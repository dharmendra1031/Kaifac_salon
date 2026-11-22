-- V4 SSMS-only full consolidation SAFETY PREVIEW. NO permanent data writes. 
-- Fixed #Services collision using unique #B_/#S_ temp tables and rerun cleanup.
-- Both databases remain separate; full checks mirror production scripts through dry-run ROLLBACK.
-- IMPORTANT: This script deliberately contains NO COMMIT, NO production UPDATE/INSERT.
-- Open an SSMS New Query window; Ctrl+A, Execute (F5). Inspect BOTH result sets.
-- If the window has an outstanding transaction, STOP rather than override it.

PRINT N'=== FULL SAFE PREVIEW: KeifacSalonDB ===';
USE [KeifacSalonDB];
GO
IF @@TRANCOUNT <> 0 THROW 52010, 'This connection already has an open transaction. Open a fresh SSMS New Query window.', 1;
-- Remove only this V4 script's own leftover temporary tables (none of your production tables).
IF OBJECT_ID(N'tempdb..#B_ProjectedSkillAccess', N'U') IS NOT NULL DROP TABLE #B_ProjectedSkillAccess;
IF OBJECT_ID(N'tempdb..#B_InactiveSkillRetire', N'U') IS NOT NULL DROP TABLE #B_InactiveSkillRetire;
IF OBJECT_ID(N'tempdb..#B_BeforeSkillAccess', N'U') IS NOT NULL DROP TABLE #B_BeforeSkillAccess;
IF OBJECT_ID(N'tempdb..#B_SkillAccessDeltas', N'U') IS NOT NULL DROP TABLE #B_SkillAccessDeltas;
IF OBJECT_ID(N'tempdb..#B_ImageChoices', N'U') IS NOT NULL DROP TABLE #B_ImageChoices;
IF OBJECT_ID(N'tempdb..#B_Assignments', N'U') IS NOT NULL DROP TABLE #B_Assignments;
IF OBJECT_ID(N'tempdb..#B_GroupSkills', N'U') IS NOT NULL DROP TABLE #B_GroupSkills;
IF OBJECT_ID(N'tempdb..#B_Services', N'U') IS NOT NULL DROP TABLE #B_Services;
IF OBJECT_ID(N'tempdb..#B_Blocked', N'U') IS NOT NULL DROP TABLE #B_Blocked;
IF OBJECT_ID(N'tempdb..#B_Move', N'U') IS NOT NULL DROP TABLE #B_Move;
-- KeifacSalonDB | BOSS REVIEW COPY | generated from verified development merge logic
-- CATEGORY MASTER: Already salon-level (service_categories); this script DOES NOT merge categories.
-- SERVICE MASTER: Consolidate ONLY genuinely equivalent legacy services across branches.
-- BRANCH PRICES: Preserve branch effective price and independent overrides.
-- Requires current production backup, restore rehearsal and EF migration
--   20261121120000_AddServiceReportAliases from the matching backend release.
-- DO NOT run Apply=1 until blocked_groups=0, WOULD_GAIN=0, WOULD_LOSE=0,
--   cloned before/after history & branch-price comparisons pass, and app pools
--   are stopped. Neither live database has demonstrated these gates yet.
--
-- SAFE PREVIEW (no writes, rolls back):
--   sqlcmd -S "<SQL_INSTANCE>" -d "KeifacSalonDB" -E -b -v Apply=0 -i "01_KeifacSalonDB_service_consolidation.sql"
-- Write mode is deliberately locked below. For an independently approved
-- production cutover the DBA must review and change @ReviewedReleaseGate=1,
-- and explicitly pass Apply=1; the script STILL aborts if any group is blocked.
-- THIS FILE IS NOT A CERTIFICATE OF PRODUCTION READINESS.

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

DECLARE @Apply int = 0;
IF @Apply IS NULL OR @Apply NOT IN (0, 1)
    THROW 51016, 'Apply must be exactly 0 or 1.', 1;
IF DB_NAME() <> N'KeifacSalonDB'
    THROW 51000, 'Wrong target database for KeifacSalonDB release script.', 1;
-- Require two deliberate approvals for writes: sqlcmd Apply=1 AND editable release gate.
-- Keep 0 for preview and until clone rehearsal, full backup and restore are signed off.
DECLARE @ReviewedReleaseGate bit = 0;
IF @Apply = 1 AND @ReviewedReleaseGate <> 1
    THROW 51017, 'Release not approved: verify clone rehearsal, backup, mappings and UI/API before enabling write gate.', 1;
-- Never allow scoped skip of blocked groups on production.
IF SESSION_CONTEXT(N'SalonMergeTargetServiceId') IS NOT NULL
    THROW 51018, 'Partial/scoped service consolidation is not allowed on production.', 1;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 51019, 'EF migrations table missing. Stop.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory
               WHERE MigrationId = N'20261121120000_AddServiceReportAliases')
    THROW 51020, 'Matching EF report alias migration missing. Apply EF migration through reviewed deployment first.', 1;
-- Category is already a salon master: report duplicates, never silently merge
-- categories with different service references.
SELECT salon_id, name_english, COUNT(*) AS active_category_records
FROM dbo.service_categories
WHERE is_active = 1 AND deleted_at_utc IS NULL
GROUP BY salon_id, name_english HAVING COUNT(*) > 1;

IF OBJECT_ID(N'dbo.service_report_aliases', N'U') IS NULL
    THROW 51001, 'Apply the service report alias EF migration first.', 1;

-- Optional narrowly scoped rehearsal, set ONLY by a single-session wrapper.
-- Default (no SESSION_CONTEXT) audits all duplicate groups as before.
-- Restrict selected mode to the verified Shams Hair Highlighting group.
DECLARE @RawMergeTarget sql_variant = SESSION_CONTEXT(N'SalonMergeTargetServiceId');
DECLARE @SelectedMergeTargetId bigint = TRY_CONVERT(bigint, @RawMergeTarget);
IF @RawMergeTarget IS NOT NULL AND (
    @SelectedMergeTargetId IS NULL OR
    DB_NAME() <> N'saloonshams_Audit_Merge' OR
    @SelectedMergeTargetId <> 7)
    THROW 51012, 'Scoped merge rehearsal is approved only for Shams service 7.', 1;

