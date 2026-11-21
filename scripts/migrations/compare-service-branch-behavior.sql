:ON ERROR EXIT
SET NOCOUNT ON;

-- Run from master with two quiescent LocalDB rehearsal databases.
IF DB_NAME() <> N'master'
    THROW 51000, 'Run the catalog comparison from master.', 1;

DECLARE @Date date = CONVERT(date, DATEADD(hour, 3, SYSUTCDATETIME()));

SELECT s.salon_id, a.branch_id, s.id,
       COALESCE(m.CurrentServiceId, s.id) AS shared_id,
       s.service_category_id, s.name_english, s.name_arabic, s.duration_minutes,
       s.description_english, s.description_arabic, s.image_url, s.display_order,
       COALESCE(p.price, s.price) AS effective_price
INTO #BeforeCatalog
FROM [$(BeforeDatabase)].dbo.services s
JOIN [$(BeforeDatabase)].dbo.branch_service_availability a
    ON a.salon_id = s.salon_id AND a.service_id = s.id AND a.is_active = 1 AND a.deleted_at_utc IS NULL
LEFT JOIN [$(AfterDatabase)].dbo.service_report_aliases m
    ON m.SalonId = s.salon_id AND m.BranchId = a.branch_id AND m.HistoricalServiceId = s.id
OUTER APPLY (
    SELECT TOP (1) r.price FROM [$(BeforeDatabase)].dbo.branch_service_price_overrides r
    WHERE r.salon_id = s.salon_id AND r.branch_id = a.branch_id AND r.service_id = s.id
      AND r.is_active = 1 AND r.deleted_at_utc IS NULL AND r.effective_from <= @Date
      AND (r.effective_to IS NULL OR r.effective_to >= @Date)
    ORDER BY r.effective_from DESC, r.id DESC
) p
WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL;

SELECT s.salon_id, a.branch_id, s.id AS shared_id,
       s.service_category_id, s.name_english, s.name_arabic, s.duration_minutes,
       s.description_english, s.description_arabic, s.image_url, s.display_order,
       COALESCE(p.price, s.price) AS effective_price
INTO #AfterCatalog
FROM [$(AfterDatabase)].dbo.services s
JOIN [$(AfterDatabase)].dbo.branch_service_availability a
    ON a.salon_id = s.salon_id AND a.service_id = s.id AND a.is_active = 1 AND a.deleted_at_utc IS NULL
OUTER APPLY (
    SELECT TOP (1) r.price FROM [$(AfterDatabase)].dbo.branch_service_price_overrides r
    WHERE r.salon_id = s.salon_id AND r.branch_id = a.branch_id AND r.service_id = s.id
      AND r.is_active = 1 AND r.deleted_at_utc IS NULL AND r.effective_from <= @Date
      AND (r.effective_to IS NULL OR r.effective_to >= @Date)
    ORDER BY r.effective_from DESC, r.id DESC
) p
WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL;

SELECT c.salon_id, c.branch_id, c.shared_id, k.employee_id, k.proficiency_level,
       k.custom_duration_minutes, k.is_bookable
INTO #BeforeSkills
FROM #BeforeCatalog c
JOIN [$(BeforeDatabase)].dbo.employee_skills k ON k.salon_id = c.salon_id AND k.service_id = c.id
JOIN [$(BeforeDatabase)].dbo.employee_branch_assignments a
    ON a.salon_id = c.salon_id AND a.branch_id = c.branch_id AND a.employee_id = k.employee_id
WHERE k.is_active = 1 AND k.deleted_at_utc IS NULL AND a.is_active = 1 AND a.deleted_at_utc IS NULL;

SELECT c.salon_id, c.branch_id, c.shared_id, k.employee_id, k.proficiency_level,
       k.custom_duration_minutes, k.is_bookable
INTO #AfterSkills
FROM #AfterCatalog c
JOIN [$(AfterDatabase)].dbo.employee_skills k ON k.salon_id = c.salon_id AND k.service_id = c.shared_id
JOIN [$(AfterDatabase)].dbo.employee_branch_assignments a
    ON a.salon_id = c.salon_id AND a.branch_id = c.branch_id AND a.employee_id = k.employee_id
WHERE k.is_active = 1 AND k.deleted_at_utc IS NULL AND a.is_active = 1 AND a.deleted_at_utc IS NULL;

SELECT salon_id, branch_id, shared_id, service_category_id,
       name_english, name_arabic, duration_minutes,
       description_english, description_arabic, image_url, display_order, effective_price
INTO #ExpectedCatalog FROM #BeforeCatalog;

IF (SELECT COUNT(*) FROM #ExpectedCatalog) <> (SELECT COUNT(*) FROM #AfterCatalog)
   OR EXISTS (SELECT * FROM #ExpectedCatalog EXCEPT SELECT * FROM #AfterCatalog)
   OR EXISTS (SELECT * FROM #AfterCatalog EXCEPT SELECT * FROM #ExpectedCatalog)
    THROW 51001, 'Branch availability, service details, images, descriptions or effective prices changed.', 1;

IF (SELECT COUNT(*) FROM #BeforeSkills) <> (SELECT COUNT(*) FROM #AfterSkills)
   OR EXISTS (SELECT * FROM #BeforeSkills EXCEPT SELECT * FROM #AfterSkills)
   OR EXISTS (SELECT * FROM #AfterSkills EXCEPT SELECT * FROM #BeforeSkills)
    THROW 51002, 'Branch staff eligibility or skill details changed.', 1;

SELECT @Date AS effective_date,
       (SELECT COUNT(*) FROM #AfterCatalog) AS matching_branch_services,
       (SELECT COUNT(*) FROM #AfterSkills) AS matching_branch_employee_skills;
