-- Read-only post-cutover verification for KeifacSalonDB.
SET NOCOUNT ON;
IF DB_NAME() <> N'KeifacSalonDB'
    THROW 51000, 'Wrong database: only KeifacSalonDB is allowed.', 1;
IF OBJECT_ID(N'dbo.branch_service_id_map', N'U') IS NULL
    THROW 51001, 'Branch service cutover has not completed.', 1;

IF (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory) <> 11
   OR (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId IN
       (N'20261006114500_ExpandPosPaymentMethodConstraint',
        N'20261007121850_AuditModelSync20261007')) <> 2
   OR (SELECT COUNT(*) FROM dbo.setting_definitions) <> 33
   OR (SELECT COUNT(*) FROM dbo.setting_definitions WHERE [key] IN
       (N'appointments.enabled', N'employees.availability_enabled',
        N'employees.shifts_enabled', N'pos.cash_register_required',
        N'pos.discount_reasons')) <> 5
    THROW 51002, 'EF migration or setting verification failed.', 1;

IF (SELECT COUNT(*) FROM dbo.services) <> 209
   OR (SELECT COUNT(*) FROM dbo.services WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 190
   OR (SELECT COUNT(*) FROM dbo.branch_service_availability WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 190
   OR (SELECT COUNT(*) FROM dbo.branch_service_id_map) <> 190
   OR (SELECT COUNT(*) FROM dbo.employee_skills sk JOIN dbo.branch_service_id_map m
       ON m.new_service_id = sk.service_id
       WHERE sk.is_active = 1 AND sk.deleted_at_utc IS NULL) <> 475
   OR (SELECT COUNT(*) FROM dbo.salon_invoices) <> 137
   OR (SELECT COUNT(*) FROM dbo.invoice_lines WHERE service_id IS NOT NULL) <> 174
   OR (SELECT COUNT(*) FROM dbo.pos_held_bills WHERE status = N'ACTIVE') <> 1
   OR (SELECT COUNT(*) FROM dbo.invoice_lines_temp) <> 13
    THROW 51003, 'Cutover row counts changed.', 1;

IF EXISTS (SELECT 1 FROM dbo.invoice_lines_temp t
    LEFT JOIN dbo.branch_service_id_map m
      ON m.branch_id = t.branch_id
     AND m.new_service_id = TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id'))
    WHERE JSON_VALUE(t.line_json, '$.type') = N'SERVICE'
      AND (m.new_service_id IS NULL
           OR t.line_key <> CONCAT(N'SERVICE:', m.new_service_id)))
   OR EXISTS (SELECT 1 FROM dbo.pos_held_bills h
      CROSS APPLY OPENJSON(h.draft_json, '$.lines') l
      LEFT JOIN dbo.branch_service_id_map m
        ON m.branch_id = h.branch_id
       AND m.new_service_id = TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id'))
      WHERE h.status = N'ACTIVE' AND JSON_VALUE(l.value, '$.type') = N'SERVICE'
        AND m.new_service_id IS NULL)
    THROW 51004, 'A POS draft still references an old or unmapped service.', 1;

SELECT N'PASS' AS result, 137 AS invoices_preserved,
       174 AS historical_service_lines_preserved,
       1 AS active_held_bills, 13 AS temp_lines,
       190 AS branch_service_mappings;
