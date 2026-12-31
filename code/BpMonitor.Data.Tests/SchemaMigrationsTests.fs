module SchemaMigrationsTests

open System
open System.Data
open Microsoft.Extensions.Time.Testing
open Xunit
open Swensen.Unquote
open Microsoft.Data.Sqlite
open Microsoft.EntityFrameworkCore
open BpMonitor.Core
open BpMonitor.Data
open BpMonitor.TestSupport

let private createRawContext () = EfTestContext.createRawContext id

let private scalarInt64 (conn: IDbConnection) (sql: string) : int64 =
  use cmd = conn.CreateCommand()
  cmd.CommandText <- sql
  cmd.ExecuteScalar() :?> int64

[<Fact>]
let ``apply on a fresh database creates the Members table`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx

  let conn = ctx.Database.GetDbConnection()

  let tableCount =
    scalarInt64 conn "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Members'"

  test <@ tableCount = 1L @>

[<Fact>]
let ``apply seeds a default member named Me with admin rights`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx

  let members = ctx.Members |> Seq.toList
  test <@ members.Length = 1 @>
  test <@ members[0].Name = "Me" @>
  test <@ members[0].IsAdmin = true @>
  test <@ members[0].IsActive = true @>

[<Fact>]
let ``apply stamps the default member with the current time in the Gregorian calendar, whatever the server culture``
  ()
  =
  let now = DateTimeOffset(2026, 6, 14, 12, 30, 0, TimeSpan.Zero)
  use ctx = createRawContext ()
  CultureScope.withCulture "th-TH" (fun () -> SchemaMigrations.apply (FakeTimeProvider now) ctx)

  let m = ctx.Members |> Seq.exactlyOne
  test <@ m.CreatedAt = now && m.ModifiedAt = now @>

[<Fact>]
let ``apply seeds the default member with English as the language`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx

  let m = ctx.Members |> Seq.exactlyOne
  test <@ m.Language = "en" @>

[<Fact>]
let ``apply adds the Language column with an English default to a legacy Members table`` () =
  use connection = new SqliteConnection("DataSource=:memory:")
  connection.Open()

  // Simulate a legacy DB: Members table predating the Language column.
  use setupCmd = connection.CreateCommand()

  setupCmd.CommandText <-
    """CREATE TABLE "Members" (
         "Id" INTEGER NOT NULL CONSTRAINT "PK_Members" PRIMARY KEY AUTOINCREMENT,
         "Name" TEXT NOT NULL,
         "IsAdmin" INTEGER NOT NULL DEFAULT 0,
         "IsActive" INTEGER NOT NULL DEFAULT 1,
         "PasswordHash" TEXT NOT NULL DEFAULT '',
         "SystolicGoalMin" INTEGER NOT NULL DEFAULT 90,
         "SystolicGoalMax" INTEGER NOT NULL DEFAULT 140,
         "DiastolicGoalMin" INTEGER NOT NULL DEFAULT 60,
         "DiastolicGoalMax" INTEGER NOT NULL DEFAULT 90,
         "CreatedAt" TEXT NOT NULL,
         "ModifiedAt" TEXT NOT NULL
       )"""

  setupCmd.ExecuteNonQuery() |> ignore

  use readingsCmd = connection.CreateCommand()

  readingsCmd.CommandText <-
    """CREATE TABLE "Readings" (
         "Id" INTEGER NOT NULL CONSTRAINT "PK_Readings" PRIMARY KEY AUTOINCREMENT,
         "Systolic" INTEGER NOT NULL,
         "Diastolic" INTEGER NOT NULL,
         "HeartRate" INTEGER NOT NULL,
         "Timestamp" TEXT NOT NULL,
         "Comments" TEXT
       )"""

  readingsCmd.ExecuteNonQuery() |> ignore

  use insertCmd = connection.CreateCommand()

  insertCmd.CommandText <-
    "INSERT INTO \"Members\" (\"Name\", \"IsAdmin\", \"IsActive\", \"CreatedAt\", \"ModifiedAt\") VALUES ('Me', 1, 1, '2026-01-01 09:00:00 +00:00', '2026-01-01 09:00:00 +00:00')"

  insertCmd.ExecuteNonQuery() |> ignore

  let options =
    DbContextOptionsBuilder<BpMonitorDbContext>().UseSqlite(connection).Options

  use ctx = new BpMonitorDbContext(options)
  SchemaMigrations.apply TimeProvider.System ctx

  let m = ctx.Members |> Seq.exactlyOne
  test <@ m.Language = "en" @>

[<Fact>]
let ``apply seeds the default member with the paper's preset goal range`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx

  let m = ctx.Members |> Seq.exactlyOne
  test <@ m.SystolicGoalMin = 90 @>
  test <@ m.SystolicGoalMax = 140 @>
  test <@ m.DiastolicGoalMin = 60 @>
  test <@ m.DiastolicGoalMax = 90 @>

