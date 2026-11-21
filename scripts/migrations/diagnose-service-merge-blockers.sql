:ON ERROR EXIT
SET NOCOUNT ON;
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

-- Read-only: only named LocalDB rehearsal copies; no personal/customer details.
IF DB_NAME() NOT IN (N'KeifacSalonDB_Audit_Merge', N'saloonshams_Audit_Merge')
    THROW 51000, 'Only Audit_Merge rehearsal databases are supported.', 1;

SELECT s.salon_id, s.id, s.name_english, s.name_arabic,
       s.service_category_id, s.duration_minutes, s.display_order,
       s.description_english, s.description_arabic,
       s.image_url, s.price,
       MIN(s.id) OVER (PARTITION BY s.salon_id, s.service_category_id, s.name_english) AS target_id,
       COUNT(*) OVER (PARTITION BY s.salon_id, s.service_category_id, s.name_english) AS group_size
INTO #Active
FROM dbo.services s
WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL;

SELECT s.salon_id, s.name_english, s.id AS source_service_id, t.id AS target_id,
       s.service_category_id AS source_category_id, t.service_category_id AS target_category_id,
       s.duration_minutes AS source_duration, t.duration_minutes AS target_duration,
       s.name_arabic AS source_arabic, t.name_arabic AS target_arabic,
       s.display_order AS source_display_order, t.display_order AS target_display_order,
       s.description_english AS source_description_english,
       t.description_english AS target_description_english,
       s.description_arabic AS source_description_arabic,
       t.description_arabic AS target_description_arabic,
       s.price AS source_base_price, t.price AS target_base_price
FROM #Active s JOIN #Active t ON t.salon_id = s.salon_id AND t.id = s.target_id
WHERE s.group_size > 1 AND s.id <> t.id
ORDER BY s.salon_id, t.id, s.id;

-- Active service-name collision affecting a particular branch.
SELECT DISTINCT a.salon_id, target.id AS target_id, a.service_id AS source_service_id,
       a.branch_id, conflict.id AS conflicting_service_id,
       conflict.name_english AS conflicting_english,
       conflict.name_arabic AS conflicting_arabic
FROM dbo.branch_service_availability a
JOIN #Active s ON s.salon_id = a.salon_id AND s.id = a.service_id AND s.group_size > 1
JOIN #Active target ON target.salon_id = s.salon_id AND target.id = s.target_id
JOIN dbo.branch_service_availability other_a ON other_a.salon_id = a.salon_id
    AND other_a.branch_id = a.branch_id
    AND other_a.is_active = 1 AND other_a.deleted_at_utc IS NULL
JOIN dbo.services conflict ON conflict.salon_id = other_a.salon_id
    AND conflict.id = other_a.service_id AND conflict.deleted_at_utc IS NULL
WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL
  AND conflict.service_category_id = target.service_category_id
  AND (conflict.name_english = target.name_english OR conflict.name_arabic = target.name_arabic)
  AND NOT EXISTS (SELECT 1 FROM #Active x WHERE x.salon_id = conflict.salon_id
                  AND x.id = conflict.id AND x.target_id = s.target_id)
ORDER BY target_id, branch_id, conflicting_service_id;

-- Current employee/skill branch assignments. No employee names or customer data.
SELECT s.salon_id, s.target_id, sk.employee_id, sk.id AS skill_id,
       sk.service_id AS source_service_id, sk.is_active AS skill_active,
       sk.is_bookable, sk.proficiency_level, sk.custom_duration_minutes,
       ea.branch_id AS active_employee_branch_id,
       a.branch_id AS source_service_branch_id
FROM #Active s
JOIN dbo.employee_skills sk ON sk.salon_id = s.salon_id AND sk.service_id = s.id
    AND sk.deleted_at_utc IS NULL
LEFT JOIN dbo.employee_branch_assignments ea ON ea.salon_id = sk.salon_id
    AND ea.employee_id = sk.employee_id
    AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
LEFT JOIN dbo.branch_service_availability a ON a.salon_id = s.salon_id
    AND a.service_id = s.id AND a.is_active = 1 AND a.deleted_at_utc IS NULL
