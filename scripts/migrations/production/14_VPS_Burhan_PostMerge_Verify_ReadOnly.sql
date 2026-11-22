-- BURHAN ONLY: Final production read-only post-merge checks.
-- Expected from successful 2026-11-22 output: 20 groups / 172 assignments / 456 skills / 38 retired inactive skills.
-- This query checks all 172 original->canonical services, aliases, branch assignments, prices and unmoved skills.
-- SSMS compatible, no updates, no temporary tables, no transaction.
USE [KeifacSalonDB];
GO
SET NOCOUNT ON;
IF DB_NAME() <> N'KeifacSalonDB'
    THROW 52850, 'Wrong target database. This verification is for Burhan only.', 1;

DECLARE @EffectiveDate date = CONVERT(date, DATEADD(hour, 3, SYSUTCDATETIME()));
DECLARE @Expected TABLE
(
  old_service_id bigint NOT NULL PRIMARY KEY,
  current_service_id bigint NOT NULL,
  branch_id bigint NOT NULL
);
-- 19 identical ten-branch service groups: IDs x (Branch 1), x+1..x+9 (Branches 2..10).
INSERT INTO @Expected(old_service_id, current_service_id, branch_id)
SELECT CONVERT(bigint, t.target_id + b.branch_offset), CONVERT(bigint, t.target_id),
       CONVERT(bigint, b.branch_offset + 1)
FROM (VALUES (20),(30),(40),(50),(60),(70),(80),(90),(100),(110),
             (120),(130),(140),(150),(160),(170),(180),(190),(200)) t(target_id)
CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9)) b(branch_offset);
-- Hair Cut is a two-branch group with a non-consecutive second ID.
INSERT INTO @Expected(old_service_id, current_service_id, branch_id)
VALUES (222,210,2);

IF (SELECT COUNT(*) FROM @Expected) <> 172
    THROW 52851, 'Expected 172 service mappings; internal checklist mismatch.', 1;

DECLARE @Check TABLE
(
  old_service_id bigint NOT NULL PRIMARY KEY,
  current_service_id bigint NOT NULL,
  branch_id bigint NOT NULL,
  original_price decimal(18,4) NULL,
  effective_branch_price decimal(18,4) NULL,
  alias_ok bit NOT NULL,
  retired_source_ok bit NOT NULL,
  active_canonical_ok bit NOT NULL,
  new_branch_assignment_ok bit NOT NULL,
  old_branch_assignment_retired_ok bit NOT NULL,
  no_old_employee_skills bit NOT NULL,
  branch_price_ok bit NOT NULL
);
INSERT INTO @Check
SELECT e.old_service_id, e.current_service_id, e.branch_id,
       old_s.price, COALESCE(ov.price, current_s.price),
       CONVERT(bit,CASE WHEN EXISTS
          (SELECT 1 FROM dbo.service_report_aliases a
           WHERE a.SalonId=1 AND a.BranchId=e.branch_id
             AND a.HistoricalServiceId=e.old_service_id
             AND a.CurrentServiceId=e.current_service_id) THEN 1 ELSE 0 END),
       CONVERT(bit,CASE WHEN old_s.id IS NOT NULL
           AND old_s.is_active=0 THEN 1 ELSE 0 END),
       CONVERT(bit,CASE WHEN current_s.id IS NOT NULL
           AND current_s.is_active=1 AND current_s.deleted_at_utc IS NULL
           THEN 1 ELSE 0 END),
       CONVERT(bit,CASE WHEN EXISTS
          (SELECT 1 FROM dbo.branch_service_availability a
           WHERE a.salon_id=1 AND a.branch_id=e.branch_id
             AND a.service_id=e.current_service_id AND a.is_active=1
             AND a.deleted_at_utc IS NULL) THEN 1 ELSE 0 END),
       CONVERT(bit,CASE WHEN NOT EXISTS
          (SELECT 1 FROM dbo.branch_service_availability a
           WHERE a.salon_id=1 AND a.branch_id=e.branch_id
             AND a.service_id=e.old_service_id AND a.is_active=1
             AND a.deleted_at_utc IS NULL) THEN 1 ELSE 0 END),
       CONVERT(bit,CASE WHEN NOT EXISTS
          (SELECT 1 FROM dbo.employee_skills sk
           WHERE sk.salon_id=1 AND sk.service_id=e.old_service_id
             AND sk.deleted_at_utc IS NULL) THEN 1 ELSE 0 END),
       CONVERT(bit,CASE WHEN old_s.id IS NOT NULL AND current_s.id IS NOT NULL
           AND COALESCE(ov.price,current_s.price)=old_s.price
           THEN 1 ELSE 0 END)
FROM @Expected e
LEFT JOIN dbo.services old_s
  ON old_s.salon_id=1 AND old_s.id=e.old_service_id
LEFT JOIN dbo.services current_s
  ON current_s.salon_id=1 AND current_s.id=e.current_service_id
OUTER APPLY (
  SELECT TOP (1) p.price FROM dbo.branch_service_price_overrides p
  WHERE p.salon_id=1 AND p.branch_id=e.branch_id
    AND p.service_id=e.current_service_id
    AND p.is_active=1 AND p.deleted_at_utc IS NULL
    AND p.effective_from <= @EffectiveDate
    AND (p.effective_to IS NULL OR p.effective_to >= @EffectiveDate)
  ORDER BY p.effective_from DESC
) ov;

-- EXPECT all seven '..._ok' columns = 172 and failed_mapping_rows=0.
SELECT DB_NAME() AS database_name, COUNT(*) AS expected_mappings,
 SUM(CONVERT(int,alias_ok)) AS verified_report_aliases,
 SUM(CONVERT(int,retired_source_ok)) AS retired_source_services,
 SUM(CONVERT(int,active_canonical_ok)) AS active_canonical_mappings,
 SUM(CONVERT(int,new_branch_assignment_ok)) AS verified_branch_assignments,
 SUM(CONVERT(int,old_branch_assignment_retired_ok)) AS old_assignments_retired,
 SUM(CONVERT(int,no_old_employee_skills)) AS service_mappings_with_no_old_skills,
 SUM(CONVERT(int,branch_price_ok)) AS verified_branch_prices,
 SUM(CASE WHEN alias_ok=0 OR retired_source_ok=0 OR active_canonical_ok=0
               OR new_branch_assignment_ok=0 OR old_branch_assignment_retired_ok=0
               OR no_old_employee_skills=0 OR branch_price_ok=0 THEN 1 ELSE 0 END)
        AS failed_mapping_rows,
 (SELECT COUNT(*) FROM
    (SELECT salon_id,service_category_id,name_english FROM dbo.services
     WHERE salon_id=1 AND is_active=1 AND deleted_at_utc IS NULL
     GROUP BY salon_id,service_category_id,name_english HAVING COUNT(*)>1) d)
     AS remaining_active_duplicate_groups
FROM @Check;

-- Only failures are printed; empty result = no mismatches.
SELECT * FROM @Check
WHERE alias_ok=0 OR retired_source_ok=0 OR active_canonical_ok=0
   OR new_branch_assignment_ok=0 OR old_branch_assignment_retired_ok=0
   OR no_old_employee_skills=0 OR branch_price_ok=0
ORDER BY current_service_id,branch_id;
