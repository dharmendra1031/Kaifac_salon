:ON ERROR EXIT
SET NOCOUNT ON;

SELECT DB_NAME() AS database_name;
SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;

SELECT
    (SELECT COUNT(*) FROM dbo.services) AS services,
    (SELECT COUNT(*) FROM dbo.services WHERE is_active = 1 AND deleted_at_utc IS NULL) AS active_services,
    (SELECT COUNT(*) FROM dbo.branch_service_availability
     WHERE is_active = 1 AND deleted_at_utc IS NULL) AS active_assignments,
    (SELECT COUNT(*) FROM dbo.setting_definitions) AS setting_definitions,
    (SELECT COUNT(*) FROM dbo.salon_invoices) AS invoices,
    (SELECT COUNT(*) FROM dbo.invoice_lines WHERE service_id IS NOT NULL) AS service_lines;

SELECT COUNT(*) AS shared_active_services
FROM (
    SELECT s.id
    FROM dbo.services s
    JOIN dbo.branch_service_availability a ON a.service_id = s.id AND a.salon_id = s.salon_id
    WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL
      AND a.is_active = 1 AND a.deleted_at_utc IS NULL
    GROUP BY s.id
    HAVING COUNT(DISTINCT a.branch_id) > 1
) shared;

SELECT
    (SELECT COUNT(*) FROM dbo.branch_service_availability a JOIN dbo.services s ON s.id = a.service_id
     WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL AND (s.is_active = 0 OR s.deleted_at_utc IS NOT NULL))
        AS active_assignments_on_inactive_services,
    (SELECT COUNT(*) FROM dbo.employee_skills sk JOIN dbo.services s ON s.id = sk.service_id
     WHERE sk.is_active = 1 AND sk.deleted_at_utc IS NULL AND (s.is_active = 0 OR s.deleted_at_utc IS NOT NULL))
        AS active_skills_on_inactive_services,
    (SELECT COUNT(*) FROM dbo.invoice_lines l LEFT JOIN dbo.services s ON s.id = l.service_id
     WHERE l.service_id IS NOT NULL AND (s.id IS NULL OR s.salon_id <> l.salon_id))
        AS invalid_historical_service_references;

IF OBJECT_ID(N'dbo.branch_service_id_map', N'U') IS NULL
    SELECT CAST(0 AS bit) AS mapping_table_present;
ELSE
    EXEC sys.sp_executesql N'
        SELECT CAST(1 AS bit) AS mapping_table_present,
            COUNT(*) AS mapping_rows,
            COUNT(CASE WHEN s.salon_id <> m.salon_id
                         OR s.code <> CONCAT(N''BS'',m.branch_id,N''-S'',m.old_service_id) THEN 1 END)
                AS invalid_mappings
        FROM dbo.branch_service_id_map m
        JOIN dbo.services s ON s.id = m.new_service_id;

        SELECT COUNT(CASE WHEN m.old_service_id = l.service_id AND m.branch_id = i.branch_id
                              AND m.salon_id = i.salon_id THEN 1 END) AS legacy_lines_with_mapping,
               COUNT(CASE WHEN m.new_service_id = l.service_id AND m.branch_id = i.branch_id
                              AND m.salon_id = i.salon_id THEN 1 END) AS mapped_service_lines,
               COUNT(CASE WHEN m.new_service_id = l.service_id AND
                            (m.branch_id <> i.branch_id OR m.salon_id <> i.salon_id) THEN 1 END)
                    AS mapped_lines_in_wrong_branch
        FROM dbo.invoice_lines l
        JOIN dbo.salon_invoices i ON i.id = l.invoice_id
        JOIN dbo.branch_service_id_map m ON m.new_service_id = l.service_id OR m.old_service_id = l.service_id;';
