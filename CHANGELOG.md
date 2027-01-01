# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.20.0] - 2027-01-01

### Added

- Login through an OpenID Connect (OIDC) provider such as Authelia, as an option next to name and password. An admin links each member to their username at the provider on the Members page. Off by default; see "OIDC login" in the install guide.
- **Deployment:** the database gets one new column for the provider username. This happens automatically on the first start; no manual migration needed.
- **Deployment:** no configuration changes are needed unless you want to use OIDC login, which is set up with the new `BpMonitor__Oidc__*` settings.

## [1.20.0-rc1] - 2027-01-01

### Added

- Login through an OpenID Connect (OIDC) provider such as Authelia, as an option next to name and password. An admin links each member to their username at the provider on the Members page. Off by default; see "OIDC login" in the install guide.
- **Deployment:** the database gets one new column for the provider username. This happens automatically on the first start; no manual migration needed.
- **Deployment:** no configuration changes are needed unless you want to use OIDC login, which is set up with the new `BpMonitor__Oidc__*` settings.

## [1.19.3] - 2026-12-22

### Security

- The container image and the release tarball ship the .NET 11.0.1 runtime, and the image's base layer is updated, fixing nine high-severity vulnerabilities in .NET, ASP.NET Core and the system C library.
- **Deployment:** No configuration or database changes; pull the new image (or download the new tarball) and restart.

## [1.19.2] - 2026-12-05

### Security

- Release tarballs and container images come with signed build provenance, and images with a software bill of materials (SBOM), so you can check with `gh attestation verify` that a download was built by this repository. See the install guide.
- **Deployment:** No application, configuration or database changes; pull the new image and restart if you want the attested build.

## [1.19.1] - 2026-12-04

### Security

- The container image is rebuilt on the latest .NET 11 runtime and base-layer security fixes from Microsoft.
- **Deployment:** No configuration or database changes; pull the new image and restart.

### Maintenance

- Renovate pins the .NET base images by digest and opens a PR whenever Microsoft republishes them, so runtime security fixes no longer wait for someone to notice. No user-facing changes.

## [1.19.0] - 2026-11-21

### Changed

- Trends: the summary numbers (readings count, averages, min/max) move from above the chart into a collapsible Statistics section below it. It starts collapsed and remembers whether you left it open.
- **Deployment:** redeploy the new image to get the runtime fix. No database or configuration changes are needed.

### Security

- The container image now runs on the .NET 11.0 GA runtime. Earlier images shipped the release-candidate runtime, which carried three high-severity ASP.NET Core vulnerabilities (CVE-2026-114146, CVE-2026-114147, CVE-2026-114149).

### Maintenance

- CI pins GitHub Actions through a verified workflow lockfile (`actions.lock`) instead of inline commit SHAs, which also covers actions used by other actions. No user-facing changes.

## [1.18.1] - 2026-11-03

### Changed

- **Deployment:** no database migration is needed. After upgrading, phones that still show stale styles need their site data cleared once (lock icon → Clear cookies and site data); later updates load without that.

### Fixed

- After an update, browsers (notably Firefox on Android) load the new styles and scripts right away instead of showing a stale cached version until the cache is cleared by hand.
- Settings, Members and Recent view on phones: wide tables scroll sideways instead of widening the page, so the top bar's theme toggle and Logout stay on-screen.
- Menu on phones: the bottom entries (Export, Settings, Members) are visible without scrolling, instead of hiding behind the browser's toolbar.

## [1.18.0] - 2026-11-03

### Changed

- The Logout button, the Edit buttons (readings tables in History, Recent view and Trends, Members, Medications) and the Delete button in Medications now show an icon instead of text. With a mouse, hovering shows a tooltip naming the row it acts on (e.g. "Delete Lisinopril"), which screen readers announce too. The Edit buttons are highlighted on hover.
- History and Trends: the readings table is now a collapsible "Readings" section, like the one in the Recent view. It starts collapsed, and each page remembers whether you left it open.
- The theme toggle shows an icon of the current theme (sun for light, moon for dark). With a mouse, hovering shows a tooltip naming the theme a click switches to.
- **Deployment:** no database migration is needed.

### Fixed

- History (Firefox): opening the collapsed Blood Pressure Graph now fits the chart to the page for members without medications; before, it could appear at the wrong width and be cut off.
- Recent view: when the chart's visible range starts exactly at midnight, readings from just after midnight no longer disappear from the value strip and readings list (or, west of UTC, readings outside the range no longer stay visible).
- Medications: hovering over the Delete button highlights it in red as intended (it turned blue before).
- Light theme: hovering over the menu button or a section header (such as "Blood Pressure Graph") no longer puts dark text on a dark background.
- Trends: the chart tooltip shows the number of readings in German for German members ("3 Messungen" instead of "3 readings").
- Medications timeline: a medication's bar now includes its end date, so readings taken that day line up inside it; a medication taken on a single day now shows a bar instead of nothing.

