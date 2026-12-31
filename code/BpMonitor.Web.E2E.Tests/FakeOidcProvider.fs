namespace BpMonitor.Web.E2E

open System
open System.Buffers.Text
open System.Collections.Concurrent
open System.Net
open System.Security.Cryptography
open System.Text
open System.Text.Json
open System.Threading.Tasks
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Hosting
open Microsoft.AspNetCore.Hosting.Server
open Microsoft.AspNetCore.Hosting.Server.Features
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.DependencyInjection
open Microsoft.Extensions.Logging

/// Minimal OIDC provider that mimics Authelia (PAR, PKCE, username only in userinfo) and lets anyone in.
type FakeOidcProvider() =
  let clientId = "bpmonitor-e2e"
  let clientSecret = "e2e-secret"
  let key = RSA.Create 2048
  /// Pushed requests by request_uri, granted requests by code, usernames by access token.
  let pushed = ConcurrentDictionary<string, Map<string, string>>()
  let granted = ConcurrentDictionary<string, Map<string, string> * string>()
  let tokens = ConcurrentDictionary<string, string>()
  let mutable app: WebApplication = null
  let mutable issuer = ""

  let base64Url (bytes: byte array) : string =
    Base64Url.EncodeToString(ReadOnlySpan bytes)

  let randomId () =
    base64Url (RandomNumberGenerator.GetBytes 16)

  let json (status: int) (payload: obj) (ctx: HttpContext) : Task =
    ctx.Response.StatusCode <- status
    ctx.Response.WriteAsJsonAsync payload

  let invalid (reason: string) =
    json
      400
      {|
        error = "invalid_request"
        error_description = reason
      |}

  let readForm (ctx: HttpContext) =
    task {
      let! form = ctx.Request.ReadFormAsync()
      return form |> Seq.map (fun f -> f.Key, f.Value.ToString()) |> Map.ofSeq
    }

  let isClient (form: Map<string, string>) =
    form.TryFind "client_id" = Some clientId
    && form.TryFind "client_secret" = Some clientSecret

  let idToken (nonce: string) (username: string) =
    let now = DateTimeOffset.UtcNow.ToUnixTimeSeconds()

    let encode (part: obj) =
      base64Url (JsonSerializer.SerializeToUtf8Bytes part)

    let header =
      encode
        {|
          alg = "RS256"
          kid = "e2e"
          typ = "JWT"
        |}

    let payload =
      encode
        {|
          iss = issuer
          aud = clientId
          sub = $"sub-{username}"
          nonce = nonce
          iat = now
          exp = now + 300L
        |}

    let signature =
      key.SignData(Encoding.ASCII.GetBytes $"{header}.{payload}", HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)

    $"{header}.{payload}.{base64Url signature}"

  let discovery (ctx: HttpContext) : Task =
    json
      200
      {|
        issuer = issuer
        authorization_endpoint = $"{issuer}/authorize"
        pushed_authorization_request_endpoint = $"{issuer}/par"
        token_endpoint = $"{issuer}/token"
        userinfo_endpoint = $"{issuer}/userinfo"
        jwks_uri = $"{issuer}/jwks"
      |}
      ctx

  let jwks (ctx: HttpContext) : Task =
    let p = key.ExportParameters false

    json
      200
      {|
        keys =
          [|
            {|
              kty = "RSA"
              ``use`` = "sig"
              alg = "RS256"
              kid = "e2e"
              n = base64Url p.Modulus
              e = base64Url p.Exponent
            |}
          |]
      |}
      ctx

  let par (ctx: HttpContext) : Task =
    task {
      let! form = readForm ctx

      if not (isClient form) then
        do! invalid "client_secret_post expected" ctx
      elif form.TryFind "code_challenge_method" <> Some "S256" then
        do! invalid "PKCE with S256 expected" ctx
      else
        let requestUri = $"urn:e2e:{randomId ()}"
        pushed[requestUri] <- form

        do!
          json
            201
            {|
              request_uri = requestUri
              expires_in = 60
            |}
            ctx
    }

  let signInPage (ctx: HttpContext) : Task =
    let requestUri = WebUtility.HtmlEncode(ctx.Request.Query["request_uri"].ToString())
    ctx.Response.ContentType <- "text/html"

    ctx.Response.WriteAsync(
      $"""<form method="post" action="/authorize">
            <input type="hidden" name="request_uri" value="{requestUri}">
            <input id="provider-username" name="username">
            <button id="allow" name="decision" value="allow">Sign in</button>
            <button id="deny" name="decision" value="deny">Cancel</button>
          </form>"""
    )

  let decide (ctx: HttpContext) : Task =
    task {
      let! form = readForm ctx
      let request = pushed[form["request_uri"]]
      let redirectUri = request["redirect_uri"]
      let state = Uri.EscapeDataString request["state"]

      if form["decision"] = "allow" then
        let code = randomId ()
        granted[code] <- (request, form["username"])
        ctx.Response.Redirect $"{redirectUri}?state={state}&code={code}"
      else
        ctx.Response.Redirect $"{redirectUri}?state={state}&error=access_denied"
    }

  let token (ctx: HttpContext) : Task =
    task {
      let! form = readForm ctx

      match granted.TryRemove form["code"] with
      | true, (request, username) when isClient form ->
        let challenge =
          base64Url (SHA256.HashData(Encoding.ASCII.GetBytes form["code_verifier"]))

        if challenge <> request["code_challenge"] then
          do! invalid "wrong code_verifier" ctx
        elif form["redirect_uri"] <> request["redirect_uri"] then
          do! invalid "wrong redirect_uri" ctx
        else
          let accessToken = randomId ()
          tokens[accessToken] <- username

          do!
            json
              200
              {|
                access_token = accessToken
                token_type = "Bearer"
                expires_in = 300
                id_token = idToken request["nonce"] username
              |}
              ctx
      | _ -> do! invalid "unknown code or client" ctx
    }

  let userinfo (ctx: HttpContext) : Task =
    let accessToken =
      ctx.Request.Headers.Authorization.ToString().Replace("Bearer ", "")

    match tokens.TryGetValue accessToken with
    | true, username ->
      json
        200
        {|
          sub = $"sub-{username}"
          preferred_username = username
        |}
        ctx
    | _ -> json 401 {| error = "invalid_token" |} ctx

  /// The app's settings for this provider, as environment variables.
  member _.AppSettings(publicUrl: string) : (string * string) list =
    [
      "BpMonitor__Oidc__Authority", issuer
      "BpMonitor__Oidc__ClientId", clientId
      "BpMonitor__Oidc__ClientSecret", clientSecret
      "BpMonitor__Oidc__PublicUrl", publicUrl
      "BpMonitor__Oidc__DisplayName", "Authelia"
    ]

  member _.StartAsync() : Task =
    task {
      let builder = WebApplication.CreateSlimBuilder()
      builder.Logging.ClearProviders() |> ignore
      builder.WebHost.UseUrls "http://127.0.0.1:0" |> ignore
      app <- builder.Build()

      for path, handler in
        [
          "/.well-known/openid-configuration", discovery
          "/jwks", jwks
          "/authorize", signInPage
          "/userinfo", userinfo
        ] do
        app.MapGet(path, RequestDelegate handler) |> ignore

      for path, handler in [ "/par", par; "/authorize", decide; "/token", token ] do
        app.MapPost(path, RequestDelegate handler) |> ignore

      do! app.StartAsync()

      issuer <-
        app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>().Addresses
        |> Seq.exactlyOne
    }

  interface IAsyncDisposable with
    member _.DisposeAsync() : ValueTask =
      key.Dispose()

      if app <> null then
        app.DisposeAsync()
      else
        ValueTask.CompletedTask
