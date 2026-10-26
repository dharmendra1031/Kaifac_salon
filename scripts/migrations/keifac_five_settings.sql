-- Run only on KeifacSalonDB after the two pending EF migrations and fresh backup.
-- Review the baseline, then set @Apply = 1 in an execution copy.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Apply bit = 0;
IF DB_NAME() <> N'KeifacSalonDB'
    THROW 51000, 'Wrong database: only KeifacSalonDB is allowed.', 1;
IF @Apply <> 1
    THROW 51001, 'Dry-run guard: review the five settings before applying.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    IF (SELECT COUNT(*) FROM dbo.setting_definitions) <> 28
       OR EXISTS (SELECT 1 FROM dbo.setting_definitions WHERE [key] IN
          (N'appointments.enabled', N'employees.availability_enabled',
           N'employees.shifts_enabled', N'pos.cash_register_required',
           N'pos.discount_reasons'))
        THROW 51002, 'Setting baseline changed; review before applying.', 1;

    INSERT dbo.setting_definitions
        ([key], data_type, default_value_json, is_branch_overridable,
         required_permission_code, created_at_utc, version_number, is_active)
    VALUES
        (N'appointments.enabled', N'BOOLEAN', N'true', 1, N'settings.branch.manage', SYSUTCDATETIME(), 1, 1),
        (N'employees.availability_enabled', N'BOOLEAN', N'true', 1, N'settings.branch.manage', SYSUTCDATETIME(), 1, 1),
        (N'employees.shifts_enabled', N'BOOLEAN', N'true', 1, N'settings.branch.manage', SYSUTCDATETIME(), 1, 1),
        (N'pos.cash_register_required', N'BOOLEAN', N'true', 1, N'settings.branch.manage', SYSUTCDATETIME(), 1, 1),
        (N'pos.discount_reasons', N'STRING_LIST', N'["Promotion","Service recovery","Staff courtesy"]', 1, N'pos.apply_discount', SYSUTCDATETIME(), 1, 1);
    IF @@ROWCOUNT <> 5
        THROW 51003, 'Expected five inserted settings.', 1;
    IF (SELECT COUNT(*) FROM dbo.setting_definitions) <> 33
        THROW 51004, 'Expected 33 setting definitions.', 1;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
