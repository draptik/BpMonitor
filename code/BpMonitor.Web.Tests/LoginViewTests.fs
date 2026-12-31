module LoginViewTests

open Xunit
open Swensen.Unquote
open Falco.Markup
open BpMonitor.Core
open BpMonitor.Web
open ViewTestHelpers

[<Fact>]
let ``loginPage renders sign-in form with username and password fields`` () =
  let html = renderHtml (LoginViews.loginPage s None [])

  test <@ html.Contains "Sign in" @>
  test <@ html.Contains "Username" @>
  test <@ html.Contains "Password" @>

[<Fact>]
let ``loginPage renders an unchecked remember-me checkbox`` () =
  let html = renderHtml (LoginViews.loginPage s None [])

  test <@ html.Contains "RememberMe" @>
  test <@ html.Contains "type=\"checkbox\"" @>
  test <@ not (html.Contains "checked=") @>

[<Fact>]
let ``loginPage renders errors when provided`` () =
  let html = renderHtml (LoginViews.loginPage s None [ "Invalid name or password" ])

  test <@ html.Contains "Invalid name or password" @>

[<Fact>]
let ``loginMember shows claim form for unclaimed member`` () =
  let html = renderHtml (LoginViews.loginMember s defaultMember [])

  test <@ html.Contains "PasswordConfirm" @>
  test <@ html.Contains "Claim account" @>

[<Fact>]
let ``loginMember shows password form for claimed member`` () =
  let claimed =
    { defaultMember with
        Credential = Password "x"
    }

  let html = renderHtml (LoginViews.loginMember s claimed [])

  test <@ not (html.Contains "PasswordConfirm") @>
  test <@ html.Contains "Login" @>

[<Fact>]
let ``loginMember renders an unchecked remember-me checkbox`` () =
  let html = renderHtml (LoginViews.loginMember s defaultMember [])

  test <@ html.Contains "RememberMe" @>
  test <@ html.Contains "type=\"checkbox\"" @>
  test <@ not (html.Contains "checked=") @>

[<Fact>]
let ``loginMember renders errors`` () =
  let html =
    renderHtml (LoginViews.loginMember s defaultMember [ "Passwords do not match" ])

  test <@ html.Contains "Passwords do not match" @>

let private oidc: OidcSettings =
  {
    Authority = "https://auth.example.org"
    ClientId = "bpmonitor"
    ClientSecret = "top-secret"
    PublicUrl = "https://bp.example.org"
    DisplayName = "Tom & Co"
  }

[<Fact>]
let ``loginPage has no OIDC link when OIDC isn't configured`` () =
  let html = renderHtml (LoginViews.loginPage s None [])

  test <@ not (html.Contains Routes.loginOidc) @>

// Absolute: the login has to start on the host the provider redirects back to.
[<Fact>]
let ``loginPage links to the OIDC login on the public URL, next to the password form`` () =
  let html = renderHtml (LoginViews.loginPage s (Some oidc) [])

  test <@ html.Contains "href=\"https://bp.example.org/login/oidc\"" @>
  test <@ html.Contains "Sign in with Tom &amp; Co" @>
  test <@ html.Contains FormFields.password @>
