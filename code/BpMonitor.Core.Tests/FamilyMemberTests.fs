module FamilyMemberTests

open System
open Xunit
open Swensen.Unquote
open BpMonitor.Core
open BpMonitor.TestSupport.TestBuilders

[<Fact>]
let ``create sets Id to 0 and CreatedAt/ModifiedAt to MinValue`` () =
  match FamilyMember.create "Alice" true with
  | Error _ -> failwith "unexpected error"
  | Ok m ->
    test <@ m.Id = 0 @>
    test <@ m.CreatedAt = DateTimeOffset.MinValue @>
    test <@ m.ModifiedAt = DateTimeOffset.MinValue @>

[<Fact>]
let ``create seeds default goal range`` () =
  match FamilyMember.create "Alice" true with
  | Error _ -> failwith "unexpected error"
  | Ok m -> test <@ m.Goal = GoalRange.defaults @>

[<Fact>]
let ``create defaults the language to English`` () =
  match FamilyMember.create "Alice" true with
  | Error _ -> failwith "unexpected error"
  | Ok m -> test <@ m.Language = English @>

[<Fact>]
let ``create with isAdmin=true yields admin active member`` () =
  match FamilyMember.create "Alice" true with
  | Error _ -> failwith "unexpected error"
  | Ok m ->
    test <@ m.IsAdmin = true @>
    test <@ m.IsActive = true @>

[<Fact>]
let ``create with isAdmin=false yields non-admin active member`` () =
  match FamilyMember.create "Bob" false with
  | Error _ -> failwith "unexpected error"
  | Ok m ->
    test <@ m.IsAdmin = false @>
    test <@ m.IsActive = true @>

[<Fact>]
let ``create trims name and keeps it`` () =
  match FamilyMember.create "  Alice  " false with
  | Error _ -> failwith "unexpected error"
  | Ok m -> test <@ m.Name = "Alice" @>

[<Fact>]
let ``create blank name returns NameIsEmpty`` () =
  test <@ FamilyMember.create "   " false = Error NameIsEmpty @>

[<Fact>]
let ``hasActiveAdmin is false for empty list`` () =
  test <@ FamilyMember.hasActiveAdmin [] = false @>

[<Fact>]
let ``hasActiveAdmin is false when no member is admin`` () =
  let members = [ mkMember 1 "A" false true ]
  test <@ FamilyMember.hasActiveAdmin members = false @>

[<Fact>]
let ``hasActiveAdmin is false when admin member is inactive`` () =
  let members = [ mkMember 1 "A" true false ]
  test <@ FamilyMember.hasActiveAdmin members = false @>

[<Fact>]
let ``hasActiveAdmin is true when at least one member is admin and active`` () =
  let members = [ mkMember 1 "A" false true; mkMember 2 "B" true true ]
  test <@ FamilyMember.hasActiveAdmin members = true @>

[<Fact>]
let ``nameTaken is true when another member has the same name, ignoring case and spaces`` () =
  let members = [ mkMember 1 "Bart" false true ]
  let candidate = mkMember 0 " bart " false true
  test <@ FamilyMember.nameTaken members candidate @>

[<Fact>]
let ``nameTaken is false when a member keeps their own name in a different case`` () =
  let members = [ mkMember 1 "Bart" false true ]
  test <@ not (FamilyMember.nameTaken members (mkMember 1 "BART" false true)) @>

let private withOidc username (m: FamilyMember) = { m with OidcUsername = Some username }

[<Fact>]
let ``oidcUsernameTaken is true when another member has the same username, ignoring case and spaces`` () =
  let members = [ mkMember 1 "Bart" false true |> withOidc "bart" ]
  let candidate = mkMember 2 "Lisa" false true |> withOidc " BART "
  test <@ FamilyMember.oidcUsernameTaken members candidate @>

[<Fact>]
let ``oidcUsernameTaken is false when a member keeps their own username`` () =
  let bart = mkMember 1 "Bart" false true |> withOidc "bart"
  test <@ not (FamilyMember.oidcUsernameTaken [ bart ] bart) @>

[<Fact>]
let ``oidcUsernameTaken is false for members without a username`` () =
  let members = [ mkMember 1 "Bart" false true ]
  test <@ not (FamilyMember.oidcUsernameTaken members (mkMember 2 "Lisa" false true)) @>

[<Fact>]
let ``tryFindByOidcUsername finds the mapped member, ignoring case`` () =
  let bart = mkMember 1 "Bart" false true |> withOidc "bart"
  let lisa = mkMember 2 "Lisa" false true |> withOidc "lisa"
  test <@ FamilyMember.tryFindByOidcUsername "Lisa" [ bart; lisa ] = Some lisa @>

[<Fact>]
let ``tryFindByOidcUsername ignores an unmapped member whose name matches`` () =
  test <@ FamilyMember.tryFindByOidcUsername "bart" [ mkMember 1 "bart" false true ] = None @>

[<Fact>]
let ``tryFindByOidcUsername ignores an inactive member`` () =
  let bart = mkMember 1 "Bart" false false |> withOidc "bart"
  test <@ FamilyMember.tryFindByOidcUsername "bart" [ bart ] = None @>

[<Fact>]
let ``credentialStamp changes when the password hash changes`` () =
  test
    <@
      FamilyMember.credentialStamp (Password "hash-1")
      <> FamilyMember.credentialStamp (Password "hash-2")
    @>

[<Fact>]
let ``credentialStamp differs between a password and a setup code with the same hash`` () =
  test
    <@
      FamilyMember.credentialStamp (Password "same")
      <> FamilyMember.credentialStamp (PendingSetup "same")
    @>

[<Fact>]
let ``isClaimed returns false for a member without a password`` () =
  match FamilyMember.create "Alice" true with
  | Error _ -> failwith "unexpected error"
  | Ok m -> test <@ FamilyMember.isClaimed m = false @>

[<Fact>]
let ``isClaimed returns true when a password is set`` () =
  match FamilyMember.create "Alice" true with
  | Error _ -> failwith "unexpected error"
  | Ok m ->
    let claimed =
      { m with
          Credential = Password "hashed"
      }

    test <@ FamilyMember.isClaimed claimed = true @>
