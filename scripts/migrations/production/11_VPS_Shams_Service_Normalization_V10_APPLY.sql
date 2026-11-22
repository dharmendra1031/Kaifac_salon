-- 2026-11-22 V10 Shams normalized service consolidation (LIVE APPLY; data changing; stop API/POS and confirm backup).
-- Fixed error 2714: isolated #SM10_ temporary tables plus cleanup.
-- Hard checks: Shams DB, 11 expected service pairs, 0 blockers and 0 skill changes.
-- Safe if re-run after failed SQL compilation: old session transaction must be rolled back first.
-- No changes to Burhan. DO NOT USE on a production system until backed up and rehearsed.
USE [saloonshams];
GO
IF @@TRANCOUNT <> 0 THROW 52821, 'Pending transaction in this SSMS connection: ROLLBACK previous failed query first.', 1;
-- Clear only this script's own session-local temporary tables.
IF OBJECT_ID(N'tempdb..#SM10_ProjectedSkillAccess', N'U') IS NOT NULL DROP TABLE #SM10_ProjectedSkillAccess;
IF OBJECT_ID(N'tempdb..#SM10_InactiveSkillRetire', N'U') IS NOT NULL DROP TABLE #SM10_InactiveSkillRetire;
IF OBJECT_ID(N'tempdb..#SM10_BeforeSkillAccess', N'U') IS NOT NULL DROP TABLE #SM10_BeforeSkillAccess;
IF OBJECT_ID(N'tempdb..#SM10_SkillAccessDeltas', N'U') IS NOT NULL DROP TABLE #SM10_SkillAccessDeltas;
IF OBJECT_ID(N'tempdb..#SM10_ActualSkillAccess', N'U') IS NOT NULL DROP TABLE #SM10_ActualSkillAccess;
IF OBJECT_ID(N'tempdb..#SM10_ImageChoices', N'U') IS NOT NULL DROP TABLE #SM10_ImageChoices;
IF OBJECT_ID(N'tempdb..#SM10_Assignments', N'U') IS NOT NULL DROP TABLE #SM10_Assignments;
IF OBJECT_ID(N'tempdb..#SM10_GroupSkills', N'U') IS NOT NULL DROP TABLE #SM10_GroupSkills;
IF OBJECT_ID(N'tempdb..#SM10_DraftMoves', N'U') IS NOT NULL DROP TABLE #SM10_DraftMoves;
IF OBJECT_ID(N'tempdb..#SM10_Services', N'U') IS NOT NULL DROP TABLE #SM10_Services;
IF OBJECT_ID(N'tempdb..#SM10_Blocked', N'U') IS NOT NULL DROP TABLE #SM10_Blocked;
IF OBJECT_ID(N'tempdb..#SM10_Move', N'U') IS NOT NULL DROP TABLE #SM10_Move;
BEGIN TRY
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

DECLARE @Apply int = 1;
IF @Apply IS NULL OR @Apply NOT IN (0, 1)
    THROW 51016, 'Apply must be exactly 0 or 1.', 1;
IF DB_NAME() <> N'saloonshams'
    THROW 51000, 'Wrong target database for saloonshams release script.', 1;
-- Require two deliberate approvals for writes: sqlcmd Apply=1 AND editable release gate.
-- Keep 0 for preview and until clone rehearsal, full backup and restore are signed off.
DECLARE @ReviewedReleaseGate bit = 1;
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
INTO #SM10_Services
FROM dbo.services s
WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL
  AND (@SelectedMergeTargetId IS NULL OR
       (s.salon_id = 1 AND s.service_category_id = @SelectedMergeCategoryId
         AND s.name_english = @SelectedMergeName));


