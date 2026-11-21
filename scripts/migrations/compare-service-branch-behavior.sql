:ON ERROR EXIT
SET NOCOUNT ON;

-- Run from master with two quiescent LocalDB rehearsal databases.
IF DB_NAME() <> N'master'
    THROW 51000, 'Run the catalog comparison from master.', 1;

DECLARE @Date date = CONVERT(date, DATEADD(hour, 3, SYSUTCDATETIME()));

-- Image differences are allowed ONLY for an actually consolidated service group.
-- The expected image must be the canonical master's existing nonblank image,
-- or, when absent, the lowest-ID source's nonblank image.
SELECT target.salon_id, target.id AS target_id,
       CASE WHEN NULLIF(LTRIM(RTRIM(target.image_url)), N'') IS NOT NULL
            THEN target.image_url ELSE donor.image_url END AS chosen_image_url
INTO #ApprovedImageChoices
FROM [$(BeforeDatabase)].dbo.services target
OUTER APPLY (
    SELECT TOP (1) member.image_url
    FROM [$(BeforeDatabase)].dbo.services member
    WHERE member.salon_id = target.salon_id
      AND member.service_category_id = target.service_category_id
      AND member.name_english = target.name_english
      AND member.id <> target.id
      AND member.is_active = 1 AND member.deleted_at_utc IS NULL
      AND NULLIF(LTRIM(RTRIM(member.image_url)), N'') IS NOT NULL
    ORDER BY member.id
) donor
WHERE target.is_active = 1 AND target.deleted_at_utc IS NULL
  AND target.id = (
      SELECT MIN(candidate.id)
      FROM [$(BeforeDatabase)].dbo.services candidate
      WHERE candidate.salon_id = target.salon_id
        AND candidate.service_category_id = target.service_category_id
        AND candidate.name_english = target.name_english
        AND candidate.is_active = 1 AND candidate.deleted_at_utc IS NULL
  )
  AND EXISTS (
      SELECT 1
      FROM [$(AfterDatabase)].dbo.service_report_aliases alias
      JOIN [$(BeforeDatabase)].dbo.services source
        ON source.salon_id = alias.SalonId AND source.id = alias.HistoricalServiceId
      WHERE alias.SalonId = target.salon_id AND alias.CurrentServiceId = target.id
        AND source.service_category_id = target.service_category_id
        AND source.is_active = 1 AND source.deleted_at_utc IS NULL
        AND source.name_english = target.name_english AND source.id <> target.id
  );

SELECT s.salon_id, a.branch_id, s.id,
       COALESCE(m.CurrentServiceId, s.id) AS shared_id,
       s.service_category_id, s.name_english, s.name_arabic, s.duration_minutes,
       s.description_english, s.description_arabic,
       CASE WHEN choice.target_id IS NOT NULL THEN choice.chosen_image_url
            ELSE s.image_url END AS image_url, s.display_order,
       COALESCE(p.price, s.price) AS effective_price
INTO #BeforeCatalog
FROM [$(BeforeDatabase)].dbo.services s
JOIN [$(BeforeDatabase)].dbo.branch_service_availability a
    ON a.salon_id = s.salon_id AND a.service_id = s.id AND a.is_active = 1 AND a.deleted_at_utc IS NULL
LEFT JOIN [$(AfterDatabase)].dbo.service_report_aliases m
    ON m.SalonId = s.salon_id AND m.BranchId = a.branch_id AND m.HistoricalServiceId = s.id
LEFT JOIN #ApprovedImageChoices choice ON choice.salon_id = s.salon_id
    AND choice.target_id = COALESCE(m.CurrentServiceId, s.id)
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

SELECT c.salon_id, c.branch_id, c.shared_id, k.id AS skill_id, k.employee_id, k.proficiency_level,
       k.custom_duration_minutes, k.is_bookable
INTO #BeforeSkills
FROM #BeforeCatalog c
JOIN [$(BeforeDatabase)].dbo.employee_skills k ON k.salon_id = c.salon_id AND k.service_id = c.id
JOIN [$(BeforeDatabase)].dbo.employee_branch_assignments a
    ON a.salon_id = c.salon_id AND a.branch_id = c.branch_id AND a.employee_id = k.employee_id
WHERE k.is_active = 1 AND k.deleted_at_utc IS NULL AND a.is_active = 1 AND a.deleted_at_utc IS NULL;

SELECT c.salon_id, c.branch_id, c.shared_id, k.id AS skill_id, k.employee_id, k.proficiency_level,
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
