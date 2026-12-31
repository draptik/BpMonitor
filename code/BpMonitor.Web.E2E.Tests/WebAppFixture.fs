namespace BpMonitor.Web.E2E

open System
open System.Collections.Generic
open System.Diagnostics
open System.IO
open System.Net
open System.Net.Http
open System.Net.Sockets
open System.Text.RegularExpressions
open System.Threading
open System.Threading.Tasks
open Microsoft.Playwright
open Xunit

/// A page whose browser context was traced from creation; disposing it flushes the trace zip.
type TracedPage(context: IBrowserContext, page: IPage, tracePath: string) =
  member _.Page = page

  interface IAsyncDisposable with
    member _.DisposeAsync() : ValueTask =
      task {
        do! context.Tracing.StopAsync(TracingStopOptions(Path = tracePath))
        do! context.CloseAsync()
      }
      |> ValueTask

/// Password every claimed E2E member shares; usernames vary per test class.
module TestAccount =
  let password = "correct-horse-battery-staple"

  /// Claims `username` (an unclaimed member) with its setup code and signs in,
  /// leaving `page` on the app's landing page.
  let claimAndLogin (baseUrl: string) (username: string) (setupCode: string) (page: IPage) : Task =
    task {
      let! _ = page.GotoAsync($"{baseUrl}/login")
      do! page.FillAsync("#Username", username)
      do! page.ClickAsync("button[type=submit]")

      do! page.FillAsync("#SetupCode", setupCode)
      do! page.FillAsync("#Password", password)
      do! page.FillAsync("#PasswordConfirm", password)
      do! page.ClickAsync("button[type=submit]")

      do! page.WaitForURLAsync($"{baseUrl}/")
    }

/// Charts end at "now", so a reading taken now sits on the plot's right edge; hovered readings use this instead.
module ReadingTimes =
  let insideWindow () = DateTime.Now.AddDays(-1.0)

/// Waits keyed to the app's own Plotly readiness signals instead of a fixed sleep.
module PlotWaits =
  /// Flushes a double-rAF update, then 60ms — just above Plotly's own HOVERMINTIME (50ms) hover-redraw throttle.
  let framesSettled (page: IPage) : Task =
    page.EvaluateAsync(
      "() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(r, 60))))"
    )
    :> Task

  /// Waits for chartGeometry(d) at `index`, then settles — theme.js's relayout can otherwise clear an in-flight scrub.
  let laidOut (page: IPage) (index: int) : Task =
    task {
      let! _ =
        page.WaitForFunctionAsync(
          "i => { const d = document.querySelectorAll('.js-plotly-plot')[i]; return !!(d && window.chartGeometry && window.chartGeometry(d)); }",
          index
        )

      do! framesSettled page
    }

  let private readScrubbed (page: IPage) : Task<string[]> =
    page.EvalOnSelectorAllAsync<string[]>(".value-strip td.scrubbed", "els => els.map(e => e.dataset.x)")

  /// Just above Plotly's own HOVERMINTIME (50ms) hover-redraw throttle, which can
  /// flicker a hover result empty for one cycle right after it's set.
  let private throttleSettle = TimeSpan.FromMilliseconds 60.0

  /// Waits for `predicate` twice, 60ms apart, then reads the settled scrubbed cells —
  /// the second check catches the HOVERMINTIME flicker the first one alone would miss.
  let private waitStableThenRead (page: IPage) (expression: string) (arg: obj) : Task<string[]> =
    task {
      let! _ = page.WaitForFunctionAsync(expression, arg)
      do! Task.Delay(throttleSettle)
      let! _ = page.WaitForFunctionAsync(expression, arg)
      return! readScrubbed page
    }

  /// Resolves once `.value-strip td.scrubbed` contains `x` and stays that way, then
  /// returns the settled snapshot.
  let scrubbedContainsStable (page: IPage) (x: string) : Task<string[]> =
    waitStableThenRead
      page
      "x => [...document.querySelectorAll('.value-strip td.scrubbed')].some(e => e.dataset.x === x)"
      x

  /// Same as scrubbedContainsStable, for a hover-to-hover transition.
  let scrubbedTransitionedTo (page: IPage) (presentX: string) (absentX: string) : Task<string[]> =
    waitStableThenRead
      page
      "([p, a]) => { const s = [...document.querySelectorAll('.value-strip td.scrubbed')].map(e => e.dataset.x); return s.includes(p) && !s.includes(a); }"
      [| presentX; absentX |]

  /// A settled read after an action that shouldn't scrub anything — no positive
  /// condition to wait for, so this just brackets a real 60ms throttle window.
  let stableScrubbed (page: IPage) : Task<string[]> =
    task {
      let! _ = readScrubbed page
      do! Task.Delay(throttleSettle)
      return! readScrubbed page
    }

