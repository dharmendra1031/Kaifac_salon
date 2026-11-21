:ON ERROR EXIT
SET NOCOUNT ON;
SET XACT_ABORT ON;
-- SQL Server requires this complete set of session options to update
-- tables participating in filtered/computed indexes and indexed views.
-- Keep them in the script so sqlcmd/SSMS client defaults cannot break Apply=1.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

-- Standalone, guarded rehearsal. NEVER run against Shams production/originals.
-- sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d saloonshams_Audit_Merge -v Apply=0 -i <this file>
DECLARE @Apply bit = $(Apply);
IF DB_NAME() <> N'saloonshams_Audit_Merge'
    THROW 51000, 'This repair only targets the isolated Shams Audit_Merge clone.', 1;
IF @Apply NOT IN (0, 1) OR @Apply IS NULL
    THROW 51001, 'Apply must be 0 (preview) or 1 (approved clone rehearsal).', 1;

BEGIN TRANSACTION;

-- Reuse the Arabic name from the already-existing same-English service:
-- Scrub: service 66 has numeric placeholder, service 98 has a nonnumeric name.
-- Hair Highlighting: service 75 has numeric placeholder, service 7 has a nonnumeric name.
-- No translations are invented or copied between unrelated services.
SELECT target.salon_id, target.id AS service_id,
    target.name_english, target.name_arabic AS old_name_arabic,
    donor.id AS donor_service_id, donor.name_arabic AS proposed_name_arabic,
    target.version_number
INTO #Repairs
FROM (VALUES (CONVERT(bigint, 66), CONVERT(bigint, 98)),
             (CONVERT(bigint, 75), CONVERT(bigint, 7))) AS service_pair(target_id, donor_id)
JOIN dbo.services target ON target.id = service_pair.target_id
JOIN dbo.services donor ON donor.id = service_pair.donor_id AND donor.salon_id = target.salon_id
WHERE target.salon_id = 1 AND target.is_active = 1 AND target.deleted_at_utc IS NULL
  AND donor.is_active = 1 AND donor.deleted_at_utc IS NULL
  AND LOWER(LTRIM(RTRIM(target.name_english))) = LOWER(LTRIM(RTRIM(donor.name_english)))
  AND LTRIM(RTRIM(target.name_arabic)) = N'1.000'
  AND NULLIF(LTRIM(RTRIM(donor.name_arabic)), N'') IS NOT NULL
  AND TRY_CONVERT(decimal(19, 4), donor.name_arabic) IS NULL
  AND donor.name_arabic <> target.name_arabic;

IF (SELECT COUNT(*) FROM #Repairs) <> 2
    THROW 51002, 'Expected two verified numeric Arabic placeholders. Data has changed; stop and review.', 1;

-- Do not introduce a new Arabic-name collision with an unrelated service
-- that is already active in the same branch.
IF EXISTS (
    SELECT 1 FROM #Repairs fix
    JOIN dbo.branch_service_availability target_branch ON target_branch.salon_id = fix.salon_id
        AND target_branch.service_id = fix.service_id
        AND target_branch.is_active = 1 AND target_branch.deleted_at_utc IS NULL
    JOIN dbo.branch_service_availability other_branch ON other_branch.salon_id = fix.salon_id
        AND other_branch.branch_id = target_branch.branch_id
        AND other_branch.is_active = 1 AND other_branch.deleted_at_utc IS NULL
    JOIN dbo.services other_s ON other_s.salon_id = other_branch.salon_id
        AND other_s.id = other_branch.service_id AND other_s.is_active = 1
        AND other_s.deleted_at_utc IS NULL
    WHERE other_s.id <> fix.service_id
      AND other_s.name_arabic = fix.proposed_name_arabic
      AND LOWER(other_s.name_english) <> LOWER(fix.name_english)
)
    THROW 51003, 'The proposed Arabic name belongs to an unrelated active branch service.', 1;

SELECT service_id, name_english, old_name_arabic,
    donor_service_id, proposed_name_arabic, version_number
FROM #Repairs ORDER BY service_id;

IF @Apply = 0
BEGIN
    ROLLBACK;
    SELECT N'PREVIEW_ONLY_NO_CHANGES' AS result;
    RETURN;
END;

DECLARE @Now datetime2 = SYSUTCDATETIME();
UPDATE target
SET name_arabic = fix.proposed_name_arabic,
    updated_at_utc = @Now,
    version_number = target.version_number + 1
FROM dbo.services target
JOIN #Repairs fix ON fix.salon_id = target.salon_id AND fix.service_id = target.id
WHERE target.version_number = fix.version_number
  AND target.name_arabic = fix.old_name_arabic;
IF @@ROWCOUNT <> 2
    THROW 51004, 'One of the two service rows changed concurrently. Repair rolled back.', 1;

IF EXISTS (
    SELECT 1 FROM #Repairs fix
    JOIN dbo.services target ON target.id = fix.service_id AND target.salon_id = fix.salon_id
    WHERE target.name_arabic <> fix.proposed_name_arabic
)
    THROW 51005, 'Arabic name verification failed. Repair rolled back.', 1;

COMMIT;
SELECT N'CLONE_REPAIR_APPLIED' AS result, COUNT(*) AS repaired_service_names
FROM #Repairs;
