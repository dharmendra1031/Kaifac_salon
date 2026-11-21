-- KeifacSalonDB ONLY. Explicitly requested POS cleanup.
-- Scope: ALL branches and users in KeifacSalonDB.
-- DELETE unposted POS drafts from dbo.invoice_lines_temp.
-- DISCARD active held bills (retain rows and audit-related history).
-- Never alter posted invoices, payments, appointments or services.
--
-- STOP all Keifac API/POS clients first: stale clients can recreate drafts.
-- Take a fresh, RESTORE-VERIFIED backup before ANY Apply=1 run.
--
-- Preview: sqlcmd -S "(localdb)\MSSQLLocalDB" -d KeifacSalonDB -E -b -v Apply=0 ConfirmCleanup=0 -i "scripts\migrations\production\03_KeifacSalonDB_reset_unposted_pos.sql"
-- Apply:   sqlcmd -S "(localdb)\MSSQLLocalDB" -d KeifacSalonDB -E -b -v Apply=1 ConfirmCleanup=1 -i "scripts\migrations\production\03_KeifacSalonDB_reset_unposted_pos.sql"

:ON ERROR EXIT
-- SQL Server requires these session options for writes against filtered indexes.
-- The ACTIVE held-bill filtered index enforces the same requirement.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 15000;

DECLARE @Apply int = $(Apply);
DECLARE @ConfirmCleanup int = $(ConfirmCleanup);

IF DB_NAME() <> N'KeifacSalonDB'
    THROW 51201, 'Wrong database: KeifacSalonDB is required.', 1;

IF @Apply NOT IN (0, 1) OR @ConfirmCleanup NOT IN (0, 1)
    THROW 51202, 'Apply and ConfirmCleanup must each be 0 or 1.', 1;

IF OBJECT_ID(N'dbo.invoice_lines_temp', N'U') IS NULL
    THROW 51203, 'Missing invoice_lines_temp table. Aborting.', 1;

IF OBJECT_ID(N'dbo.pos_held_bills', N'U') IS NULL
    THROW 51204, 'Missing pos_held_bills table. Aborting.', 1;

PRINT 'TARGET: KeifacSalonDB; SCOPE: all branches / all users';
PRINT 'Drafts will be DELETED. ACTIVE held bills will be marked DISCARDED.';
SELECT DB_NAME() AS database_name, N'PREVIEW' AS execution_mode,
       (SELECT COUNT_BIG(*) FROM dbo.invoice_lines_temp) AS unposted_draft_rows,
       (SELECT COUNT_BIG(*) FROM dbo.pos_held_bills WHERE status = N'ACTIVE') AS active_held_bills,
       (SELECT COUNT_BIG(*) FROM dbo.pos_held_bills WHERE status = N'CONSUMED') AS consumed_held_bills_preserved,
       (SELECT COUNT_BIG(*) FROM dbo.pos_held_bills WHERE status = N'DISCARDED') AS previously_discarded_held_bills_preserved;

SELECT branch_id, COUNT_BIG(*) AS unposted_draft_rows
FROM dbo.invoice_lines_temp
GROUP BY branch_id ORDER BY branch_id;

SELECT branch_id, COUNT_BIG(*) AS active_held_bills
FROM dbo.pos_held_bills WHERE status = N'ACTIVE'
GROUP BY branch_id ORDER BY branch_id;

IF EXISTS (
    SELECT 1 FROM dbo.pos_held_bills
    WHERE status = N'ACTIVE' AND consumed_invoice_id IS NOT NULL
)
    THROW 51205, 'Unexpected ACTIVE held bill linked to an invoice. Do not clean until reviewed.', 1;

IF @Apply = 0
BEGIN
    PRINT 'PREVIEW ONLY: no database rows changed.';
    RETURN;
END;

IF @ConfirmCleanup <> 1
    THROW 51206, 'Apply=1 requires ConfirmCleanup=1 and a verified pre-cleanup backup.', 1;

DECLARE @NowUtc datetime2(6) = SYSUTCDATETIME();
DECLARE @ExpectedDrafts bigint;
DECLARE @ExpectedHeld bigint;
DECLARE @DeletedDrafts bigint;
DECLARE @DiscardedHeld bigint;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Hold write locks while counting/cleaning, to prevent concurrent POS updates.
    SELECT @ExpectedDrafts = COUNT_BIG(*)
    FROM dbo.invoice_lines_temp WITH (TABLOCKX, HOLDLOCK);

    SELECT @ExpectedHeld = COUNT_BIG(*)
    FROM dbo.pos_held_bills WITH (TABLOCKX, HOLDLOCK)
    WHERE status = N'ACTIVE';

    IF EXISTS (
        SELECT 1 FROM dbo.pos_held_bills
        WHERE status = N'ACTIVE' AND consumed_invoice_id IS NOT NULL
    )
        THROW 51207, 'ACTIVE held bill linked to an invoice: rolled back.', 1;

    -- Discard rows instead of hard-deleting. This direct SQL maintenance
    -- does not create the API's operator audit-log entry; retain backup
    -- and execution log, and do not assign a fabricated operator ID.
    UPDATE dbo.pos_held_bills
       SET status = N'DISCARDED',
           discarded_at_utc = @NowUtc,
           updated_at_utc = @NowUtc,
           version_number = version_number + 1
     WHERE status = N'ACTIVE' AND consumed_invoice_id IS NULL;
    SET @DiscardedHeld = @@ROWCOUNT;

    DELETE FROM dbo.invoice_lines_temp;
    SET @DeletedDrafts = @@ROWCOUNT;

    IF @DeletedDrafts <> @ExpectedDrafts OR @DiscardedHeld <> @ExpectedHeld
        THROW 51208, 'Cleanup row counts changed unexpectedly: rolled back.', 1;

    IF EXISTS (SELECT 1 FROM dbo.invoice_lines_temp)
       OR EXISTS (SELECT 1 FROM dbo.pos_held_bills WHERE status = N'ACTIVE')
        THROW 51209, 'Cleanup post-check failed: rolled back.', 1;

    COMMIT TRANSACTION;

    SELECT DB_NAME() AS database_name,
           N'APPLIED' AS execution_mode,
           @DeletedDrafts AS unposted_drafts_deleted,
           @DiscardedHeld AS active_held_bills_discarded,
           (SELECT COUNT_BIG(*) FROM dbo.invoice_lines_temp) AS drafts_remaining,
           (SELECT COUNT_BIG(*) FROM dbo.pos_held_bills WHERE status = N'ACTIVE') AS active_held_remaining;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