[<Fact>]
let ``apply adds goal-range columns with preset defaults to a legacy Members table`` () =
  use connection = new SqliteConnection("DataSource=:memory:")
  connection.Open()

  // Simulate a legacy DB: Members table predating the goal-range columns.
  use setupCmd = connection.CreateCommand()

  setupCmd.CommandText <-
    """CREATE TABLE "Members" (
         "Id" INTEGER NOT NULL CONSTRAINT "PK_Members" PRIMARY KEY AUTOINCREMENT,
         "Name" TEXT NOT NULL,
         "IsAdmin" INTEGER NOT NULL DEFAULT 0,
         "IsActive" INTEGER NOT NULL DEFAULT 1,
         "PasswordHash" TEXT NOT NULL DEFAULT '',
         "CreatedAt" TEXT NOT NULL,
         "ModifiedAt" TEXT NOT NULL
       )"""

  setupCmd.ExecuteNonQuery() |> ignore

  // apply() also back-fills the Readings table — it must exist for apply() to succeed,
  // even though this test only exercises the Members goal-range columns.
  use readingsCmd = connection.CreateCommand()

  readingsCmd.CommandText <-
    """CREATE TABLE "Readings" (
         "Id" INTEGER NOT NULL CONSTRAINT "PK_Readings" PRIMARY KEY AUTOINCREMENT,
         "Systolic" INTEGER NOT NULL,
         "Diastolic" INTEGER NOT NULL,
         "HeartRate" INTEGER NOT NULL,
         "Timestamp" TEXT NOT NULL,
         "Comments" TEXT
       )"""

  readingsCmd.ExecuteNonQuery() |> ignore

  use insertCmd = connection.CreateCommand()

  insertCmd.CommandText <-
    "INSERT INTO \"Members\" (\"Name\", \"IsAdmin\", \"IsActive\", \"CreatedAt\", \"ModifiedAt\") VALUES ('Me', 1, 1, '2026-01-01 09:00:00 +00:00', '2026-01-01 09:00:00 +00:00')"

  insertCmd.ExecuteNonQuery() |> ignore

  let options =
    DbContextOptionsBuilder<BpMonitorDbContext>().UseSqlite(connection).Options

  use ctx = new BpMonitorDbContext(options)
  SchemaMigrations.apply TimeProvider.System ctx

  let m = ctx.Members |> Seq.exactlyOne
  test <@ m.SystolicGoalMin = 90 @>
  test <@ m.SystolicGoalMax = 140 @>
  test <@ m.DiastolicGoalMin = 60 @>
  test <@ m.DiastolicGoalMax = 90 @>

[<Fact>]
let ``apply adds an empty SetupCodeHash column to a legacy Members table`` () =
  use connection = new SqliteConnection("DataSource=:memory:")
  connection.Open()

  // Simulate a legacy DB: Members table predating setup codes (ADR 0012).
  use setupCmd = connection.CreateCommand()

  setupCmd.CommandText <-
    """CREATE TABLE "Members" (
         "Id" INTEGER NOT NULL CONSTRAINT "PK_Members" PRIMARY KEY AUTOINCREMENT,
         "Name" TEXT NOT NULL,
         "IsAdmin" INTEGER NOT NULL DEFAULT 0,
         "IsActive" INTEGER NOT NULL DEFAULT 1,
         "PasswordHash" TEXT NOT NULL DEFAULT '',
         "CreatedAt" TEXT NOT NULL,
         "ModifiedAt" TEXT NOT NULL
       );
       CREATE TABLE "Readings" (
         "Id" INTEGER NOT NULL CONSTRAINT "PK_Readings" PRIMARY KEY AUTOINCREMENT,
         "Systolic" INTEGER NOT NULL,
         "Diastolic" INTEGER NOT NULL,
         "HeartRate" INTEGER NOT NULL,
         "Timestamp" TEXT NOT NULL,
         "Comments" TEXT
       );
       INSERT INTO "Members" ("Name", "IsAdmin", "IsActive", "CreatedAt", "ModifiedAt")
       VALUES ('Me', 1, 1, '2026-01-01 09:00:00 +00:00', '2026-01-01 09:00:00 +00:00');"""

  setupCmd.ExecuteNonQuery() |> ignore

  let options =
    DbContextOptionsBuilder<BpMonitorDbContext>().UseSqlite(connection).Options

  use ctx = new BpMonitorDbContext(options)
  SchemaMigrations.apply TimeProvider.System ctx

  let m = ctx.Members |> Seq.exactlyOne
  test <@ m.SetupCodeHash = "" @>