/// Locates the repository's `code/` directory (the one containing BpMonitor.slnx)
/// by walking up from the test assembly's own output directory.
module private RepoLayout =
  let rec private findUpwards (marker: string) (dir: DirectoryInfo) : DirectoryInfo =
    if File.Exists(Path.Combine(dir.FullName, marker)) then
      dir
    elif dir.Parent = null then
      failwith $"Could not locate '{marker}' above {AppContext.BaseDirectory}"
    else
      findUpwards marker dir.Parent

  let codeDir () : string =
    (findUpwards "BpMonitor.slnx" (DirectoryInfo(AppContext.BaseDirectory))).FullName

  let tracesDir () : string =
    let dir = Path.Combine(codeDir (), "TestResults", "traces")
    Directory.CreateDirectory(dir) |> ignore
    dir

/// One BpMonitor.Web process and one browser per engine for the whole assembly.
type AppFixture() =
  let mutable webProcess: Process = null
  let mutable playwright: IPlaywright = null
  let mutable chromium: IBrowser = null
  let mutable firefox: IBrowser = null
  let mutable dbPath = ""
  let mutable appLogWriter: StreamWriter = null
  let mutable adminClient: HttpClient = null
  let oidcProvider = new FakeOidcProvider()
  let capturedLines = Queue<string>()
  let captureLock = obj ()
  let memberLock = new SemaphoreSlim(1, 1)
  let mutable nextMemberIndex = 0

  /// Releasing port 0 leaves a bind race; StartAppAsync retries on it below.
  let reserveFreePort () =
    let listener = new TcpListener(IPAddress.Loopback, 0)
    listener.Start()
    let p = (listener.LocalEndpoint :?> IPEndPoint).Port
    listener.Stop()
    p

  /// Bounded so a long-lived shared process doesn't grow this without limit; the
  /// full app log still goes to `appLogWriter` on disk.
  let onProcessLine (line: string) =
    lock captureLock (fun () ->
      appLogWriter.WriteLine(line)
      capturedLines.Enqueue(line)

      if capturedLines.Count > 200 then
        capturedLines.Dequeue() |> ignore)

  let capturedOutput () =
    lock captureLock (fun () -> String.concat "\n" capturedLines)

  member val BaseUrl = "" with get, set
  member _.Chromium: IBrowser = chromium
  member _.Firefox: IBrowser = firefox

  /// Opens an isolated, traced browser context and page on `browser`; disposing the
  /// result flushes the trace zip regardless of whether the test passed or failed.
  member _.NewTracedPageAsync(browser: IBrowser, ?viewport: ViewportSize, ?timezoneId: string) : Task<TracedPage> =
    task {
      let opts = BrowserNewContextOptions()
      viewport |> Option.iter (fun v -> opts.ViewportSize <- v)
      timezoneId |> Option.iter (fun tz -> opts.TimezoneId <- tz)
      let! context = browser.NewContextAsync(opts)
      // TracedPage stops the trace with a path on dispose; the returned disposable isn't needed
      let! _ =
        context.Tracing.StartAsync(TracingStartOptions(Screenshots = true, Snapshots = true, Sources = true))

      let! page = context.NewPageAsync()
      let displayName = TestContext.Current.Test.TestDisplayName
      let tracePath = TraceArtifacts.pathFor (RepoLayout.tracesDir ()) displayName
      return TracedPage(context, page, tracePath)
    }

  /// Creates a fresh, unclaimed, non-admin member via the admin-only POST /members
  /// route and returns its name and the setup code the response page shows once.
  /// Serialized: concurrent test classes share one SQLite writer.
  member this.CreateMemberAsync() : Task<string * string> =
    task {
      do! memberLock.WaitAsync()

      try
        nextMemberIndex <- nextMemberIndex + 1
        let name = $"e2e-member-{nextMemberIndex}"
        use body = new FormUrlEncodedContent([ KeyValuePair("Name", name) ])
        let! resp = adminClient.PostAsync($"{this.BaseUrl}/members", body)
        let! html = resp.Content.ReadAsStringAsync()
        let code = Regex.Match(html, "class=\"setup-code\">([^<]+)<").Groups[1].Value

        if code = "" then
          failwith $"No setup code on the create-member page for {name}"

        return name, code
      finally
        memberLock.Release() |> ignore
    }

  member private this.WaitUntilReadyAsync(port: int) : Task =
    task {
      use client = new HttpClient(Timeout = TimeSpan.FromSeconds 2.0)

      let isReady () =
        task {
          try
            let! resp = client.GetAsync($"{this.BaseUrl}/health")
            return resp.IsSuccessStatusCode
          with _ ->
            return false
        }

      do!
        ProcessReadiness.waitUntilReadyAsync
          isReady
          (fun () -> webProcess.HasExited)
          capturedOutput
          (TimeSpan.FromSeconds 30.0)
          port

      // /health doesn't JIT-warm the request pipeline; pay that cost here, where a slow first response can't fail a test.
      use warmupClient = new HttpClient(Timeout = TimeSpan.FromSeconds 30.0)

      try
        let! _ = warmupClient.GetAsync($"{this.BaseUrl}/login")
        ()
      with _ ->
        ()
    }

  /// Claims the auto-seeded admin "Me" member with the setup code the app logged at
  /// startup, and keeps the authenticated `HttpClient` around to create per-class
  /// members for the rest of the run.
  member private this.ClaimAdminAsync() : Task =
    task {
      let setupCode =
        Regex.Match(capturedOutput (), @"Setup code for member Me \(Id=\d+\): (\S+)").Groups[1].Value

      if setupCode = "" then
        failwith "The app didn't log a setup code for Me"

      let handler = new HttpClientHandler(AllowAutoRedirect = false)
      let client = new HttpClient(handler)

      use step1Body =
        new FormUrlEncodedContent([ KeyValuePair("Username", "Me"); KeyValuePair("Password", "") ])

      let! redirectResp = client.PostAsync($"{this.BaseUrl}/login", step1Body)
      let claimUrl = Uri(Uri(this.BaseUrl), redirectResp.Headers.Location).ToString()

      use step2Body =
        new FormUrlEncodedContent(
          [
            KeyValuePair("SetupCode", setupCode)
            KeyValuePair("Password", TestAccount.password)
            KeyValuePair("PasswordConfirm", TestAccount.password)
          ]
        )

      let! _ = client.PostAsync(claimUrl, step2Body)
      adminClient <- client
    }

  /// Boots the app on a freshly reserved port; retries on the reserve/bind race
  /// above rather than tying up the whole readiness budget on a doomed attempt.
  member private this.StartAppAsync(webProjectDir: string, appDll: string, attemptsLeft: int) : Task =
    task {
      let p = reserveFreePort ()
      this.BaseUrl <- $"http://127.0.0.1:{p}"

      if appLogWriter <> null then
        appLogWriter.Dispose()

      appLogWriter <- new StreamWriter(Path.Combine(RepoLayout.tracesDir (), $"e2e-app-{p}.log"), AutoFlush = true)
      capturedLines.Clear()

      let psi =
        ProcessStartInfo(
          FileName = "dotnet",
          Arguments = $"exec \"%s{appDll}\" --urls=%s{this.BaseUrl}",
          // dotnet exec doesn't run from the project directory the way `dotnet run` does;
          // wwwroot and appsettings.json are only found there, not next to the built dll.
          WorkingDirectory = webProjectDir,
          UseShellExecute = false,
          RedirectStandardOutput = true,
          RedirectStandardError = true
        )

      psi.EnvironmentVariables["ConnectionStrings__DefaultConnection"] <- $"Data Source={dbPath}"
      psi.EnvironmentVariables["BpMonitor__SeedDemoData"] <- "false"

      for name, value in oidcProvider.AppSettings this.BaseUrl do
        psi.EnvironmentVariables[name] <- value

      let proc = new Process(StartInfo = psi)

      proc.OutputDataReceived.Add(fun e ->
        if e.Data <> null then
          onProcessLine e.Data)

      proc.ErrorDataReceived.Add(fun e ->
        if e.Data <> null then
          onProcessLine e.Data)

      proc.Start() |> ignore
      proc.BeginOutputReadLine()
      proc.BeginErrorReadLine()
      webProcess <- proc

      try
        do! this.WaitUntilReadyAsync p
      with ex ->
        let boundElsewhere =
          proc.HasExited
          && capturedOutput().Contains("address already in use", StringComparison.OrdinalIgnoreCase)

        if boundElsewhere && attemptsLeft > 1 then
          do! this.StartAppAsync(webProjectDir, appDll, attemptsLeft - 1)
        else
          raise ex
    }

  interface IAsyncLifetime with
    member this.InitializeAsync() : ValueTask =
      task {
        dbPath <- Path.Combine(Path.GetTempPath(), $"bpmonitor-e2e-{Guid.NewGuid():N}.db")

        let codeDir = RepoLayout.codeDir ()
        let webProjectDir = Path.Combine(codeDir, "BpMonitor.Web")
        let appDll = WebAppLauncher.resolveAppDll codeDir AppContext.BaseDirectory

        if not (File.Exists appDll) then
          failwith $"BpMonitor.Web build output not found at {appDll} — build the solution first."

        do! oidcProvider.StartAsync()
        do! this.StartAppAsync(webProjectDir, appDll, attemptsLeft = 3)
        do! this.ClaimAdminAsync()

        let! pw = Playwright.CreateAsync()
        playwright <- pw
        let! c = pw.Chromium.LaunchAsync()
        chromium <- c
        let! f = pw.Firefox.LaunchAsync()
        firefox <- f
      }
      |> ValueTask

    member _.DisposeAsync() : ValueTask =
      task {
        // Each stage runs even if an earlier one throws: a leaked app process keeps
        // burning CPU on the runner for the rest of the job.
        let errors = ResizeArray<exn>()

        let inline attempt (f: unit -> Task) =
          task {
            try
              do! f ()
            with ex ->
              errors.Add ex
          }

        do!
          attempt (fun () ->
            if chromium <> null then
              chromium.CloseAsync()
            else
              Task.CompletedTask)

        do!
          attempt (fun () ->
            if firefox <> null then
              firefox.CloseAsync()
            else
              Task.CompletedTask)

        do!
          attempt (fun () ->
            if playwright <> null then
              playwright.Dispose()

            Task.CompletedTask)

        do!
          attempt (fun () ->
            if webProcess <> null && not webProcess.HasExited then
              webProcess.Kill(entireProcessTree = true)
              webProcess.WaitForExit(5000) |> ignore

            Task.CompletedTask)

        do! attempt (fun () -> (oidcProvider :> IAsyncDisposable).DisposeAsync().AsTask())

        do!
          attempt (fun () ->
            if File.Exists(dbPath) then
              File.Delete(dbPath)

            if appLogWriter <> null then
              appLogWriter.Dispose()

            if adminClient <> null then
              adminClient.Dispose()

            Task.CompletedTask)

        if errors.Count > 0 then
          raise (AggregateException errors)
      }
      |> ValueTask