DECLARE @SelectedMergeName nvarchar(160) = NULL;
DECLARE @SelectedMergeCategoryId bigint = NULL;
IF @SelectedMergeTargetId IS NOT NULL
BEGIN
    SELECT @SelectedMergeName = s.name_english,
           @SelectedMergeCategoryId = s.service_category_id
    FROM dbo.services s
    WHERE s.id = @SelectedMergeTargetId AND s.salon_id = 1
      AND s.is_active = 1 AND s.deleted_at_utc IS NULL;
    IF @SelectedMergeName IS NULL
        THROW 51013, 'Selected Shams canonical service is absent or inactive.', 1;
END;

-- Only services in the SAME salon/category with the same English name
-- are eligible to share one master. Equal names across different categories
-- are distinct catalog services and must never share a master ID.
BEGIN TRANSACTION;

SELECT s.*, MIN(id) OVER (PARTITION BY salon_id, service_category_id, name_english) AS target_id,
    COUNT(*) OVER (PARTITION BY salon_id, service_category_id, name_english) AS group_size
INTO #B_Services
FROM dbo.services s
WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL
  AND (@SelectedMergeTargetId IS NULL OR
       (s.salon_id = 1 AND s.service_category_id = @SelectedMergeCategoryId
         AND s.name_english = @SelectedMergeName));

