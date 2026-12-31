namespace BpMonitor.Core

open System
open System.Globalization

/// Shell chrome: nav links, topbar, page shell primitives shared by every page.
type ShellStrings =
  {
    AppTagline: string
    Menu: string
    SwitchToLightTheme: string
    SwitchToDarkTheme: string
    Logout: string
    NavAdd: string
    NavRecent: string
    NavTrends: string
    NavHistory: string
    NavExportJson: string
    NavExportCsv: string
    NavSettings: string
    NavMembers: string
    Save: string
    Cancel: string
    Back: string
    /// Row-specific Edit/Delete labels for icon-only buttons, e.g. "Edit HCTZ".
    EditNamed: string -> string
    DeleteNamed: string -> string
    Name: string
    Comment: string
  }

/// The shared readings table (ViewLayout.readingsTable) and its column units.
type ReadingTableStrings =
  {
    Timestamp: string
    Systolic: string
    Diastolic: string
    HeartRate: string
    MmHg: string
    Bpm: string
    /// Label for a reading's icon-only Edit button, given its formatted timestamp.
    EditReading: string -> string
  }

type LoginStrings =
  {
    PageTitle: string
    SignIn: string
    Password: string
    RememberMe: string
    LoginAs: string -> string
    NewPassword: string
    ConfirmPassword: string
    ClaimHint: string
    SetupCode: string
    InvalidSetupCode: string
    ClaimAccount: string
    Login: string
    InvalidNameOrPassword: string
    IncorrectPassword: string
    AccountInactive: string
    PasswordCannotBeEmpty: string
    PasswordsDoNotMatch: string
    PasswordTooShort: int -> string
    SignInWith: string -> string
    OidcNotMapped: string -> string
    OidcFailed: string -> string
  }

type ReadingPageStrings =
  {
    LandingTitle: string
    LandingTagline: string
    HistoryTitle: string
    BloodPressureGraph: string
    RecentTitle: string
    LoadFullHistory: string
    ChartCitationPrefix: string
    Last7Days: string
    Last30Days: string
    RecentReadingsSection: string
    ReadingsSection: string
    AddReadingTitle: string
    EditReadingTitle: string
    TimestampHint: string
  }

type MemberPageStrings =
  {
    FamilyMembersTitle: string
    AddFamilyMember: string
    AddMember: string
    EditMemberTitle: string
    AdminHeader: string
    ActiveHeader: string
    PasswordHeader: string
    AdminBadge: string
    ActiveBadge: string
    ClaimedBadge: string
    UnclaimedBadge: string
    NoneBadge: string
    You: string
    ResetPassword: string
    SetupCodeTitle: string -> string
    SetupCodeHint: string -> string
    BackToMembers: string
    AdminCheckboxLabel: string
    ActiveCheckboxLabel: string
    OidcUsername: string -> string
    LanguageTitle: string
    GoalRangeTitle: string
    SystolicMin: string
    SystolicMax: string
    DiastolicMin: string
    DiastolicMax: string
  }

type MedicationStrings =
  {
    Required: string
    Optional: string
    DeleteConfirm: string -> string
    MedicationsTitle: string
    FullNameHeader: string
    StartHeader: string
    EndHeader: string
    AddMedicationTitle: string
    NameHint: string
    FullNameHint: string
    StartDateLabel: string
    StartDateHint: string
    EndDateLabel: string
    EndDateHint: string
    EditMedicationTitle: string
    MedicationsTimelineTitle: string
    NameIsEmpty: string
    EndDateBeforeStartDate: string
  }

type TrendStrings =
  {
    TrendsTitle: string
    Weekly: string
    Monthly: string
    Yearly: string
    NoReadingsIn: string -> string
    Readings: string
    AvgSystolic: string
    AvgDiastolic: string
    AvgHeartRate: string
    StatValue: int -> int -> int -> string
    Statistics: string
    ThisWeek: string
    LastWeek: string
    CalendarWeek: int -> string
    CalendarWeekOfYear: int -> int -> string
    ThisMonth: string
    LastMonth: string
    MonthOfYear: int -> int -> string
    ThisYear: string
    LastYear: string
    Year: int -> string
  }

