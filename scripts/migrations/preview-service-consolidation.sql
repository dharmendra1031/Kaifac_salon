:ON ERROR EXIT
SET NOCOUNT ON;

-- Read-only inventory of candidate service identities WITHIN ONE CATEGORY.
-- Same display name across distinct categories is valid and not a merge candidate.
-- Confirm operational equivalence before choosing a target ID.
WITH ActiveServices AS (
    SELECT s.*, COUNT(*) OVER (PARTITION BY s.salon_id, s.service_category_id, s.name_english) AS same_name_count
    FROM dbo.services s
    WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL
)
SELECT s.salon_id, s.name_english, s.name_arabic, s.id AS service_id, s.code,
       s.service_category_id, s.duration_minutes, b.id AS branch_id, b.code AS branch_code,
       s.price AS base_price,
       (SELECT COUNT(*) FROM dbo.branch_service_price_overrides p
        WHERE p.salon_id = s.salon_id AND p.service_id = s.id AND p.branch_id = b.id
          AND p.is_active = 1 AND p.deleted_at_utc IS NULL) AS active_price_rules,
       (SELECT COUNT(*) FROM dbo.employee_skills sk
        WHERE sk.salon_id = s.salon_id AND sk.service_id = s.id
          AND sk.is_active = 1 AND sk.deleted_at_utc IS NULL) AS active_skills_on_service,
       (SELECT COUNT(*) FROM dbo.invoice_lines l JOIN dbo.salon_invoices i ON i.id = l.invoice_id
        WHERE l.salon_id = s.salon_id AND l.service_id = s.id AND i.branch_id = b.id) AS historical_lines,
       (SELECT COUNT(*) FROM dbo.invoice_lines_temp t
        WHERE t.salon_id = s.salon_id AND t.branch_id = b.id
          AND JSON_VALUE(t.line_json, '$.type') = 'SERVICE'
          AND TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id')) = s.id) AS temp_service_lines,
       (SELECT COUNT(*) FROM dbo.pos_held_bills h CROSS APPLY OPENJSON(h.draft_json, '$.lines') l
        WHERE h.salon_id = s.salon_id AND h.branch_id = b.id AND h.status = 'ACTIVE'
          AND JSON_VALUE(l.value, '$.type') = 'SERVICE'
          AND TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id')) = s.id) AS held_service_lines
INTO #Candidates
FROM ActiveServices s
LEFT JOIN dbo.branch_service_availability a ON a.salon_id = s.salon_id AND a.service_id = s.id
    AND a.is_active = 1 AND a.deleted_at_utc IS NULL
LEFT JOIN dbo.branches b ON b.id = a.branch_id AND b.salon_id = s.salon_id
    AND b.is_active = 1 AND b.deleted_at_utc IS NULL
WHERE s.same_name_count > 1;

SELECT salon_id, service_category_id, name_english, COUNT(DISTINCT service_id) AS service_ids,
       COUNT(DISTINCT name_arabic) AS arabic_names,
       COUNT(DISTINCT duration_minutes) AS durations,
       COUNT(DISTINCT base_price) AS base_prices,
       SUM(active_price_rules) AS active_price_rules,
       SUM(temp_service_lines + held_service_lines) AS open_service_lines
FROM #Candidates
GROUP BY salon_id, service_category_id, name_english
ORDER BY salon_id, service_category_id, name_english;

SELECT * FROM #Candidates
ORDER BY salon_id, service_category_id, name_english, branch_id, service_id;