WHERE s.group_size > 1
ORDER BY s.salon_id, s.target_id, sk.employee_id, sk.id, ea.branch_id;

-- POS open draft diagnosis. Only record/employee/branch IDs, no invoice JSON,
-- names, customer contacts, payment details or notes.
SELECT t.salon_id, s.target_id, s.id AS source_service_id,
       t.id AS temp_line_id, t.branch_id AS actual_branch_id,
       a.branch_id AS service_assigned_branch_id, t.pos_no, t.user_id,
       t.line_key, context_row.id AS context_row_id,
       TRY_CONVERT(bigint, employee_row.value) AS assigned_employee_id,
       CASE WHEN a.branch_id IS NULL OR t.branch_id <> a.branch_id THEN 1 ELSE 0 END AS wrong_service_branch,
       CASE WHEN t.line_key <> CONCAT(N'SERVICE:', s.id) THEN 1 ELSE 0 END AS wrong_line_key,
       CASE WHEN JSON_VALUE(context_row.draft_context_json, '$.checkout.appointmentId') IS NOT NULL
            THEN 1 ELSE 0 END AS linked_to_appointment,
       CASE WHEN employee_row.[key] IS NOT NULL AND NOT EXISTS (
           SELECT 1 FROM dbo.employee_branch_assignments ea
           WHERE ea.salon_id = t.salon_id
             AND ea.employee_id = TRY_CONVERT(bigint, employee_row.value)
             AND ea.branch_id = t.branch_id AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
       ) THEN 1 ELSE 0 END AS employee_not_assigned_to_branch
FROM dbo.invoice_lines_temp t
JOIN #Active s ON s.salon_id = t.salon_id AND s.group_size > 1 AND s.id <> s.target_id
    AND TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id')) = s.id
LEFT JOIN dbo.branch_service_availability a ON a.salon_id = s.salon_id AND a.service_id = s.id
    AND a.branch_id = t.branch_id AND a.is_active = 1 AND a.deleted_at_utc IS NULL
OUTER APPLY (
    SELECT TOP (1) x.id, x.draft_context_json
    FROM dbo.invoice_lines_temp x
    WHERE x.salon_id = t.salon_id AND x.branch_id = t.branch_id
      AND x.pos_no = t.pos_no AND x.user_id = t.user_id
      AND ISJSON(x.draft_context_json) = 1
      AND (JSON_VALUE(x.draft_context_json, '$.checkout.appointmentId') IS NOT NULL
           OR EXISTS (SELECT 1 FROM OPENJSON(x.draft_context_json, '$.checkout.lineEmployeeIds') k
                      WHERE k.[key] = CONCAT(N'SERVICE:', s.id)))
    ORDER BY CASE WHEN x.id = t.id THEN 0 ELSE 1 END, x.id
) context_row
OUTER APPLY (
    SELECT TOP (1) e.[key], e.value
    FROM OPENJSON(context_row.draft_context_json, '$.checkout.lineEmployeeIds') e
    WHERE e.[key] = CONCAT(N'SERVICE:', s.id)
) employee_row
WHERE JSON_VALUE(t.line_json, '$.type') = 'SERVICE'
ORDER BY t.salon_id, s.target_id, t.branch_id, t.id;

SELECT h.salon_id, h.id AS held_bill_id, h.branch_id,
       s.id AS source_service_id, s.target_id,
       COUNT(*) AS active_held_service_lines
FROM dbo.pos_held_bills h
CROSS APPLY OPENJSON(h.draft_json, '$.lines') line
JOIN #Active s ON s.salon_id = h.salon_id AND s.group_size > 1 AND s.id <> s.target_id
    AND TRY_CONVERT(bigint, JSON_VALUE(line.value, '$.id')) = s.id
WHERE h.status = N'ACTIVE' AND JSON_VALUE(line.value, '$.type') = N'SERVICE'
GROUP BY h.salon_id, h.id, h.branch_id, s.id, s.target_id
ORDER BY h.salon_id, h.branch_id, h.id, s.id;
