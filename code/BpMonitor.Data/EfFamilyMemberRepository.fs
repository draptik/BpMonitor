namespace BpMonitor.Data

open System
open System.Linq
open Microsoft.EntityFrameworkCore
open BpMonitor.Core

module private MemberMapping =
  let toDomain (r: MemberRecord) : FamilyMember =
    {
      Id = r.Id
      Name = r.Name
      IsAdmin = r.IsAdmin
      IsActive = r.IsActive
      // A password wins over a leftover setup code.
      Credential =
        if not (String.IsNullOrEmpty r.PasswordHash) then
          Password r.PasswordHash
        elif not (String.IsNullOrEmpty r.SetupCodeHash) then
          PendingSetup r.SetupCodeHash
        else
          NoCredential
      OidcUsername =
        if String.IsNullOrEmpty r.OidcUsername then
          None
        else
          Some r.OidcUsername
      Goal =
        {
          SystolicMin = r.SystolicGoalMin
          SystolicMax = r.SystolicGoalMax
          DiastolicMin = r.DiastolicGoalMin
          DiastolicMax = r.DiastolicGoalMax
        }
      Language = r.Language |> Language.tryParse |> Option.defaultValue Language.defaultLanguage
      CreatedAt = r.CreatedAt
      ModifiedAt = r.ModifiedAt
    }

  let toEntity (createdAt: DateTimeOffset) (modifiedAt: DateTimeOffset) (m: FamilyMember) : MemberRecord =
    {
      Id = m.Id
      Name = m.Name
      IsAdmin = m.IsAdmin
      IsActive = m.IsActive
      PasswordHash =
        match m.Credential with
        | Password hash -> hash
        | PendingSetup _
        | NoCredential -> ""
      SetupCodeHash =
        match m.Credential with
        | PendingSetup hash -> hash
        | Password _
        | NoCredential -> ""
      OidcUsername = m.OidcUsername |> Option.defaultValue ""
      Language = Language.code m.Language
      SystolicGoalMin = m.Goal.SystolicMin
      SystolicGoalMax = m.Goal.SystolicMax
      DiastolicGoalMin = m.Goal.DiastolicMin
      DiastolicGoalMax = m.Goal.DiastolicMax
      CreatedAt = createdAt
      ModifiedAt = modifiedAt
    }

type EfFamilyMemberRepository(ctx: BpMonitorDbContext, timeProvider: TimeProvider) =
  interface IFamilyMemberRepository with
    member _.GetAll() =
      ctx.Members.AsNoTracking() |> Seq.map MemberMapping.toDomain |> Seq.toList

    member _.GetById(id) =
      query {
        for m in ctx.Members.AsNoTracking() do
          where (m.Id = id)
          select m
      }
      |> Seq.tryHead
      |> Option.map MemberMapping.toDomain

    member _.Add(m) =
      let now = timeProvider.GetUtcNow()
      let entity = MemberMapping.toEntity now now m
      let entry = ctx.Members.Add(entity)
      ctx.SaveChanges() |> ignore
      MemberMapping.toDomain entry.Entity

    // Checking first avoids a DbUpdateConcurrencyException on a missing row.
    member _.Update(m) =
      EfUpdate.ReplaceIfExists(
        ctx,
        ctx.Members,
        (fun r -> r.Id = m.Id),
        _.Id,
        MemberMapping.toEntity m.CreatedAt (timeProvider.GetUtcNow()) m
      )

    // ExecuteUpdate writes only these columns in one UPDATE, without reading the row first.
    member _.UpdateLanguage id language =
      let now = timeProvider.GetUtcNow()

      ctx.Members
        .Where(fun r -> r.Id = id)
        .ExecuteUpdate(fun setters ->
          setters.SetProperty(_.Language, Language.code language).SetProperty(_.ModifiedAt, now)
          |> ignore)
      |> ignore

    member _.UpdateGoal id goal =
      let now = timeProvider.GetUtcNow()

      ctx.Members
        .Where(fun r -> r.Id = id)
        .ExecuteUpdate(fun setters ->
          setters
            .SetProperty(_.SystolicGoalMin, goal.SystolicMin)
            .SetProperty(_.SystolicGoalMax, goal.SystolicMax)
            .SetProperty(_.DiastolicGoalMin, goal.DiastolicMin)
            .SetProperty(_.DiastolicGoalMax, goal.DiastolicMax)
            .SetProperty(_.ModifiedAt, now)
          |> ignore)
      |> ignore
