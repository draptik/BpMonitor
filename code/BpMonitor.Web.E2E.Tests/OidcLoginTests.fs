module BpMonitor.Web.E2E.OidcLoginTests

open System.Threading.Tasks
open BpMonitor.Web.E2E
open Microsoft.Playwright
open Xunit

/// Clicks the OIDC link on the login page and signs in at the provider as `username`.
let private signInAtProvider (baseUrl: string) (username: string) (page: IPage) : Task =
  task {
    let! _ = page.GotoAsync($"{baseUrl}/login")
    do! page.ClickAsync("a.oidc-login")
    do! page.FillAsync("#provider-username", username)
    do! page.ClickAsync("#allow")
  }

/// The admin's side: links the member to a username at the provider on the member form.
let private linkMember (baseUrl: string) (memberName: string) (username: string) (page: IPage) : Task =
  task {
    let! _ = page.GotoAsync($"{baseUrl}/login")
    do! page.FillAsync("#Username", "Me")
    do! page.FillAsync("#Password", TestAccount.password)
    do! page.ClickAsync("button[type=submit]")
    do! page.WaitForURLAsync($"{baseUrl}/")

    let! _ = page.GotoAsync($"{baseUrl}/members")

    let name = page.GetByText(memberName, PageGetByTextOptions(Exact = true))

    do! page.Locator("tr", PageLocatorOptions(Has = name)).Locator("a[href$='/edit']").ClickAsync()
    do! page.FillAsync("#OidcUsername", username)
    do! page.ClickAsync("form[action^='/members/'] button[type=submit]")
    do! page.WaitForURLAsync($"{baseUrl}/members")
  }

type OidcLoginTests(fixture: ChromiumFixture) =
  interface IClassFixture<ChromiumFixture>

  // The fixture's member is unclaimed: no BpMonitor password is involved at any point.
  [<Fact>]
  member _.``a linked member signs in through the provider without a password and stays signed in``() : Task =
    task {
      let username = $"{fixture.MemberName}-at-provider"
      // Untraced: a test has only one trace file, and the member's side is the interesting one.
      let! adminContext = fixture.Browser.NewContextAsync()
      let! adminPage = adminContext.NewPageAsync()
      do! linkMember fixture.BaseUrl fixture.MemberName username adminPage
      do! adminContext.CloseAsync()

      use! traced = fixture.NewTracedPageAsync()
      let page = traced.Page
      do! signInAtProvider fixture.BaseUrl username page
      do! page.WaitForURLAsync($"{fixture.BaseUrl}/")

      let! body = page.Locator("body").TextContentAsync()
      Assert.Contains(fixture.MemberName, body)

      let! cookies = page.Context.CookiesAsync()
      let session = cookies |> Seq.find (fun c -> c.Name = ".AspNetCore.Cookies")
      // -1 marks a session cookie, which would be gone after closing the browser.
      Assert.True(session.Expires > 0f)
    }

  // Its username equals an existing member's name, which must not be enough.
  [<Fact>]
  member _.``an account that isn't linked to a member is refused``() : Task =
    task {
      use! traced = fixture.NewTracedPageAsync()
      let page = traced.Page
      do! signInAtProvider fixture.BaseUrl "Me" page
      do! page.WaitForURLAsync($"{fixture.BaseUrl}/login?oidcError=not-mapped")

      let! alert = page.Locator("[role=alert]").TextContentAsync()
      Assert.Contains("No active member is linked", alert)

      let! _ = page.GotoAsync($"{fixture.BaseUrl}/history")
      Assert.EndsWith("/login", page.Url)
    }

  [<Fact>]
  member _.``canceling at the provider leads back to the login page``() : Task =
    task {
      use! traced = fixture.NewTracedPageAsync()
      let page = traced.Page
      let! _ = page.GotoAsync($"{fixture.BaseUrl}/login")
      do! page.ClickAsync("a.oidc-login")
      do! page.ClickAsync("#deny")
      do! page.WaitForURLAsync($"{fixture.BaseUrl}/login?oidcError=failed")

      let! alert = page.Locator("[role=alert]").TextContentAsync()
      Assert.Contains("Signing in with Authelia failed", alert)
    }
