namespace BpMonitor.Web

open Falco.Markup
open BpMonitor.Core

/// Server-rendered HTML views for family-member management pages.
module MemberViews =
  let private membersList
    (s: LocalizedStrings)
    (allMembers: FamilyMember list)
    (active: FamilyMember)
    (errors: string list)
    : XmlNode list =
    let badge (text: string) (cls: string) =
      Elem.span [ Attr.class' cls ] [ Text.raw text ]

    let memberRow (m: FamilyMember) =
      let isCurrent = m.Id = active.Id

      Elem.tr
        []
        [
          Elem.td [] [ Text.enc m.Name ]
          Elem.td
            []
            [
              if m.IsAdmin then
                badge s.Member.AdminBadge "badge"
              else
                Text.raw s.Member.NoneBadge
            ]
          Elem.td
            []
            [
              if m.IsActive then
                badge s.Member.ActiveBadge "badge"
              else
                Text.raw s.Member.NoneBadge
            ]
          Elem.td
            []
            [
              if FamilyMember.isClaimed m then
                badge s.Member.ClaimedBadge "badge badge-claimed"
              else
                badge s.Member.UnclaimedBadge "badge badge-unclaimed"
            ]
          Elem.td
            [ Attr.class' "member-actions" ]
            [
              if isCurrent then
                Elem.span [ Attr.class' "current-member" ] [ Text.raw s.Member.You ]
              ViewLayout.editLink (s.Shell.EditNamed m.Name) (Routes.memberEdit m.Id)
              ViewLayout.inlinePostButton (Routes.memberResetPassword m.Id) s.Member.ResetPassword
            ]
        ]

    [
      yield ViewLayout.errorBox errors
      yield
        Elem.table
          []
          [
            Elem.thead
              []
              [
                Elem.tr
                  []
                  [
                    Elem.th [] [ Text.raw s.Shell.Name ]
                    Elem.th [] [ Text.raw s.Member.AdminHeader ]
                    Elem.th [] [ Text.raw s.Member.ActiveHeader ]
                    Elem.th [] [ Text.raw s.Member.PasswordHeader ]
                    Elem.th [] [ Text.raw "" ]
                  ]
              ]
            Elem.tbody [] (allMembers |> List.map memberRow)
          ]
        |> ViewLayout.tableScroll
      yield Elem.h2 [] [ Text.raw s.Member.AddFamilyMember ]
      yield
        Elem.form
          [ Attr.method "post"; Attr.action Routes.members; Attr.class' "stacked" ]
          [
            Elem.div
              [ Attr.class' "field" ]
              [
                Elem.label [ Attr.for' FormFields.name ] [ Text.raw s.Shell.Name ]
                Elem.input [ Attr.type' "text"; Attr.id FormFields.name; Attr.name FormFields.name ]
              ]
            Elem.label
              [ Attr.for' FormFields.isAdmin ]
              [
                Elem.input
                  [
                    Attr.type' "checkbox"
                    Attr.id FormFields.isAdmin
                    Attr.name FormFields.isAdmin
                  ]
                Text.raw s.Member.AdminCheckboxLabel
              ]
            Elem.button [ Attr.type' "submit" ] [ Text.raw s.Member.AddMember ]
          ]
    ]

  /// Shows a freshly issued setup code once (ADR 0012); the admin passes it on to `target`.
  let setupCodeIssued (s: LocalizedStrings) (adminName: string) (target: FamilyMember) (code: string) : XmlNode =
    let title = s.Member.SetupCodeTitle target.Name

    ViewLayout.layout
      s
      Routes.members
      adminName
      true
      title
      [
        Elem.h1 [] [ Text.enc title ]
        Elem.p [] [ Elem.code [ Attr.class' "setup-code" ] [ Text.enc code ] ]
        Elem.p [] [ Text.enc (s.Member.SetupCodeHint target.Name) ]
        Elem.a [ Attr.href Routes.members ] [ Text.raw s.Member.BackToMembers ]
      ]

  /// Shared add/edit form for family members. `action` is the POST target; `errors`
  /// are rendered above the fields when re-displaying after a failed submit. `oidcName`
  /// is the OIDC provider's display name; without one there's no OIDC username field.
  let memberForm
    (s: LocalizedStrings)
    (active: string)
    (memberName: string)
    (isAdmin: bool)
    (title: string)
    (action: string)
    (oidcName: string option)
    (errors: string list)
    (m: FamilyMember)
    : XmlNode =
    let checkedAttr isChecked =
      if isChecked then
        [ Attr.type' "checkbox"; Attr.create "checked" "checked" ]
      else
        [ Attr.type' "checkbox" ]

    ViewLayout.layout
      s
      active
      memberName
      isAdmin
      title
      [
        Elem.h1 [] [ Text.raw title ]
        ViewLayout.errorBox errors
        Elem.form
          [ Attr.method "post"; Attr.action action ]
          [
            ViewLayout.field s.Shell.Name FormFields.name m.Name "text"
            match oidcName with
            | Some provider ->
              ViewLayout.field
                (s.Member.OidcUsername provider)
                FormFields.oidcUsername
                (m.OidcUsername |> Option.defaultValue "")
                "text"
            | None -> ()
            Elem.div
              [ Attr.class' "field" ]
              [
                Elem.label
                  [ Attr.for' FormFields.isAdmin ]
                  [
                    Elem.input (
                      checkedAttr m.IsAdmin
                      @ [ Attr.id FormFields.isAdmin; Attr.name FormFields.isAdmin ]
                    )
                    Text.raw s.Member.AdminCheckboxLabel
                  ]
              ]
            Elem.div
              [ Attr.class' "field" ]
              [
                Elem.label
                  [ Attr.for' FormFields.isActive ]
                  [
                    Elem.input (
                      checkedAttr m.IsActive
                      @ [ Attr.id FormFields.isActive; Attr.name FormFields.isActive ]
                    )
                    Text.raw s.Member.ActiveCheckboxLabel
                  ]
              ]
            ViewLayout.formActions s Routes.members
          ]
      ]

  /// Self-service language picker fragment: submits a `<select>` of every `Language.all`
  /// entry (each labeled by its own `Language.nativeName`) to `/settings/language`.
  let languageSection (s: LocalizedStrings) (current: Language) : XmlNode list =
    let option (lang: Language) =
      let attrs =
        [
          yield Attr.value (Language.code lang)
          if lang = current then
            yield Attr.create "selected" "selected"
        ]

      Elem.option attrs [ Text.raw (Language.nativeName lang) ]

    [
      Elem.details
        [
          Attr.class' "collapsible settings-section"
          Attr.create "open" ""
          Attr.create "data-persist-key" "settings-language"
        ]
        [
          Elem.summary [] [ Elem.h2 [] [ Text.raw s.Member.LanguageTitle ] ]
          // hx-boost="false": submitting must be a full page load, not an htmx body-only
          // swap — otherwise <html lang> (set at the outer document level) never updates.
          Elem.form
            [
              Attr.method "post"
              Attr.action Routes.settingsLanguage
              Attr.create "hx-boost" "false"
            ]
            [
              Elem.div
                [ Attr.class' "field" ]
                [
                  Elem.select
                    [
                      Attr.id FormFields.language
                      Attr.name FormFields.language
                      Attr.create "aria-label" s.Member.LanguageTitle
                    ]
                    (Language.all |> List.map option)
                ]
              ViewLayout.formActions s Routes.settings
            ]
        ]
    ]

  /// Self-service goal-range settings fragment: a fragment (not a full page) so `/settings`
  /// can compose it with `MedicationViews.medicationsSection` under one shell.
  let goalRangeSection
    (s: LocalizedStrings)
    (errors: string list)
    (goalInput: Binding.GoalRangeFormModel)
    : XmlNode list =
    [
      Elem.details
        [
          Attr.class' "collapsible settings-section"
          Attr.create "open" ""
          Attr.create "data-persist-key" "settings-goal-range"
        ]
        [
          Elem.summary [] [ Elem.h2 [] [ Text.raw s.Member.GoalRangeTitle ] ]
          ViewLayout.errorBox errors
          Elem.form
            [ Attr.method "post"; Attr.action Routes.settings ]
            [
              ViewLayout.field s.Member.SystolicMin FormFields.systolicGoalMin goalInput.SysMin "number"
              ViewLayout.field s.Member.SystolicMax FormFields.systolicGoalMax goalInput.SysMax "number"
              ViewLayout.field s.Member.DiastolicMin FormFields.diastolicGoalMin goalInput.DiaMin "number"
              ViewLayout.field s.Member.DiastolicMax FormFields.diastolicGoalMax goalInput.DiaMax "number"
              ViewLayout.formActions s Routes.history
            ]
        ]
    ]

  /// Members page: list of family members with Edit/Reset-password buttons and an add form.
  /// Pass non-empty `errors` to show validation errors above the add form.
  let members
    (s: LocalizedStrings)
    (allMembers: FamilyMember list)
    (active: FamilyMember)
    (errors: string list)
    : XmlNode =
    ViewLayout.layout
      s
      Routes.members
      active.Name
      active.IsAdmin
      s.Member.FamilyMembersTitle
      [
        Elem.div
          [ Attr.class' "dense-page" ]
          (Elem.h1 [] [ Text.raw s.Member.FamilyMembersTitle ]
           :: membersList s allMembers active errors)
      ]