-- Restrict the selected run to precisely the audited pair 75 -> 7.
IF @SelectedMergeTargetId IS NOT NULL AND (
    (SELECT COUNT(*) FROM #B_Services) <> 2 OR
    (SELECT COUNT(*) FROM #B_Services
      WHERE id = 7 AND target_id = 7 AND group_size = 2) <> 1 OR
    (SELECT COUNT(*) FROM #B_Services
      WHERE id = 75 AND target_id = 7 AND group_size = 2) <> 1)
    THROW 51014, 'Shams Hair Highlighting candidate identity has changed.', 1;

SELECT s.salon_id, s.name_english, s.id, s.target_id, a.branch_id, s.price, target.price AS target_price
INTO #B_Assignments
FROM #B_Services s JOIN #B_Services target ON target.id = s.target_id
JOIN dbo.branch_service_availability a ON a.salon_id = s.salon_id AND a.service_id = s.id
    AND a.is_active = 1 AND a.deleted_at_utc IS NULL
WHERE s.group_size > 1;

-- A shared service can display only one image across its branches.
-- Business-approved normalization: keep the canonical (lowest-ID) master's
-- nonblank image, otherwise use the lowest-ID group member with an image.
-- Never overwrite retired source images or historical invoice snapshots.
SELECT t.salon_id, t.id AS target_id,
    CASE WHEN NULLIF(LTRIM(RTRIM(t.image_url)), N'') IS NOT NULL
        THEN t.image_url ELSE donor.image_url END AS chosen_image_url,
    CASE WHEN NULLIF(LTRIM(RTRIM(t.image_url)), N'') IS NOT NULL
        THEN t.id ELSE donor.id END AS chosen_from_service_id
INTO #B_ImageChoices
FROM #B_Services t
OUTER APPLY (
    SELECT TOP (1) member.id, member.image_url
    FROM #B_Services member
    WHERE member.salon_id = t.salon_id
      AND member.target_id = t.id
      AND member.id <> t.id
      AND NULLIF(LTRIM(RTRIM(member.image_url)), N'') IS NOT NULL
    ORDER BY member.id
) donor
WHERE t.group_size > 1 AND t.id = t.target_id;

-- Record who can deliver each candidate service in each branch BEFORE the
-- IDs are unified. A skill has no branch_id: membership is the intersection of
-- employee branch assignment and that branch's existing service assignment.
SELECT a.salon_id, a.target_id, a.branch_id, sk.id AS skill_id,
       sk.employee_id, sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable
INTO #B_BeforeSkillAccess
FROM #B_Assignments a
JOIN dbo.employee_skills sk ON sk.salon_id = a.salon_id AND sk.service_id = a.id
    AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL;

-- Project what the existing booking/POS queries will see AFTER all group
-- members share the canonical master. This catches privilege/skill leakage
-- into another branch, even when only the canonical service had a skill.
SELECT a.salon_id, a.target_id, a.branch_id, sk.id AS skill_id,
       sk.employee_id, sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable
INTO #B_ProjectedSkillAccess
FROM #B_Assignments a
JOIN #B_Services member ON member.salon_id = a.salon_id
    AND member.target_id = a.target_id
JOIN dbo.employee_skills sk ON sk.salon_id = member.salon_id AND sk.service_id = member.id
    AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL;

CREATE TABLE #B_Blocked (target_id bigint NOT NULL, reason nvarchar(100) NOT NULL);
INSERT #B_Blocked
SELECT DISTINCT s.target_id, N'Service details differ'
FROM #B_Services s JOIN #B_Services t ON t.id = s.target_id
WHERE s.id <> t.id AND EXISTS (
    SELECT s.name_arabic, s.service_category_id, s.duration_minutes,
        s.description_english, s.description_arabic, s.display_order
    EXCEPT
    SELECT t.name_arabic, t.service_category_id, t.duration_minutes,
        t.description_english, t.description_arabic, t.display_order
);
-- Image-path differences are intentionally not blockers. Every branch of an
-- approved merged group uses the deterministic choice in #B_ImageChoices.
INSERT #B_Blocked
SELECT s.target_id, N'Service has no active assignment'
FROM #B_Services s WHERE s.group_size > 1 AND NOT EXISTS (SELECT 1 FROM #B_Assignments a WHERE a.id = s.id);
INSERT #B_Blocked
SELECT target_id, N'Branch has more than one candidate assignment'
FROM #B_Assignments GROUP BY target_id, branch_id HAVING COUNT(*) > 1;
INSERT #B_Blocked
SELECT DISTINCT a.target_id, N'Another service name conflicts in the branch'
FROM #B_Assignments a
JOIN #B_Services target ON target.id = a.target_id AND target.salon_id = a.salon_id
JOIN dbo.branch_service_availability assigned ON assigned.salon_id = a.salon_id
    AND assigned.branch_id = a.branch_id AND assigned.is_active = 1 AND assigned.deleted_at_utc IS NULL
JOIN dbo.services other ON other.id = assigned.service_id AND other.salon_id = assigned.salon_id
    AND other.deleted_at_utc IS NULL
WHERE other.service_category_id = target.service_category_id
    AND (other.name_english = target.name_english OR other.name_arabic = target.name_arabic)
    AND NOT EXISTS (SELECT 1 FROM #B_Services candidate
        WHERE candidate.id = other.id AND candidate.target_id = a.target_id);
INSERT #B_Blocked
SELECT DISTINCT a.target_id, N'Target already has a non-deleted branch assignment'
FROM #B_Assignments a JOIN dbo.branch_service_availability existing
    ON existing.salon_id = a.salon_id AND existing.branch_id = a.branch_id
    AND existing.service_id = a.target_id AND existing.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #B_Blocked
SELECT DISTINCT a.target_id, N'Existing branch price schedule requires review'
FROM #B_Assignments a JOIN dbo.branch_service_price_overrides p
    ON p.salon_id = a.salon_id AND p.branch_id = a.branch_id
    AND p.service_id IN (a.id, a.target_id) AND p.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #B_Blocked
SELECT DISTINCT a.target_id, N'Open POS line requires review'
FROM #B_Assignments a
WHERE a.id <> a.target_id AND (
    EXISTS (SELECT 1 FROM dbo.invoice_lines_temp t
        OUTER APPLY OPENJSON(t.draft_context_json, '$.checkout.lineEmployeeIds') employee
        WHERE t.salon_id = a.salon_id
        AND TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id')) = a.id
        AND JSON_VALUE(t.line_json, '$.type') = 'SERVICE'
        AND (t.branch_id <> a.branch_id OR t.line_key <> CONCAT(N'SERVICE:', a.id)
            OR JSON_VALUE(t.draft_context_json, '$.checkout.appointmentId') IS NOT NULL
            OR (employee.[key] = CONCAT(N'SERVICE:', a.id)
                AND NOT EXISTS (SELECT 1 FROM dbo.employee_branch_assignments ea
                    WHERE ea.salon_id = a.salon_id AND ea.branch_id = a.branch_id
                      AND ea.employee_id = TRY_CONVERT(bigint, employee.value)
                      AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL))))
    OR EXISTS (SELECT 1 FROM dbo.pos_held_bills h CROSS APPLY OPENJSON(h.draft_json, '$.lines') l
        WHERE h.salon_id = a.salon_id AND h.status = 'ACTIVE'
          AND TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id')) = a.id
          AND JSON_VALUE(l.value, '$.type') = 'SERVICE')
);

-- The checkout context may be on a different/sentinel temp row.
-- Inspect the entire POS session: otherwise an employee who is not assigned
-- to the source branch could silently survive a service-ID remap.
INSERT #B_Blocked
SELECT DISTINCT a.target_id, N'POS session checkout employee or appointment needs review'
FROM #B_Assignments a
JOIN dbo.invoice_lines_temp line ON line.salon_id = a.salon_id
    AND line.branch_id = a.branch_id
    AND TRY_CONVERT(bigint, JSON_VALUE(line.line_json, '$.id')) = a.id
    AND JSON_VALUE(line.line_json, '$.type') = N'SERVICE'
JOIN dbo.invoice_lines_temp context_row ON context_row.salon_id = line.salon_id
    AND context_row.branch_id = line.branch_id
    AND context_row.pos_no = line.pos_no AND context_row.user_id = line.user_id
OUTER APPLY OPENJSON(context_row.draft_context_json, '$.checkout.lineEmployeeIds') employee
WHERE a.id <> a.target_id
  AND (JSON_VALUE(context_row.draft_context_json, '$.checkout.appointmentId') IS NOT NULL
       OR (employee.[key] = CONCAT(N'SERVICE:', a.id)
           AND NOT EXISTS (
               SELECT 1 FROM dbo.employee_branch_assignments assigned
               WHERE assigned.salon_id = a.salon_id
                 AND assigned.branch_id = a.branch_id
                 AND assigned.employee_id = TRY_CONVERT(bigint, employee.value)
                 AND assigned.is_active = 1 AND assigned.deleted_at_utc IS NULL
           )));

INSERT #B_Blocked
SELECT DISTINCT s.target_id, N'Appointment, package, offer or commission references'
FROM #B_Services s WHERE s.group_size > 1 AND s.id <> s.target_id AND (
    EXISTS (SELECT 1 FROM dbo.appointment_services r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.service_package_items r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.customer_package_balances r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.customer_package_usage_transactions r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.customer_offer_services r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.commission_rules r WHERE r.service_id = s.id)
);
-- EmployeeSkill has a filtered UNIQUE (salon_id, employee_id, service_id)
-- where deleted_at_utc IS NULL. When old source IDs consolidate, rank all
-- non-deleted skills of one employee in the same service group.
-- Prefer the sole ACTIVE skill, then a canonical-service skill, then lowest ID.
-- If multiple active skills remain, different booking semantics might be
-- involved: leave the entire group blocked for manual review.
SELECT sk.salon_id, s.target_id, sk.employee_id, sk.id AS skill_id,
       sk.service_id AS old_service_id, sk.is_active, sk.is_bookable,
       sk.proficiency_level, sk.custom_duration_minutes,
       SUM(CASE WHEN sk.is_active = 1 THEN 1 ELSE 0 END) OVER (
           PARTITION BY sk.salon_id, s.target_id, sk.employee_id) AS active_skill_count,
       ROW_NUMBER() OVER (
           PARTITION BY sk.salon_id, s.target_id, sk.employee_id
           ORDER BY CASE WHEN sk.is_active = 1 THEN 0 ELSE 1 END,
                    CASE WHEN sk.service_id = s.target_id THEN 0 ELSE 1 END, sk.id
       ) AS keep_rank