type ErrorStrings =
  {
    NotAnInteger: string -> string -> string
    NotAValidDateTime: string -> string
    NotAValidDate: string -> string -> string
    NameIsEmpty: string
    NameAlreadyTaken: string
    OidcUsernameAlreadyTaken: string
    AtLeastOneActiveAdmin: string
    SystolicMinMustBeLessThanMax: string
    DiastolicMinMustBeLessThanMax: string
    SystolicOutOfRange: int -> int -> int -> string
    DiastolicOutOfRange: int -> int -> int -> string
    HeartRateOutOfRange: int -> int -> int -> string
  }

type ChartStrings =
  {
    Systolic: string
    Diastolic: string
    SystolicTrend: string
    DiastolicTrend: string
    Comments: string
    Ongoing: string
    AxisTitle: string
    CalendarWeekTick: int -> string
    ReadingCount: int -> string
    DayMonthTick: DateTime -> string
    MonthTick: DateTime -> string
    /// Sunday-first abbreviated weekday names, for Plotly's locale mechanism (see Charts.fs).
    ShortWeekdays: string list
  }

/// All user-facing text for one language. Every language must supply every field —
/// the compiler enforces completeness, which is the point of this type over `.resx`.
type LocalizedStrings =
  {
    Language: Language
    Shell: ShellStrings
    Table: ReadingTableStrings
    Login: LoginStrings
    Reading: ReadingPageStrings
    Member: MemberPageStrings
    Medication: MedicationStrings
    Trend: TrendStrings
    Errors: ErrorStrings
    Charts: ChartStrings
  }