[<Fact>]
let ``apply upgrades a 1.19 database without OIDC usernames and keeps the member's password`` () =
  use connection = new SqliteConnection("DataSource=:memory:")
  connection.Open()

  let options =
    DbContextOptionsBuilder<BpMonitorDbContext>().UseSqlite(connection).Options

  use ctx = new BpMonitorDbContext(options)
  SchemaMigrations.apply TimeProvider.System ctx

  ctx.Database.ExecuteSqlRaw(
    "UPDATE \"Members\" SET \"PasswordHash\" = 'hashed'; ALTER TABLE \"Members\" DROP COLUMN \"OidcUsername\""
  )
  |> ignore

  SchemaMigrations.apply TimeProvider.System ctx

  let repo =
    EfFamilyMemberRepository(ctx, TimeProvider.System) :> IFamilyMemberRepository

  let m = repo.GetAll() |> List.exactlyOne
  test <@ m.OidcUsername = None && m.Credential = Password "hashed" @>

[<Fact>]
let ``apply is idempotent - calling it twice does not create duplicate members`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx
  SchemaMigrations.apply TimeProvider.System ctx

  let members = ctx.Members |> Seq.toList
  test <@ members.Length = 1 @>

[<Fact>]
let ``apply adds missing columns to an existing Readings table without MemberId`` () =
  use connection = new SqliteConnection("DataSource=:memory:")
  connection.Open()

  // Simulate a legacy DB: Readings table without MemberId, CreatedAt, or ModifiedAt.
  use setupCmd = connection.CreateCommand()

  setupCmd.CommandText <-
    """CREATE TABLE "Readings" (
         "Id" INTEGER NOT NULL CONSTRAINT "PK_Readings" PRIMARY KEY AUTOINCREMENT,
         "Systolic" INTEGER NOT NULL,
         "Diastolic" INTEGER NOT NULL,
         "HeartRate" INTEGER NOT NULL,
         "Timestamp" TEXT NOT NULL,
         "Comments" TEXT
       )"""

  setupCmd.ExecuteNonQuery() |> ignore

  use insertCmd = connection.CreateCommand()

  insertCmd.CommandText <-
    "-- noinspection SqlInsertValues
    INSERT INTO \"Readings\" (Systolic, Diastolic, HeartRate, Timestamp) VALUES (120, 80, 70, '2026-01-01 09:00:00 +00:00')"

  insertCmd.ExecuteNonQuery() |> ignore

  let options =
    DbContextOptionsBuilder<BpMonitorDbContext>().UseSqlite(connection).Options

  use ctx = new BpMonitorDbContext(options)
  SchemaMigrations.apply TimeProvider.System ctx

  // After apply the reading should have MemberId set to the default member's Id (1).
  let memberId =
    scalarInt64 connection "SELECT \"MemberId\" FROM \"Readings\" LIMIT 1"

  test <@ memberId > 0L @>

[<Fact>]
let ``apply on a fresh database creates the Medications table`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx

  let conn = ctx.Database.GetDbConnection()

  let tableCount =
    scalarInt64 conn "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Medications'"

  test <@ tableCount = 1L @>

[<Fact>]
let ``apply is idempotent when the Medications table already exists`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx
  SchemaMigrations.apply TimeProvider.System ctx

  let conn = ctx.Database.GetDbConnection()

  let tableCount =
    scalarInt64 conn "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Medications'"

  test <@ tableCount = 1L @>

[<Fact>]
let ``apply promotes lowest-Id member to active admin when no active admin exists`` () =
  use ctx = createRawContext ()
  SchemaMigrations.apply TimeProvider.System ctx

  // Demote the seeded member to non-admin via raw SQL (bypasses domain invariant).
  ctx.Database.ExecuteSqlRaw("UPDATE \"Members\" SET \"IsAdmin\" = 0") |> ignore

  // Verify there is no active admin now.
  let conn = ctx.Database.GetDbConnection()

  let adminCount =
    scalarInt64 conn "SELECT COUNT(*) FROM \"Members\" WHERE \"IsAdmin\" = 1 AND \"IsActive\" = 1"

  test <@ adminCount = 0L @>

  // Re-apply — ensureActiveAdmin should promote the lowest-Id member.
  SchemaMigrations.apply TimeProvider.System ctx

  let promoted = ctx.Members |> Seq.minBy _.Id
  test <@ promoted.IsAdmin = true @>
  test <@ promoted.IsActive = true @>
