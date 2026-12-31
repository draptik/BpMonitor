namespace BpMonitor.Web

open System
open BpMonitor.Core

/// Why an OIDC login ended back on the login page; `slug` is its value in the URL.
type OidcLoginError =
  /// Signed in at the provider, but no active member has that username.
  | NotMapped
  /// Canceled, rejected, or the provider can't be reached.
  | Failed

module OidcLoginError =
  let slug (error: OidcLoginError) =
    match error with
    | NotMapped -> "not-mapped"
    | Failed -> "failed"

  let tryParse (value: string) =
    [ NotMapped; Failed ] |> List.tryFind (fun e -> slug e = value)

/// Navigation targets used in redirects and links — single source of truth.
module Routes =
  let home = "/"
  let login = "/login"
  let loginOidc = "/login/oidc"
  /// Where the provider sends the browser back; handled by the OIDC middleware, not by an endpoint.
  let loginOidcCallback = "/login/oidc/callback"
  let oidcErrorParam = "oidcError"

  let loginWithOidcError (error: OidcLoginError) =
    $"{login}?{oidcErrorParam}={OidcLoginError.slug error}"

  let logout = "/logout"
  let add = "/add"
  let history = "/history"
  let trends = "/trends"
  let readings = "/readings"
  let members = "/members"
  let recent = "/recent"
  let recentFull = "/recent/full"
  let exportJson = "/export"
  let exportCsv = "/export.csv"
  let settings = "/settings"
  let settingsLanguage = "/settings/language"
  let medications = "/medications"
  let health = "/health"

  /// Pages hosting a readings table, where a reading edit may return to (Trends also with a `trendsPeriod`).
  let readingReturnTargets = [ history; recent; trends ]

  // Parametric URL builders for id-scoped resources.
  /// `returnTo` is the page that save/cancel lead back to.
  let readingEdit (id: int) (returnTo: string) =
    $"/readings/{id}/edit?{FormFields.returnTo}={Uri.EscapeDataString returnTo}"

  let readingUpdate (id: int) = $"/readings/{id}"
  let memberEdit (id: int) = $"/members/{id}/edit"
  let memberUpdate (id: int) = $"/members/{id}"
  let memberResetPassword (id: int) = $"/members/{id}/reset-password"
  let medicationEdit (id: int) = $"/medications/{id}/edit"
  let medicationUpdate (id: int) = $"/medications/{id}"
  let medicationDelete (id: int) = $"/medications/{id}/delete"
  let loginMember (id: int) = $"{login}/{id}"
  let trendsGran (gran: string) = $"{trends}/{gran}"
  let trendsGranKey (gran: string) (key: string) = $"{trends}/{gran}/{key}"

  /// Query parameter names of the full Trends page.
  let trendsGranParam = "gran"
  let trendsKeyParam = "key"

  /// The full Trends page opened on one period (the `/trends/{gran}/{key}` routes are fragments).
  let trendsPeriod (gran: Granularity) (key: string) =
    $"{trends}?{trendsGranParam}={TrendPeriod.slug gran}&{trendsKeyParam}={Uri.EscapeDataString key}"
