# Numeric IDs and Employee Update Guide

## 1. Entity ID generation

Database entity primary and foreign keys use numeric IDs. The common base type is:

```csharp
public abstract class Entity
{
    public long Id { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public long VersionNumber { get; set; } = 1;
}
```

SQL Server stores these IDs as `BIGINT IDENTITY`. The committed baseline migration is:

```text
backend/src/Salon.Infrastructure/Persistence/Migrations/20260902101735_InitialNumericIds.cs
```

The database generates an ID when each entity is inserted. Services save parent records before using their generated IDs in dependent records when required.

### Technical identifiers that are not entity primary keys

Technical values use random hexadecimal strings rather than entity IDs, including:

- JWT `jti` token identifiers
- collision-resistant media filenames
- public verification/reset challenges
- request idempotency keys

These values are not database entity primary or foreign keys.

## 2. Legacy developer databases

Databases created before the numeric-ID baseline may have `uniqueidentifier` in `dbo.salons.id`. They cannot be upgraded by replaying the replacement initial migration.

`setup-project.ps1`, `seed-foundation-data.ps1`, and `validate-installation.ps1` detect this condition. They never delete a database by default.

For a disposable local development database only:

1. Back up any data that must be retained.
2. Confirm that `.env` points to the expected local SQL Server and database.
3. Run:

```powershell
.\scripts\setup-project.ps1 `
  -RecreateLegacyGuidDatabase `
  -ConfirmDatabaseRecreation
```

Recreation is rejected for non-local SQL Server connections and SQL Server system databases. Shared or production databases require a separately reviewed data-migration and backup plan.

To inspect the schema manually:

```sql
SELECT DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = 'dbo'
  AND TABLE_NAME = 'salons'
  AND COLUMN_NAME = 'id';
```

Expected result: `bigint`.

## 3. Employee create and update flow

Create:

```http
POST /api/employees
```

Update:

```http
PUT /api/employees/{employee-id}
```

`employee-id` is a positive numeric ID. Updates must include the current `versionNumber`, employee profile, branch assignments, and skills. The backend checks salon scope, branch-management access, optimistic concurrency, and permissions before saving.

Required permissions:

```text
employees.view
employees.manage
```

Common responses:

- `200`: update succeeded.
- `400`: input, mobile number, branch, or skill is invalid.
- `401`: token/session validation failed; sign in again.
- `403`: permission or branch-management access is missing.
- `404`: employee is unavailable in the authenticated salon scope.
- `409 Record changed`: reload the employee and retry with the latest `versionNumber`.
- `409 Employee management conflict`: duplicate code/mobile/email or another business rule failed.

Keep `MultipleActiveResultSets=False` in the SQL Server connection string so EF Core transactions can use savepoints safely.