## [1.17.0] - 2026-10-22

### Changed

- The container image is now based on Microsoft's chiseled Ubuntu image (no shell, package manager or curl), which removes most base-image vulnerabilities.
- **Deployment:** if your Quadlet or Compose file defines its own health check calling `curl`, replace it with `["dotnet", "BpMonitor.Web.dll", "--healthcheck"]` in exec/JSON form (see docs/example-deploy), or the container reports as unhealthy.
- **Deployment:** no database migration is needed.

## [1.16.1] - 2026-10-22

### Fixed

- Readings: saving or canceling an edit returns to the page it was started from (History, Recent view or Trends, where the same week, month or year stays open); previously it always went to History.

### Maintenance

- Docs and code are spell-checked with typos, which also enforces American spelling, and Markdown prose is linted with Vale (proselint plus a project rule for "Recent view" naming); both run as pre-commit hooks and in CI. No user-facing changes.
- CI workflows are hardened against supply-chain and token-misuse risks (read-only default permissions, no persisted checkout credentials, no build cache in the release job) and linted with zizmor; Renovate pins GitHub Actions to commit SHAs. No user-facing changes.
- A weekly link check (lychee) verifies the links in the docs and keeps a single "Broken links in docs" issue open while any are broken. No user-facing changes.

## [1.16.0] - 2026-10-21

<!-- released notes stay as published; Vale checks only newer sections -->
<!-- vale off -->

### Changed

- **Deployment:** the container now runs as an unprivileged user (UID 1654) instead of root. Existing data must be handed to that user once before upgrading, or the app can no longer save readings. Podman users can add `:U` to the volume; Docker users run `chown` once. See docs/example-deploy/README.md.
- **Deployment:** no database migration is needed.

### Security

- Login: a damaged or truncated password entry in the database no longer accepts any password; previously an empty one let anyone sign in as that member.

### Fixed

- Container: building the image locally without `--build-arg VERSION=…` no longer fails during `dotnet publish`. Local builds now report version `0.0.0-dev`.
- Login: the sign-in page follows the browser's language preferences by weight, and skips a language marked as not wanted; previously it took the first supported language listed.
- Readings: timestamps are read and shown in the standard calendar on any server language setting; previously a server set to Thai or Persian stored readings years off. Timestamps must now be entered as `yyyy-MM-dd HH:mm` or `yyyy-MM-dd`; other formats such as `01.05.2026` are rejected instead of being guessed, sometimes as 5 January.
- Trends: a hand-edited period link such as `/trends/weekly/2026-W5` shows the current period, like any other unknown link; previously it opened that week without highlighting it in the period list.
- Recent view: the chart and the medications timeline end a little after now, so the newest reading is no longer drawn on the chart's right edge, where it was hard to hover.

## [1.16.0-rc1] - 2026-10-21

### Changed

- **Deployment:** the container now runs as an unprivileged user (UID 1654) instead of root. Existing data must be handed to that user once before upgrading, or the app can no longer save readings. Podman users can add `:U` to the volume; Docker users run `chown` once. See docs/example-deploy/README.md.
- **Deployment:** no database migration is needed.

### Security

- Login: a damaged or truncated password entry in the database no longer accepts any password; previously an empty one let anyone sign in as that member.

### Fixed

- Container: building the image locally without `--build-arg VERSION=…` no longer fails during `dotnet publish`. Local builds now report version `0.0.0-dev`.
- Login: the sign-in page follows the browser's language preferences by weight, and skips a language marked as not wanted; previously it took the first supported language listed.
- Readings: timestamps are read and shown in the standard calendar on any server language setting; previously a server set to Thai or Persian stored readings years off. Timestamps must now be entered as `yyyy-MM-dd HH:mm` or `yyyy-MM-dd`; other formats such as `01.05.2026` are rejected instead of being guessed, sometimes as 5 January.
- Trends: a hand-edited period link such as `/trends/weekly/2026-W5` shows the current period, like any other unknown link; previously it opened that week without highlighting it in the period list.
- Recent view: the chart and the medications timeline end a little after now, so the newest reading is no longer drawn on the chart's right edge, where it was hard to hover.

## [1.15.1] - 2026-10-16

### Changed

- Recent view: the trend line is calculated much faster and with far less memory, especially with "Load full history".
- **Deployment:** everyone is signed out once after the upgrade, because older login cookies can't be revoked. No database migration is needed.
- **Deployment:** the minimum password length can be changed with the new setting `BpMonitor:MinPasswordLength` (default 8). See CONTRIBUTING.md.

### Security

- Members: a new password needs at least 8 characters; existing passwords keep working.
- Members: resetting a member's password signs them out everywhere, including "remember me" logins; previously existing sessions stayed valid until they expired.
- Forms: values containing quotes (e.g. a comment like `took "Ramipril" 5mg`) show and save in full when editing; previously everything after the first quote was cut off, and a crafted name or comment could inject markup into the page.

