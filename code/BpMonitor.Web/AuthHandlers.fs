namespace BpMonitor.Web

open System
open System.Security.Claims
open System.Threading.Tasks
open Microsoft.AspNetCore.Authentication
open Microsoft.AspNetCore.Authentication.Cookies
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.Logging
open Falco.Markup
open BpMonitor.Core
open HandlerHelpers

/// Authentication combinators and login/logout handlers.
module AuthHandlers =
  // ── Auth: resolve identity from the authenticated principal ──

  [<Literal>]
  let private CredentialStampClaim = "BpMonitor:CredentialStamp"

  /// Resolves the authenticated member from the principal's NameIdentifier claim.
  /// Only valid inside a `protect`ed route — the principal is guaranteed to be present.
  /// A deactivated member, or a cookie whose credential stamp no longer matches (password
  /// reset or changed since sign-in), resolves to None, so that cookie stops working.
  let authenticatedMember (ctx: HttpContext) : FamilyMember option =
    let claim = ctx.User.FindFirst(ClaimTypes.NameIdentifier)
    let stamp = ctx.User.FindFirst(CredentialStampClaim)

    if claim = null || stamp = null then
      None
    else
      match Int32.TryParse(claim.Value) with
      | true, id ->
        (memberRepo ctx).GetById(id)
        |> Option.filter (fun m -> m.IsActive && FamilyMember.credentialStamp m.Credential = stamp.Value)
      | _ -> None

  /// LocalizedStrings for an already-resolved member — avoids re-fetching from the
  /// repo when the caller already has the member in scope (e.g. inside withMember).
  let stringsForMember (m: FamilyMember) : LocalizedStrings = LocalizedStrings.forLanguage m.Language

  /// Builds the auth claims principal for a member.
  let claimsPrincipal (m: FamilyMember) : ClaimsPrincipal =
    let claims =
      [
        Claim(ClaimTypes.NameIdentifier, string m.Id)
        Claim(ClaimTypes.Name, m.Name)
        Claim(CredentialStampClaim, FamilyMember.credentialStamp m.Credential)
      ]

    let identity =
      ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)

    ClaimsPrincipal(identity)

  // ── Auth combinators ──

  let private redirectToLogin (ctx: HttpContext) : Task =
    ctx.Response.Redirect(Routes.login)
    Task.CompletedTask

  /// Wraps a handler so it requires an authenticated user. Unauthenticated
  /// requests are redirected to /login.
  let protect (handler: HttpContext -> Task) : HttpContext -> Task =
    fun ctx ->
      if ctx.User.Identity <> null && ctx.User.Identity.IsAuthenticated then
        handler ctx
      else
        redirectToLogin ctx

  /// Resolves the authenticated member and passes it to `handler`. If the member
  /// cannot be resolved (e.g., stale principal after account removal), redirects to
  /// /login instead of throwing. Mirrors `protect` but hands the member to the handler.
  let withMember (handler: FamilyMember -> HttpContext -> Task) : HttpContext -> Task =
    fun ctx ->
      match authenticatedMember ctx with
      | None -> redirectToLogin ctx
      | Some m -> handler m ctx

  /// Like `withMember` but additionally requires the member to be an admin; others get a 403.
  /// Checks the current IsAdmin flag, not the cookie, so a demotion takes effect at once.
  let withAdmin (handler: FamilyMember -> HttpContext -> Task) : HttpContext -> Task =
    withMember (fun m ctx -> if m.IsAdmin then handler m ctx else forbidden ctx)

  /// Resolves both the authenticated member and the "id" route segment, passing both to
  /// `handler`. Redirects to /login if the member cannot be resolved; returns 400 for a
  /// noninteger id.
  let withMemberAndRouteId
    (handlerName: string)
    (handler: FamilyMember -> int -> HttpContext -> Task)
    : HttpContext -> Task =
    withMember (fun m -> withRouteId handlerName (handler m))

  /// Like `withMemberAndRouteId`, but also finds the member's own record with that id
  /// (`tryGet ctx memberId id` is member-scoped); logs and returns 404 when there is none.
  let withOwnedRecord
    (handlerName: string)
    (tryGet: HttpContext -> int -> int -> 'T option)
    (handler: FamilyMember -> 'T -> HttpContext -> Task)
    : HttpContext -> Task =
    withMemberAndRouteId handlerName (fun m id ctx ->
      match tryGet ctx m.Id id with
      | Some record -> handler m record ctx
      | None ->
        (logger ctx).LogWarning("{Handler}: record {Id} not found for member {MemberId}", handlerName, id, m.Id)
        notFound ctx)

  // ── Login / logout ──

  let loginPage: HttpContext -> Task =
    fun ctx ->
      let s = strings ctx
      let oidc = oidcSettings ctx

      let errors =
        match oidc, queryStr ctx Routes.oidcErrorParam |> Option.bind OidcLoginError.tryParse with
        | Some settings, Some NotMapped -> [ s.Login.OidcNotMapped settings.DisplayName ]
        | Some settings, Some Failed -> [ s.Login.OidcFailed settings.DisplayName ]
        | _ -> []

      htmlResponse (LoginViews.loginPage s oidc errors) ctx

  /// Signs `m` in, remembers their language for the login page, and goes home.
  let private signIn (m: FamilyMember) (rememberMe: bool) (ctx: HttpContext) : Task =
    task {
      setLanguageCookie ctx m.Language

      do!
        ctx.SignInAsync(
          CookieAuthenticationDefaults.AuthenticationScheme,
          claimsPrincipal m,
          AuthenticationProperties(IsPersistent = rememberMe)
        )

      ctx.Response.Redirect Routes.home
    }

  /// `onFailure` lets callers choose what to render on a bad password (loginPage vs. loginMember).
  let private claimedLogin
    (m: FamilyMember)
    (password: string)
    (hash: string)
    (rememberMe: bool)
    (onFailure: LocalizedStrings -> XmlNode)
    (ctx: HttpContext)
    : Task =
    task {
      let log = logger ctx

      if PasswordHashing.verify password hash then
        log.LogInformation("Member {Name} (Id={Id}) logged in", m.Name, m.Id)
        do! signIn m rememberMe ctx
      else
        log.LogWarning("Failed login attempt for member {Name} (Id={Id})", m.Name, m.Id)
        ctx.Response.StatusCode <- 401
        do! htmlResponse (onFailure (strings ctx)) ctx
    }
    :> Task

  /// Claims an unclaimed account; the setup code is checked before anything else (ADR 0012).
  let private unclaimedLogin
    (m: FamilyMember)
    (setupCode: string)
    (password: string)
    (confirm: string)
    (rememberMe: bool)
    (ctx: HttpContext)
    : Task =
    task {
      let log = logger ctx
      let s = strings ctx

      let codeMatches =
        match m.Credential with
        | PendingSetup hash -> SetupCode.verify setupCode hash
        | Password _
        | NoCredential -> false

      if not codeMatches then
        log.LogWarning("Failed claim attempt for member {Name} (Id={Id})", m.Name, m.Id)
        ctx.Response.StatusCode <- 401
        do! htmlResponse (LoginViews.loginMember s m [ s.Login.InvalidSetupCode ]) ctx
      elif String.IsNullOrWhiteSpace(password) then
        ctx.Response.StatusCode <- 422
        do! htmlResponse (LoginViews.loginMember s m [ s.Login.PasswordCannotBeEmpty ]) ctx
      elif password <> confirm then
        ctx.Response.StatusCode <- 422
        do! htmlResponse (LoginViews.loginMember s m [ s.Login.PasswordsDoNotMatch ]) ctx
      elif password.Length < minPasswordLength ctx then
        ctx.Response.StatusCode <- 422
        do! htmlResponse (LoginViews.loginMember s m [ s.Login.PasswordTooShort(minPasswordLength ctx) ]) ctx
      else
        let hashed = PasswordHashing.hash password
        let claimed = { m with Credential = Password hashed }
        (memberRepo ctx).Update(claimed)
        log.LogInformation("Member {Name} (Id={Id}) claimed their account", m.Name, m.Id)
        do! signIn claimed rememberMe ctx
    }
    :> Task

  let loginWithCredentials: HttpContext -> Task =
    fun ctx ->
      task {
        let s = strings ctx
        let! form = ctx.Request.ReadFormAsync()
        let username = form[FormFields.username].ToString().Trim()
        let password = form[FormFields.password].ToString()
        let rememberMe = form.ContainsKey(FormFields.rememberMe)

        let found =
          (memberRepo ctx).GetAll()
          |> List.tryFind (fun m -> m.IsActive && m.Name.Equals(username, StringComparison.OrdinalIgnoreCase))

        match found with
        | None ->
          ctx.Response.StatusCode <- 401
          do! htmlResponse (LoginViews.loginPage s (oidcSettings ctx) [ s.Login.InvalidNameOrPassword ]) ctx
        | Some m ->
          match m.Credential with
          | Password hash ->
            do!
              claimedLogin
                m
                password
                hash
                rememberMe
                (fun s -> LoginViews.loginPage s (oidcSettings ctx) [ s.Login.InvalidNameOrPassword ])
                ctx
          | PendingSetup _
          | NoCredential ->
            // Unclaimed: redirect to per-member claim page
            ctx.Response.Redirect(Routes.loginMember m.Id)
      }
      :> Task

  let loginMember: HttpContext -> Task =
    withRouteMember "loginMember" (fun m ctx ->
      let s = strings ctx

      if not m.IsActive then
        ctx.Response.StatusCode <- 403
        ctx.Response.WriteAsync(s.Login.AccountInactive)
      else
        htmlResponse (LoginViews.loginMember s m []) ctx)

  let loginSubmit: HttpContext -> Task =
    withRouteMember "loginSubmit" (fun m ctx ->
      task {
        let s = strings ctx

        if not m.IsActive then
          ctx.Response.StatusCode <- 403
          do! ctx.Response.WriteAsync(s.Login.AccountInactive)
        else
          let! form = ctx.Request.ReadFormAsync()
          let password = form[FormFields.password].ToString()
          let rememberMe = form.ContainsKey(FormFields.rememberMe)

          match m.Credential with
          | Password hash ->
            do!
              claimedLogin
                m
                password
                hash
                rememberMe
                (fun s -> LoginViews.loginMember s m [ s.Login.IncorrectPassword ])
                ctx
          | PendingSetup _
          | NoCredential ->
            do!
              unclaimedLogin
                m
                (form[FormFields.setupCode].ToString())
                password
                (form[FormFields.passwordConfirm].ToString())
                rememberMe
                ctx
      }
      :> Task)

  let logout: HttpContext -> Task =
    fun ctx ->
      task {
        do! ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme)
        ctx.Response.Redirect Routes.login
      }
      :> Task
