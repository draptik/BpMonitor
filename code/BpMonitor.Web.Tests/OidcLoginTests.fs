module OidcLoginTests

open System
open System.Security.Claims
open System.Web
open Microsoft.AspNetCore.Authentication
open Microsoft.AspNetCore.Authentication.Cookies
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.DependencyInjection
open Microsoft.IdentityModel.Protocols.OpenIdConnect
open Xunit
open Swensen.Unquote
open BpMonitor.Core
open BpMonitor.Web
open BpMonitor.TestSupport.TestBuilders

let private settings: OidcSettings =
  {
    Authority = "https://auth.example.org"
    ClientId = "bpmonitor"
    ClientSecret = "secret"
    PublicUrl = "https://bp.example.org"
    DisplayName = "Authelia"
  }

/// Runs the login against `settings`; `discovered` replaces the provider's discovery document.
let private startLogin (settings: OidcSettings) (discovered: OpenIdConnectConfiguration option) : HttpContext =
  let ctx = TestHost.contextWithConfig TestHost.oidcSettings []
  let services = ServiceCollection()
  services.AddLogging() |> ignore

  services.AddSingleton(ctx.RequestServices.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>())
  |> ignore

  services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie()
    .AddOpenIdConnect(
      OidcLogin.scheme,
      fun o ->
        OidcLogin.configure settings o
        discovered |> Option.iter (fun d -> o.Configuration <- d)
    )
  |> ignore

  ctx.RequestServices <- services.BuildServiceProvider()
  // The container sees plain HTTP on an internal host, whatever the browser used.
  ctx.Request.Scheme <- "http"
  ctx.Request.Host <- HostString "10.88.0.2:5000"
  TestHost.run OidcLogin.start ctx
  ctx

let private discovery =
  OpenIdConnectConfiguration(AuthorizationEndpoint = "https://auth.example.org/authorize")

let private authorizeQuery (ctx: HttpContext) =
  HttpUtility.ParseQueryString(Uri(ctx.Response.Headers.Location.ToString()).Query)

[<Fact>]
let ``start sends the browser to the provider with a redirect URI on the public URL`` () =
  let query = authorizeQuery (startLogin settings (Some discovery))

  test <@ query["redirect_uri"] = "https://bp.example.org/login/oidc/callback" @>

[<Fact>]
let ``start asks for a code with PKCE and only the profile scope`` () =
  let query = authorizeQuery (startLogin settings (Some discovery))

  test
    <@ (query["response_type"], query["code_challenge_method"], query["scope"]) = ("code", "S256", "openid profile") @>

// SameSite=None would need form_post and Secure; the callback is a plain top-level GET.
[<Theory>]
[<InlineData("https://bp.example.org", true)>]
[<InlineData("http://bp.lan", false)>]
let ``start sets Lax cookies that are Secure exactly when the public URL is HTTPS`` (publicUrl: string) (secure: bool) =
  let ctx = startLogin { settings with PublicUrl = publicUrl } (Some discovery)

  let cookies = ctx.Response.Headers.SetCookie.ToArray() |> Array.toList

  test <@ not cookies.IsEmpty @>
  test <@ cookies |> List.forall _.Contains("samesite=lax") @>
  test <@ cookies |> List.forall (fun c -> c.Contains "secure" = secure) @>

[<Fact>]
let ``start goes back to the login page when the provider can't be reached`` () =
  let ctx =
    startLogin
      { settings with
          Authority = "http://127.0.0.1:1"
      }
      None

  test <@ ctx.Response.Headers.Location.ToString() = "/login?oidcError=failed" @>

[<Fact>]
let ``start returns 404 when OIDC isn't configured`` () =
  let ctx = TestHost.contextWithConfig [] []
  TestHost.run OidcLogin.start ctx

  test <@ ctx.Response.StatusCode = 404 @>

let private principal (claims: (string * string) list) =
  ClaimsPrincipal(ClaimsIdentity(claims |> List.map Claim))

let private bart =
  { mkMember 1 "Bart" false true with
      OidcUsername = Some "bart.s"
  }

[<Fact>]
let ``tryFindMember finds the member by preferred_username`` () =
  let user = principal [ "sub", "opaque"; "preferred_username", "bart.s" ]
  test <@ OidcLogin.tryFindMember [ bart ] user = Some bart @>

[<Fact>]
let ``tryFindMember finds nobody without a preferred_username`` () =
  let user = principal [ "sub", "bart.s"; "name", "bart.s" ]
  test <@ OidcLogin.tryFindMember [ bart ] user = None @>