### Fixed

- Trends: links to periods at the very start of year 1 show the current period instead of an error page on servers east of UTC.
- Settings: saving your language or goal range no longer undoes an admin's change made at the same moment, such as deactivating you or resetting your password.
- Trends: averages are rounded to the nearest whole value (139.67 → 140); previously they were always rounded down, by up to 1 mmHg.

## [1.15.0] - 2026-10-16

### Changed

- Add reading: the cursor starts in the systolic field, so you can type straight away.
- History and Recent view charts: the chart toolbar follows the light/dark theme — its icons match the page, and the selected tool is highlighted in the app's accent color.
- **Deployment:** the `Members` table gets a new `SetupCodeHash` column, added automatically on first start — no manual migration needed. Members who haven't set a password yet get a setup code in the log on that start (`Setup code for member …`). See [First sign-in](docs/install.md#first-sign-in).

### Security

- Members: claiming an account needs a one-time setup code. Admins see it once after creating a member or resetting a password; on first start, the code for `Me` is written to the log. Previously, anyone who opened an unclaimed account's sign-in page first could set its password — including the admin account on a fresh install.
- Members: deactivating a member signs them out on their next page load; previously a "remember me" login kept working until it expired.
- Members: removing a member's admin rights takes effect immediately; previously they kept access to the members page until they signed in again.
- CSV export: comments starting with a tab or line break are written as plain text too, so spreadsheet apps can't run them as formulas.

### Fixed

- Recent view: comment tooltips show the comment as written — umlauts, `&` and quotes no longer appear as codes like `&#252;`.
- Recent view: comment tooltips appear for members using German; previously they only worked in English.
- Medications Timeline: row labels show a medication's name as plain text, so markup in a name can't render as a link.
- The version link in the page footer opens the matching GitHub release instead of a missing page.
- History and Recent view: pages no longer hang when more than eight different medications are shown; from the ninth on, colors repeat.
- Editing a reading keeps its original creation time; previously the export showed it as `0001-01-01` afterwards.
- Trends: links to a week, month or year that doesn't exist (e.g. week 53 of a 52-week year) show the current period instead of an error page.
- Members: a new or renamed member can't take a name another member already has (ignoring upper/lower case); previously the second member could never sign in with name and password.
- Recent view: the Medications Timeline shows medications from the whole loaded history, so panning the chart back no longer leaves the timeline empty.
- History: the Medications Timeline starts out aligned with the chart above it; previously it cut off readings from later on the newest day and could be an hour off across a daylight-saving change.

## [1.14.0] - 2026-10-03

### Maintenance

- Runs on .NET 11 (currently release candidate 1). No user-facing changes.
- **Deployment:** the container image now uses the .NET 11 base images (Ubuntu 26.04 instead of 24.04). No configuration or database changes are needed; existing databases work as-is.

## [1.14.0-rc1] - 2026-10-03

### Maintenance

- Runs on .NET 11 (release candidate). No user-facing changes.
- **Deployment:** the container image now uses the .NET 11 base images (Ubuntu 26.04 instead of 24.04). No configuration or database changes are needed; existing databases work as-is.

## [1.13.2] - 2026-09-18

### Maintenance

- Dependency updates and CI/test reliability fixes. No user-facing changes.

## [1.13.1] - 2026-09-02

### Fixed

- Recent view: the "Readings in view" table now uses the same, smaller font-size as the History table.

## [1.13.0] - 2026-08-29

### Added

- Recent view: a collapsible "Readings in view" section below the chart, filtered to what's currently in view.

### Changed

- Settings and Family members are more compact, with cleaner section indentation and header styling.
- Collapsible sections look like clickable header bars, wrap their content in a light border, and remember whether you left them open or closed.

### Fixed

- Fixed a stored-HTML-injection hole in chart hover tooltips (reading/medication comments are now HTML-encoded).
- Recent view: the scrubber's hover label now shows the weekday in your selected language, not always English.

## [1.12.3] - 2026-08-28

### Fixed

- Medications Timeline: an ongoing medication's hover tooltip always said "ongoing" in English regardless of language — now localized (German: "laufend").
- Recent: hovering a medication bar in the Medications Timeline now moves the scrubber in the BP chart and value strip too, instead of doing nothing — and no longer occasionally jumps the BP chart's scrubber off-screen when hovering a sparse date near the visible window's edge.

## [1.12.2] - 2026-08-24

### Fixed

- Recent: the value strip's scrubber still only lit up on every other column after v1.12.1's fix — a second, more direct cause of the same symptom is now fixed too, so hovering works reliably regardless of reading count or Medications Timeline state.

## [1.12.1] - 2026-08-24

### Fixed

- Recent: on Firefox, the value strip's scrubber (the box that highlights the hovered reading) only lit up on every other column when the Medications Timeline panel was collapsed — hovering now works reliably regardless of the panel's state.

## [1.12.0] - 2026-08-24