INTO #B_GroupSkills
FROM dbo.employee_skills sk
JOIN #B_Services s ON s.salon_id = sk.salon_id AND s.id = sk.service_id
WHERE s.group_size > 1 AND sk.deleted_at_utc IS NULL;

-- These inactive records are redundant for the merged identity.
-- They are SOFT-deleted (not erased); original IDs, service IDs and
-- creation metadata remain available for audit and previous backups.
SELECT * INTO #B_InactiveSkillRetire
FROM #B_GroupSkills WHERE keep_rank > 1 AND is_active = 0;

INSERT #B_Blocked
SELECT DISTINCT target_id, N'Employee has multiple active skills for merged service'
FROM #B_GroupSkills WHERE active_skill_count > 1;


-- Do not silently remap a skill which currently has no valid active employee
-- assignment to its source branch. Such orphans need manual employee review.
INSERT #B_Blocked
SELECT DISTINCT s.target_id, N'Employee skill lacks source-branch assignment'
FROM #B_Services s JOIN dbo.employee_skills sk
    ON sk.salon_id = s.salon_id AND sk.service_id = s.id
WHERE s.group_size > 1 AND s.id <> s.target_id
  AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
  AND NOT EXISTS (
      SELECT 1 FROM #B_Assignments a
      JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
          AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
      WHERE a.salon_id = s.salon_id AND a.id = s.id
  );

-- The actual read paths for POS and appointments intersect employee skills
-- with both employee-branch and service-branch availability. A merge cannot
-- change this effective branch/employee/skill/metadata matrix.
SELECT N'WOULD_GAIN' AS change_type, gained.*
INTO #B_SkillAccessDeltas
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #B_ProjectedSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #B_BeforeSkillAccess
) gained
UNION ALL
SELECT N'WOULD_LOSE', lost.*
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #B_BeforeSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #B_ProjectedSkillAccess
) lost;

