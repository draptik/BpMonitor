namespace BpMonitor.Web

open System
open System.Security.Claims
open System.Threading.Tasks
open Microsoft.AspNetCore.Authentication
open Microsoft.AspNetCore.Authentication.Cookies
open Microsoft.AspNetCore.Authentication.OpenIdConnect
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.Logging
open Microsoft.IdentityModel.Protocols.OpenIdConnect
open BpMonitor.Core
open HandlerHelpers

/// The optional login through an OIDC provider such as Authelia (ADR 0013). It ends in the
/// same cookie as a password login, so everything behind the login works the same.
module OidcLogin =
  let scheme = OpenIdConnectDefaults.AuthenticationScheme

  [<Literal>]
  let private UsernameClaim = "preferred_username"

  /// The active member linked to the signed-in provider account.
  let tryFindMember (members: FamilyMember list) (user: ClaimsPrincipal) : FamilyMember option =
    user.FindFirst UsernameClaim
    |> Option.ofObj
    |> Option.bind (fun claim -> FamilyMember.tryFindByOidcUsername claim.Value members)

  let private backToLogin (error: OidcLoginError) (ctx: HttpContext) =
    ctx.Response.Redirect(Routes.loginWithOidcError error)

  /// Swaps the provider's identity for the member's; the handler then issues the cookie.
  let private onTicketReceived (ctx: TicketReceivedContext) : Task =
    let log = logger ctx.HttpContext

    match tryFindMember ((memberRepo ctx.HttpContext).GetAll()) ctx.Principal with
    | Some m ->
      log.LogInformation("Member {Name} (Id={Id}) logged in through OIDC", m.Name, m.Id)
      setLanguageCookie ctx.HttpContext m.Language
      ctx.Principal <- AuthHandlers.claimsPrincipal m
    | None ->
      let username = ctx.Principal.FindFirstValue UsernameClaim
      log.LogWarning("OIDC login refused: no active member has the OIDC username {OidcUsername}", username)
      backToLogin NotMapped ctx.HttpContext
      ctx.HandleResponse()

    Task.CompletedTask

  let private onRemoteFailure (ctx: RemoteFailureContext) : Task =
    (logger ctx.HttpContext).LogWarning(ctx.Failure, "OIDC login failed")
    backToLogin Failed ctx.HttpContext
    ctx.HandleResponse()
    Task.CompletedTask

  let configure (settings: OidcSettings) (o: OpenIdConnectOptions) : unit =
    o.SignInScheme <- CookieAuthenticationDefaults.AuthenticationScheme
    o.Authority <- settings.Authority
    // Config.readOidc allows plain HTTP only for a provider on the same machine.
    o.RequireHttpsMetadata <- not (Uri(settings.Authority).IsLoopback)
    o.ClientId <- settings.ClientId
    o.ClientSecret <- settings.ClientSecret
    o.CallbackPath <- PathString Routes.loginOidcCallback
    o.BackchannelTimeout <- TimeSpan.FromSeconds 10.0

    o.ResponseType <- OpenIdConnectResponseType.Code
    o.ResponseMode <- OpenIdConnectResponseMode.Query
    o.UsePkce <- true
    o.Scope.Clear()
    o.Scope.Add "openid"
    o.Scope.Add "profile"

    // Authelia keeps preferred_username out of the ID token, so it comes from the userinfo endpoint.
    o.GetClaimsFromUserInfoEndpoint <- true
    o.MapInboundClaims <- false
    o.ClaimActions.MapUniqueJsonKey(UsernameClaim, UsernameClaim)

    // Behind a TLS proxy the app itself sees plain HTTP, so the public URL decides here.
    let securePolicy =
      if settings.PublicUrl.StartsWith("https:", StringComparison.OrdinalIgnoreCase) then
        CookieSecurePolicy.Always
      else
        CookieSecurePolicy.SameAsRequest

    for cookie in [ o.CorrelationCookie; o.NonceCookie ] do
      cookie.SameSite <- SameSiteMode.Lax
      cookie.SecurePolicy <- securePolicy

    o.Events.OnRedirectToIdentityProvider <-
      fun ctx ->
        ctx.ProtocolMessage.RedirectUri <- $"{settings.PublicUrl}{Routes.loginOidcCallback}"
        Task.CompletedTask

    o.Events.OnTicketReceived <- onTicketReceived
    o.Events.OnRemoteFailure <- onRemoteFailure

  /// Sends the browser to the provider; the login that comes back is always "remembered".
  let start (ctx: HttpContext) : Task =
    match oidcSettings ctx with
    | None -> notFound ctx
    | Some _ ->
      task {
        try
          do! ctx.ChallengeAsync(scheme, AuthenticationProperties(RedirectUri = Routes.home, IsPersistent = true))
        with ex when not ctx.Response.HasStarted ->
          (logger ctx).LogWarning(ex, "OIDC provider can't be reached")
          backToLogin Failed ctx
      }