### Added

- German translation: BpMonitor is now fully available in German — Settings > Language lets each family member switch between English and Deutsch. The choice is per-member and also remembered on the login page.

### Changed

- History and Trends: the Edit action in the readings table now renders as a button, matching the style and sizing already used on Settings and Members.

## [1.11.0] - 2026-08-21

### Added

- Medications Timeline: a collapsible panel below the blood pressure chart on Recent and History showing each medication as a bar spanning its start and end dates, in the style of Wegier et al. 2021's Fig. 5. Manage medications from a new section on the Settings page, where dates are entered and shown as dd.mm.yyyy. On Recent, the timeline's scrubber line stays in sync with the blood pressure chart's as you hover or pan.

### Changed

- Reordered sidebar and landing-page navigation: top group is now Add, Recent, Trends, History; Members moved into the bottom group alongside Export JSON, Export CSV, and Settings. The landing page now mirrors the sidebar's order and two-group layout.
- Recent page: the "Chart layout inspired by Wegier et al. 2021" citation now sits below the Medications Timeline panel instead of above it.
- Medications Timeline: each medication now gets its own color (consistent across visits), and its bar is thicker with rounded ends. Fixed a stray white line that could appear across the top row in dark mode.
- Settings: the Goal Range and Medications sections are now collapsible. The medications table's Start and End columns are now center-aligned, and its Edit action now renders as a button, matching Delete — which is now styled as a warning (red outline) and asks for confirmation, naming the medication, before it actually deletes anything. The add-medication form's fields are now labeled Required or Optional. Family Members table's Edit action likewise now matches Reset password's button style.

### Fixed

- Medications Timeline: hovering anywhere along a medication's bar now shows its tooltip — previously only the two ends (start/end date) were hoverable, so long-running medications showed nothing but the scrubber line across most of the bar.
- Settings: section headings (Goal Range, Medications, Add medication) now render smaller than page titles instead of larger, and no longer skip a heading level.

### Deployment

- The database schema is automatically extended with a new `Medications` table on first startup — no manual migration needed.

## [1.10.1] - 2026-08-15

### Maintenance

- Internal maintenance release: dependency updates and test reliability fixes. No user-facing changes.

## [1.10.0] - 2026-08-03

### Changed

- Recent chart's hover box now shows the day name alongside the date and time (e.g. `2026-08-03 12:45 (Mon)`)

## [1.9.0] - 2026-07-30

### Added

- "Remember me" checkbox on the login page keeps you signed in across browser restarts (up to 30 days by default, configurable via `BpMonitor__RememberMeDays`) — helps on Android, where the browser is routinely killed by the OS to reclaim memory

### Changed

- Auth cookie `SameSite` policy relaxed from `Strict` to `Lax`, so tapping a BpMonitor link from another app (e.g. a chat app or a home-screen shortcut) doesn't land you on the login page even when already signed in

### Fixed

- Data protection keys (which encrypt the auth cookie) are now persisted to the same volume as the database, so signed-in sessions — especially "remember me" ones — survive a container restart instead of silently logging everyone out

### Maintenance

- GitHub release notes are now grouped into categorized sections (Added/Changed/Fixed/Security/Maintenance), matching this changelog, instead of one flat "What's Changed" list — routine dependency bumps are collapsed into a details block so they don't bury the real changes

## [1.8.0] - 2026-07-29

### Added

- New `/health` endpoint reports whether the database is reachable — useful for container health checks and deployment monitoring
- **Deployment:** the example Docker Compose and Podman Quadlet configs now include a `healthcheck`/`HealthCmd` polling `/health`; if you deploy from the example configs, pulling the latest examples picks this up automatically

### Maintenance

- E2E test fixture now captures the `BpMonitor.Web` child process's stdout/stderr and fails fast with that output when the process exits early (e.g. a missing Release build), instead of always waiting out a 30s timeout with a generic error

## [1.7.8] - 2026-07-05

### Maintenance

- No user-facing changes in this release — internal tooling and documentation updates only (screenshot generation for the README)

## [1.7.7] - 2026-07-04

### Fixed

- Recent page: "Last 7 days" and "Last 30 days" buttons no longer both appear selected — only the active range is highlighted
- Recent page: comment marker tooltip now only appears when hovering directly over the comment marker, instead of anywhere near its column; comment tooltips (Recent and History) now also show the reading's timestamp, dimmed, below the comment text
- Fixed chart x-axis line covering comment markers at the bottom of the chart
- Fixed validation error messages not appearing after submitting an invalid reading form

## [1.7.6] - 2026-06-28

### Fixed

- **Deployment:** Added `BpMonitor:SecureCookies` config key (default `false`) — set to `true` when running behind an HTTPS reverse proxy; leave unset for direct HTTP deployments

## [1.7.5] - 2026-06-28

### Changed

- Database schema migration adds an index on `MemberId` in the `Readings` table on first startup — improves query performance for all reading lookups
- Faster history and trend pages — member/reading filters are now pushed to the database

