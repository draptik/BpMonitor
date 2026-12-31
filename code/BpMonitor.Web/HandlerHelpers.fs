namespace BpMonitor.Web

open System
open System.Text.Json
open System.Threading.Tasks
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.Configuration
open Microsoft.Extensions.DependencyInjection
open Microsoft.Extensions.Logging
open Falco.Markup
open BpMonitor.Core
open BpMonitor.Data

/// DI accessors, response primitives, route helpers, and form parsing shared by all handler modules.
module HandlerHelpers =
  let repo (ctx: HttpContext) =
    ctx.RequestServices.GetRequiredService<IReadingRepository>()

  let memberRepo (ctx: HttpContext) =
    ctx.RequestServices.GetRequiredService<IFamilyMemberRepository>()

  let medicationRepo (ctx: HttpContext) =
    ctx.RequestServices.GetRequiredService<IMedicationRepository>()

  let dbContext (ctx: HttpContext) =
    ctx.RequestServices.GetRequiredService<BpMonitorDbContext>()

  let ranges (ctx: HttpContext) =
    Config.readRanges (ctx.RequestServices.GetRequiredService<IConfiguration>())

  let minPasswordLength (ctx: HttpContext) =
    Config.readMinPasswordLength (ctx.RequestServices.GetRequiredService<IConfiguration>())

  /// The OIDC settings, if OIDC login is on; startup already rejected an invalid configuration.
  let oidcSettings (ctx: HttpContext) : OidcSettings option =
    Config.readOidc (ctx.RequestServices.GetRequiredService<IConfiguration>())
    |> Result.defaultValue None

  let timeProvider (ctx: HttpContext) =
    ctx.RequestServices.GetRequiredService<TimeProvider>()

  let logger (ctx: HttpContext) =
    ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("BpMonitor.Web.Handlers")

  let languageCookieName = "bpmonitor_lang"

  let private languageFromCookie (ctx: HttpContext) : Language option =
    match ctx.Request.Cookies.TryGetValue languageCookieName with
    | true, v -> Language.tryParse v
    | _ -> None

  /// An Accept-Language entry's q-weight; a missing or malformed one counts as 1.
  let private qWeight (parameters: string array) : float =
    parameters
    |> Array.tryPick (fun p ->
      match p.Split('=') with
      | [| key; value |] when key.Trim().Equals("q", StringComparison.OrdinalIgnoreCase) ->
        match
          Double.TryParse(value.Trim(), Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture)
        with
        | true, q -> Some q
        | _ -> None
      | _ -> None)
    |> Option.defaultValue 1.0

  /// The supported language with the highest q-weight; q=0 means "not acceptable".
  let private languageFromAcceptHeader (ctx: HttpContext) : Language option =
    let header = ctx.Request.Headers.AcceptLanguage.ToString()

    if String.IsNullOrWhiteSpace header then
      None
    else
      header.Split(',')
      |> Array.toList
      |> List.choose (fun part ->
        let pieces = part.Split(';')

        Language.tryParse (pieces[0].Trim())
        |> Option.map (fun lang -> lang, qWeight pieces[1..]))
      |> List.filter (fun (_, q) -> q > 0.0)
      // List.sortByDescending is stable, so equal weights keep header order.
      |> List.sortByDescending snd
      |> List.tryHead
      |> Option.map fst

  /// Resolves the UI language for an unauthenticated request: cookie, then
  /// Accept-Language, then the deployment's configured default.
  let strings (ctx: HttpContext) : LocalizedStrings =
    let lang =
      languageFromCookie ctx
      |> Option.orElseWith (fun () -> languageFromAcceptHeader ctx)
      |> Option.defaultWith (fun () ->
        Config.readDefaultLanguage (ctx.RequestServices.GetRequiredService<IConfiguration>()))

    LocalizedStrings.forLanguage lang

  /// Persists the member's chosen language so unauthenticated pages (e.g. /login,
  /// reached again after signing out) render in the same language.
  let setLanguageCookie (ctx: HttpContext) (lang: Language) : unit =
    ctx.Response.Cookies.Append(
      languageCookieName,
      Language.code lang,
      CookieOptions(HttpOnly = false, SameSite = SameSiteMode.Lax, Expires = DateTimeOffset.UtcNow.AddYears(1))
    )

  let htmlResponse (node: XmlNode) (ctx: HttpContext) : Task =
    ctx.Response.ContentType <- "text/html; charset=utf-8"
    ctx.Response.WriteAsync(renderHtml node)

  let private jsonOptions =
    JsonSerializerOptions(PropertyNamingPolicy = JsonNamingPolicy.CamelCase)

  let jsonResponse (status: int) (payload: obj) (ctx: HttpContext) : Task =
    ctx.Response.StatusCode <- status
    ctx.Response.ContentType <- "application/json; charset=utf-8"
    ctx.Response.WriteAsync(JsonSerializer.Serialize(payload, jsonOptions))

  let badRequest (ctx: HttpContext) : Task =
    ctx.Response.StatusCode <- 400
    ctx.Response.WriteAsync("Bad request")

  let notFound (ctx: HttpContext) : Task =
    ctx.Response.StatusCode <- 404
    ctx.Response.WriteAsync("Not found")

  let forbidden (ctx: HttpContext) : Task =
    ctx.Response.StatusCode <- 403
    ctx.Response.WriteAsync("Forbidden")

  let routeInt (ctx: HttpContext) (key: string) : int option =
    match ctx.Request.RouteValues.TryGetValue key with
    | true, v ->
      match Int32.TryParse(string v) with
      | true, n -> Some n
      | _ -> None
    | _ -> None

  let routeStr (ctx: HttpContext) (key: string) : string option =
    match ctx.Request.RouteValues.TryGetValue key with
    | true, v ->
      let s = string v

      if String.IsNullOrEmpty s then None else Some s
    | _ -> None

  let queryStr (ctx: HttpContext) (key: string) : string option =
    match ctx.Request.Query[key].ToString() with
    | "" -> None
    | v -> Some v

  let formModel (ctx: HttpContext) : Task<Binding.FormModel> =
    task {
      let! form = ctx.Request.ReadFormAsync()
      // A missing field reads as "".
      let get (k: string) = form[k].ToString()

      return
        {
          Binding.Systolic = get FormFields.systolic
          Binding.Diastolic = get FormFields.diastolic
          Binding.HeartRate = get FormFields.heartRate
          Binding.Timestamp = get FormFields.timestamp
          Binding.Comments = get FormFields.comments
          Binding.ReturnTo = get FormFields.returnTo
        }
    }

  let sortedReadings (memberId: int) (ctx: HttpContext) =
    (repo ctx).GetAll(memberId) |> List.sortByDescending _.Timestamp

  let private logBadRouteId (handlerName: string) (ctx: HttpContext) =
    (logger ctx)
      .LogWarning(
        "{Handler}: bad route value for {RouteId}",
        handlerName,
        routeStr ctx "id" |> Option.defaultValue "<missing>"
      )

  /// Matches an HttpContext whose "id" route segment parses as an int.
  let private (|RouteId|_|) (ctx: HttpContext) : int option = routeInt ctx "id"

  /// Resolves the "id" route segment to an int, logging and returning 400 for a noninteger id.
  let withRouteId (handlerName: string) (handler: int -> HttpContext -> Task) : HttpContext -> Task =
    fun ctx ->
      match ctx with
      | RouteId id -> handler id ctx
      | _ ->
        logBadRouteId handlerName ctx
        badRequest ctx

  /// Resolves the "id" route segment to a FamilyMember, logging and returning
  /// 400 for a noninteger id or 404 when no member with that id exists.
  let withRouteMember (handlerName: string) (handler: FamilyMember -> HttpContext -> Task) : HttpContext -> Task =
    fun ctx ->
      match ctx with
      | RouteId id ->
        match (memberRepo ctx).GetById(id) with
        | None ->
          (logger ctx).LogWarning("{Handler}: member {Id} not found", handlerName, id)
          notFound ctx
        | Some m -> handler m ctx
      | _ ->
        logBadRouteId handlerName ctx
        badRequest ctx
