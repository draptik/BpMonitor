namespace BpMonitor.Core

open System
open System.Security.Cryptography
open System.Text

/// How a member signs in (see ADR 0012).
type Credential =
  /// Claimed: signs in with name and password.
  | Password of passwordHash: string
  /// Unclaimed: claiming requires the one-time setup code.
  | PendingSetup of setupCodeHash: string
  /// Unclaimed, no setup code issued yet (fresh install, upgrade, demo data).
  | NoCredential

type FamilyMember =
  {
    Id: int
    Name: string
    IsAdmin: bool
    IsActive: bool
    Credential: Credential
    /// Username at the OIDC provider that signs in as this member (see ADR 0013).
    OidcUsername: string option
    Goal: GoalRange
    Language: Language
    CreatedAt: DateTimeOffset
    ModifiedAt: DateTimeOffset
  }

type FamilyMemberError = | NameIsEmpty

module FamilyMember =
  let create (name: string) (isAdmin: bool) : Result<FamilyMember, FamilyMemberError> =
    if String.IsNullOrWhiteSpace(name) then
      Error NameIsEmpty
    else
      Ok
        {
          Id = 0
          Name = name.Trim()
          IsAdmin = isAdmin
          IsActive = true
          Credential = NoCredential
          OidcUsername = None
          Goal = GoalRange.defaults
          Language = Language.defaultLanguage
          CreatedAt = DateTimeOffset.MinValue
          ModifiedAt = DateTimeOffset.MinValue
        }

  /// Returns true when the list contains at least one member that is both admin and active.
  /// Used to enforce the invariant before saving member changes.
  let hasActiveAdmin (members: FamilyMember list) =
    members |> List.exists (fun m -> m.IsAdmin && m.IsActive)

  let private sameName (a: string) (b: string) =
    a.Trim().Equals(b.Trim(), StringComparison.OrdinalIgnoreCase)

  /// Returns true when a different member (by Id) already uses the candidate's name,
  /// ignoring case and surrounding spaces — login looks members up the same way.
  let nameTaken (members: FamilyMember list) (candidate: FamilyMember) =
    members
    |> List.exists (fun m -> m.Id <> candidate.Id && sameName m.Name candidate.Name)

  let private hasOidcUsername (username: string) (m: FamilyMember) =
    m.OidcUsername |> Option.exists (sameName username)

  /// Like `nameTaken`, for the OIDC username; members without one never clash.
  let oidcUsernameTaken (members: FamilyMember list) (candidate: FamilyMember) =
    candidate.OidcUsername
    |> Option.exists (fun username ->
      members
      |> List.exists (fun m -> m.Id <> candidate.Id && hasOidcUsername username m))

  /// The active member mapped to this OIDC username; never falls back to the member's name.
  let tryFindByOidcUsername (username: string) (members: FamilyMember list) =
    members |> List.tryFind (fun m -> m.IsActive && hasOidcUsername username m)

  /// A short fingerprint of the credential for the session cookie; it changes on every
  /// password reset or new password (the hash is salted), which revokes older sessions.
  let credentialStamp (credential: Credential) : string =
    let source =
      match credential with
      | Password hash -> $"password:{hash}"
      | PendingSetup hash -> $"setup:{hash}"
      | NoCredential -> "none"

    let digest = SHA256.HashData(Encoding.UTF8.GetBytes source)

    Convert.ToBase64String(digest, 0, 16)

  /// Returns true when the member has a password set (has claimed their account).
  let isClaimed (m: FamilyMember) =
    match m.Credential with
    | Password _ -> true
    | PendingSetup _
    | NoCredential -> false