### Fixed

- Fixed stored XSS vulnerability — page titles are now HTML-encoded
- Fixed CSV formula injection in exported comment fields
- Fixed script injection via Plotly chart comment text
- Editing a reading now returns 404 if it does not exist or belongs to another member
- **Deployment:** Cookies are now set `Secure`-only and the app reads `X-Forwarded-*` headers; if you run behind a reverse proxy (nginx, Caddy, etc.), ensure it forwards `X-Forwarded-Proto` and `X-Forwarded-For`

## [1.7.4] - 2026-06-27

### Fixed

- Fixed the readings history table overflowing the screen on mobile devices.

## [1.7.3] - 2026-06-27

### Fixed

- Fixed legend overlapping x-axis labels on trends and recent charts on mobile viewports

## [1.7.2] - 2026-06-27

### Fixed

- Fixed a page shift that occurred when selecting a trends pill on mobile

## [1.7.1] - 2026-06-27

### Fixed

- Fixed mobile topbar overflow: the member name now truncates with an ellipsis on narrow screens, keeping the logout and theme buttons visible

## [1.7.0] - 2026-06-27

### Added

- Recent chart now overlays a LOWESS-smoothed trend line and a Fig. 5-style scrubber bar that snaps to readings and highlights the matching value in the strip above the chart
- Recent page now shows a value strip listing every systolic/diastolic reading in the visible window, color-coded against your goal range (orange = above goal, blue = below goal)
- Recent chart now loads the last 12 months of readings; pan left to explore older data, or click "Load full history" to see everything; added "Last 7/30 days" zoom shortcuts

### Changed

- Navigation redesigned: always-visible top bar with a sidebar showing icon buttons; logout moved to the top bar; landing page gains icon-button shortcuts to trends, recent, settings, exports, and members
- History and Recent charts: comment markers now render as dark-red hexagons (matching Wegier et al. 2021 Fig. 5), hover tooltips cleaned up, pan tool pre-selected, y-axis locked against accidental zoom

## [1.7.0-rc7] - 2026-06-27

### Changed

- Refreshed navigation layout: always-visible top bar, sidebar icons, logout button moved to the top bar, and the app title links back to the home page
- Page headings now styled with the primary color for better visual hierarchy
- Charts no longer show a redundant "Comments" y-axis label

## [1.7.0-rc6] - 2026-06-26

### Added

- Chart scrubber now follows the hovered value strip for more precise navigation

### Changed

- JS: replaced all `var` with `const`/`let` and added five Biome linter rules (`useConst`, `useTemplate`, `noUselessElse`, `useSingleVarDeclarator`, `useCollapsedElseIf`) to enforce modern JS style

## [1.7.0-rc5] - 2026-06-25

### Added

- Recent chart: added a "Load full history" button, shown once readings older than the chart's 365-day load window exist, that loads the member's entire history so panning left can reveal it all
- Recent chart: added a caption crediting the Wegier et al. 2021 paper the chart layout is based on, linking to its DOI
- Recent chart: added "Last 7/30 days" zoom shortcut buttons

### Changed

