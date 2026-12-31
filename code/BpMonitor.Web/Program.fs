module Program

open System
open System.IO
open Falco
open Microsoft.AspNetCore.Authentication.Cookies
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.DataProtection
open Microsoft.AspNetCore.Http
open Microsoft.AspNetCore.HttpOverrides
open Microsoft.EntityFrameworkCore
open Microsoft.Extensions.Configuration
open Microsoft.Extensions.DependencyInjection
open Serilog
open Serilog.Events
open BpMonitor.Core
open BpMonitor.Data
open BpMonitor.Web

[<EntryPoint>]
let main args =
  if Array.contains "--healthcheck" args then
    use client = new Net.Http.HttpClient(Timeout = TimeSpan.FromSeconds 3.0)
    exit (HealthProbe.run client "http://127.0.0.1:5000/health")

  // Bootstrap logger captures startup failures before the host is built.
  Log.Logger <- LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger()

  try
    let builder = WebApplication.CreateBuilder(args)

    // Replace the default logging pipeline with Serilog, configured from appsettings.
    builder.Host.UseSerilog(fun ctx _services cfg ->
      cfg.ReadFrom.Configuration(ctx.Configuration).Enrich.FromLogContext() |> ignore)
    |> ignore

    let connectionString =
      builder.Configuration.GetConnectionString("DefaultConnection")

    builder.Services.AddDbContext<BpMonitorDbContext>(fun opts -> opts.UseSqlite(connectionString) |> ignore)
    |> ignore

    builder.Services.AddSingleton<TimeProvider>(TimeProvider.System) |> ignore

    builder.Services.AddScoped<IReadingRepository>(fun sp ->
      EfReadingRepository(sp.GetRequiredService<BpMonitorDbContext>(), sp.GetRequiredService<TimeProvider>()))
    |> ignore

    builder.Services.AddScoped<IFamilyMemberRepository>(fun sp ->
      EfFamilyMemberRepository(sp.GetRequiredService<BpMonitorDbContext>(), sp.GetRequiredService<TimeProvider>()))
    |> ignore

    builder.Services.AddScoped<IMedicationRepository>(fun sp ->
      EfMedicationRepository(sp.GetRequiredService<BpMonitorDbContext>(), sp.GetRequiredService<TimeProvider>()))
    |> ignore

    let secureCookies = builder.Configuration.GetValue<bool>("BpMonitor:SecureCookies")
    let rememberMeDays = Config.readRememberMeDays builder.Configuration

    let oidc =
      Config.readOidc builder.Configuration
      |> Result.defaultWith (fun error -> failwith error)

    let authentication =
      builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)

    authentication.AddCookie(fun o ->
      o.LoginPath <- PathString("/login")
      o.Cookie.HttpOnly <- true
      // Lax (not Strict): a Strict cookie is withheld on top-level navigations that
      // arrive from outside the site — e.g. tapping a BpMonitor link from another
      // Android app — which looks like an unexplained logout even with "remember me"
      // checked. Lax still withholds the cookie on cross-site POSTs, which is what
      // matters here since the app has no antiforgery tokens.
      o.Cookie.SameSite <- SameSiteMode.Lax

      o.Cookie.SecurePolicy <-
        if secureCookies then
          CookieSecurePolicy.Always
        else
          CookieSecurePolicy.SameAsRequest

      o.SlidingExpiration <- true
      // Only takes effect for persistent ("remember me") logins; a non-persistent
      // sign-in still produces a session cookie that dies with the browser process.
      o.ExpireTimeSpan <- TimeSpan.FromDays(float rememberMeDays))
    |> ignore

    // Optional; the provider is only contacted when someone uses it, so it can be down at startup.
    match oidc with
    | Some settings ->
      authentication.AddOpenIdConnect(OidcLogin.scheme, OidcLogin.configure settings)
      |> ignore

      Log.Information("OIDC login is on ({Authority})", settings.Authority)
    | None -> ()

    // Data Protection keys encrypt/validate the auth cookie. Left unset, they land in
    // the container's ephemeral home directory, so a "remember me" cookie would stop
    // validating on every redeploy. Pointing this at the same volume as the SQLite
    // database keeps it stable across container recreation.
    let dataProtectionKeyPath = builder.Configuration["BpMonitor:DataProtectionKeyPath"]

    let dataProtection =
      builder.Services.AddDataProtection().SetApplicationName("BpMonitor")

    if not (String.IsNullOrWhiteSpace dataProtectionKeyPath) then
      dataProtection.PersistKeysToFileSystem(DirectoryInfo(dataProtectionKeyPath))
      |> ignore

    builder.Services.Configure<ForwardedHeadersOptions>(fun (opts: ForwardedHeadersOptions) ->
      opts.ForwardedHeaders <- ForwardedHeaders.XForwardedFor ||| ForwardedHeaders.XForwardedProto)
    |> ignore

    builder.Services.AddAuthorization() |> ignore

    let app = builder.Build()

    // Apply schema migrations once at startup against a transient scope.
    let minPasswordLength = Config.readMinPasswordLength builder.Configuration

    if minPasswordLength < 8 then
      Log.Warning("Minimum password length is {MinPasswordLength} — for development only", minPasswordLength)

    Log.Information("Applying schema migrations…")
    use scope = app.Services.CreateScope()
    let sp = scope.ServiceProvider
    SchemaMigrations.apply (sp.GetRequiredService<TimeProvider>()) (sp.GetRequiredService<BpMonitorDbContext>())

    // Optionally seed the Simpson-family demo dataset (off by default).
    let seedDemo = builder.Configuration.GetValue<bool>("BpMonitor:SeedDemoData")
    let members = sp.GetRequiredService<IFamilyMemberRepository>()
    let readings = sp.GetRequiredService<IReadingRepository>()

    if seedDemo && DemoSeeder.isEmpty members readings then
      Log.Information("Seeding Simpson-family demo data…")

      DemoSeeder.seedIfEmpty
        members
        readings
        (sp.GetRequiredService<IMedicationRepository>())
        (Config.readRanges builder.Configuration)
        (sp.GetRequiredService<TimeProvider>())

    // Members without a credential can't be claimed until they get a setup code (ADR 0012).
    for m, code in SetupCode.issueMissing (members.GetAll()) do
      members.Update m
      Log.Information("Setup code for member {Name} (Id={Id}): {SetupCode}", m.Name, m.Id, code)

    // One structured log line per request (method, path, status, elapsed ms).
    // Successful /health polls are dropped to Verbose (below the configured minimum
    // level) so a container HEALTHCHECK doesn't flood stdout; a failing probe still
    // logs at Error.
    app.UseSerilogRequestLogging(fun opts ->
      opts.GetLevel <-
        fun httpCtx _elapsed ex ->
          if ex <> null || httpCtx.Response.StatusCode >= 500 then
            LogEventLevel.Error
          elif httpCtx.Request.Path.StartsWithSegments(PathString Routes.health) then
            LogEventLevel.Verbose
          else
            LogEventLevel.Information)
    |> ignore

    app.UseForwardedHeaders() |> ignore

    app.UseStaticFiles().UseRouting().UseAuthentication().UseAuthorization().UseFalco(Endpoints.all)
    |> ignore

    app.Lifetime.ApplicationStarted.Register(fun () ->
      Log.Information("BpMonitor.Web {Version} starting on {Urls}", Version.current, app.Urls))
    |> ignore

    app.Run()
    0
  with ex ->
    Log.Fatal(ex, "BpMonitor.Web terminated unexpectedly")

    Log.CloseAndFlush()
    1
