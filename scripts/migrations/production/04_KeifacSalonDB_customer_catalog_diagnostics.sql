-- Read-only Customer Catalog / service migration diagnostic for the LOCAL KeifacSalonDB.
-- DO NOT run against VPS or another database.
-- Reports branch catalog counts, required booking settings and catalog dependencies.
-- Intentionally contains no DML, DDL, EXEC, migrations, or repair actions.
:ON ERROR EXIT
SET NOCOUNT ON;
SET LOCK_TIMEOUT 10000;
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

IF DB_NAME() <> N'KeifacSalonDB'
    THROW 51240, 'Wrong target. This diagnostic requires local KeifacSalonDB.', 1;

PRINT 'READ-ONLY DIAGNOSTIC: NO ROWS CHANGED';
SELECT DB_NAME() AS database_name, @@SERVERNAME AS sql_instance, SYSUTCDATETIME() AS checked_at_utc;

-- Master and operational invariants.
SELECT
    (SELECT COUNT_BIG(*) FROM dbo.salons WHERE is_active = 1 AND deleted_at_utc IS NULL) AS active_salons,
    (SELECT COUNT_BIG(*) FROM dbo.branches WHERE is_active = 1 AND deleted_at_utc IS NULL) AS active_branches,
    (SELECT COUNT_BIG(*) FROM dbo.services WHERE is_active = 1 AND deleted_at_utc IS NULL) AS active_service_masters,
    (SELECT COUNT_BIG(*) FROM dbo.branch_service_availability WHERE is_active = 1 AND deleted_at_utc IS NULL) AS active_branch_service_assignments,
    (SELECT COUNT_BIG(*) FROM dbo.salon_invoices) AS historical_invoices,
    (SELECT COUNT_BIG(*) FROM dbo.invoice_lines_temp) AS pos_draft_rows,
    (SELECT COUNT_BIG(*) FROM dbo.pos_held_bills WHERE status = N'ACTIVE') AS active_held_bills;

PRINT 'EF alias migration and Customer Catalog tables';
SELECT
    (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = N'20261121120000_AddServiceReportAliases') AS report_alias_migration_present,
    CASE WHEN OBJECT_ID(N'dbo.service_report_aliases', N'U') IS NOT NULL THEN 1 ELSE 0 END AS report_alias_table_present,
    CASE WHEN OBJECT_ID(N'dbo.customer_appointment_reviews', N'U') IS NOT NULL THEN 1 ELSE 0 END AS customer_review_table_present,
    CASE WHEN OBJECT_ID(N'dbo.setting_definitions', N'U') IS NOT NULL THEN 1 ELSE 0 END AS setting_definitions_table_present,
    CASE WHEN OBJECT_ID(N'dbo.salon_setting_values', N'U') IS NOT NULL THEN 1 ELSE 0 END AS salon_setting_values_table_present,
    CASE WHEN OBJECT_ID(N'dbo.branch_setting_values', N'U') IS NOT NULL THEN 1 ELSE 0 END AS branch_setting_values_table_present;

-- In the API, CustomerCatalogService asks AppointmentRuntimeResolver for
-- the first active branch BEFORE it selects any service rows. Inspect those
-- branch/salon/phone/timezone dependencies, without changing them.
PRINT 'Active branch configuration, including the first branch used by the public catalog';
SELECT b.id AS branch_id, b.code AS branch_code, b.name AS branch_name,
       b.time_zone_id AS branch_timezone,
       bs.time_zone_id AS branch_override_timezone,
       ss.time_zone_id AS salon_timezone,
       bs.currency_decimal_digits AS branch_currency_digits,
       ss.currency_decimal_digits AS salon_currency_digits,
       cp.phone_country_code, cp.phone_min_length, cp.phone_max_length,
       (SELECT COUNT_BIG(*) FROM dbo.branch_service_availability a
          JOIN dbo.services srv ON srv.id = a.service_id AND srv.salon_id = a.salon_id
          JOIN dbo.service_categories c ON c.id = srv.service_category_id
          WHERE a.branch_id = b.id AND a.salon_id = b.salon_id
            AND a.is_active = 1 AND a.deleted_at_utc IS NULL
            AND srv.is_active = 1 AND srv.deleted_at_utc IS NULL
            AND c.is_active = 1 AND c.deleted_at_utc IS NULL) AS catalog_services