/// Per-test-class isolation on the shared app: its own family member (repository
/// queries are member-scoped) and its own browser context per page.
[<AbstractClass>]
type MemberFixture(app: AppFixture) =
  let mutable memberName = ""
  let mutable memberSetupCode = ""

  abstract member Browser: IBrowser

  member _.BaseUrl = app.BaseUrl
  member _.MemberName = memberName
  member _.MemberSetupCode = memberSetupCode

  member this.NewTracedPageAsync(?viewport: ViewportSize, ?timezoneId: string) : Task<TracedPage> =
    app.NewTracedPageAsync(this.Browser, ?viewport = viewport, ?timezoneId = timezoneId)

  interface IAsyncLifetime with
    member _.InitializeAsync() : ValueTask =
      task {
        let! name, code = app.CreateMemberAsync()
        memberName <- name
        memberSetupCode <- code
      }
      |> ValueTask

    member _.DisposeAsync() : ValueTask = ValueTask.CompletedTask

type ChromiumFixture(app: AppFixture) =
  inherit MemberFixture(app)
  override _.Browser = app.Chromium

/// Same as ChromiumFixture but on Firefox, for regressions Chromium tolerates silently
/// (e.g. a non-finite MouseEventInit field, which Firefox validates per-spec and throws on).
type FirefoxFixture(app: AppFixture) =
  inherit MemberFixture(app)
  override _.Browser = app.Firefox