module LocalizedStrings =
  let en: LocalizedStrings =
    {
      Language = English
      Shell =
        {
          AppTagline = "Blood pressure tracker"
          Menu = "Menu"
          SwitchToLightTheme = "Switch to light theme"
          SwitchToDarkTheme = "Switch to dark theme"
          Logout = "Logout"
          NavAdd = "Add"
          NavRecent = "Recent"
          NavTrends = "Trends"
          NavHistory = "History"
          NavExportJson = "Export JSON"
          NavExportCsv = "Export CSV"
          NavSettings = "Settings"
          NavMembers = "Members"
          Save = "Save"
          Cancel = "Cancel"
          Back = "Back"
          EditNamed = fun name -> $"Edit {name}"
          DeleteNamed = fun name -> $"Delete {name}"
          Name = "Name"
          Comment = "Comment"
        }
      Table =
        {
          Timestamp = "Timestamp"
          Systolic = "Systolic"
          Diastolic = "Diastolic"
          HeartRate = "Heart Rate"
          MmHg = "mmHg"
          Bpm = "bpm"
          EditReading = fun timestamp -> $"Edit reading from {timestamp}"
        }
      Login =
        {
          PageTitle = "Login"
          SignIn = "Sign in"
          Password = "Password"
          RememberMe = "Remember me on this device"
          LoginAs = fun name -> $"Login as {name}"
          NewPassword = "New password"
          ConfirmPassword = "Confirm password"
          ClaimHint =
            "This account hasn't been claimed yet. Enter the setup code from your admin and choose a password."
          SetupCode = "Setup code"
          InvalidSetupCode = "Invalid setup code"
          ClaimAccount = "Claim account"
          Login = "Login"
          InvalidNameOrPassword = "Invalid name or password"
          IncorrectPassword = "Incorrect password"
          AccountInactive = "This account is inactive"
          PasswordCannotBeEmpty = "Password cannot be empty"
          PasswordsDoNotMatch = "Passwords do not match"
          PasswordTooShort = fun n -> $"Password must be at least {n} characters"
          SignInWith = fun provider -> $"Sign in with {provider}"
          OidcNotMapped =
            fun provider -> $"No active member is linked to your {provider} account. Ask your admin to link it."
          OidcFailed = fun provider -> $"Signing in with {provider} failed. Try again, or use your password."
        }
      Reading =
        {
          LandingTitle = "BpMonitor"
          LandingTagline = "Track and review your blood pressure readings."
          HistoryTitle = "History"
          BloodPressureGraph = "Blood Pressure Graph"
          RecentTitle = "Recent"
          LoadFullHistory = "Load full history"
          ChartCitationPrefix = "Chart layout inspired by "
          Last7Days = "Last 7 days"
          Last30Days = "Last 30 days"
          RecentReadingsSection = "Readings in view"
          ReadingsSection = "Readings"
          AddReadingTitle = "Add reading"
          EditReadingTitle = "Edit reading"
          TimestampHint = "yyyy-MM-dd HH:mm"
        }
      Member =
        {
          FamilyMembersTitle = "Family Members"
          AddFamilyMember = "Add family member"
          AddMember = "Add member"
          EditMemberTitle = "Edit member"
          AdminHeader = "Admin"
          ActiveHeader = "Active"
          PasswordHeader = "Password"
          AdminBadge = "Admin"
          ActiveBadge = "Active"
          ClaimedBadge = "Claimed"
          UnclaimedBadge = "Unclaimed"
          NoneBadge = "—"
          You = "You"
          ResetPassword = "Reset password"
          SetupCodeTitle = fun name -> $"Setup code for {name}"
          SetupCodeHint =
            fun name ->
              $"Give this code to {name}. It's shown only once. They need it to set their password the first time they sign in."
          BackToMembers = "Back to members"
          AdminCheckboxLabel = " Admin"
          ActiveCheckboxLabel = " Active"
          OidcUsername = fun provider -> $"Username at {provider}"
          LanguageTitle = "Language"
          GoalRangeTitle = "Goal Range"
          SystolicMin = "Systolic min"
          SystolicMax = "Systolic max"
          DiastolicMin = "Diastolic min"
          DiastolicMax = "Diastolic max"
        }
      Medication =
        {
          Required = "Required"
          Optional = "Optional"
          DeleteConfirm = fun name -> $"Delete {name}? This cannot be undone."
          MedicationsTitle = "Medications"
          FullNameHeader = "Full name"
          StartHeader = "Start"
          EndHeader = "End"
          AddMedicationTitle = "Add medication"
          NameHint = "Short label shown on the timeline, e.g. HCTZ"
          FullNameHint = "Long form, shown in the timeline's hover tooltip"
          StartDateLabel = "Start date"
          StartDateHint = "dd.mm.yyyy"
          EndDateLabel = "End date"
          EndDateHint = "dd.mm.yyyy"
          EditMedicationTitle = "Edit medication"
          MedicationsTimelineTitle = "Medications Timeline"
          NameIsEmpty = "Name cannot be empty"
          EndDateBeforeStartDate = "End date must be on or after the start date"
        }
      Trend =
        {
          TrendsTitle = "Trends"
          Weekly = "Weekly"
          Monthly = "Monthly"
          Yearly = "Yearly"
          NoReadingsIn = fun label -> $"No readings in {label}."
          Readings = "Readings"
          AvgSystolic = "Avg Systolic"
          AvgDiastolic = "Avg Diastolic"
          AvgHeartRate = "Avg Heart Rate"
          StatValue = fun avg mn mx -> $"{avg} (min: {mn}, max: {mx})"
          Statistics = "Statistics"
          ThisWeek = "This Week"
          LastWeek = "Last Week"
          CalendarWeek = fun week -> $"CW {week}"
          CalendarWeekOfYear = fun week year -> $"CW {week}/{year}"
          ThisMonth = "This Month"
          LastMonth = "Last Month"
          MonthOfYear =
            fun month year -> DateTime(year, month, 1).ToString("MMM yyyy", CultureInfo.GetCultureInfo("en-US"))
          ThisYear = "This Year"
          LastYear = "Last Year"
          Year = string
        }
      Errors =
        {
          NotAnInteger = fun label value -> $"{label}: '{value}' is not a valid integer"
          NotAValidDateTime = fun value -> $"Timestamp: '{value}' is not a valid date/time (expected yyyy-MM-dd HH:mm)"
          NotAValidDate = fun label value -> $"{label}: '{value}' is not a valid date (expected dd.mm.yyyy)"
          NameIsEmpty = "Name cannot be empty"
          NameAlreadyTaken = "A member with this name already exists"
          OidcUsernameAlreadyTaken = "Another member already uses this username"
          AtLeastOneActiveAdmin = "At least one member must be an active admin"
          SystolicMinMustBeLessThanMax = "Systolic min must be less than systolic max"
          DiastolicMinMustBeLessThanMax = "Diastolic min must be less than diastolic max"
          SystolicOutOfRange = fun v lo hi -> $"Systolic {v} is out of range ({lo}–{hi})"
          DiastolicOutOfRange = fun v lo hi -> $"Diastolic {v} is out of range ({lo}–{hi})"
          HeartRateOutOfRange = fun v lo hi -> $"Heart rate {v} is out of range ({lo}–{hi})"
        }
      Charts =
        {
          Systolic = "Systolic"
          Diastolic = "Diastolic"
          SystolicTrend = "Systolic (trend)"
          DiastolicTrend = "Diastolic (trend)"
          Comments = "Comments"
          Ongoing = "ongoing"
          AxisTitle = "blood pressure [mmHg]"
          CalendarWeekTick = fun week -> $"W{week}"
          ReadingCount = fun n -> if n = 1 then "1 reading" else $"{n} readings"
          DayMonthTick = _.ToString("d MMM", CultureInfo.GetCultureInfo("en-US"))
          MonthTick = _.ToString("MMM", CultureInfo.GetCultureInfo("en-US"))
          ShortWeekdays =
            CultureInfo.GetCultureInfo("en-US").DateTimeFormat.AbbreviatedDayNames
            |> Array.toList
        }
    }

  let de: LocalizedStrings =
    {
      Language = German
      Shell =
        {
          AppTagline = "Blutdruck-Tracker"
          Menu = "Menü"
          SwitchToLightTheme = "Zum hellen Design wechseln"
          SwitchToDarkTheme = "Zum dunklen Design wechseln"
          Logout = "Abmelden"
          NavAdd = "Hinzufügen"
          NavRecent = "Aktuell"
          NavTrends = "Trends"
          NavHistory = "Verlauf"
          NavExportJson = "JSON exportieren"
          NavExportCsv = "CSV exportieren"
          NavSettings = "Einstellungen"
          NavMembers = "Mitglieder"
          Save = "Speichern"
          Cancel = "Abbrechen"
          Back = "Zurück"
          EditNamed = fun name -> $"{name} bearbeiten"
          DeleteNamed = fun name -> $"{name} löschen"
          Name = "Name"
          Comment = "Kommentar"
        }
      Table =
        {
          Timestamp = "Zeitstempel"
          Systolic = "Systolisch"
          Diastolic = "Diastolisch"
          HeartRate = "Herzfrequenz"
          MmHg = "mmHg"
          Bpm = "bpm"
          EditReading = fun timestamp -> $"Messung vom {timestamp} bearbeiten"
        }
      Login =
        {
          PageTitle = "Anmeldung"
          SignIn = "Anmelden"
          Password = "Passwort"
          RememberMe = "Auf diesem Gerät angemeldet bleiben"
          LoginAs = fun name -> $"Anmelden als {name}"
          NewPassword = "Neues Passwort"
          ConfirmPassword = "Passwort bestätigen"
          ClaimHint =
            "Dieses Konto wurde noch nicht aktiviert. Gib den Einrichtungscode von deinem Admin ein und wähle ein Passwort."
          SetupCode = "Einrichtungscode"
          InvalidSetupCode = "Ungültiger Einrichtungscode"
          ClaimAccount = "Konto aktivieren"
          Login = "Anmelden"
          InvalidNameOrPassword = "Ungültiger Name oder ungültiges Passwort"
          IncorrectPassword = "Falsches Passwort"
          AccountInactive = "Dieses Konto ist inaktiv"
          PasswordCannotBeEmpty = "Passwort darf nicht leer sein"
          PasswordsDoNotMatch = "Passwörter stimmen nicht überein"
          PasswordTooShort = fun n -> $"Das Passwort muss mindestens {n} Zeichen lang sein"
          SignInWith = fun provider -> $"Mit {provider} anmelden"
          OidcNotMapped =
            fun provider ->
              $"Mit deinem Konto bei {provider} ist kein aktives Mitglied verknüpft. Bitte deinen Admin, es zu verknüpfen."
          OidcFailed =
            fun provider ->
              $"Die Anmeldung mit {provider} hat nicht geklappt. Versuche es noch einmal oder nimm dein Passwort."
        }
      Reading =
        {
          LandingTitle = "BpMonitor"
          LandingTagline = "Erfasse und überprüfe deine Blutdruckwerte."
          HistoryTitle = "Verlauf"
          BloodPressureGraph = "Blutdruck-Diagramm"
          RecentTitle = "Aktuell"
          LoadFullHistory = "Gesamten Verlauf laden"
          ChartCitationPrefix = "Diagramm-Layout inspiriert von "
          Last7Days = "Letzte 7 Tage"
          Last30Days = "Letzte 30 Tage"
          RecentReadingsSection = "Angezeigte Messwerte"
          ReadingsSection = "Messungen"
          AddReadingTitle = "Messung hinzufügen"
          EditReadingTitle = "Messung bearbeiten"
          TimestampHint = "yyyy-MM-dd HH:mm"
        }
      Member =
        {
          FamilyMembersTitle = "Familienmitglieder"
          AddFamilyMember = "Familienmitglied hinzufügen"
          AddMember = "Mitglied hinzufügen"
          EditMemberTitle = "Mitglied bearbeiten"
          AdminHeader = "Admin"
          ActiveHeader = "Aktiv"
          PasswordHeader = "Passwort"
          AdminBadge = "Admin"
          ActiveBadge = "Aktiv"
          ClaimedBadge = "Aktiviert"
          UnclaimedBadge = "Nicht aktiviert"
          NoneBadge = "—"
          You = "Du"
          ResetPassword = "Passwort zurücksetzen"
          SetupCodeTitle = fun name -> $"Einrichtungscode für {name}"
          SetupCodeHint =
            fun name ->
              $"Gib diesen Code an {name} weiter. Er wird nur einmal angezeigt. {name} braucht ihn, um beim ersten Anmelden ein Passwort festzulegen."
          BackToMembers = "Zurück zu den Mitgliedern"
          AdminCheckboxLabel = " Admin"
          ActiveCheckboxLabel = " Aktiv"
          OidcUsername = fun provider -> $"Benutzername bei {provider}"
          LanguageTitle = "Sprache"
          GoalRangeTitle = "Zielbereich"
          SystolicMin = "Systolisch min"
          SystolicMax = "Systolisch max"
          DiastolicMin = "Diastolisch min"
          DiastolicMax = "Diastolisch max"
        }
      Medication =
        {
          Required = "Erforderlich"
          Optional = "Optional"
          DeleteConfirm = fun name -> $"{name} löschen? Dies kann nicht rückgängig gemacht werden."
          MedicationsTitle = "Medikamente"
          FullNameHeader = "Vollständiger Name"
          StartHeader = "Start"
          EndHeader = "Ende"
          AddMedicationTitle = "Medikament hinzufügen"
          NameHint = "Kurzbezeichnung, die im Zeitstrahl angezeigt wird, z. B. HCTZ"
          FullNameHint = "Ausführliche Form, angezeigt im Tooltip des Zeitstrahls"
          StartDateLabel = "Startdatum"
          StartDateHint = "dd.mm.yyyy"
          EndDateLabel = "Enddatum"
          EndDateHint = "dd.mm.yyyy"
          EditMedicationTitle = "Medikament bearbeiten"
          MedicationsTimelineTitle = "Medikamenten-Zeitstrahl"
          NameIsEmpty = "Name darf nicht leer sein"
          EndDateBeforeStartDate = "Enddatum muss am oder nach dem Startdatum liegen"
        }
      Trend =
        {
          TrendsTitle = "Trends"
          Weekly = "Wöchentlich"
          Monthly = "Monatlich"
          Yearly = "Jährlich"
          NoReadingsIn = fun label -> $"Keine Messungen in {label}."
          Readings = "Messungen"
          AvgSystolic = "Ø Systolisch"
          AvgDiastolic = "Ø Diastolisch"
          AvgHeartRate = "Ø Herzfrequenz"
          StatValue = fun avg mn mx -> $"{avg} (Min: {mn}, Max: {mx})"
          Statistics = "Statistik"
          ThisWeek = "Diese Woche"
          LastWeek = "Letzte Woche"
          CalendarWeek = fun week -> $"KW {week}"
          CalendarWeekOfYear = fun week year -> $"KW {week}/{year}"
          ThisMonth = "Dieser Monat"
          LastMonth = "Letzter Monat"
          MonthOfYear =
            fun month year -> DateTime(year, month, 1).ToString("MMM yyyy", CultureInfo.GetCultureInfo("de-DE"))
          ThisYear = "Dieses Jahr"
          LastYear = "Letztes Jahr"
          Year = string
        }
      Errors =
        {
          NotAnInteger = fun label value -> $"{label}: '{value}' ist keine gültige Ganzzahl"
          NotAValidDateTime =
            fun value ->
              $"Zeitstempel: '{value}' ist kein gültiges Datum/keine gültige Uhrzeit (erwartet: yyyy-MM-dd HH:mm)"
          NotAValidDate = fun label value -> $"{label}: '{value}' ist kein gültiges Datum (erwartet: dd.mm.yyyy)"
          NameIsEmpty = "Name darf nicht leer sein"
          NameAlreadyTaken = "Ein Mitglied mit diesem Namen existiert bereits"
          OidcUsernameAlreadyTaken = "Ein anderes Mitglied verwendet diesen Benutzernamen bereits"
          AtLeastOneActiveAdmin = "Mindestens ein Mitglied muss ein aktiver Admin sein"
          SystolicMinMustBeLessThanMax = "Systolisch min muss kleiner sein als Systolisch max"
          DiastolicMinMustBeLessThanMax = "Diastolisch min muss kleiner sein als Diastolisch max"
          SystolicOutOfRange = fun v lo hi -> $"Systolisch {v} liegt außerhalb des Bereichs ({lo}–{hi})"
          DiastolicOutOfRange = fun v lo hi -> $"Diastolisch {v} liegt außerhalb des Bereichs ({lo}–{hi})"
          HeartRateOutOfRange = fun v lo hi -> $"Herzfrequenz {v} liegt außerhalb des Bereichs ({lo}–{hi})"
        }
      Charts =
        {
          Systolic = "Systolisch"
          Diastolic = "Diastolisch"
          SystolicTrend = "Systolisch (Trend)"
          DiastolicTrend = "Diastolisch (Trend)"
          Comments = "Kommentare"
          Ongoing = "laufend"
          AxisTitle = "Blutdruck [mmHg]"
          CalendarWeekTick = fun week -> $"KW{week}"
          ReadingCount = fun n -> if n = 1 then "1 Messung" else $"{n} Messungen"
          DayMonthTick = _.ToString("d. MMM", CultureInfo.GetCultureInfo("de-DE"))
          MonthTick = _.ToString("MMM", CultureInfo.GetCultureInfo("de-DE"))
          ShortWeekdays =
            CultureInfo.GetCultureInfo("de-DE").DateTimeFormat.AbbreviatedDayNames
            |> Array.toList
        }
    }

  /// Every language routes through here, so a third language is one new value
  /// plus one match arm.
  let forLanguage =
    function
    | English -> en
    | German -> de