FROM dbo.branches b
JOIN dbo.salons s ON s.id = b.salon_id
LEFT JOIN dbo.branch_settings bs ON bs.branch_id = b.id
LEFT JOIN dbo.salon_settings ss ON ss.salon_id = s.id
LEFT JOIN dbo.country_profiles cp ON cp.id = s.country_profile_id
WHERE b.is_active = 1 AND b.deleted_at_utc IS NULL
  AND s.is_active = 1 AND s.deleted_at_utc IS NULL
ORDER BY b.created_at_utc, b.id;

-- Required keys taken from AppointmentRuntimeResolver. Missing definitions
-- or defaults/overrides are a common way for the catalog endpoint to fail.
DECLARE @Required TABLE ([key] nvarchar(128) NOT NULL PRIMARY KEY);
INSERT INTO @Required ([key]) VALUES
 (N'appointments.slot_interval_minutes'),
 (N'appointments.allow_walk_in'),
 (N'services.max_employees_per_service'),
 (N'services.default_contribution_method'),
 (N'online_booking.enabled'),
 (N'online_booking.staff_selection_mode'),
 (N'online_booking.allow_any_employee'),
 (N'online_booking.payment_mode'),
 (N'online_booking.deposit_type'),
 (N'online_booking.deposit_value'),
 (N'online_booking.confirmation_mode'),
 (N'online_booking.minimum_notice_minutes'),
 (N'online_booking.maximum_advance_days'),
 (N'online_booking.cancellation_notice_minutes'),
 (N'online_booking.reschedule_notice_minutes'),
 (N'online_booking.coupons_enabled'),
 (N'online_booking.loyalty_enabled');

PRINT 'Required appointment/booking setting definitions (must all be present and active)';
SELECT r.[key], d.id AS definition_id,
       CASE
         WHEN d.id IS NULL THEN N'MISSING'
         WHEN d.is_active <> 1 OR d.deleted_at_utc IS NOT NULL THEN N'INACTIVE'
         WHEN d.default_value_json IS NULL THEN N'NO_DEFAULT_REQUIRES_OVERRIDE'
         WHEN ISJSON(d.default_value_json) <> 1 THEN N'INVALID_DEFAULT_JSON'
         ELSE N'OK'
       END AS definition_status,
       d.default_value_json
FROM @Required r
LEFT JOIN dbo.setting_definitions d ON d.[key] = r.[key]
ORDER BY r.[key];

PRINT 'Effective required setting JSON for the first active branch';
DECLARE @FirstBranchId bigint;
DECLARE @FirstSalonId bigint;
SELECT TOP (1) @FirstBranchId = b.id, @FirstSalonId = b.salon_id
FROM dbo.branches b JOIN dbo.salons s ON s.id = b.salon_id
WHERE b.is_active = 1 AND b.deleted_at_utc IS NULL
  AND s.is_active = 1 AND s.deleted_at_utc IS NULL
ORDER BY b.created_at_utc, b.id;

IF @FirstBranchId IS NOT NULL
BEGIN
    SELECT @FirstBranchId AS branch_id, r.[key],
           CASE
               WHEN d.id IS NULL THEN N'DEFINITION_MISSING'
               WHEN bv.value_json IS NOT NULL THEN N'BRANCH_OVERRIDE'
               WHEN sv.value_json IS NOT NULL THEN N'SALON_OVERRIDE'
               WHEN d.default_value_json IS NOT NULL THEN N'DEFAULT'
               ELSE N'NO_EFFECTIVE_VALUE'
           END AS value_source,
           COALESCE(bv.value_json, sv.value_json, d.default_value_json) AS effective_json,
           ISJSON(COALESCE(bv.value_json, sv.value_json, d.default_value_json)) AS json_valid
    FROM @Required r
    LEFT JOIN dbo.setting_definitions d ON d.[key] = r.[key]
    LEFT JOIN dbo.salon_setting_values sv
      ON sv.salon_id = @FirstSalonId AND sv.setting_definition_id = d.id
    LEFT JOIN dbo.branch_setting_values bv
      ON bv.branch_id = @FirstBranchId AND bv.setting_definition_id = d.id
    ORDER BY r.[key];
END;

-- Be explicit about the test coverage: this SQL does not execute EF or ASP.NET.
PRINT 'FINISHED: SQL catalog diagnostics only. To locate HTTP 500, inspect 07_api_stdout.txt and 07_api_stderr.txt for the test API.';