INSERT #B_Blocked
SELECT g.target_id, N'Employee branch skill eligibility would change'
FROM (SELECT DISTINCT salon_id, target_id FROM #B_Assignments) g
WHERE EXISTS (
    SELECT 1 FROM #B_SkillAccessDeltas d
    WHERE d.salon_id = g.salon_id AND d.target_id = g.target_id
) OR (SELECT COUNT(*) FROM #B_BeforeSkillAccess b
      WHERE b.salon_id = g.salon_id AND b.target_id = g.target_id)
  <> (SELECT COUNT(*) FROM #B_ProjectedSkillAccess p
      WHERE p.salon_id = g.salon_id AND p.target_id = g.target_id);

-- Show the original row IDs and metadata. These must remain unchanged when
-- a skill is rekeyed; users can review the exact employee/service mapping.
SELECT s.salon_id, s.name_english, s.target_id, s.id AS source_service_id,
       a.branch_id, sk.id AS skill_id, sk.employee_id, sk.is_active,
       sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable,
       (SELECT COUNT(*) FROM dbo.employee_branch_assignments ea
        WHERE ea.salon_id = sk.salon_id AND ea.employee_id = sk.employee_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL) AS active_employee_branches
FROM #B_Services s JOIN dbo.employee_skills sk ON sk.salon_id = s.salon_id
    AND sk.service_id = s.id AND sk.deleted_at_utc IS NULL
LEFT JOIN #B_Assignments a ON a.salon_id = s.salon_id AND a.id = s.id
WHERE s.group_size > 1
ORDER BY s.salon_id, s.target_id, sk.employee_id, s.id, a.branch_id;
SELECT * FROM #B_SkillAccessDeltas
ORDER BY salon_id, target_id, branch_id, employee_id, skill_id, change_type;
SELECT salon_id, target_id, employee_id, skill_id, old_service_id,
       is_active, is_bookable, proficiency_level, custom_duration_minutes,
       N'SOFT_DELETE_INACTIVE_DUPLICATE' AS planned_action
FROM #B_InactiveSkillRetire
ORDER BY salon_id, target_id, employee_id, skill_id;

SELECT DISTINCT target_id, reason FROM #B_Blocked ORDER BY target_id, reason;
SELECT i.salon_id, s.name_english, i.target_id, i.chosen_from_service_id,
       i.chosen_image_url
FROM #B_ImageChoices i
JOIN #B_Services s ON s.id = i.target_id AND s.salon_id = i.salon_id
ORDER BY i.salon_id, i.target_id;
SELECT a.* INTO #B_Move FROM #B_Assignments a WHERE a.id <> a.target_id
    AND NOT EXISTS (SELECT 1 FROM #B_Blocked b WHERE b.target_id = a.target_id);
-- Compact headline for the dry-run log; the preceding resultsets provide
-- per-employee mapping details and exact reasons for unsafe groups.
SELECT DB_NAME() AS database_name,
    (SELECT COUNT(DISTINCT target_id) FROM #B_Services WHERE group_size > 1) AS duplicate_groups,
    (SELECT COUNT(DISTINCT target_id) FROM #B_Blocked) AS blocked_groups,
    (SELECT COUNT(*) FROM #B_Move) AS safe_candidate_branch_moves,
    (SELECT COUNT(*) FROM #B_SkillAccessDeltas WHERE change_type = N'WOULD_GAIN') AS would_gain_skills,
    (SELECT COUNT(*) FROM #B_SkillAccessDeltas WHERE change_type = N'WOULD_LOSE') AS would_lose_skills,
    (SELECT COUNT(*) FROM dbo.employee_skills sk
        JOIN (SELECT DISTINCT salon_id, id FROM #B_Move) m
            ON m.salon_id = sk.salon_id AND m.id = sk.service_id
        WHERE sk.deleted_at_utc IS NULL
          AND NOT EXISTS (SELECT 1 FROM #B_InactiveSkillRetire d WHERE d.skill_id = sk.id))
            AS safe_candidate_skill_moves,
    (SELECT COUNT(*) FROM #B_InactiveSkillRetire d
        WHERE EXISTS (SELECT 1 FROM #B_Move m
            WHERE m.salon_id = d.salon_id AND m.target_id = d.target_id))
            AS safe_candidate_inactive_skill_soft_deletes;
SELECT * FROM #B_Move ORDER BY target_id, branch_id;
IF @Apply = 0
BEGIN
    ROLLBACK;
    RETURN;
END;
GO
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
GO


PRINT N'=== FULL SAFE PREVIEW: saloonshams ===';
USE [saloonshams];
GO
IF @@TRANCOUNT <> 0 THROW 52010, 'This connection already has an open transaction. Open a fresh SSMS New Query window.', 1;
-- Remove only this V4 script's own leftover temporary tables (none of your production tables).
IF OBJECT_ID(N'tempdb..#S_ProjectedSkillAccess', N'U') IS NOT NULL DROP TABLE #S_ProjectedSkillAccess;
IF OBJECT_ID(N'tempdb..#S_InactiveSkillRetire', N'U') IS NOT NULL DROP TABLE #S_InactiveSkillRetire;
IF OBJECT_ID(N'tempdb..#S_BeforeSkillAccess', N'U') IS NOT NULL DROP TABLE #S_BeforeSkillAccess;
IF OBJECT_ID(N'tempdb..#S_SkillAccessDeltas', N'U') IS NOT NULL DROP TABLE #S_SkillAccessDeltas;
IF OBJECT_ID(N'tempdb..#S_ImageChoices', N'U') IS NOT NULL DROP TABLE #S_ImageChoices;
IF OBJECT_ID(N'tempdb..#S_Assignments', N'U') IS NOT NULL DROP TABLE #S_Assignments;
IF OBJECT_ID(N'tempdb..#S_GroupSkills', N'U') IS NOT NULL DROP TABLE #S_GroupSkills;
IF OBJECT_ID(N'tempdb..#S_Services', N'U') IS NOT NULL DROP TABLE #S_Services;
IF OBJECT_ID(N'tempdb..#S_Blocked', N'U') IS NOT NULL DROP TABLE #S_Blocked;
IF OBJECT_ID(N'tempdb..#S_Move', N'U') IS NOT NULL DROP TABLE #S_Move;
-- saloonshams | BOSS REVIEW COPY | generated from verified development merge logic
-- CATEGORY MASTER: Already salon-level (service_categories); this script DOES NOT merge categories.
-- SERVICE MASTER: Consolidate ONLY genuinely equivalent legacy services across branches.
-- BRANCH PRICES: Preserve branch effective price and independent overrides.
-- Requires current production backup, restore rehearsal and EF migration
--   20261121120000_AddServiceReportAliases from the matching backend release.
-- DO NOT run Apply=1 until blocked_groups=0, WOULD_GAIN=0, WOULD_LOSE=0,
--   cloned before/after history & branch-price comparisons pass, and app pools
--   are stopped. Neither live database has demonstrated these gates yet.
--
-- SAFE PREVIEW (no writes, rolls back):
--   sqlcmd -S "<SQL_INSTANCE>" -d "saloonshams" -E -b -v Apply=0 -i "02_saloonshams_service_consolidation.sql"
-- Write mode is deliberately locked below. For an independently approved
-- production cutover the DBA must review and change @ReviewedReleaseGate=1,
-- and explicitly pass Apply=1; the script STILL aborts if any group is blocked.
-- THIS FILE IS NOT A CERTIFICATE OF PRODUCTION READINESS.

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

DECLARE @Apply int = 0;
IF @Apply IS NULL OR @Apply NOT IN (0, 1)
    THROW 51016, 'Apply must be exactly 0 or 1.', 1;
IF DB_NAME() <> N'saloonshams'
    THROW 51000, 'Wrong target database for saloonshams release script.', 1;
-- Require two deliberate approvals for writes: sqlcmd Apply=1 AND editable release gate.
-- Keep 0 for preview and until clone rehearsal, full backup and restore are signed off.
DECLARE @ReviewedReleaseGate bit = 0;
IF @Apply = 1 AND @ReviewedReleaseGate <> 1
    THROW 51017, 'Release not approved: verify clone rehearsal, backup, mappings and UI/API before enabling write gate.', 1;
-- Never allow scoped skip of blocked groups on production.
IF SESSION_CONTEXT(N'SalonMergeTargetServiceId') IS NOT NULL
    THROW 51018, 'Partial/scoped service consolidation is not allowed on production.', 1;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 51019, 'EF migrations table missing. Stop.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory
               WHERE MigrationId = N'20261121120000_AddServiceReportAliases')
    THROW 51020, 'Matching EF report alias migration missing. Apply EF migration through reviewed deployment first.', 1;
-- Category is already a salon master: report duplicates, never silently merge
-- categories with different service references.
SELECT salon_id, name_english, COUNT(*) AS active_category_records
FROM dbo.service_categories
WHERE is_active = 1 AND deleted_at_utc IS NULL
GROUP BY salon_id, name_english HAVING COUNT(*) > 1;

IF OBJECT_ID(N'dbo.service_report_aliases', N'U') IS NULL
    THROW 51001, 'Apply the service report alias EF migration first.', 1;

-- Optional narrowly scoped rehearsal, set ONLY by a single-session wrapper.
-- Default (no SESSION_CONTEXT) audits all duplicate groups as before.
-- Restrict selected mode to the verified Shams Hair Highlighting group.
DECLARE @RawMergeTarget sql_variant = SESSION_CONTEXT(N'SalonMergeTargetServiceId');
DECLARE @SelectedMergeTargetId bigint = TRY_CONVERT(bigint, @RawMergeTarget);
IF @RawMergeTarget IS NOT NULL AND (
    @SelectedMergeTargetId IS NULL OR
    DB_NAME() <> N'saloonshams_Audit_Merge' OR
    @SelectedMergeTargetId <> 7)
    THROW 51012, 'Scoped merge rehearsal is approved only for Shams service 7.', 1;

DECLARE @SelectedMergeName nvarchar(160) = NULL;
DECLARE @SelectedMergeCategoryId bigint = NULL;
IF @SelectedMergeTargetId IS NOT NULL
BEGIN
    SELECT @SelectedMergeName = s.name_english,
           @SelectedMergeCategoryId = s.service_category_id
    FROM dbo.services s
    WHERE s.id = @SelectedMergeTargetId AND s.salon_id = 1
      AND s.is_active = 1 AND s.deleted_at_utc IS NULL;
    IF @SelectedMergeName IS NULL
        THROW 51013, 'Selected Shams canonical service is absent or inactive.', 1;
END;

-- Only services in the SAME salon/category with the same English name
-- are eligible to share one master. Equal names across different categories
-- are distinct catalog services and must never share a master ID.
BEGIN TRANSACTION;

SELECT s.*, MIN(id) OVER (PARTITION BY salon_id, service_category_id, name_english) AS target_id,
    COUNT(*) OVER (PARTITION BY salon_id, service_category_id, name_english) AS group_size
INTO #S_Services
FROM dbo.services s
WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL
  AND (@SelectedMergeTargetId IS NULL OR
       (s.salon_id = 1 AND s.service_category_id = @SelectedMergeCategoryId
         AND s.name_english = @SelectedMergeName));

-- Restrict the selected run to precisely the audited pair 75 -> 7.
IF @SelectedMergeTargetId IS NOT NULL AND (
    (SELECT COUNT(*) FROM #S_Services) <> 2 OR
    (SELECT COUNT(*) FROM #S_Services
      WHERE id = 7 AND target_id = 7 AND group_size = 2) <> 1 OR
    (SELECT COUNT(*) FROM #S_Services
      WHERE id = 75 AND target_id = 7 AND group_size = 2) <> 1)
    THROW 51014, 'Shams Hair Highlighting candidate identity has changed.', 1;

SELECT s.salon_id, s.name_english, s.id, s.target_id, a.branch_id, s.price, target.price AS target_price
INTO #S_Assignments
FROM #S_Services s JOIN #S_Services target ON target.id = s.target_id
JOIN dbo.branch_service_availability a ON a.salon_id = s.salon_id AND a.service_id = s.id
    AND a.is_active = 1 AND a.deleted_at_utc IS NULL
WHERE s.group_size > 1;

-- A shared service can display only one image across its branches.
-- Business-approved normalization: keep the canonical (lowest-ID) master's
-- nonblank image, otherwise use the lowest-ID group member with an image.
-- Never overwrite retired source images or historical invoice snapshots.
SELECT t.salon_id, t.id AS target_id,
    CASE WHEN NULLIF(LTRIM(RTRIM(t.image_url)), N'') IS NOT NULL
        THEN t.image_url ELSE donor.image_url END AS chosen_image_url,
    CASE WHEN NULLIF(LTRIM(RTRIM(t.image_url)), N'') IS NOT NULL
        THEN t.id ELSE donor.id END AS chosen_from_service_id
INTO #S_ImageChoices
FROM #S_Services t
OUTER APPLY (
    SELECT TOP (1) member.id, member.image_url
    FROM #S_Services member
    WHERE member.salon_id = t.salon_id
      AND member.target_id = t.id
      AND member.id <> t.id
      AND NULLIF(LTRIM(RTRIM(member.image_url)), N'') IS NOT NULL
    ORDER BY member.id
) donor
WHERE t.group_size > 1 AND t.id = t.target_id;

-- Record who can deliver each candidate service in each branch BEFORE the
-- IDs are unified. A skill has no branch_id: membership is the intersection of
-- employee branch assignment and that branch's existing service assignment.
SELECT a.salon_id, a.target_id, a.branch_id, sk.id AS skill_id,
       sk.employee_id, sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable
INTO #S_BeforeSkillAccess
FROM #S_Assignments a
JOIN dbo.employee_skills sk ON sk.salon_id = a.salon_id AND sk.service_id = a.id
    AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL;

-- Project what the existing booking/POS queries will see AFTER all group
-- members share the canonical master. This catches privilege/skill leakage
-- into another branch, even when only the canonical service had a skill.
SELECT a.salon_id, a.target_id, a.branch_id, sk.id AS skill_id,
       sk.employee_id, sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable
INTO #S_ProjectedSkillAccess
FROM #S_Assignments a
JOIN #S_Services member ON member.salon_id = a.salon_id
    AND member.target_id = a.target_id
JOIN dbo.employee_skills sk ON sk.salon_id = member.salon_id AND sk.service_id = member.id
    AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL;

CREATE TABLE #S_Blocked (target_id bigint NOT NULL, reason nvarchar(100) NOT NULL);
INSERT #S_Blocked
SELECT DISTINCT s.target_id, N'Service details differ'
FROM #S_Services s JOIN #S_Services t ON t.id = s.target_id
WHERE s.id <> t.id AND EXISTS (
    SELECT s.name_arabic, s.service_category_id, s.duration_minutes,
        s.description_english, s.description_arabic, s.display_order
    EXCEPT
    SELECT t.name_arabic, t.service_category_id, t.duration_minutes,
        t.description_english, t.description_arabic, t.display_order
);
-- Image-path differences are intentionally not blockers. Every branch of an
-- approved merged group uses the deterministic choice in #S_ImageChoices.
INSERT #S_Blocked
SELECT s.target_id, N'Service has no active assignment'
FROM #S_Services s WHERE s.group_size > 1 AND NOT EXISTS (SELECT 1 FROM #S_Assignments a WHERE a.id = s.id);
INSERT #S_Blocked
SELECT target_id, N'Branch has more than one candidate assignment'
FROM #S_Assignments GROUP BY target_id, branch_id HAVING COUNT(*) > 1;
INSERT #S_Blocked
SELECT DISTINCT a.target_id, N'Another service name conflicts in the branch'
FROM #S_Assignments a
JOIN #S_Services target ON target.id = a.target_id AND target.salon_id = a.salon_id
JOIN dbo.branch_service_availability assigned ON assigned.salon_id = a.salon_id
    AND assigned.branch_id = a.branch_id AND assigned.is_active = 1 AND assigned.deleted_at_utc IS NULL
JOIN dbo.services other ON other.id = assigned.service_id AND other.salon_id = assigned.salon_id
    AND other.deleted_at_utc IS NULL
WHERE other.service_category_id = target.service_category_id
    AND (other.name_english = target.name_english OR other.name_arabic = target.name_arabic)
    AND NOT EXISTS (SELECT 1 FROM #S_Services candidate
        WHERE candidate.id = other.id AND candidate.target_id = a.target_id);
INSERT #S_Blocked
SELECT DISTINCT a.target_id, N'Target already has a non-deleted branch assignment'
FROM #S_Assignments a JOIN dbo.branch_service_availability existing
    ON existing.salon_id = a.salon_id AND existing.branch_id = a.branch_id
    AND existing.service_id = a.target_id AND existing.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #S_Blocked
SELECT DISTINCT a.target_id, N'Existing branch price schedule requires review'
FROM #S_Assignments a JOIN dbo.branch_service_price_overrides p
    ON p.salon_id = a.salon_id AND p.branch_id = a.branch_id
    AND p.service_id IN (a.id, a.target_id) AND p.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #S_Blocked
SELECT DISTINCT a.target_id, N'Open POS line requires review'
FROM #S_Assignments a
WHERE a.id <> a.target_id AND (
    EXISTS (SELECT 1 FROM dbo.invoice_lines_temp t
        OUTER APPLY OPENJSON(t.draft_context_json, '$.checkout.lineEmployeeIds') employee
        WHERE t.salon_id = a.salon_id
        AND TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id')) = a.id
        AND JSON_VALUE(t.line_json, '$.type') = 'SERVICE'
        AND (t.branch_id <> a.branch_id OR t.line_key <> CONCAT(N'SERVICE:', a.id)
            OR JSON_VALUE(t.draft_context_json, '$.checkout.appointmentId') IS NOT NULL
            OR (employee.[key] = CONCAT(N'SERVICE:', a.id)
                AND NOT EXISTS (SELECT 1 FROM dbo.employee_branch_assignments ea
                    WHERE ea.salon_id = a.salon_id AND ea.branch_id = a.branch_id
                      AND ea.employee_id = TRY_CONVERT(bigint, employee.value)
                      AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL))))
    OR EXISTS (SELECT 1 FROM dbo.pos_held_bills h CROSS APPLY OPENJSON(h.draft_json, '$.lines') l
        WHERE h.salon_id = a.salon_id AND h.status = 'ACTIVE'
          AND TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id')) = a.id
          AND JSON_VALUE(l.value, '$.type') = 'SERVICE')
);

-- The checkout context may be on a different/sentinel temp row.
-- Inspect the entire POS session: otherwise an employee who is not assigned
-- to the source branch could silently survive a service-ID remap.
INSERT #S_Blocked
SELECT DISTINCT a.target_id, N'POS session checkout employee or appointment needs review'
FROM #S_Assignments a
JOIN dbo.invoice_lines_temp line ON line.salon_id = a.salon_id
    AND line.branch_id = a.branch_id
    AND TRY_CONVERT(bigint, JSON_VALUE(line.line_json, '$.id')) = a.id
    AND JSON_VALUE(line.line_json, '$.type') = N'SERVICE'
JOIN dbo.invoice_lines_temp context_row ON context_row.salon_id = line.salon_id
    AND context_row.branch_id = line.branch_id
    AND context_row.pos_no = line.pos_no AND context_row.user_id = line.user_id
OUTER APPLY OPENJSON(context_row.draft_context_json, '$.checkout.lineEmployeeIds') employee
WHERE a.id <> a.target_id
  AND (JSON_VALUE(context_row.draft_context_json, '$.checkout.appointmentId') IS NOT NULL
       OR (employee.[key] = CONCAT(N'SERVICE:', a.id)
           AND NOT EXISTS (
               SELECT 1 FROM dbo.employee_branch_assignments assigned
               WHERE assigned.salon_id = a.salon_id
                 AND assigned.branch_id = a.branch_id
                 AND assigned.employee_id = TRY_CONVERT(bigint, employee.value)
                 AND assigned.is_active = 1 AND assigned.deleted_at_utc IS NULL
           )));

INSERT #S_Blocked
SELECT DISTINCT s.target_id, N'Appointment, package, offer or commission references'
FROM #S_Services s WHERE s.group_size > 1 AND s.id <> s.target_id AND (
    EXISTS (SELECT 1 FROM dbo.appointment_services r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.service_package_items r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.customer_package_balances r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.customer_package_usage_transactions r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.customer_offer_services r WHERE r.service_id = s.id)
    OR EXISTS (SELECT 1 FROM dbo.commission_rules r WHERE r.service_id = s.id)
);
-- EmployeeSkill has a filtered UNIQUE (salon_id, employee_id, service_id)
-- where deleted_at_utc IS NULL. When old source IDs consolidate, rank all
-- non-deleted skills of one employee in the same service group.
-- Prefer the sole ACTIVE skill, then a canonical-service skill, then lowest ID.
-- If multiple active skills remain, different booking semantics might be
-- involved: leave the entire group blocked for manual review.
SELECT sk.salon_id, s.target_id, sk.employee_id, sk.id AS skill_id,
       sk.service_id AS old_service_id, sk.is_active, sk.is_bookable,
       sk.proficiency_level, sk.custom_duration_minutes,
       SUM(CASE WHEN sk.is_active = 1 THEN 1 ELSE 0 END) OVER (
           PARTITION BY sk.salon_id, s.target_id, sk.employee_id) AS active_skill_count,
       ROW_NUMBER() OVER (
           PARTITION BY sk.salon_id, s.target_id, sk.employee_id
           ORDER BY CASE WHEN sk.is_active = 1 THEN 0 ELSE 1 END,
                    CASE WHEN sk.service_id = s.target_id THEN 0 ELSE 1 END, sk.id
       ) AS keep_rank
INTO #S_GroupSkills
FROM dbo.employee_skills sk
JOIN #S_Services s ON s.salon_id = sk.salon_id AND s.id = sk.service_id
WHERE s.group_size > 1 AND sk.deleted_at_utc IS NULL;

-- These inactive records are redundant for the merged identity.
-- They are SOFT-deleted (not erased); original IDs, service IDs and
-- creation metadata remain available for audit and previous backups.
SELECT * INTO #S_InactiveSkillRetire
FROM #S_GroupSkills WHERE keep_rank > 1 AND is_active = 0;

INSERT #S_Blocked
SELECT DISTINCT target_id, N'Employee has multiple active skills for merged service'
FROM #S_GroupSkills WHERE active_skill_count > 1;


-- Do not silently remap a skill which currently has no valid active employee
-- assignment to its source branch. Such orphans need manual employee review.
INSERT #S_Blocked
SELECT DISTINCT s.target_id, N'Employee skill lacks source-branch assignment'
FROM #S_Services s JOIN dbo.employee_skills sk
    ON sk.salon_id = s.salon_id AND sk.service_id = s.id
WHERE s.group_size > 1 AND s.id <> s.target_id
  AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
  AND NOT EXISTS (
      SELECT 1 FROM #S_Assignments a
      JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
          AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
      WHERE a.salon_id = s.salon_id AND a.id = s.id
  );

-- The actual read paths for POS and appointments intersect employee skills
-- with both employee-branch and service-branch availability. A merge cannot
-- change this effective branch/employee/skill/metadata matrix.
SELECT N'WOULD_GAIN' AS change_type, gained.*
INTO #S_SkillAccessDeltas
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #S_ProjectedSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #S_BeforeSkillAccess
) gained
UNION ALL
SELECT N'WOULD_LOSE', lost.*
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #S_BeforeSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #S_ProjectedSkillAccess
) lost;

INSERT #S_Blocked
SELECT g.target_id, N'Employee branch skill eligibility would change'
FROM (SELECT DISTINCT salon_id, target_id FROM #S_Assignments) g
WHERE EXISTS (
    SELECT 1 FROM #S_SkillAccessDeltas d
    WHERE d.salon_id = g.salon_id AND d.target_id = g.target_id
) OR (SELECT COUNT(*) FROM #S_BeforeSkillAccess b
      WHERE b.salon_id = g.salon_id AND b.target_id = g.target_id)
  <> (SELECT COUNT(*) FROM #S_ProjectedSkillAccess p
      WHERE p.salon_id = g.salon_id AND p.target_id = g.target_id);

-- Show the original row IDs and metadata. These must remain unchanged when
-- a skill is rekeyed; users can review the exact employee/service mapping.
SELECT s.salon_id, s.name_english, s.target_id, s.id AS source_service_id,
       a.branch_id, sk.id AS skill_id, sk.employee_id, sk.is_active,
       sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable,
       (SELECT COUNT(*) FROM dbo.employee_branch_assignments ea
        WHERE ea.salon_id = sk.salon_id AND ea.employee_id = sk.employee_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL) AS active_employee_branches
FROM #S_Services s JOIN dbo.employee_skills sk ON sk.salon_id = s.salon_id
    AND sk.service_id = s.id AND sk.deleted_at_utc IS NULL
LEFT JOIN #S_Assignments a ON a.salon_id = s.salon_id AND a.id = s.id
WHERE s.group_size > 1
ORDER BY s.salon_id, s.target_id, sk.employee_id, s.id, a.branch_id;
SELECT * FROM #S_SkillAccessDeltas
ORDER BY salon_id, target_id, branch_id, employee_id, skill_id, change_type;
SELECT salon_id, target_id, employee_id, skill_id, old_service_id,
       is_active, is_bookable, proficiency_level, custom_duration_minutes,
       N'SOFT_DELETE_INACTIVE_DUPLICATE' AS planned_action
FROM #S_InactiveSkillRetire
ORDER BY salon_id, target_id, employee_id, skill_id;

SELECT DISTINCT target_id, reason FROM #S_Blocked ORDER BY target_id, reason;
SELECT i.salon_id, s.name_english, i.target_id, i.chosen_from_service_id,
       i.chosen_image_url
FROM #S_ImageChoices i
JOIN #S_Services s ON s.id = i.target_id AND s.salon_id = i.salon_id
ORDER BY i.salon_id, i.target_id;
SELECT a.* INTO #S_Move FROM #S_Assignments a WHERE a.id <> a.target_id
    AND NOT EXISTS (SELECT 1 FROM #S_Blocked b WHERE b.target_id = a.target_id);
-- Compact headline for the dry-run log; the preceding resultsets provide
-- per-employee mapping details and exact reasons for unsafe groups.
SELECT DB_NAME() AS database_name,
    (SELECT COUNT(DISTINCT target_id) FROM #S_Services WHERE group_size > 1) AS duplicate_groups,
    (SELECT COUNT(DISTINCT target_id) FROM #S_Blocked) AS blocked_groups,
    (SELECT COUNT(*) FROM #S_Move) AS safe_candidate_branch_moves,
    (SELECT COUNT(*) FROM #S_SkillAccessDeltas WHERE change_type = N'WOULD_GAIN') AS would_gain_skills,
    (SELECT COUNT(*) FROM #S_SkillAccessDeltas WHERE change_type = N'WOULD_LOSE') AS would_lose_skills,
    (SELECT COUNT(*) FROM dbo.employee_skills sk
        JOIN (SELECT DISTINCT salon_id, id FROM #S_Move) m
            ON m.salon_id = sk.salon_id AND m.id = sk.service_id
        WHERE sk.deleted_at_utc IS NULL
          AND NOT EXISTS (SELECT 1 FROM #S_InactiveSkillRetire d WHERE d.skill_id = sk.id))
            AS safe_candidate_skill_moves,
    (SELECT COUNT(*) FROM #S_InactiveSkillRetire d
        WHERE EXISTS (SELECT 1 FROM #S_Move m
            WHERE m.salon_id = d.salon_id AND m.target_id = d.target_id))
            AS safe_candidate_inactive_skill_soft_deletes;
SELECT * FROM #S_Move ORDER BY target_id, branch_id;
IF @Apply = 0
BEGIN
    ROLLBACK;
    RETURN;
END;
GO
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
GO