- History and Recent charts: comment markers now render as a dark-red hexagon (matching Wegier et al. 2021's Fig. 5) instead of a teal circle, sit on a y-axis baseline labeled "Comments", and are no longer clipped by the x-axis
- History and Recent charts: hovering a comment marker now shows only the comment text, without the "Comments" trace name prefix
- History, Trends, and Recent charts: hovering a systolic/diastolic data point no longer repeats the "Systolic"/"Diastolic" word, since the color-coded legend already identifies the series
- Trends page: sub-period selector pills are now compact with horizontal scrolling instead of wrapping
- History and Recent charts: the pan tool is now pre-selected in the chart toolbar
- Recent chart: reduced the trend line thickness for readability

## [1.7.0-rc4] - 2026-06-24

### Changed

- Settings: Goal Range inputs and the Save/Cancel buttons are now more compact and centered
- History chart's legend moved from the default top-right position to a horizontal bar centered below the chart, matching the Trends and Recent charts

## [1.7.0-rc3] - 2026-06-24

### Added

- New icon-button navigation on the landing page for trends, recent, settings, exports, and members

### Changed

- Recent page's chart no longer sits behind a "Blood Pressure Graph" collapse toggle — it now renders directly under the page heading
- Recent and History charts: removed the lasso, autoscale and box-select buttons from Plotly's toolbar, and locked the y-axis so zoom can no longer stretch or compress the blood-pressure scale (only the x-axis is zoomable)
- Recent page now loads the last 12 months of readings into the chart and value strip, opening focused on the last 30 days — pan left to see older readings instead of them being hidden entirely
- Recent page's value strip stays in sync with the chart when zooming or panning, instead of always showing the last 30 days

## [1.7.0-rc2] - 2026-06-23

### Fixed

- Recent chart's LOWESS trend line no longer breaks into gaps when readings cluster on the same day — a zero-weight local fit was dividing by zero and producing NaN

## [1.7.0-rc1] - 2026-06-23

### Added

- Recent chart now overlays a LOWESS-smoothed trend line for systolic and diastolic; the trend line is the visual focus (full color, thicker) and the raw per-reading line is faded, matching the Wegier et al. 2021 design
- Recent page now shows a Fig. 5-style "value strip" directly above the chart, listing every Systolic/Diastolic value in the chart's 30-day window in chronological order, sized to match the chart's width with no horizontal scrolling
- Demo dataset gains a sixth member, Ned Flanders, whose readings tell a Fig. 5-style story (elevated readings, a week-long gap, then improved control after starting medication) to showcase the new trend line and missing-data dashing
- Recent chart now has a Fig. 5-style scrubber bar: hovering shows a vertical line that snaps to the nearest reading and boxes the matching column in the value strip above the chart, linking the two together
- Recent page's value strip now color-codes each value against the member's goal range, matching Fig. 5: above the goal max renders orange, below the goal min renders blue, in-range values stay neutral

### Changed

- History page heading no longer repeats the family member's name
- Adding a new reading now redirects to the **Recent** page instead of **History**
- History and Recent charts no longer show a "Blood Pressure History" title, matching the Trends chart, and now use the freed-up vertical space with more compact margins
- Sidebar navigation links on mobile have more spacing between them, making them easier to tap accurately
- Redesigned the hamburger menu and theme toggle to fit the rest of the design: mobile now has a slim top app bar (menu, title, theme toggle) instead of floating corner buttons, and the desktop theme toggle now lives in the sidebar next to the member name

## [1.6.0] - 2026-06-21

### Added

- New **Recent** page (`/recent`) showing raw readings from the last 7, 14, and 30 days as three separate tables, plus a 30-day chart — no aggregates
- Charts now show a color-coded goal range band for systolic and diastolic readings, personalizable per family member at the new **Settings** page (`/settings`); defaults to 90–140 (systolic) and 60–90 (diastolic)

### Changed

- Charts now load plotly.js from a locally vendored copy instead of the `cdn.plot.ly` CDN — no third-party request needed to view charts
- Systolic/diastolic chart colors changed to a colorblind-safe mint/cocoa palette to match the new goal-range bands
- Charts now show denser y-axis gridlines, visible x/y axis lines and tick marks that adapt to the light/dark theme, and a "blood pressure [mmHg]" y-axis label
- History and Recent charts now mark every reading with a circle, and comment markers sit on the x-axis baseline instead of overlapping the systolic line
- Recent chart now shows a dashed connecting line across gaps where data is missing (more than 10% of the displayed 30-day window), with its legend styling matching the History chart

### Fixed

- Charts (History, Recent, Trends) no longer clip their x-axis date labels on narrow mobile screens — Plotly was rendering at a fixed default height regardless of the actual container size, and the excess was silently cut off

## [1.5.1] - 2026-06-16

### Changed

- Internal code quality improvements and refactoring (no user-facing changes).

## [1.5.0] - 2026-06-16

### Added

- Trends chart is now rendered inline — no iframe, no fixed-height clipping, smoother on all screen sizes
- Trends chart colors improved: systolic trace in green, error bars dimmed, hovered point highlighted
- Period pills with no readings are now visibly grayed out and unclickable

## [1.4.3] - 2026-06-15

### Changed

- **Deployment:** `install.sh` has been removed. Install by downloading and extracting the release tarball manually, or use Docker Compose — see the updated [install guide](https://github.com/draptik/BpMonitor/blob/main/docs/install.md).

## [1.4.2] - 2026-06-15

### Added

- Added `CHANGELOG.md` — version history is now tracked in the repository.

## [1.4.1] - 2026-06-15

### Changed

- Internal tooling improvements (no user-facing changes).

## [1.4.0] - 2026-06-15

### Fixed

- Chart height rendering in the history view is now correct.

### Changed

- Pico CSS is now vendored locally — no CDN request at startup.
  No action needed; existing deployments update automatically on upgrade.

## [1.3.0] - 2026-06-14

### Changed

- Internal code organization improvements (no user-facing changes).

## [1.2.1] - 2026-06-13

### Changed

- Internal code organization improvements (no user-facing changes).

## [1.2.0] - 2026-06-12

### Changed

- Test suite now runs all projects in parallel, significantly reducing local CI time.

## [1.1.0] - 2026-06-12

### Added

- Granularity selector on the history chart: switch between Weekly, Monthly, and Yearly views.
- Horizontally-scrollable sub-period row (12 weeks / 12 months / 5 years) with chronological navigation.
- Chart aggregation and X-axis labels adapt per granularity (daily / weekly / monthly averages).

## [1.0.1] - 2026-06-10

### Fixed

- Version number in the footer now displays correctly for a tagged `v1.0.0` release
  (previously it was shown as "dev").

## [1.0.0] - 2026-06-09

First stable release of the BpMonitor web app.

### Added

- `/trends` page: windowed daily-grouped chart for spotting long-term trends.
- Admin and Active flags for family members, with an admin edit flow.

### Fixed

- Trends chart hover tooltip no longer shows the reading count once per trace.

## [0.1.14] - 2026-06-04

### Changed

- MIT license now mentioned explicitly in contribution docs.

## [0.1.13] - 2026-06-01

### Changed

- Release assets restructured: TUI and web app now ship as separate named tarballs.

## [0.1.12] - 2026-06-01

### Added

- Web app container image published to `ghcr.io/draptik/bpmonitor-web` on every release.
- Web install paths added to `install.sh`.

## [0.1.11] - 2026-06-01

### Changed

- Pre-release tags (containing `-`) are now correctly flagged as GitHub pre-releases,
  keeping `/releases/latest` on the stable release.

## [0.1.10] - 2026-04-29

### Changed

- Dependency update (no user-facing changes).

## [0.1.9] - 2026-04-14

### Changed

- Internal refactoring (no user-facing changes).

## [0.1.8] - 2026-04-14

### Changed

- Install documentation updated; helper scripts added.

## [0.1.7] - 2026-04-14

### Changed

- `install.sh` now accepts CLI arguments for a configurable install.

## [0.1.6] - 2026-04-13

### Fixed

- Chart and import timestamps now display in local time instead of UTC.

## [0.1.5] - 2026-04-13

### Fixed

- Tilde (`~`) in the `Import:MarkdownDirectory` config path is now expanded correctly
  before the file dialog opens.

## [0.1.4] - 2026-04-13

### Added

- Serilog file logging with a configurable path via `appsettings.json`.

## [0.1.3] - 2026-04-13

### Added

- `Import:MarkdownDirectory` config key in `appsettings.json` (default: current directory).

## [0.1.2] - 2026-04-13

### Changed

- Internal test refactoring (no user-facing changes).

## [0.1.1] - 2026-04-13

### Fixed

- `appsettings.json` is now included in release assets and picked up by `install.sh`.

## [0.1.0] - 2026-04-13

### Added

- Initial GitHub release workflow and `install.sh` for automated deployment.

[Unreleased]: https://github.com/draptik/BpMonitor/compare/v1.20.0...HEAD
[1.20.0]: https://github.com/draptik/BpMonitor/compare/v1.19.3...v1.20.0
[1.20.0-rc1]: https://github.com/draptik/BpMonitor/compare/v1.19.3...v1.20.0-rc1
[1.19.3]: https://github.com/draptik/BpMonitor/compare/v1.19.2...v1.19.3
[1.19.2]: https://github.com/draptik/BpMonitor/compare/v1.19.1...v1.19.2
[1.19.1]: https://github.com/draptik/BpMonitor/compare/v1.19.0...v1.19.1
[1.19.0]: https://github.com/draptik/BpMonitor/compare/v1.18.1...v1.19.0
[1.18.1]: https://github.com/draptik/BpMonitor/compare/v1.18.0...v1.18.1
[1.18.0]: https://github.com/draptik/BpMonitor/compare/v1.17.0...v1.18.0
[1.17.0]: https://github.com/draptik/BpMonitor/compare/v1.16.1...v1.17.0
[1.16.1]: https://github.com/draptik/BpMonitor/compare/v1.16.0...v1.16.1
[1.16.0]: https://github.com/draptik/BpMonitor/compare/v1.15.1...v1.16.0
[1.16.0-rc1]: https://github.com/draptik/BpMonitor/compare/v1.15.1...v1.16.0-rc1
[1.15.1]: https://github.com/draptik/BpMonitor/compare/v1.15.0...v1.15.1
[1.15.0]: https://github.com/draptik/BpMonitor/compare/v1.14.0...v1.15.0
[1.14.0]: https://github.com/draptik/BpMonitor/compare/v1.13.2...v1.14.0
[1.14.0-rc1]: https://github.com/draptik/BpMonitor/compare/v1.13.2...v1.14.0-rc1
[1.13.2]: https://github.com/draptik/BpMonitor/compare/v1.13.1...v1.13.2
[1.13.1]: https://github.com/draptik/BpMonitor/compare/v1.13.0...v1.13.1
[1.13.0]: https://github.com/draptik/BpMonitor/compare/v1.12.3...v1.13.0
[1.12.3]: https://github.com/draptik/BpMonitor/compare/v1.12.2...v1.12.3
[1.12.2]: https://github.com/draptik/BpMonitor/compare/v1.12.1...v1.12.2
[1.12.1]: https://github.com/draptik/BpMonitor/compare/v1.12.0...v1.12.1
[1.12.0]: https://github.com/draptik/BpMonitor/compare/v1.11.0...v1.12.0
[1.11.0]: https://github.com/draptik/BpMonitor/compare/v1.10.1...v1.11.0
[1.10.1]: https://github.com/draptik/BpMonitor/compare/v1.10.0...v1.10.1
[1.10.0]: https://github.com/draptik/BpMonitor/compare/v1.9.0...v1.10.0
[1.9.0]: https://github.com/draptik/BpMonitor/compare/v1.8.0...v1.9.0
[1.8.0]: https://github.com/draptik/BpMonitor/compare/v1.7.8...v1.8.0
[1.7.8]: https://github.com/draptik/BpMonitor/compare/v1.7.7...v1.7.8
[1.7.7]: https://github.com/draptik/BpMonitor/compare/v1.7.6...v1.7.7
[1.7.6]: https://github.com/draptik/BpMonitor/compare/v1.7.5...v1.7.6
[1.7.5]: https://github.com/draptik/BpMonitor/compare/v1.7.4...v1.7.5
[1.7.4]: https://github.com/draptik/BpMonitor/compare/v1.7.3...v1.7.4
[1.7.3]: https://github.com/draptik/BpMonitor/compare/v1.7.2...v1.7.3
[1.7.2]: https://github.com/draptik/BpMonitor/compare/v1.7.1...v1.7.2
[1.7.1]: https://github.com/draptik/BpMonitor/compare/v1.7.0...v1.7.1
[1.7.0]: https://github.com/draptik/BpMonitor/compare/v1.6.0...v1.7.0
[1.7.0-rc7]: https://github.com/draptik/BpMonitor/compare/v1.7.0-rc6...v1.7.0-rc7
[1.7.0-rc6]: https://github.com/draptik/BpMonitor/compare/v1.7.0-rc5...v1.7.0-rc6
[1.7.0-rc5]: https://github.com/draptik/BpMonitor/compare/v1.7.0-rc4...v1.7.0-rc5
[1.7.0-rc4]: https://github.com/draptik/BpMonitor/compare/v1.7.0-rc3...v1.7.0-rc4
[1.7.0-rc3]: https://github.com/draptik/BpMonitor/compare/v1.7.0-rc2...v1.7.0-rc3
[1.7.0-rc2]: https://github.com/draptik/BpMonitor/compare/v1.7.0-rc1...v1.7.0-rc2
[1.7.0-rc1]: https://github.com/draptik/BpMonitor/compare/v1.6.0...v1.7.0-rc1
[1.6.0]: https://github.com/draptik/BpMonitor/compare/v1.5.1...v1.6.0
[1.5.1]: https://github.com/draptik/BpMonitor/compare/v1.5.0...v1.5.1
[1.5.0]: https://github.com/draptik/BpMonitor/compare/v1.4.3...v1.5.0
[1.4.3]: https://github.com/draptik/BpMonitor/compare/v1.4.2...v1.4.3
[1.4.2]: https://github.com/draptik/BpMonitor/compare/v1.4.1...v1.4.2
[1.4.1]: https://github.com/draptik/BpMonitor/compare/v1.4.0...v1.4.1
[1.4.0]: https://github.com/draptik/BpMonitor/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/draptik/BpMonitor/compare/v1.2.1...v1.3.0
[1.2.1]: https://github.com/draptik/BpMonitor/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/draptik/BpMonitor/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/draptik/BpMonitor/compare/v1.0.1...v1.1.0
[1.0.1]: https://github.com/draptik/BpMonitor/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/draptik/BpMonitor/compare/v0.1.14...v1.0.0
[0.1.14]: https://github.com/draptik/BpMonitor/compare/v0.1.13...v0.1.14
[0.1.13]: https://github.com/draptik/BpMonitor/compare/v0.1.12...v0.1.13
[0.1.12]: https://github.com/draptik/BpMonitor/compare/v0.1.11...v0.1.12
[0.1.11]: https://github.com/draptik/BpMonitor/compare/v0.1.10...v0.1.11
[0.1.10]: https://github.com/draptik/BpMonitor/compare/v0.1.9...v0.1.10
[0.1.9]: https://github.com/draptik/BpMonitor/compare/v0.1.8...v0.1.9
[0.1.8]: https://github.com/draptik/BpMonitor/compare/v0.1.7...v0.1.8
[0.1.7]: https://github.com/draptik/BpMonitor/compare/v0.1.6...v0.1.7
[0.1.6]: https://github.com/draptik/BpMonitor/compare/v0.1.5...v0.1.6
[0.1.5]: https://github.com/draptik/BpMonitor/compare/v0.1.4...v0.1.5
[0.1.4]: https://github.com/draptik/BpMonitor/compare/v0.1.3...v0.1.4
[0.1.3]: https://github.com/draptik/BpMonitor/compare/v0.1.2...v0.1.3
[0.1.2]: https://github.com/draptik/BpMonitor/compare/v0.1.1...v0.1.2
[0.1.1]: https://github.com/draptik/BpMonitor/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/draptik/BpMonitor/releases/tag/v0.1.0
