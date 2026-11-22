-- SHAMS-only matching-catalog PREVIEW: no data updates, rolls back.
-- Database: saloonshams. Open in FRESH SSMS New Query window.
-- Timing is non-business-critical: use canonical lower-ID duration.
-- Differences in Arabic spelling & display order also normalized to canonical.
-- Price, invoice history and branch/employee authorization preserved.
USE [saloonshams];
GO
IF @@TRANCOUNT <> 0 THROW 52821, 'Use a new SSMS window without an open transaction.', 1;
-- saloonshams | BOSS REVIEW COPY | generated from verified development merge logic
-- CATEGORY MASTER: Already salon-level (service_categories); this script DOES NOT merge categories.
-- SERVICE MASTER: Shams same-category/name identities; canonical time, Arabic text and order approved by owner.
-- BRANCH PRICES: Preserve branch effective price and independent overrides, never normalize price.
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
INTO #Services
FROM dbo.services s
WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL
  AND (@SelectedMergeTargetId IS NULL OR
       (s.salon_id = 1 AND s.service_category_id = @SelectedMergeCategoryId
         AND s.name_english = @SelectedMergeName));


-- One-time approved Shams catalog normalization. Only the exact 11 reviewed
-- branch-specific duplicate pairs may be merged; any other mapping aborts.
-- Canonical English/Arabic name, duration and display order come from the lower ID.
-- Historical rows and inactive old service records retain their original data.
-- Prices are NOT normalized: original per-branch prices must be retained.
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
    LEFT JOIN #Services s ON s.id=expected.source_id AND s.target_id=expected.target_id AND s.group_size=2
    WHERE s.id IS NULL
) OR (SELECT COUNT(*) FROM #Services WHERE group_size=2) <> 22
    THROW 52820, 'Shams service pair baseline differs from approved 2026-11-22 data. No merge allowed.', 1;

-- Approved Shams differences are duration, display order, and Arabic spelling:
-- Hair Highlighting ID75 N'1.000' -> canonical ID7 Arabic label;
-- Threading ID97 spelling -> canonical ID30 spelling.
-- Standardize those on the SHARED active master; retain retired source rows.

-- Restrict the selected run to precisely the audited pair 75 -> 7.
IF @SelectedMergeTargetId IS NOT NULL AND (
    (SELECT COUNT(*) FROM #Services) <> 2 OR
    (SELECT COUNT(*) FROM #Services
      WHERE id = 7 AND target_id = 7 AND group_size = 2) <> 1 OR
    (SELECT COUNT(*) FROM #Services
      WHERE id = 75 AND target_id = 7 AND group_size = 2) <> 1)
    THROW 51014, 'Shams Hair Highlighting candidate identity has changed.', 1;

SELECT s.salon_id, s.name_english, s.id, s.target_id, a.branch_id, s.price, target.price AS target_price
INTO #Assignments
FROM #Services s JOIN #Services target ON target.id = s.target_id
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
INTO #ImageChoices
FROM #Services t
OUTER APPLY (
    SELECT TOP (1) member.id, member.image_url
    FROM #Services member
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
INTO #BeforeSkillAccess
FROM #Assignments a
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
INTO #ProjectedSkillAccess
FROM #Assignments a
JOIN #Services member ON member.salon_id = a.salon_id
    AND member.target_id = a.target_id
JOIN dbo.employee_skills sk ON sk.salon_id = member.salon_id AND sk.service_id = member.id
    AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL;

CREATE TABLE #Blocked (target_id bigint NOT NULL, reason nvarchar(100) NOT NULL);
-- Ignore ONLY owner-approved differences in Arabic spelling, display order and duration.
-- Do not ignore category or descriptions; the shared canonical master carries its own metadata.
INSERT #Blocked
SELECT DISTINCT s.target_id, N'Service category or descriptions differ'
FROM #Services s JOIN #Services t ON t.id = s.target_id
WHERE s.id <> t.id AND EXISTS (
    SELECT s.service_category_id, s.description_english, s.description_arabic
    EXCEPT
    SELECT t.service_category_id, t.description_english, t.description_arabic
);
-- Image-path differences are intentionally not blockers. Every branch of an
-- approved merged group uses the deterministic choice in #ImageChoices.
INSERT #Blocked
SELECT s.target_id, N'Service has no active assignment'
FROM #Services s WHERE s.group_size > 1 AND NOT EXISTS (SELECT 1 FROM #Assignments a WHERE a.id = s.id);
INSERT #Blocked
SELECT target_id, N'Branch has more than one candidate assignment'
FROM #Assignments GROUP BY target_id, branch_id HAVING COUNT(*) > 1;
INSERT #Blocked
SELECT DISTINCT a.target_id, N'Another service name conflicts in the branch'
FROM #Assignments a
JOIN #Services target ON target.id = a.target_id AND target.salon_id = a.salon_id
JOIN dbo.branch_service_availability assigned ON assigned.salon_id = a.salon_id
    AND assigned.branch_id = a.branch_id AND assigned.is_active = 1 AND assigned.deleted_at_utc IS NULL
JOIN dbo.services other ON other.id = assigned.service_id AND other.salon_id = assigned.salon_id
    AND other.deleted_at_utc IS NULL
WHERE other.service_category_id = target.service_category_id
    AND (other.name_english = target.name_english OR other.name_arabic = target.name_arabic)
    AND NOT EXISTS (SELECT 1 FROM #Services candidate
        WHERE candidate.id = other.id AND candidate.target_id = a.target_id);
INSERT #Blocked
SELECT DISTINCT a.target_id, N'Target already has a non-deleted branch assignment'
FROM #Assignments a JOIN dbo.branch_service_availability existing
    ON existing.salon_id = a.salon_id AND existing.branch_id = a.branch_id
    AND existing.service_id = a.target_id AND existing.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #Blocked
SELECT DISTINCT a.target_id, N'Existing branch price schedule requires review'
FROM #Assignments a JOIN dbo.branch_service_price_overrides p
    ON p.salon_id = a.salon_id AND p.branch_id = a.branch_id
    AND p.service_id IN (a.id, a.target_id) AND p.deleted_at_utc IS NULL
WHERE a.id <> a.target_id;
INSERT #Blocked
SELECT DISTINCT a.target_id, N'Open POS line requires review'
FROM #Assignments a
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
INSERT #Blocked
SELECT DISTINCT a.target_id, N'POS session checkout employee or appointment needs review'
FROM #Assignments a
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

INSERT #Blocked
SELECT DISTINCT s.target_id, N'Appointment, package, offer or commission references'
FROM #Services s WHERE s.group_size > 1 AND s.id <> s.target_id AND (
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
INTO #GroupSkills
FROM dbo.employee_skills sk
JOIN #Services s ON s.salon_id = sk.salon_id AND s.id = sk.service_id
WHERE s.group_size > 1 AND sk.deleted_at_utc IS NULL;

-- These inactive records are redundant for the merged identity.
-- They are SOFT-deleted (not erased); original IDs, service IDs and
-- creation metadata remain available for audit and previous backups.
SELECT * INTO #InactiveSkillRetire
FROM #GroupSkills WHERE keep_rank > 1 AND is_active = 0;

INSERT #Blocked
SELECT DISTINCT target_id, N'Employee has multiple active skills for merged service'
FROM #GroupSkills WHERE active_skill_count > 1;


-- Do not silently remap a skill which currently has no valid active employee
-- assignment to its source branch. Such orphans need manual employee review.
INSERT #Blocked
SELECT DISTINCT s.target_id, N'Employee skill lacks source-branch assignment'
FROM #Services s JOIN dbo.employee_skills sk
    ON sk.salon_id = s.salon_id AND sk.service_id = s.id
WHERE s.group_size > 1 AND s.id <> s.target_id
  AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL
  AND NOT EXISTS (
      SELECT 1 FROM #Assignments a
      JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
          AND ea.employee_id = sk.employee_id AND ea.branch_id = a.branch_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
      WHERE a.salon_id = s.salon_id AND a.id = s.id
  );

-- The actual read paths for POS and appointments intersect employee skills
-- with both employee-branch and service-branch availability. A merge cannot
-- change this effective branch/employee/skill/metadata matrix.
SELECT N'WOULD_GAIN' AS change_type, gained.*
INTO #SkillAccessDeltas
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #ProjectedSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #BeforeSkillAccess
) gained
UNION ALL
SELECT N'WOULD_LOSE', lost.*
FROM (
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #BeforeSkillAccess
    EXCEPT
    SELECT salon_id, target_id, branch_id, skill_id, employee_id,
           proficiency_level, custom_duration_minutes, is_bookable
    FROM #ProjectedSkillAccess
) lost;

INSERT #Blocked
SELECT g.target_id, N'Employee branch skill eligibility would change'
FROM (SELECT DISTINCT salon_id, target_id FROM #Assignments) g
WHERE EXISTS (
    SELECT 1 FROM #SkillAccessDeltas d
    WHERE d.salon_id = g.salon_id AND d.target_id = g.target_id
) OR (SELECT COUNT(*) FROM #BeforeSkillAccess b
      WHERE b.salon_id = g.salon_id AND b.target_id = g.target_id)
  <> (SELECT COUNT(*) FROM #ProjectedSkillAccess p
      WHERE p.salon_id = g.salon_id AND p.target_id = g.target_id);

-- Show the original row IDs and metadata. These must remain unchanged when
-- a skill is rekeyed; users can review the exact employee/service mapping.
SELECT s.salon_id, s.name_english, s.target_id, s.id AS source_service_id,
       a.branch_id, sk.id AS skill_id, sk.employee_id, sk.is_active,
       sk.proficiency_level, sk.custom_duration_minutes, sk.is_bookable,
       (SELECT COUNT(*) FROM dbo.employee_branch_assignments ea
        WHERE ea.salon_id = sk.salon_id AND ea.employee_id = sk.employee_id
          AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL) AS active_employee_branches
FROM #Services s JOIN dbo.employee_skills sk ON sk.salon_id = s.salon_id
    AND sk.service_id = s.id AND sk.deleted_at_utc IS NULL
LEFT JOIN #Assignments a ON a.salon_id = s.salon_id AND a.id = s.id
WHERE s.group_size > 1
ORDER BY s.salon_id, s.target_id, sk.employee_id, s.id, a.branch_id;
SELECT * FROM #SkillAccessDeltas
ORDER BY salon_id, target_id, branch_id, employee_id, skill_id, change_type;
SELECT salon_id, target_id, employee_id, skill_id, old_service_id,
       is_active, is_bookable, proficiency_level, custom_duration_minutes,
       N'SOFT_DELETE_INACTIVE_DUPLICATE' AS planned_action
FROM #InactiveSkillRetire
ORDER BY salon_id, target_id, employee_id, skill_id;

SELECT DISTINCT target_id, reason FROM #Blocked ORDER BY target_id, reason;
SELECT i.salon_id, s.name_english, i.target_id, i.chosen_from_service_id,
       i.chosen_image_url
FROM #ImageChoices i
JOIN #Services s ON s.id = i.target_id AND s.salon_id = i.salon_id
ORDER BY i.salon_id, i.target_id;
SELECT a.* INTO #Move FROM #Assignments a WHERE a.id <> a.target_id
    AND NOT EXISTS (SELECT 1 FROM #Blocked b WHERE b.target_id = a.target_id);
-- Compact headline for the dry-run log; the preceding resultsets provide
-- per-employee mapping details and exact reasons for unsafe groups.
SELECT DB_NAME() AS database_name,
    (SELECT COUNT(DISTINCT target_id) FROM #Services WHERE group_size > 1) AS duplicate_groups,
    (SELECT COUNT(DISTINCT target_id) FROM #Blocked) AS blocked_groups,
    (SELECT COUNT(*) FROM #Move) AS safe_candidate_branch_moves,
    (SELECT COUNT(*) FROM #SkillAccessDeltas WHERE change_type = N'WOULD_GAIN') AS would_gain_skills,
    (SELECT COUNT(*) FROM #SkillAccessDeltas WHERE change_type = N'WOULD_LOSE') AS would_lose_skills,
    (SELECT COUNT(*) FROM dbo.employee_skills sk
        JOIN (SELECT DISTINCT salon_id, id FROM #Move) m
            ON m.salon_id = sk.salon_id AND m.id = sk.service_id
        WHERE sk.deleted_at_utc IS NULL
          AND NOT EXISTS (SELECT 1 FROM #InactiveSkillRetire d WHERE d.skill_id = sk.id))
            AS safe_candidate_skill_moves,
    (SELECT COUNT(*) FROM #InactiveSkillRetire d
        WHERE EXISTS (SELECT 1 FROM #Move m
            WHERE m.salon_id = d.salon_id AND m.target_id = d.target_id))
            AS safe_candidate_inactive_skill_soft_deletes;
SELECT * FROM #Move ORDER BY target_id, branch_id;
IF @Apply = 0
BEGIN
    ROLLBACK;
    RETURN;
END;
GO