-- Strict expected Shams identity mapping from user's latest 2026-11-22 export.
-- Catalog identity becomes shared; canonical attributes (incl. duration,
-- Arabic spelling, display_order) are the existing lower-ID values.
-- Branch prices stay branch-specific; historic rows retain original IDs.
IF EXISTS (
    SELECT 1 FROM (VALUES
        (CONVERT(bigint,1),CONVERT(bigint,69)),
        (CONVERT(bigint,3),CONVERT(bigint,71)),
        (CONVERT(bigint,5),CONVERT(bigint,73)),
        (CONVERT(bigint,6),CONVERT(bigint,74)),
        (CONVERT(bigint,7),CONVERT(bigint,75)),
        (CONVERT(bigint,8),CONVERT(bigint,76)),
        (CONVERT(bigint,10),CONVERT(bigint,77)),
        (CONVERT(bigint,19),CONVERT(bigint,89)),
        (CONVERT(bigint,22),CONVERT(bigint,94)),
        (CONVERT(bigint,30),CONVERT(bigint,97)),
        (CONVERT(bigint,58),CONVERT(bigint,92))
    ) expected(target_id, source_id)
    LEFT JOIN #SM10_Services s ON s.id=expected.source_id AND s.target_id=expected.target_id AND s.group_size=2
    WHERE s.id IS NULL
) OR (SELECT COUNT(*) FROM #SM10_Services WHERE group_size=2) <> 22
    THROW 52820, 'Shams service pairs have changed since reviewed export; no changes allowed.', 1;

-- Restrict the selected run to precisely the audited pair 75 -> 7.
IF @SelectedMergeTargetId IS NOT NULL AND (
    (SELECT COUNT(*) FROM #SM10_Services) <> 2 OR
    (SELECT COUNT(*) FROM #SM10_Services
      WHERE id = 7 AND target_id = 7 AND group_size = 2) <> 1 OR
    (SELECT COUNT(*) FROM #SM10_Services
      WHERE id = 75 AND target_id = 7 AND group_size = 2) <> 1)
    THROW 51014, 'Shams Hair Highlighting candidate identity has changed.', 1;

SELECT s.salon_id, s.name_english, s.id, s.target_id, a.branch_id, s.price, target.price AS target_price
INTO #SM10_Assignments
FROM #SM10_Services s JOIN #SM10_Services target ON target.id = s.target_id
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
INTO #SM10_ImageChoices
FROM #SM10_Services t
OUTER APPLY (
    SELECT TOP (1) member.id, member.image_url
    FROM #SM10_Services member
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
INTO #SM10_BeforeSkillAccess
FROM #SM10_Assignments a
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
INTO #SM10_ProjectedSkillAccess
FROM #SM10_Assignments a
JOIN #SM10_Services member ON member.salon_id = a.salon_id
    AND member.target_id = a.target_id
JOIN dbo.employee_skills sk ON sk.salon_id = member.salon_id AND sk.service_id = member.id
    AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL;

CREATE TABLE #SM10_Blocked (target_id bigint NOT NULL, reason nvarchar(100) NOT NULL);
-- Shams owner permits normalization of service duration; canonical Arabic name
-- and display order are shared across branches. Different categories or
-- descriptions still prevent merging.
INSERT #SM10_Blocked
SELECT DISTINCT s.target_id, N'Service category or descriptions differ'
FROM #SM10_Services s JOIN #SM10_Services t ON t.id = s.target_id
WHERE s.id <> t.id AND EXISTS (
    SELECT s.service_category_id, s.description_english, s.description_arabic
    EXCEPT
    SELECT t.service_category_id, t.description_english, t.description_arabic
);
-- Image-path differences are intentionally not blockers. Every branch of an
-- approved merged group uses the deterministic choice in #SM10_ImageChoices.
INSERT #SM10_Blocked
SELECT s.target_id, N'Service has no active assignment'
FROM #SM10_Services s WHERE s.group_size > 1 AND NOT EXISTS (SELECT 1 FROM #SM10_Assignments a WHERE a.id = s.id);
INSERT #SM10_Blocked
SELECT target_id, N'Branch has more than one candidate assignment'
FROM #SM10_Assignments GROUP BY target_id, branch_id HAVING COUNT(*) > 1;
INSERT #SM10_Blocked
SELECT DISTINCT a.target_id, N'Another service name conflicts in the branch'
FROM #SM10_Assignments a
JOIN #SM10_Services target ON target.id = a.target_id AND target.salon_id = a.salon_id
JOIN dbo.branch_service_availability assigned ON assigned.salon_id = a.salon_id
    AND assigned.branch_id = a.branch_id AND assigned.is_active = 1 AND assigned.deleted_at_utc IS NULL
JOIN dbo.services other ON other.id = assigned.service_id AND other.salon_id = assigned.salon_id
    AND other.deleted_at_utc IS NULL
WHERE other.service_category_id = target.service_category_id
    AND (other.name_english = target.name_english OR other.name_arabic = target.name_arabic)
    AND NOT EXISTS (SELECT 1 FROM #SM10_Services candidate
        WHERE candidate.id = other.id AND candidate.target_id = a.target_id);
INSERT #SM10_Blocked
SELECT DISTINCT a.target_id, N'Target already has a non-deleted branch assignment'
FROM #SM10_Assignments a JOIN dbo.branch_service_availability existing
    ON existing.salon_id = a.salon_id AND existing.branch_id = a.branch_id
    AND existing.service_id = a.target_id AND existing.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #SM10_Blocked
SELECT DISTINCT a.target_id, N'Existing branch price schedule requires review'
FROM #SM10_Assignments a JOIN dbo.branch_service_price_overrides p
    ON p.salon_id = a.salon_id AND p.branch_id = a.branch_id
    AND p.service_id IN (a.id, a.target_id) AND p.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #SM10_Blocked
SELECT DISTINCT a.target_id, N'Open POS line requires review'
FROM #SM10_Assignments a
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
INSERT #SM10_Blocked
SELECT DISTINCT a.target_id, N'POS session checkout employee or appointment needs review'
FROM #SM10_Assignments a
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

INSERT #SM10_Blocked
SELECT DISTINCT s.target_id, N'Appointment, package, offer or commission references'
FROM #SM10_Services s WHERE s.group_size > 1 AND s.id <> s.target_id AND (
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
INTO #SM10_GroupSkills
FROM dbo.employee_skills sk
JOIN #SM10_Services s ON s.salon_id = sk.salon_id AND s.id = sk.service_id
WHERE s.group_size > 1 AND sk.deleted_at_utc IS NULL;

-- These inactive records are redundant for the merged identity.
-- They are SOFT-deleted (not erased); original IDs, service IDs and
-- creation metadata remain available for audit and previous backups.
SELECT * INTO #SM10_InactiveSkillRetire
FROM #SM10_GroupSkills WHERE keep_rank > 1 AND is_active = 0;

INSERT #SM10_Blocked
SELECT DISTINCT target_id, N'Employee has multiple active skills for merged service'
FROM #SM10_GroupSkills WHERE active_skill_count > 1;


-- Do not silently remap a skill which currently has no valid active employee
-- assignment to its source branch. Such orphans need manual employee review.
INSERT #SM10_Blocked
SELECT DISTINCT s.target_id, N'Employee skill lacks source-branch assignment'
FROM #SM10_Services s JOIN dbo.employee_skills sk
    ON sk.salon_id = s.salon_id AND sk.service_id = s.id
WHERE s.group_size > 1 AND s.id <> s.target_id
  AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
  AND NOT EXISTS (
      SELECT 1 FROM #SM10_Assignments a
      JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
          AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
      WHERE a.salon_id = s.salon_id AND a.id = s.id
  );

-- The actual read paths for POS and appointments intersect employee skills
-- with both employee-branch and service-branch availability. A merge cannot
-- change this effective branch/employee/skill/metadata matrix.
SELECT N'WOULD_GAIN' AS change_type, gained.*
INTO #SM10_SkillAccessDeltas
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #SM10_ProjectedSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #SM10_BeforeSkillAccess
) gained
UNION ALL
SELECT N'WOULD_LOSE', lost.*
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #SM10_BeforeSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #SM10_ProjectedSkillAccess
) lost;

INSERT #SM10_Blocked
SELECT g.target_id, N'Employee branch skill eligibility would change'
FROM (SELECT DISTINCT salon_id, target_id FROM #SM10_Assignments) g
WHERE EXISTS (
    SELECT 1 FROM #SM10_SkillAccessDeltas d
    WHERE d.salon_id = g.salon_id AND d.target_id = g.target_id
) OR (SELECT COUNT(*) FROM #SM10_BeforeSkillAccess b
      WHERE b.salon_id = g.salon_id AND b.target_id = g.target_id)
  <> (SELECT COUNT(*) FROM #SM10_ProjectedSkillAccess p
      WHERE p.salon_id = g.salon_id AND p.target_id = g.target_id);

-- Show the original row IDs and metadata. These must remain unchanged when
-- a skill is rekeyed; users can review the exact employee/service mapping.
SELECT s.salon_id, s.name_english, s.target_id, s.id AS source_service_id,
       a.branch_id, sk.id AS skill_id, sk.employee_id, sk.is_active,
       sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable,
       (SELECT COUNT(*) FROM dbo.employee_branch_assignments ea
        WHERE ea.salon_id = sk.salon_id AND ea.employee_id = sk.employee_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL) AS active_employee_branches
FROM #SM10_Services s JOIN dbo.employee_skills sk ON sk.salon_id = s.salon_id
    AND sk.service_id = s.id AND sk.deleted_at_utc IS NULL
LEFT JOIN #SM10_Assignments a ON a.salon_id = s.salon_id AND a.id = s.id
WHERE s.group_size > 1
ORDER BY s.salon_id, s.target_id, sk.employee_id, s.id, a.branch_id;
SELECT * FROM #SM10_SkillAccessDeltas
ORDER BY salon_id, target_id, branch_id, employee_id, skill_id, change_type;
SELECT salon_id, target_id, employee_id, skill_id, old_service_id,
       is_active, is_bookable, proficiency_level, custom_duration_minutes,
       N'SOFT_DELETE_INACTIVE_DUPLICATE' AS planned_action
FROM #SM10_InactiveSkillRetire
ORDER BY salon_id, target_id, employee_id, skill_id;

SELECT DISTINCT target_id, reason FROM #SM10_Blocked ORDER BY target_id, reason;
SELECT i.salon_id, s.name_english, i.target_id, i.chosen_from_service_id,
       i.chosen_image_url
FROM #SM10_ImageChoices i
JOIN #SM10_Services s ON s.id = i.target_id AND s.salon_id = i.salon_id
ORDER BY i.salon_id, i.target_id;
SELECT a.* INTO #SM10_Move FROM #SM10_Assignments a WHERE a.id <> a.target_id
    AND NOT EXISTS (SELECT 1 FROM #SM10_Blocked b WHERE b.target_id = a.target_id);
-- Compact headline for the dry-run log; the preceding resultsets provide
-- per-employee mapping details and exact reasons for unsafe groups.
SELECT DB_NAME() AS database_name,
    (SELECT COUNT(DISTINCT target_id) FROM #SM10_Services WHERE group_size > 1) AS duplicate_groups,
    (SELECT COUNT(DISTINCT target_id) FROM #SM10_Blocked) AS blocked_groups,
    (SELECT COUNT(*) FROM #SM10_Move) AS safe_candidate_branch_moves,
    (SELECT COUNT(*) FROM #SM10_SkillAccessDeltas WHERE change_type = N'WOULD_GAIN') AS would_gain_skills,
    (SELECT COUNT(*) FROM #SM10_SkillAccessDeltas WHERE change_type = N'WOULD_LOSE') AS would_lose_skills,
    (SELECT COUNT(*) FROM dbo.employee_skills sk
        JOIN (SELECT DISTINCT salon_id, id FROM #SM10_Move) m
            ON m.salon_id = sk.salon_id AND m.id = sk.service_id
        WHERE sk.deleted_at_utc IS NULL
          AND NOT EXISTS (SELECT 1 FROM #SM10_InactiveSkillRetire d WHERE d.skill_id = sk.id))
            AS safe_candidate_skill_moves,
    (SELECT COUNT(*) FROM #SM10_InactiveSkillRetire d
        WHERE EXISTS (SELECT 1 FROM #SM10_Move m
            WHERE m.salon_id = d.salon_id AND m.target_id = d.target_id))
            AS safe_candidate_inactive_skill_soft_deletes;
SELECT * FROM #SM10_Move ORDER BY target_id, branch_id;
IF @Apply = 0
BEGIN
    ROLLBACK;
    RETURN;
END;

-- A normal (unscoped) Apply=1 never silently skips blocked groups.
-- A narrowly selected Shams 7 run is independent and must be completely
-- blocker-free within that group. No other group's data is touched.
IF EXISTS (SELECT 1 FROM #SM10_Blocked)
    THROW 51008, 'Consolidation blocked: selected group or full catalog has blockers. No migration was committed.', 1;
IF @SelectedMergeTargetId IS NOT NULL AND (
    (SELECT COUNT(*) FROM #SM10_Move WHERE salon_id = 1 AND id = 75
                               AND target_id = 7 AND branch_id = 4) <> 1
    OR (SELECT COUNT(*) FROM #SM10_Move) <> 1)
    THROW 51015, 'Selected Shams migration must move exactly service 75 from branch 4 to 7.', 1;

DECLARE @Now datetime2 = SYSUTCDATETIME();
-- Base differences are carried forward as open-ended overrides. These backups use Kuwait business dates.
IF EXISTS (SELECT 1 FROM #SM10_Move m JOIN dbo.branches b ON b.id = m.branch_id
    LEFT JOIN dbo.branch_settings bs ON bs.branch_id = b.id
    WHERE m.price <> m.target_price
      AND COALESCE(NULLIF(bs.time_zone_id, N''), b.time_zone_id) <> N'Asia/Kuwait')
    THROW 51002, 'Resolve the branch-local effective date before creating a price override.', 1;

INSERT dbo.service_report_aliases (SalonId, BranchId, HistoricalServiceId, CurrentServiceId)
SELECT salon_id, branch_id, id, target_id FROM #SM10_Move;
IF OBJECT_ID(N'dbo.branch_service_id_map', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'
        INSERT dbo.service_report_aliases (SalonId, BranchId, HistoricalServiceId, CurrentServiceId)
        SELECT m.salon_id, m.branch_id, m.old_service_id, a.target_id
        FROM dbo.branch_service_id_map m JOIN #SM10_Move a ON a.id = m.new_service_id
            AND a.salon_id = m.salon_id AND a.branch_id = m.branch_id
        WHERE m.old_service_id <> a.target_id;';

SELECT t.id, t.salon_id, t.branch_id, t.pos_no, t.user_id, t.line_key AS old_key,
       CONCAT(N'SERVICE:', m.target_id) AS new_key, m.target_id, s.code
INTO #SM10_DraftMoves
FROM dbo.invoice_lines_temp t JOIN #SM10_Move m ON m.salon_id = t.salon_id AND m.branch_id = t.branch_id
    AND t.line_key = CONCAT(N'SERVICE:', m.id)
JOIN dbo.services s ON s.salon_id = m.salon_id AND s.id = m.target_id
WHERE JSON_VALUE(t.line_json, '$.type') = 'SERVICE'
  AND TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id')) = m.id;

IF EXISTS (SELECT 1 FROM #SM10_DraftMoves m JOIN dbo.invoice_lines_temp t
    ON t.salon_id = m.salon_id AND t.branch_id = m.branch_id AND t.pos_no = m.pos_no
    AND t.user_id = m.user_id AND t.line_key = m.new_key)
    THROW 51005, 'A remapped POS draft line would collide with an existing line.', 1;
IF EXISTS (SELECT 1 FROM #SM10_DraftMoves
    GROUP BY salon_id, branch_id, pos_no, user_id, new_key HAVING COUNT(*) > 1)
    THROW 51005, 'Two POS draft lines would map to the same service.', 1;

-- Checkout context can be stored on the sentinel row or alongside older line rows.
DECLARE @RecordId bigint, @Path nvarchar(100), @OldKey nvarchar(100), @NewKey nvarchar(100),
    @Value nvarchar(max), @ValueType int, @OldPath nvarchar(220), @NewPath nvarchar(220);
DECLARE checkout_keys CURSOR LOCAL STATIC FOR
    SELECT t.id, p.path, m.old_key, m.new_key, j.value, j.[type]
    FROM #SM10_DraftMoves m JOIN dbo.invoice_lines_temp t
       ON t.salon_id = m.salon_id AND t.branch_id = m.branch_id AND t.pos_no = m.pos_no
       AND t.user_id = m.user_id
    CROSS JOIN (VALUES (N'$.checkout.lineEmployeeIds'), (N'$.checkout.lineDiscounts'),
        (N'$.checkout.lineOverrides')) p(path)
    CROSS APPLY OPENJSON(t.draft_context_json, p.path) j
    WHERE j.[key] COLLATE DATABASE_DEFAULT = m.old_key;
OPEN checkout_keys;
FETCH NEXT FROM checkout_keys INTO @RecordId, @Path, @OldKey, @NewKey, @Value, @ValueType;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @OldPath = CONCAT(@Path, N'."', @OldKey, N'"');
    SET @NewPath = CONCAT(@Path, N'."', @NewKey, N'"');
    IF EXISTS (SELECT 1 FROM dbo.invoice_lines_temp t CROSS APPLY OPENJSON(t.draft_context_json, @Path) j
        WHERE t.id = @RecordId AND j.[key] COLLATE DATABASE_DEFAULT = @NewKey)
        THROW 51006, 'A remapped checkout key would collide with an existing key.', 1;
    IF @Path = N'$.checkout.lineEmployeeIds' AND @ValueType = 2 AND TRY_CONVERT(bigint, @Value) IS NOT NULL
        UPDATE dbo.invoice_lines_temp SET draft_context_json =
            JSON_MODIFY(JSON_MODIFY(draft_context_json, @OldPath, NULL), @NewPath, CONVERT(bigint, @Value))
        WHERE id = @RecordId;
    ELSE IF @Path <> N'$.checkout.lineEmployeeIds' AND @ValueType = 5
        UPDATE dbo.invoice_lines_temp SET draft_context_json =
            JSON_MODIFY(JSON_MODIFY(draft_context_json, @OldPath, NULL), @NewPath, JSON_QUERY(@Value))
        WHERE id = @RecordId;
    ELSE THROW 51007, 'Unexpected JSON type in POS draft checkout data.', 1;
    FETCH NEXT FROM checkout_keys INTO @RecordId, @Path, @OldKey, @NewKey, @Value, @ValueType;
END;
CLOSE checkout_keys;
DEALLOCATE checkout_keys;

UPDATE t SET line_key = m.new_key,
    line_json = JSON_MODIFY(JSON_MODIFY(t.line_json, '$.id', m.target_id), '$.code', m.code)
FROM dbo.invoice_lines_temp t JOIN #SM10_DraftMoves m ON m.id = t.id;

UPDATE a SET service_id = m.target_id, updated_at_utc = @Now, version_number = a.version_number + 1
FROM dbo.branch_service_availability a JOIN #SM10_Move m ON m.salon_id = a.salon_id
    AND m.branch_id = a.branch_id AND m.id = a.service_id
WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL;
IF @@ROWCOUNT <> (SELECT COUNT(*) FROM #SM10_Move)
    THROW 51003, 'Branch assignment count changed during consolidation.', 1;

INSERT dbo.branch_service_price_overrides
    (salon_id, branch_id, service_id, effective_from, price, is_active, created_at_utc, version_number)
SELECT salon_id, branch_id, target_id, CONVERT(date, DATEADD(hour, 3, @Now)), price, 1, @Now, 1
FROM #SM10_Move WHERE price <> target_price;

-- Only inactive duplicate skill rows may be retired. Preserve active rows
-- and original skill IDs; soft-delete before moving sources to avoid UNIQUE
-- collisions if the inactive duplicate already belongs to the target master.
DECLARE @ExpectedInactiveSkillRetires int = (
    SELECT COUNT(*) FROM #SM10_InactiveSkillRetire d
    WHERE EXISTS (SELECT 1 FROM #SM10_Move m
        WHERE m.salon_id = d.salon_id AND m.target_id = d.target_id)
);
UPDATE sk
SET deleted_at_utc = @Now, updated_at_utc = @Now,
    version_number = sk.version_number + 1
FROM dbo.employee_skills sk
JOIN #SM10_InactiveSkillRetire d ON d.salon_id = sk.salon_id AND d.skill_id = sk.id
WHERE sk.is_active = 0 AND sk.deleted_at_utc IS NULL
  AND EXISTS (SELECT 1 FROM #SM10_Move m
      WHERE m.salon_id = d.salon_id AND m.target_id = d.target_id);
IF @@ROWCOUNT <> @ExpectedInactiveSkillRetires
    THROW 51011, 'Inactive employee skill duplicate count changed; rolling back.', 1;

DECLARE @ExpectedSkillMoves int = (
    SELECT COUNT(*) FROM dbo.employee_skills sk
    JOIN (SELECT DISTINCT salon_id, id FROM #SM10_Move) m
        ON m.salon_id = sk.salon_id AND m.id = sk.service_id
    WHERE sk.deleted_at_utc IS NULL
);
UPDATE sk SET service_id = m.target_id, updated_at_utc = @Now, version_number = sk.version_number + 1
FROM dbo.employee_skills sk
JOIN (SELECT DISTINCT salon_id, id, target_id FROM #SM10_Move) m ON m.salon_id = sk.salon_id AND m.id = sk.service_id
WHERE sk.deleted_at_utc IS NULL;
IF @@ROWCOUNT <> @ExpectedSkillMoves
    THROW 51009, 'Employee skill rows changed during service consolidation.', 1;

UPDATE s SET is_active = 0, updated_at_utc = @Now, version_number = s.version_number + 1
FROM dbo.services s WHERE EXISTS (SELECT 1 FROM #SM10_Move m WHERE m.id = s.id);
UPDATE s SET image_url = i.chosen_image_url,
             updated_at_utc = @Now, version_number = s.version_number + 1
FROM dbo.services s
JOIN #SM10_ImageChoices i ON i.salon_id = s.salon_id AND i.target_id = s.id
WHERE EXISTS (SELECT 1 FROM #SM10_Move m
              WHERE m.salon_id = s.salon_id AND m.target_id = s.id);

IF EXISTS (
    SELECT 1 FROM #SM10_Move m JOIN dbo.services s ON s.id = m.target_id AND s.salon_id = m.salon_id
    OUTER APPLY (
        SELECT TOP (1) p.price
        FROM dbo.branch_service_price_overrides p
        WHERE p.salon_id = m.salon_id AND p.branch_id = m.branch_id AND p.service_id = m.target_id
          AND p.is_active = 1 AND p.deleted_at_utc IS NULL
          AND p.effective_from <= CONVERT(date, DATEADD(hour, 3, @Now))
          AND (p.effective_to IS NULL OR p.effective_to >= CONVERT(date, DATEADD(hour, 3, @Now)))
        ORDER BY p.effective_from DESC
    ) override_price
    WHERE COALESCE(override_price.price, s.price) <> m.price
       OR NOT EXISTS (SELECT 1 FROM dbo.branch_service_availability a
           WHERE a.salon_id = m.salon_id AND a.branch_id = m.branch_id AND a.service_id = m.target_id
             AND a.is_active = 1 AND a.deleted_at_utc IS NULL)
)
    THROW 51004, 'Consolidation changed a branch price or lost a branch assignment.', 1;

-- Recheck the real booking/POS eligibility after reassignment, before COMMIT.
-- Exact skill row IDs and their attributes must match the baseline per branch.
SELECT a.salon_id, a.branch_id, m.target_id, sk.id AS skill_id,
       sk.employee_id, sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable
INTO #SM10_ActualSkillAccess
FROM dbo.branch_service_availability a
JOIN (SELECT DISTINCT salon_id, target_id FROM #SM10_Move) m
    ON m.salon_id = a.salon_id AND m.target_id = a.service_id
JOIN dbo.employee_skills sk ON sk.salon_id = a.salon_id AND sk.service_id = a.service_id
    AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL;

IF (SELECT COUNT(*) FROM #SM10_ActualSkillAccess) <>
   (SELECT COUNT(*) FROM #SM10_BeforeSkillAccess b
    WHERE EXISTS (SELECT 1 FROM #SM10_Move m WHERE m.salon_id = b.salon_id AND m.target_id = b.target_id))
 OR EXISTS (
     SELECT salon_id, target_id, branch_id, skill_id, employee_id, proficiency_level,
            custom_duration_minutes, is_bookable
     FROM #SM10_BeforeSkillAccess b
     WHERE EXISTS (SELECT 1 FROM #SM10_Move m WHERE m.salon_id = b.salon_id AND m.target_id = b.target_id)
     EXCEPT
     SELECT salon_id, target_id, branch_id, skill_id, employee_id, proficiency_level,
            custom_duration_minutes, is_bookable
     FROM #SM10_ActualSkillAccess
 ) OR EXISTS (
     SELECT salon_id, target_id, branch_id, skill_id, employee_id, proficiency_level,
            custom_duration_minutes, is_bookable
     FROM #SM10_ActualSkillAccess
     EXCEPT
     SELECT salon_id, target_id, branch_id, skill_id, employee_id, proficiency_level,
            custom_duration_minutes, is_bookable
     FROM #SM10_BeforeSkillAccess b
     WHERE EXISTS (SELECT 1 FROM #SM10_Move m WHERE m.salon_id = b.salon_id AND m.target_id = b.target_id)
 ) OR EXISTS (
     SELECT 1 FROM dbo.employee_skills sk
     JOIN (SELECT DISTINCT salon_id, id FROM #SM10_Move) m
         ON m.salon_id = sk.salon_id AND m.id = sk.service_id
     WHERE sk.deleted_at_utc IS NULL
 )
    THROW 51010, 'Employee skill mapping or branch eligibility changed; rolling back.', 1;

COMMIT;
SELECT COUNT(DISTINCT target_id) AS consolidated_groups,
       COUNT(*) AS moved_assignments, @ExpectedSkillMoves AS remapped_employee_skills,
       @ExpectedInactiveSkillRetires AS soft_deleted_inactive_duplicate_skills
FROM #SM10_Move;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
