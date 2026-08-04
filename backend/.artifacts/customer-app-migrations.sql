IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [audit_logs] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NULL,
        [branch_id] uniqueidentifier NULL,
        [user_id] uniqueidentifier NULL,
        [action] nvarchar(100) NOT NULL,
        [entity_name] nvarchar(120) NOT NULL,
        [entity_id] nvarchar(100) NULL,
        [metadata_json] nvarchar(max) NULL,
        [ip_address] nvarchar(64) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_audit_logs] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [country_profiles] (
        [id] uniqueidentifier NOT NULL,
        [country_code] nvarchar(2) NOT NULL,
        [country_name] nvarchar(120) NOT NULL,
        [default_currency_code] nvarchar(3) NOT NULL,
        [default_currency_symbol] nvarchar(12) NOT NULL,
        [default_currency_decimal_digits] int NOT NULL,
        [default_time_zone_id] nvarchar(100) NOT NULL,
        [default_language_code] nvarchar(10) NOT NULL,
        [phone_country_code] nvarchar(8) NOT NULL,
        [phone_min_length] int NULL,
        [phone_max_length] int NULL,
        [date_format] nvarchar(40) NOT NULL,
        [time_format] nvarchar(40) NOT NULL,
        [week_start_day] int NOT NULL,
        [fiscal_year_start_month] int NOT NULL,
        [fiscal_year_start_day] int NOT NULL,
        [default_tax_system_code] nvarchar(40) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_country_profiles] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [idempotency_records] (
        [id] uniqueidentifier NOT NULL,
        [scope] nvarchar(120) NOT NULL,
        [idempotency_key] nvarchar(160) NOT NULL,
        [request_hash] nvarchar(128) NOT NULL,
        [response_status_code] int NULL,
        [response_body_json] nvarchar(max) NULL,
        [expires_at_utc] datetime2(6) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_idempotency_records] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [languages] (
        [id] uniqueidentifier NOT NULL,
        [code] nvarchar(10) NOT NULL,
        [name] nvarchar(80) NOT NULL,
        [native_name] nvarchar(80) NOT NULL,
        [is_right_to_left] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_languages] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [module_catalog] (
        [id] uniqueidentifier NOT NULL,
        [parent_module_id] uniqueidentifier NULL,
        [code] nvarchar(80) NOT NULL,
        [name] nvarchar(120) NOT NULL,
        [description] nvarchar(500) NULL,
        [is_core] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_module_catalog] PRIMARY KEY ([id]),
        CONSTRAINT [FK_module_catalog_module_catalog_parent_module_id] FOREIGN KEY ([parent_module_id]) REFERENCES [module_catalog] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [outbox_messages] (
        [id] uniqueidentifier NOT NULL,
        [message_type] nvarchar(160) NOT NULL,
        [payload_json] nvarchar(max) NOT NULL,
        [occurred_at_utc] datetime2(6) NOT NULL,
        [available_at_utc] datetime2(6) NOT NULL,
        [processed_at_utc] datetime2(6) NULL,
        [retry_count] int NOT NULL,
        [last_error] nvarchar(max) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_outbox_messages] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [payment_method_catalog] (
        [id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name] nvarchar(100) NOT NULL,
        [supported_country_codes_json] nvarchar(max) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_payment_method_catalog] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [permissions] (
        [id] uniqueidentifier NOT NULL,
        [code] nvarchar(160) NOT NULL,
        [name] nvarchar(160) NOT NULL,
        [module_code] nvarchar(80) NULL,
        [description] nvarchar(500) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_permissions] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [setting_change_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [setting_key] nvarchar(160) NOT NULL,
        [old_value_json] nvarchar(max) NULL,
        [new_value_json] nvarchar(max) NULL,
        [reason] nvarchar(500) NULL,
        [ip_address] nvarchar(64) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_setting_change_history] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [setting_definitions] (
        [id] uniqueidentifier NOT NULL,
        [key] nvarchar(160) NOT NULL,
        [data_type] nvarchar(30) NOT NULL,
        [default_value_json] nvarchar(max) NULL,
        [minimum_value] nvarchar(100) NULL,
        [maximum_value] nvarchar(100) NULL,
        [allowed_values_json] nvarchar(max) NULL,
        [is_branch_overridable] bit NOT NULL,
        [required_permission_code] nvarchar(160) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_setting_definitions] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [salons] (
        [id] uniqueidentifier NOT NULL,
        [country_profile_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name] nvarchar(160) NOT NULL,
        [business_phone] nvarchar(30) NULL,
        [business_email] nvarchar(254) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_salons] PRIMARY KEY ([id]),
        CONSTRAINT [FK_salons_country_profiles_country_profile_id] FOREIGN KEY ([country_profile_id]) REFERENCES [country_profiles] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [module_dependencies] (
        [module_id] uniqueidentifier NOT NULL,
        [depends_on_module_id] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_module_dependencies] PRIMARY KEY ([module_id], [depends_on_module_id]),
        CONSTRAINT [FK_module_dependencies_module_catalog_depends_on_module_id] FOREIGN KEY ([depends_on_module_id]) REFERENCES [module_catalog] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_module_dependencies_module_catalog_module_id] FOREIGN KEY ([module_id]) REFERENCES [module_catalog] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [app_users] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NULL,
        [customer_id] uniqueidentifier NULL,
        [full_name] nvarchar(160) NOT NULL,
        [email_normalized] nvarchar(254) NULL,
        [phone_normalized] nvarchar(30) NULL,
        [password_hash] nvarchar(500) NOT NULL,
        [user_type] nvarchar(30) NOT NULL,
        [last_login_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_app_users] PRIMARY KEY ([id]),
        CONSTRAINT [FK_app_users_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [branches] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name] nvarchar(160) NOT NULL,
        [phone] nvarchar(30) NULL,
        [email] nvarchar(254) NULL,
        [address_line1] nvarchar(250) NULL,
        [address_line2] nvarchar(250) NULL,
        [locality] nvarchar(120) NULL,
        [administrative_area] nvarchar(120) NULL,
        [postal_code] nvarchar(20) NULL,
        [country_code] nvarchar(2) NULL,
        [time_zone_id] nvarchar(100) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_branches] PRIMARY KEY ([id]),
        CONSTRAINT [FK_branches_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [roles] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(80) NOT NULL,
        [name] nvarchar(120) NOT NULL,
        [description] nvarchar(500) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_roles] PRIMARY KEY ([id]),
        CONSTRAINT [FK_roles_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [salon_languages] (
        [salon_id] uniqueidentifier NOT NULL,
        [language_id] uniqueidentifier NOT NULL,
        [is_default] bit NOT NULL,
        [is_required] bit NOT NULL,
        [is_enabled] bit NOT NULL,
        CONSTRAINT [PK_salon_languages] PRIMARY KEY ([salon_id], [language_id]),
        CONSTRAINT [FK_salon_languages_languages_language_id] FOREIGN KEY ([language_id]) REFERENCES [languages] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_salon_languages_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [salon_module_entitlements] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [module_id] uniqueidentifier NOT NULL,
        [is_allowed] bit NOT NULL,
        [starts_at_utc] datetime2(6) NULL,
        [ends_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_salon_module_entitlements] PRIMARY KEY ([id]),
        CONSTRAINT [FK_salon_module_entitlements_module_catalog_module_id] FOREIGN KEY ([module_id]) REFERENCES [module_catalog] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_salon_module_entitlements_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [salon_module_settings] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [module_id] uniqueidentifier NOT NULL,
        [is_enabled] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_salon_module_settings] PRIMARY KEY ([id]),
        CONSTRAINT [FK_salon_module_settings_module_catalog_module_id] FOREIGN KEY ([module_id]) REFERENCES [module_catalog] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_salon_module_settings_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [salon_payment_methods] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [payment_method_id] uniqueidentifier NOT NULL,
        [display_name] nvarchar(100) NOT NULL,
        [display_order] int NOT NULL,
        [is_enabled] bit NOT NULL,
        [provider_code] nvarchar(80) NULL,
        [secret_reference] nvarchar(250) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_salon_payment_methods] PRIMARY KEY ([id]),
        CONSTRAINT [FK_salon_payment_methods_payment_method_catalog_payment_method_id] FOREIGN KEY ([payment_method_id]) REFERENCES [payment_method_catalog] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_salon_payment_methods_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [salon_setting_values] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [setting_definition_id] uniqueidentifier NOT NULL,
        [value_json] nvarchar(max) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_salon_setting_values] PRIMARY KEY ([id]),
        CONSTRAINT [FK_salon_setting_values_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE,
        CONSTRAINT [FK_salon_setting_values_setting_definitions_setting_definition_id] FOREIGN KEY ([setting_definition_id]) REFERENCES [setting_definitions] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [salon_settings] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [country_code] nvarchar(2) NOT NULL,
        [currency_code] nvarchar(3) NOT NULL,
        [currency_symbol] nvarchar(12) NOT NULL,
        [currency_decimal_digits] int NOT NULL,
        [time_zone_id] nvarchar(100) NOT NULL,
        [default_language_code] nvarchar(10) NOT NULL,
        [date_format] nvarchar(40) NOT NULL,
        [time_format] nvarchar(40) NOT NULL,
        [week_start_day] int NOT NULL,
        [fiscal_year_start_month] int NOT NULL,
        [fiscal_year_start_day] int NOT NULL,
        [invoice_rounding_mode] nvarchar(30) NOT NULL,
        [invoice_rounding_decimal_digits] int NOT NULL,
        [is_tax_enabled] bit NOT NULL,
        [prices_include_tax] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_salon_settings] PRIMARY KEY ([id]),
        CONSTRAINT [ck_salon_settings_currency_decimal_digits] CHECK ([currency_decimal_digits] BETWEEN 0 AND 4),
        CONSTRAINT [ck_salon_settings_fiscal_day] CHECK ([fiscal_year_start_day] BETWEEN 1 AND 31),
        CONSTRAINT [ck_salon_settings_fiscal_month] CHECK ([fiscal_year_start_month] BETWEEN 1 AND 12),
        CONSTRAINT [ck_salon_settings_rounding_decimal_digits] CHECK ([invoice_rounding_decimal_digits] BETWEEN 0 AND 4),
        CONSTRAINT [ck_salon_settings_week_start_day] CHECK ([week_start_day] BETWEEN 0 AND 6),
        CONSTRAINT [FK_salon_settings_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [tax_schemes] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name] nvarchar(120) NOT NULL,
        [country_code] nvarchar(2) NOT NULL,
        [prices_include_tax] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_tax_schemes] PRIMARY KEY ([id]),
        CONSTRAINT [FK_tax_schemes_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [branch_module_overrides] (
        [id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [module_id] uniqueidentifier NOT NULL,
        [is_enabled] bit NOT NULL,
        [override_salon_setting] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_branch_module_overrides] PRIMARY KEY ([id]),
        CONSTRAINT [FK_branch_module_overrides_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE CASCADE,
        CONSTRAINT [FK_branch_module_overrides_module_catalog_module_id] FOREIGN KEY ([module_id]) REFERENCES [module_catalog] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [branch_payment_method_overrides] (
        [id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [payment_method_id] uniqueidentifier NOT NULL,
        [is_enabled] bit NOT NULL,
        [display_order] int NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_branch_payment_method_overrides] PRIMARY KEY ([id]),
        CONSTRAINT [FK_branch_payment_method_overrides_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE CASCADE,
        CONSTRAINT [FK_branch_payment_method_overrides_payment_method_catalog_payment_method_id] FOREIGN KEY ([payment_method_id]) REFERENCES [payment_method_catalog] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [branch_setting_values] (
        [id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [setting_definition_id] uniqueidentifier NOT NULL,
        [value_json] nvarchar(max) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_branch_setting_values] PRIMARY KEY ([id]),
        CONSTRAINT [FK_branch_setting_values_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE CASCADE,
        CONSTRAINT [FK_branch_setting_values_setting_definitions_setting_definition_id] FOREIGN KEY ([setting_definition_id]) REFERENCES [setting_definitions] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [branch_settings] (
        [id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [currency_code] nvarchar(3) NULL,
        [currency_symbol] nvarchar(12) NULL,
        [currency_decimal_digits] int NULL,
        [time_zone_id] nvarchar(100) NULL,
        [date_format] nvarchar(40) NULL,
        [time_format] nvarchar(40) NULL,
        [invoice_rounding_mode] nvarchar(30) NULL,
        [invoice_rounding_decimal_digits] int NULL,
        [is_tax_enabled] bit NULL,
        [prices_include_tax] bit NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_branch_settings] PRIMARY KEY ([id]),
        CONSTRAINT [ck_branch_settings_currency_decimal_digits] CHECK ([currency_decimal_digits] IS NULL OR [currency_decimal_digits] BETWEEN 0 AND 4),
        CONSTRAINT [ck_branch_settings_rounding_decimal_digits] CHECK ([invoice_rounding_decimal_digits] IS NULL OR [invoice_rounding_decimal_digits] BETWEEN 0 AND 4),
        CONSTRAINT [FK_branch_settings_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [document_sequences] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [scope_type] nvarchar(20) NOT NULL,
        [scope_id] uniqueidentifier NOT NULL,
        [document_type] nvarchar(50) NOT NULL,
        [prefix] nvarchar(30) NOT NULL,
        [current_value] bigint NOT NULL,
        [reset_policy] nvarchar(30) NOT NULL,
        [last_reset_date] date NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_document_sequences] PRIMARY KEY ([id]),
        CONSTRAINT [FK_document_sequences_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_document_sequences_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [notification_templates] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [scope_type] nvarchar(20) NOT NULL,
        [scope_id] uniqueidentifier NOT NULL,
        [language_id] uniqueidentifier NOT NULL,
        [code] nvarchar(100) NOT NULL,
        [channel] nvarchar(30) NOT NULL,
        [subject] nvarchar(250) NULL,
        [body] nvarchar(max) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_notification_templates] PRIMARY KEY ([id]),
        CONSTRAINT [FK_notification_templates_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_notification_templates_languages_language_id] FOREIGN KEY ([language_id]) REFERENCES [languages] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_notification_templates_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [user_branch_access] (
        [user_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [is_default] bit NOT NULL,
        [is_active] bit NOT NULL,
        CONSTRAINT [PK_user_branch_access] PRIMARY KEY ([user_id], [branch_id]),
        CONSTRAINT [FK_user_branch_access_app_users_user_id] FOREIGN KEY ([user_id]) REFERENCES [app_users] ([id]) ON DELETE CASCADE,
        CONSTRAINT [FK_user_branch_access_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [role_permissions] (
        [role_id] uniqueidentifier NOT NULL,
        [permission_id] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_role_permissions] PRIMARY KEY ([role_id], [permission_id]),
        CONSTRAINT [FK_role_permissions_permissions_permission_id] FOREIGN KEY ([permission_id]) REFERENCES [permissions] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_role_permissions_roles_role_id] FOREIGN KEY ([role_id]) REFERENCES [roles] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [user_role_assignments] (
        [id] uniqueidentifier NOT NULL,
        [user_id] uniqueidentifier NOT NULL,
        [role_id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [scope_type] nvarchar(20) NOT NULL,
        [scope_id] uniqueidentifier NOT NULL,
        [is_active] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_user_role_assignments] PRIMARY KEY ([id]),
        CONSTRAINT [FK_user_role_assignments_app_users_user_id] FOREIGN KEY ([user_id]) REFERENCES [app_users] ([id]) ON DELETE CASCADE,
        CONSTRAINT [FK_user_role_assignments_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_user_role_assignments_roles_role_id] FOREIGN KEY ([role_id]) REFERENCES [roles] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_user_role_assignments_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [tax_components] (
        [id] uniqueidentifier NOT NULL,
        [tax_scheme_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name] nvarchar(120) NOT NULL,
        [calculation_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_tax_components] PRIMARY KEY ([id]),
        CONSTRAINT [FK_tax_components_tax_schemes_tax_scheme_id] FOREIGN KEY ([tax_scheme_id]) REFERENCES [tax_schemes] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE TABLE [tax_rates] (
        [id] uniqueidentifier NOT NULL,
        [tax_component_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [scope_type] nvarchar(20) NOT NULL,
        [scope_id] uniqueidentifier NOT NULL,
        [percentage] decimal(7,4) NOT NULL,
        [effective_from] date NOT NULL,
        [effective_to] date NULL,
        [is_enabled] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_tax_rates] PRIMARY KEY ([id]),
        CONSTRAINT [FK_tax_rates_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tax_rates_tax_components_tax_component_id] FOREIGN KEY ([tax_component_id]) REFERENCES [tax_components] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_app_users_is_active_deleted_at_utc] ON [app_users] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_app_users_salon_id_customer_id] ON [app_users] ([salon_id], [customer_id]) WHERE [customer_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_app_users_salon_id_email_normalized] ON [app_users] ([salon_id], [email_normalized]) WHERE [email_normalized] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_app_users_salon_id_employee_id] ON [app_users] ([salon_id], [employee_id]) WHERE [employee_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_app_users_salon_id_phone_normalized] ON [app_users] ([salon_id], [phone_normalized]) WHERE [phone_normalized] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_audit_logs_entity_name_entity_id] ON [audit_logs] ([entity_name], [entity_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_audit_logs_salon_id_branch_id_created_at_utc] ON [audit_logs] ([salon_id], [branch_id], [created_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_branch_module_overrides_branch_id_module_id] ON [branch_module_overrides] ([branch_id], [module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_module_overrides_module_id] ON [branch_module_overrides] ([module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_branch_payment_method_overrides_branch_id_payment_method_id] ON [branch_payment_method_overrides] ([branch_id], [payment_method_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_payment_method_overrides_payment_method_id] ON [branch_payment_method_overrides] ([payment_method_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_branch_setting_values_branch_id_setting_definition_id] ON [branch_setting_values] ([branch_id], [setting_definition_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_setting_values_setting_definition_id] ON [branch_setting_values] ([setting_definition_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_branch_settings_branch_id] ON [branch_settings] ([branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_branches_is_active_deleted_at_utc] ON [branches] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_branches_salon_id_code] ON [branches] ([salon_id], [code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_country_profiles_country_code] ON [country_profiles] ([country_code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_country_profiles_is_active_deleted_at_utc] ON [country_profiles] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_document_sequences_branch_id] ON [document_sequences] ([branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_document_sequences_salon_id] ON [document_sequences] ([salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_document_sequences_scope_type_scope_id_document_type] ON [document_sequences] ([scope_type], [scope_id], [document_type]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_idempotency_records_expires_at_utc] ON [idempotency_records] ([expires_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_idempotency_records_scope_idempotency_key] ON [idempotency_records] ([scope], [idempotency_key]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_languages_code] ON [languages] ([code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_languages_is_active_deleted_at_utc] ON [languages] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_module_catalog_code] ON [module_catalog] ([code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_module_catalog_is_active_deleted_at_utc] ON [module_catalog] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_module_catalog_parent_module_id] ON [module_catalog] ([parent_module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_module_dependencies_depends_on_module_id] ON [module_dependencies] ([depends_on_module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_notification_templates_branch_id] ON [notification_templates] ([branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_notification_templates_is_active_deleted_at_utc] ON [notification_templates] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_notification_templates_language_id] ON [notification_templates] ([language_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_notification_templates_salon_id] ON [notification_templates] ([salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_notification_templates_scope_type_scope_id_code_channel_language_id] ON [notification_templates] ([scope_type], [scope_id], [code], [channel], [language_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_outbox_messages_processed_at_utc_available_at_utc] ON [outbox_messages] ([processed_at_utc], [available_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_payment_method_catalog_code] ON [payment_method_catalog] ([code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_payment_method_catalog_is_active_deleted_at_utc] ON [payment_method_catalog] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_permissions_code] ON [permissions] ([code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_permissions_is_active_deleted_at_utc] ON [permissions] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_role_permissions_permission_id] ON [role_permissions] ([permission_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_roles_is_active_deleted_at_utc] ON [roles] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_roles_salon_id_code] ON [roles] ([salon_id], [code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_languages_language_id] ON [salon_languages] ([language_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_module_entitlements_module_id] ON [salon_module_entitlements] ([module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_salon_module_entitlements_salon_id_module_id] ON [salon_module_entitlements] ([salon_id], [module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_module_settings_module_id] ON [salon_module_settings] ([module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_salon_module_settings_salon_id_module_id] ON [salon_module_settings] ([salon_id], [module_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_payment_methods_payment_method_id] ON [salon_payment_methods] ([payment_method_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_salon_payment_methods_salon_id_payment_method_id] ON [salon_payment_methods] ([salon_id], [payment_method_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_salon_setting_values_salon_id_setting_definition_id] ON [salon_setting_values] ([salon_id], [setting_definition_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_setting_values_setting_definition_id] ON [salon_setting_values] ([setting_definition_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_salon_settings_salon_id] ON [salon_settings] ([salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_salons_code] ON [salons] ([code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_salons_country_profile_id] ON [salons] ([country_profile_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_salons_is_active_deleted_at_utc] ON [salons] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_setting_change_history_salon_id_branch_id_created_at_utc] ON [setting_change_history] ([salon_id], [branch_id], [created_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_setting_definitions_is_active_deleted_at_utc] ON [setting_definitions] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_setting_definitions_key] ON [setting_definitions] ([key]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_tax_components_is_active_deleted_at_utc] ON [tax_components] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tax_components_tax_scheme_id_code] ON [tax_components] ([tax_scheme_id], [code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_tax_rates_branch_id] ON [tax_rates] ([branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tax_rates_tax_component_id_scope_type_scope_id_effective_from] ON [tax_rates] ([tax_component_id], [scope_type], [scope_id], [effective_from]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_tax_schemes_is_active_deleted_at_utc] ON [tax_schemes] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tax_schemes_salon_id_code] ON [tax_schemes] ([salon_id], [code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_user_branch_access_branch_id_is_active] ON [user_branch_access] ([branch_id], [is_active]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_user_role_assignments_branch_id] ON [user_role_assignments] ([branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_user_role_assignments_role_id] ON [user_role_assignments] ([role_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE INDEX [IX_user_role_assignments_salon_id_branch_id_is_active] ON [user_role_assignments] ([salon_id], [branch_id], [is_active]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_user_role_assignments_user_id_role_id_scope_type_scope_id] ON [user_role_assignments] ([user_id], [role_id], [scope_type], [scope_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260713084213_InitialFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260713084213_InitialFoundation', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    CREATE TABLE [service_categories] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(160) NOT NULL,
        [name_arabic] nvarchar(160) NOT NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_service_categories] PRIMARY KEY ([id]),
        CONSTRAINT [AK_service_categories_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_service_categories_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [FK_service_categories_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    CREATE TABLE [services] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [service_category_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(160) NOT NULL,
        [name_arabic] nvarchar(160) NOT NULL,
        [description_english] nvarchar(1000) NULL,
        [description_arabic] nvarchar(1000) NULL,
        [duration_minutes] int NOT NULL,
        [price] decimal(19,4) NOT NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_services] PRIMARY KEY ([id]),
        CONSTRAINT [ck_services_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_services_duration_minutes] CHECK ([duration_minutes] BETWEEN 5 AND 720),
        CONSTRAINT [ck_services_price] CHECK ([price] >= 0),
        CONSTRAINT [FK_services_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_services_service_categories_service_category_id_salon_id] FOREIGN KEY ([service_category_id], [salon_id]) REFERENCES [service_categories] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    CREATE INDEX [IX_service_categories_is_active_deleted_at_utc] ON [service_categories] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_service_categories_salon_id_code] ON [service_categories] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    CREATE INDEX [IX_service_categories_salon_id_display_order_name_english] ON [service_categories] ([salon_id], [display_order], [name_english]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    CREATE INDEX [IX_services_is_active_deleted_at_utc] ON [services] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_services_salon_id_code] ON [services] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    CREATE INDEX [IX_services_salon_id_service_category_id_display_order_name_english] ON [services] ([salon_id], [service_category_id], [display_order], [name_english]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    CREATE INDEX [IX_services_service_category_id_salon_id] ON [services] ([service_category_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052558_ServiceManagement'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260714052558_ServiceManagement', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    CREATE TABLE [customers] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [full_name] nvarchar(160) NOT NULL,
        [mobile_normalized] nvarchar(30) NOT NULL,
        [whats_app_normalized] nvarchar(30) NULL,
        [email_normalized] nvarchar(254) NULL,
        [gender] nvarchar(30) NULL,
        [date_of_birth] date NULL,
        [preferred_language_code] nvarchar(10) NULL,
        [address_line1] nvarchar(250) NULL,
        [address_line2] nvarchar(250) NULL,
        [locality] nvarchar(120) NULL,
        [administrative_area] nvarchar(120) NULL,
        [postal_code] nvarchar(30) NULL,
        [notes] nvarchar(2000) NULL,
        [last_visit_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_customers] PRIMARY KEY ([id]),
        CONSTRAINT [ck_customers_gender] CHECK ([gender] IS NULL OR [gender] IN ('MALE', 'FEMALE', 'OTHER', 'PREFER_NOT_TO_SAY')),
        CONSTRAINT [ck_customers_mobile_normalized] CHECK (LEN([mobile_normalized]) BETWEEN 1 AND 30 AND [mobile_normalized] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'),
        CONSTRAINT [ck_customers_whatsapp_normalized] CHECK ([whats_app_normalized] IS NULL OR (LEN([whats_app_normalized]) BETWEEN 1 AND 30 AND [whats_app_normalized] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%')),
        CONSTRAINT [FK_customers_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    CREATE INDEX [IX_customers_is_active_deleted_at_utc] ON [customers] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_customers_salon_id_code] ON [customers] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    CREATE INDEX [IX_customers_salon_id_date_of_birth] ON [customers] ([salon_id], [date_of_birth]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    CREATE INDEX [IX_customers_salon_id_email_normalized] ON [customers] ([salon_id], [email_normalized]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    CREATE INDEX [IX_customers_salon_id_full_name] ON [customers] ([salon_id], [full_name]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    CREATE INDEX [IX_customers_salon_id_last_visit_at_utc] ON [customers] ([salon_id], [last_visit_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_customers_salon_id_mobile_normalized] ON [customers] ([salon_id], [mobile_normalized]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714052853_CustomerManagement'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260714052853_CustomerManagement', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    ALTER TABLE [services] ADD CONSTRAINT [AK_services_id_salon_id] UNIQUE ([id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    ALTER TABLE [branches] ADD CONSTRAINT [AK_branches_id_salon_id] UNIQUE ([id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE TABLE [branch_service_price_overrides] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [service_id] uniqueidentifier NOT NULL,
        [price] decimal(19,4) NOT NULL,
        [effective_from] date NOT NULL,
        [effective_to] date NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_branch_service_price_overrides] PRIMARY KEY ([id]),
        CONSTRAINT [ck_branch_service_price_overrides_dates] CHECK ([effective_to] IS NULL OR [effective_to] >= [effective_from]),
        CONSTRAINT [ck_branch_service_price_overrides_price] CHECK ([price] >= 0),
        CONSTRAINT [FK_branch_service_price_overrides_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_branch_service_price_overrides_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE TABLE [service_packages] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(160) NOT NULL,
        [name_arabic] nvarchar(160) NOT NULL,
        [description_english] nvarchar(1000) NULL,
        [description_arabic] nvarchar(1000) NULL,
        [price] decimal(19,4) NOT NULL,
        [validity_days] int NOT NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_service_packages] PRIMARY KEY ([id]),
        CONSTRAINT [AK_service_packages_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_service_packages_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_service_packages_price] CHECK ([price] >= 0),
        CONSTRAINT [ck_service_packages_validity_days] CHECK ([validity_days] BETWEEN 1 AND 3650),
        CONSTRAINT [FK_service_packages_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE TABLE [branch_service_packages] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [service_package_id] uniqueidentifier NOT NULL,
        [override_price] decimal(19,4) NULL,
        [available_from] date NULL,
        [available_to] date NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_branch_service_packages] PRIMARY KEY ([id]),
        CONSTRAINT [ck_branch_service_packages_dates] CHECK ([available_to] IS NULL OR [available_from] IS NULL OR [available_to] >= [available_from]),
        CONSTRAINT [ck_branch_service_packages_price] CHECK ([override_price] IS NULL OR [override_price] >= 0),
        CONSTRAINT [FK_branch_service_packages_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_branch_service_packages_service_packages_service_package_id_salon_id] FOREIGN KEY ([service_package_id], [salon_id]) REFERENCES [service_packages] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE TABLE [service_package_items] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [service_package_id] uniqueidentifier NOT NULL,
        [service_id] uniqueidentifier NOT NULL,
        [allowed_quantity] int NOT NULL,
        [validity_days_override] int NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_service_package_items] PRIMARY KEY ([id]),
        CONSTRAINT [ck_service_package_items_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_service_package_items_quantity] CHECK ([allowed_quantity] BETWEEN 1 AND 999),
        CONSTRAINT [ck_service_package_items_validity_override] CHECK ([validity_days_override] IS NULL OR [validity_days_override] BETWEEN 1 AND 3650),
        CONSTRAINT [FK_service_package_items_service_packages_service_package_id_salon_id] FOREIGN KEY ([service_package_id], [salon_id]) REFERENCES [service_packages] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_service_package_items_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_branch_service_packages_branch_id_salon_id] ON [branch_service_packages] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_branch_service_packages_is_active_deleted_at_utc] ON [branch_service_packages] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_branch_service_packages_salon_id_branch_id_service_package_id] ON [branch_service_packages] ([salon_id], [branch_id], [service_package_id]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_branch_service_packages_service_package_id_salon_id] ON [branch_service_packages] ([service_package_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_branch_service_price_overrides_branch_id_salon_id] ON [branch_service_price_overrides] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_branch_service_price_overrides_is_active_deleted_at_utc] ON [branch_service_price_overrides] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_from] ON [branch_service_price_overrides] ([salon_id], [branch_id], [service_id], [effective_from]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_to] ON [branch_service_price_overrides] ([salon_id], [branch_id], [service_id], [effective_to]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_branch_service_price_overrides_service_id_salon_id] ON [branch_service_price_overrides] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_service_package_items_is_active_deleted_at_utc] ON [service_package_items] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_service_package_items_salon_id_service_package_id_display_order] ON [service_package_items] ([salon_id], [service_package_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_service_package_items_salon_id_service_package_id_service_id] ON [service_package_items] ([salon_id], [service_package_id], [service_id]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_service_package_items_service_id_salon_id] ON [service_package_items] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_service_package_items_service_package_id_salon_id] ON [service_package_items] ([service_package_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_service_packages_is_active_deleted_at_utc] ON [service_packages] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_service_packages_salon_id_code] ON [service_packages] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    CREATE INDEX [IX_service_packages_salon_id_display_order_name_english] ON [service_packages] ([salon_id], [display_order], [name_english]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714070803_ServicePackages'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260714070803_ServicePackages', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    CREATE TABLE [membership_plans] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(160) NOT NULL,
        [name_arabic] nvarchar(160) NOT NULL,
        [description_english] nvarchar(1000) NULL,
        [description_arabic] nvarchar(1000) NULL,
        [price] decimal(19,4) NOT NULL,
        [validity_days] int NOT NULL,
        [discount_percentage] decimal(7,4) NOT NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_membership_plans] PRIMARY KEY ([id]),
        CONSTRAINT [AK_membership_plans_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_membership_plans_discount] CHECK ([discount_percentage] BETWEEN 0 AND 100),
        CONSTRAINT [ck_membership_plans_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_membership_plans_price] CHECK ([price] >= 0),
        CONSTRAINT [ck_membership_plans_validity_days] CHECK ([validity_days] BETWEEN 1 AND 3650),
        CONSTRAINT [FK_membership_plans_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    CREATE TABLE [branch_membership_plans] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [membership_plan_id] uniqueidentifier NOT NULL,
        [override_price] decimal(19,4) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_branch_membership_plans] PRIMARY KEY ([id]),
        CONSTRAINT [ck_branch_membership_plans_price] CHECK ([override_price] IS NULL OR [override_price] >= 0),
        CONSTRAINT [FK_branch_membership_plans_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_branch_membership_plans_membership_plans_membership_plan_id_salon_id] FOREIGN KEY ([membership_plan_id], [salon_id]) REFERENCES [membership_plans] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    CREATE INDEX [IX_branch_membership_plans_branch_id_salon_id] ON [branch_membership_plans] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    CREATE INDEX [IX_branch_membership_plans_is_active_deleted_at_utc] ON [branch_membership_plans] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    CREATE INDEX [IX_branch_membership_plans_membership_plan_id_salon_id] ON [branch_membership_plans] ([membership_plan_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_branch_membership_plans_salon_id_branch_id_membership_plan_id] ON [branch_membership_plans] ([salon_id], [branch_id], [membership_plan_id]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    CREATE INDEX [IX_membership_plans_is_active_deleted_at_utc] ON [membership_plans] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_membership_plans_salon_id_code] ON [membership_plans] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    CREATE INDEX [IX_membership_plans_salon_id_display_order_name_english] ON [membership_plans] ([salon_id], [display_order], [name_english]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714085928_MembershipPlans'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260714085928_MembershipPlans', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    ALTER TABLE [customers] ADD CONSTRAINT [AK_customers_id_salon_id] UNIQUE ([id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE TABLE [membership_subscriptions] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [membership_plan_id] uniqueidentifier NOT NULL,
        [purchase_branch_id] uniqueidentifier NOT NULL,
        [renewed_from_subscription_id] uniqueidentifier NULL,
        [plan_code_snapshot] nvarchar(50) NOT NULL,
        [plan_name_english_snapshot] nvarchar(160) NOT NULL,
        [plan_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [plan_price_snapshot] decimal(19,4) NOT NULL,
        [purchased_price] decimal(19,4) NOT NULL,
        [paid_amount] decimal(19,4) NOT NULL,
        [validity_days_snapshot] int NOT NULL,
        [discount_percentage_snapshot] decimal(7,4) NOT NULL,
        [purchase_date] date NOT NULL,
        [start_date] date NOT NULL,
        [expiry_date] date NOT NULL,
        [cancelled_at_utc] datetime2(6) NULL,
        [cancellation_reason] nvarchar(500) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_membership_subscriptions] PRIMARY KEY ([id]),
        CONSTRAINT [AK_membership_subscriptions_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_membership_subscriptions_cancellation] CHECK (([cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL) OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL)),
        CONSTRAINT [ck_membership_subscriptions_dates] CHECK ([purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]),
        CONSTRAINT [ck_membership_subscriptions_discount] CHECK ([discount_percentage_snapshot] BETWEEN 0 AND 100),
        CONSTRAINT [ck_membership_subscriptions_paid_amount] CHECK ([paid_amount] = [purchased_price]),
        CONSTRAINT [ck_membership_subscriptions_plan_price] CHECK ([plan_price_snapshot] >= 0),
        CONSTRAINT [ck_membership_subscriptions_purchased_price] CHECK ([purchased_price] >= 0),
        CONSTRAINT [ck_membership_subscriptions_validity_days] CHECK ([validity_days_snapshot] BETWEEN 1 AND 3650),
        CONSTRAINT [FK_membership_subscriptions_branches_purchase_branch_id_salon_id] FOREIGN KEY ([purchase_branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_membership_subscriptions_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_membership_subscriptions_membership_plans_membership_plan_id_salon_id] FOREIGN KEY ([membership_plan_id], [salon_id]) REFERENCES [membership_plans] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id] FOREIGN KEY ([renewed_from_subscription_id], [salon_id]) REFERENCES [membership_subscriptions] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_customer_id_salon_id] ON [membership_subscriptions] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_membership_plan_id_salon_id] ON [membership_subscriptions] ([membership_plan_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_purchase_branch_id_salon_id] ON [membership_subscriptions] ([purchase_branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id] ON [membership_subscriptions] ([renewed_from_subscription_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_salon_id_customer_id_start_date_expiry_date] ON [membership_subscriptions] ([salon_id], [customer_id], [start_date], [expiry_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_salon_id_membership_plan_id_purchase_date] ON [membership_subscriptions] ([salon_id], [membership_plan_id], [purchase_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_salon_id_purchase_branch_id_purchase_date] ON [membership_subscriptions] ([salon_id], [purchase_branch_id], [purchase_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_membership_subscriptions_salon_id_renewed_from_subscription_id] ON [membership_subscriptions] ([salon_id], [renewed_from_subscription_id]) WHERE [renewed_from_subscription_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714100334_MembershipSubscriptions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260714100334_MembershipSubscriptions', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [user_role_assignments] DROP CONSTRAINT [FK_user_role_assignments_app_users_user_id];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [user_role_assignments] DROP CONSTRAINT [FK_user_role_assignments_branches_branch_id];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [user_role_assignments] DROP CONSTRAINT [FK_user_role_assignments_roles_role_id];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    DROP INDEX [IX_user_role_assignments_branch_id] ON [user_role_assignments];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    DROP INDEX [IX_user_role_assignments_role_id] ON [user_role_assignments];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [roles] ADD CONSTRAINT [AK_roles_id_salon_id] UNIQUE ([id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [app_users] ADD CONSTRAINT [AK_app_users_id_salon_id] UNIQUE ([id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    CREATE INDEX [IX_user_role_assignments_branch_id_salon_id] ON [user_role_assignments] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    CREATE INDEX [IX_user_role_assignments_role_id_salon_id] ON [user_role_assignments] ([role_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    CREATE INDEX [IX_user_role_assignments_user_id_salon_id] ON [user_role_assignments] ([user_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    EXEC(N'ALTER TABLE [user_role_assignments] ADD CONSTRAINT [ck_user_role_assignment_scope] CHECK (([scope_type] = ''SALON'' AND [branch_id] IS NULL AND [scope_id] = [salon_id]) OR ([scope_type] = ''BRANCH'' AND [branch_id] IS NOT NULL AND [scope_id] = [branch_id]))');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_user_branch_access_user_id] ON [user_branch_access] ([user_id]) WHERE [is_default] = 1 AND [is_active] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [user_role_assignments] ADD CONSTRAINT [FK_user_role_assignments_app_users_user_id_salon_id] FOREIGN KEY ([user_id], [salon_id]) REFERENCES [app_users] ([id], [salon_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [user_role_assignments] ADD CONSTRAINT [FK_user_role_assignments_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    ALTER TABLE [user_role_assignments] ADD CONSTRAINT [FK_user_role_assignments_roles_role_id_salon_id] FOREIGN KEY ([role_id], [salon_id]) REFERENCES [roles] ([id], [salon_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714112108_SecurityIntegrityHardening'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260714112108_SecurityIntegrityHardening', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE TABLE [loyalty_accounts] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [current_points] bigint NOT NULL,
        [last_transaction_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_loyalty_accounts] PRIMARY KEY ([id]),
        CONSTRAINT [AK_loyalty_accounts_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_loyalty_accounts_current_points] CHECK ([current_points] >= 0),
        CONSTRAINT [FK_loyalty_accounts_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE TABLE [loyalty_transactions] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [loyalty_account_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [reverses_transaction_id] uniqueidentifier NULL,
        [transaction_type] nvarchar(30) NOT NULL,
        [points_delta] bigint NOT NULL,
        [balance_before] bigint NOT NULL,
        [balance_after] bigint NOT NULL,
        [source_type] nvarchar(30) NOT NULL,
        [reference_type] nvarchar(80) NULL,
        [reference_id] nvarchar(160) NULL,
        [reason] nvarchar(500) NOT NULL,
        [idempotency_key] nvarchar(100) NOT NULL,
        [request_hash] nvarchar(64) NOT NULL,
        [occurred_at_utc] datetime2(6) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_loyalty_transactions] PRIMARY KEY ([id]),
        CONSTRAINT [AK_loyalty_transactions_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_loyalty_transactions_balance] CHECK ([balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [points_delta]),
        CONSTRAINT [ck_loyalty_transactions_points_range] CHECK ([points_delta] BETWEEN -1000000000 AND 1000000000 AND [points_delta] <> 0),
        CONSTRAINT [ck_loyalty_transactions_reversal] CHECK (([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR ([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)),
        CONSTRAINT [ck_loyalty_transactions_source] CHECK ([source_type] IN ('MANUAL', 'POS', 'SYSTEM', 'MIGRATION')),
        CONSTRAINT [ck_loyalty_transactions_type_delta] CHECK (([transaction_type] = 'EARN' AND [points_delta] > 0) OR ([transaction_type] IN ('REDEEM', 'EXPIRE') AND [points_delta] < 0) OR ([transaction_type] IN ('ADJUSTMENT', 'REVERSAL') AND [points_delta] <> 0)),
        CONSTRAINT [FK_loyalty_transactions_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_loyalty_transactions_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id] FOREIGN KEY ([loyalty_account_id], [salon_id]) REFERENCES [loyalty_accounts] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id] FOREIGN KEY ([reverses_transaction_id], [salon_id]) REFERENCES [loyalty_transactions] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_accounts_customer_id_salon_id] ON [loyalty_accounts] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE UNIQUE INDEX [IX_loyalty_accounts_salon_id_customer_id] ON [loyalty_accounts] ([salon_id], [customer_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_accounts_salon_id_last_transaction_at_utc] ON [loyalty_accounts] ([salon_id], [last_transaction_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_branch_id_salon_id] ON [loyalty_transactions] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_customer_id_salon_id] ON [loyalty_transactions] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id] ON [loyalty_transactions] ([loyalty_account_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id] ON [loyalty_transactions] ([reverses_transaction_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_salon_id_branch_id_occurred_at_utc] ON [loyalty_transactions] ([salon_id], [branch_id], [occurred_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_salon_id_customer_id_occurred_at_utc] ON [loyalty_transactions] ([salon_id], [customer_id], [occurred_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE UNIQUE INDEX [IX_loyalty_transactions_salon_id_idempotency_key] ON [loyalty_transactions] ([salon_id], [idempotency_key]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_loyalty_transactions_salon_id_reverses_transaction_id] ON [loyalty_transactions] ([salon_id], [reverses_transaction_id]) WHERE [reverses_transaction_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_salon_id_transaction_type_occurred_at_utc] ON [loyalty_transactions] ([salon_id], [transaction_type], [occurred_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260714115027_LoyaltyLedger'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260714115027_LoyaltyLedger', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [employees] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(160) NOT NULL,
        [name_arabic] nvarchar(160) NOT NULL,
        [mobile_normalized] nvarchar(30) NULL,
        [email_normalized] nvarchar(254) NULL,
        [job_title_english] nvarchar(120) NULL,
        [job_title_arabic] nvarchar(120) NULL,
        [hire_date] date NOT NULL,
        [is_bookable] bit NOT NULL,
        [notes] nvarchar(2000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_employees] PRIMARY KEY ([id]),
        CONSTRAINT [AK_employees_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [FK_employees_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [products] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(160) NOT NULL,
        [name_arabic] nvarchar(160) NOT NULL,
        [description_english] nvarchar(1000) NULL,
        [description_arabic] nvarchar(1000) NULL,
        [brand] nvarchar(120) NULL,
        [unit_of_measure] nvarchar(30) NOT NULL,
        [cost_price] decimal(19,4) NOT NULL,
        [retail_price] decimal(19,4) NOT NULL,
        [display_order] int NOT NULL,
        [track_stock] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_products] PRIMARY KEY ([id]),
        CONSTRAINT [AK_products_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_products_cost_price] CHECK ([cost_price] >= 0),
        CONSTRAINT [ck_products_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_products_retail_price] CHECK ([retail_price] >= 0),
        CONSTRAINT [FK_products_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [employee_availability_rules] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [day_of_week] int NOT NULL,
        [start_time] time NOT NULL,
        [end_time] time NOT NULL,
        [effective_from] date NOT NULL,
        [effective_to] date NULL,
        [is_available] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_employee_availability_rules] PRIMARY KEY ([id]),
        CONSTRAINT [ck_employee_availability_dates] CHECK ([effective_to] IS NULL OR [effective_to] >= [effective_from]),
        CONSTRAINT [ck_employee_availability_day] CHECK ([day_of_week] BETWEEN 0 AND 6),
        CONSTRAINT [ck_employee_availability_time] CHECK ([start_time] < [end_time]),
        CONSTRAINT [FK_employee_availability_rules_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_availability_rules_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [employee_branch_assignments] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [is_primary] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_employee_branch_assignments] PRIMARY KEY ([id]),
        CONSTRAINT [FK_employee_branch_assignments_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_branch_assignments_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [employee_shifts] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [shift_date] date NOT NULL,
        [start_time] time NOT NULL,
        [end_time] time NOT NULL,
        [break_minutes] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_employee_shifts] PRIMARY KEY ([id]),
        CONSTRAINT [ck_employee_shifts_break] CHECK ([break_minutes] BETWEEN 0 AND 720),
        CONSTRAINT [ck_employee_shifts_time] CHECK ([start_time] < [end_time]),
        CONSTRAINT [FK_employee_shifts_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_shifts_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [employee_skills] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [service_id] uniqueidentifier NOT NULL,
        [proficiency_level] int NOT NULL,
        [custom_duration_minutes] int NULL,
        [is_bookable] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_employee_skills] PRIMARY KEY ([id]),
        CONSTRAINT [ck_employee_skills_custom_duration] CHECK ([custom_duration_minutes] IS NULL OR [custom_duration_minutes] BETWEEN 5 AND 720),
        CONSTRAINT [ck_employee_skills_proficiency] CHECK ([proficiency_level] BETWEEN 1 AND 5),
        CONSTRAINT [FK_employee_skills_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_skills_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [branch_product_settings] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [product_id] uniqueidentifier NOT NULL,
        [override_price] decimal(19,4) NULL,
        [reorder_level] decimal(19,4) NOT NULL,
        [is_available_for_sale] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_branch_product_settings] PRIMARY KEY ([id]),
        CONSTRAINT [ck_branch_product_override_price] CHECK ([override_price] IS NULL OR [override_price] >= 0),
        CONSTRAINT [ck_branch_product_reorder_level] CHECK ([reorder_level] >= 0),
        CONSTRAINT [FK_branch_product_settings_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_branch_product_settings_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [branch_stock_balances] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [product_id] uniqueidentifier NOT NULL,
        [quantity_on_hand] decimal(19,4) NOT NULL,
        [quantity_reserved] decimal(19,4) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_branch_stock_balances] PRIMARY KEY ([id]),
        CONSTRAINT [ck_branch_stock_on_hand] CHECK ([quantity_on_hand] >= 0),
        CONSTRAINT [ck_branch_stock_reserved] CHECK ([quantity_reserved] >= 0),
        CONSTRAINT [ck_branch_stock_reserved_not_exceed_on_hand] CHECK ([quantity_reserved] <= [quantity_on_hand]),
        CONSTRAINT [FK_branch_stock_balances_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_branch_stock_balances_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE TABLE [product_barcodes] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [product_id] uniqueidentifier NOT NULL,
        [barcode] nvarchar(80) NOT NULL,
        [barcode_type] nvarchar(30) NOT NULL,
        [is_primary] bit NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_product_barcodes] PRIMARY KEY ([id]),
        CONSTRAINT [FK_product_barcodes_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_app_users_employee_id_salon_id] ON [app_users] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_product_settings_branch_id_salon_id] ON [branch_product_settings] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_product_settings_is_active_deleted_at_utc] ON [branch_product_settings] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_product_settings_product_id_salon_id] ON [branch_product_settings] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_branch_product_settings_salon_id_branch_id_product_id] ON [branch_product_settings] ([salon_id], [branch_id], [product_id]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_stock_balances_branch_id_salon_id] ON [branch_stock_balances] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_branch_stock_balances_product_id_salon_id] ON [branch_stock_balances] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_branch_stock_balances_salon_id_branch_id_product_id] ON [branch_stock_balances] ([salon_id], [branch_id], [product_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_availability_rules_branch_id_salon_id] ON [employee_availability_rules] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_availability_rules_employee_id_salon_id] ON [employee_availability_rules] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_availability_rules_is_active_deleted_at_utc] ON [employee_availability_rules] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_availability_rules_salon_id_employee_id_branch_id_day_of_week_effective_from] ON [employee_availability_rules] ([salon_id], [employee_id], [branch_id], [day_of_week], [effective_from]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_branch_assignments_branch_id_salon_id] ON [employee_branch_assignments] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_branch_assignments_employee_id_salon_id] ON [employee_branch_assignments] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_branch_assignments_is_active_deleted_at_utc] ON [employee_branch_assignments] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_employee_branch_assignments_salon_id_employee_id_branch_id] ON [employee_branch_assignments] ([salon_id], [employee_id], [branch_id]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_branch_assignments_salon_id_employee_id_is_active_is_primary] ON [employee_branch_assignments] ([salon_id], [employee_id], [is_active], [is_primary]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_shifts_branch_id_salon_id] ON [employee_shifts] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_shifts_employee_id_salon_id] ON [employee_shifts] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_shifts_is_active_deleted_at_utc] ON [employee_shifts] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_shifts_salon_id_branch_id_shift_date] ON [employee_shifts] ([salon_id], [branch_id], [shift_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_shifts_salon_id_employee_id_shift_date_start_time] ON [employee_shifts] ([salon_id], [employee_id], [shift_date], [start_time]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_skills_employee_id_salon_id] ON [employee_skills] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_skills_is_active_deleted_at_utc] ON [employee_skills] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_employee_skills_salon_id_employee_id_service_id] ON [employee_skills] ([salon_id], [employee_id], [service_id]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employee_skills_service_id_salon_id] ON [employee_skills] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employees_is_active_deleted_at_utc] ON [employees] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_employees_salon_id_code] ON [employees] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_employees_salon_id_email_normalized] ON [employees] ([salon_id], [email_normalized]) WHERE [email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_employees_salon_id_mobile_normalized] ON [employees] ([salon_id], [mobile_normalized]) WHERE [mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_employees_salon_id_name_english] ON [employees] ([salon_id], [name_english]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_product_barcodes_is_active_deleted_at_utc] ON [product_barcodes] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_product_barcodes_product_id_salon_id] ON [product_barcodes] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_product_barcodes_salon_id_barcode] ON [product_barcodes] ([salon_id], [barcode]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_product_barcodes_salon_id_product_id_is_active_is_primary] ON [product_barcodes] ([salon_id], [product_id], [is_active], [is_primary]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_products_is_active_deleted_at_utc] ON [products] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_products_salon_id_code] ON [products] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    CREATE INDEX [IX_products_salon_id_display_order_name_english] ON [products] ([salon_id], [display_order], [name_english]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    ALTER TABLE [app_users] ADD CONSTRAINT [FK_app_users_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715072918_Phase2EmployeeProductFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260715072918_Phase2EmployeeProductFoundation', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE TABLE [appointments] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [appointment_number] nvarchar(50) NOT NULL,
        [customer_id] uniqueidentifier NULL,
        [guest_name] nvarchar(160) NULL,
        [guest_mobile_normalized] nvarchar(30) NULL,
        [source] nvarchar(30) NOT NULL,
        [status] nvarchar(30) NOT NULL,
        [local_appointment_date] date NOT NULL,
        [start_at_utc] datetime2(6) NOT NULL,
        [end_at_utc] datetime2(6) NOT NULL,
        [time_zone_id_snapshot] nvarchar(100) NOT NULL,
        [local_start_time_snapshot] time NOT NULL,
        [local_end_time_snapshot] time NOT NULL,
        [notes] nvarchar(2000) NULL,
        [customer_notes_snapshot] nvarchar(1000) NULL,
        [cancellation_reason] nvarchar(1000) NULL,
        [no_show_reason] nvarchar(1000) NULL,
        [checked_in_at_utc] datetime2(6) NULL,
        [started_at_utc] datetime2(6) NULL,
        [completed_at_utc] datetime2(6) NULL,
        [cancelled_at_utc] datetime2(6) NULL,
        [deleted_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_appointments] PRIMARY KEY ([id]),
        CONSTRAINT [AK_appointments_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_salon_appointments_cancelled_timestamp] CHECK ([status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL)),
        CONSTRAINT [ck_salon_appointments_completed_timestamp] CHECK ([status] <> 'COMPLETED' OR [completed_at_utc] IS NOT NULL),
        CONSTRAINT [ck_salon_appointments_guest_identity] CHECK ([customer_id] IS NOT NULL OR ([source] = 'WALK_IN' AND [guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)),
        CONSTRAINT [ck_salon_appointments_source] CHECK ([source] IN ('ADMIN','WALK_IN','CUSTOMER_APP','ONLINE_BOOKING')),
        CONSTRAINT [ck_salon_appointments_status] CHECK ([status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')),
        CONSTRAINT [ck_salon_appointments_time] CHECK ([start_at_utc] < [end_at_utc]),
        CONSTRAINT [FK_appointments_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_appointments_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_appointments_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE TABLE [appointment_services] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [appointment_id] uniqueidentifier NOT NULL,
        [service_id] uniqueidentifier NOT NULL,
        [service_code_snapshot] nvarchar(50) NOT NULL,
        [service_name_english_snapshot] nvarchar(160) NOT NULL,
        [service_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [duration_minutes_snapshot] int NOT NULL,
        [unit_price_snapshot] decimal(19,4) NOT NULL,
        [quantity] int NOT NULL,
        [line_start_at_utc] datetime2(6) NOT NULL,
        [line_end_at_utc] datetime2(6) NOT NULL,
        [status] nvarchar(30) NOT NULL,
        [display_order] int NOT NULL,
        [notes] nvarchar(1000) NULL,
        [deleted_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_appointment_services] PRIMARY KEY ([id]),
        CONSTRAINT [AK_appointment_services_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_appointment_services_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_appointment_services_duration] CHECK ([duration_minutes_snapshot] BETWEEN 5 AND 720),
        CONSTRAINT [ck_appointment_services_price] CHECK ([unit_price_snapshot] >= 0),
        CONSTRAINT [ck_appointment_services_quantity] CHECK ([quantity] BETWEEN 1 AND 999),
        CONSTRAINT [ck_appointment_services_status] CHECK ([status] IN ('PENDING','IN_SERVICE','COMPLETED','CANCELLED')),
        CONSTRAINT [ck_appointment_services_time] CHECK ([line_start_at_utc] < [line_end_at_utc]),
        CONSTRAINT [FK_appointment_services_appointments_appointment_id_salon_id] FOREIGN KEY ([appointment_id], [salon_id]) REFERENCES [appointments] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_appointment_services_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE TABLE [appointment_status_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [appointment_id] uniqueidentifier NOT NULL,
        [from_status] nvarchar(30) NULL,
        [to_status] nvarchar(30) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [changed_at_utc] datetime2(6) NOT NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [branch_id_snapshot] uniqueidentifier NOT NULL,
        [metadata_json] nvarchar(4000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_appointment_status_history] PRIMARY KEY ([id]),
        CONSTRAINT [ck_appointment_status_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')),
        CONSTRAINT [ck_appointment_status_history_to_status] CHECK ([to_status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')),
        CONSTRAINT [FK_appointment_status_history_appointments_appointment_id_salon_id] FOREIGN KEY ([appointment_id], [salon_id]) REFERENCES [appointments] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE TABLE [appointment_service_employees] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [appointment_service_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [is_primary] bit NOT NULL,
        [role_code] nvarchar(50) NULL,
        [contribution_method] nvarchar(30) NOT NULL,
        [contribution_value] decimal(9,4) NULL,
        [assigned_start_at_utc] datetime2(6) NOT NULL,
        [assigned_end_at_utc] datetime2(6) NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_appointment_service_employees] PRIMARY KEY ([id]),
        CONSTRAINT [ck_appointment_service_employees_contribution_method] CHECK ([contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')),
        CONSTRAINT [ck_appointment_service_employees_contribution_value] CHECK ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100),
        CONSTRAINT [ck_appointment_service_employees_percentage_required] CHECK ([contribution_method] <> 'PERCENTAGE' OR [contribution_value] IS NOT NULL),
        CONSTRAINT [ck_appointment_service_employees_time] CHECK ([assigned_start_at_utc] < [assigned_end_at_utc]),
        CONSTRAINT [FK_appointment_service_employees_appointment_services_appointment_service_id_salon_id] FOREIGN KEY ([appointment_service_id], [salon_id]) REFERENCES [appointment_services] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_appointment_service_employees_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_appointment_service_employees_appointment_service_id_is_primary] ON [appointment_service_employees] ([appointment_service_id], [is_primary]) WHERE [is_primary] = 1 AND [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_service_employees_appointment_service_id_salon_id] ON [appointment_service_employees] ([appointment_service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_service_employees_employee_id_salon_id] ON [appointment_service_employees] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_appointment_service_employees_salon_id_appointment_service_id_employee_id] ON [appointment_service_employees] ([salon_id], [appointment_service_id], [employee_id]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_service_employees_salon_id_employee_id_assigned_start_at_utc_assigned_end_at_utc] ON [appointment_service_employees] ([salon_id], [employee_id], [assigned_start_at_utc], [assigned_end_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_services_appointment_id_salon_id] ON [appointment_services] ([appointment_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_appointment_services_salon_id_appointment_id_display_order] ON [appointment_services] ([salon_id], [appointment_id], [display_order]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_services_salon_id_service_id] ON [appointment_services] ([salon_id], [service_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_services_service_id_salon_id] ON [appointment_services] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_status_history_appointment_id_salon_id] ON [appointment_status_history] ([appointment_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointment_status_history_salon_id_appointment_id_changed_at_utc] ON [appointment_status_history] ([salon_id], [appointment_id], [changed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointments_branch_id_salon_id] ON [appointments] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointments_customer_id_salon_id] ON [appointments] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_appointments_salon_id_appointment_number] ON [appointments] ([salon_id], [appointment_number]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointments_salon_id_branch_id_local_appointment_date_status] ON [appointments] ([salon_id], [branch_id], [local_appointment_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointments_salon_id_customer_id_start_at_utc] ON [appointments] ([salon_id], [customer_id], [start_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    CREATE INDEX [IX_appointments_salon_id_start_at_utc_end_at_utc] ON [appointments] ([salon_id], [start_at_utc], [end_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260715123922_Phase3AppointmentScheduling'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260715123922_Phase3AppointmentScheduling', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    IF EXISTS (
        SELECT 1
        FROM [branch_stock_balances]
        WHERE [quantity_on_hand] <> 0
           OR [quantity_reserved] <> 0
    )
    BEGIN
        THROW 51000, 'Phase 4 inventory migration requires zero legacy branch stock balances. Convert existing quantities into audited opening-balance stock transactions before applying this migration.', 1;
    END;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    ALTER TABLE [branch_stock_balances] ADD [average_cost] decimal(19,4) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    ALTER TABLE [branch_stock_balances] ADD [last_movement_at_utc] datetime2(6) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [stock_transactions] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [transaction_number] nvarchar(60) NOT NULL,
        [transaction_type] nvarchar(40) NOT NULL,
        [local_business_date] date NOT NULL,
        [time_zone_id_snapshot] nvarchar(100) NOT NULL,
        [source_reference_type] nvarchar(40) NOT NULL,
        [source_reference_id] uniqueidentifier NULL,
        [source_reference_number] nvarchar(100) NULL,
        [reverses_transaction_id] uniqueidentifier NULL,
        [reason] nvarchar(1000) NULL,
        [idempotency_key] nvarchar(160) NULL,
        [posted_at_utc] datetime2(6) NOT NULL,
        [posted_by_user_id] uniqueidentifier NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_stock_transactions] PRIMARY KEY ([id]),
        CONSTRAINT [AK_stock_transactions_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [AK_stock_transactions_id_salon_id_branch_id] UNIQUE ([id], [salon_id], [branch_id]),
        CONSTRAINT [ck_stock_transactions_reason] CHECK ([transaction_type] NOT IN ('PURCHASE_RECEIPT_REVERSAL','MANUAL_ADJUSTMENT','DAMAGE_WASTAGE','SUPPLIER_RETURN','POS_VOID','CUSTOMER_RETURN') OR ([reason] IS NOT NULL AND LEN(LTRIM(RTRIM([reason]))) > 0)),
        CONSTRAINT [ck_stock_transactions_reference_type] CHECK ([source_reference_type] IN ('GOODS_RECEIPT','INVENTORY_ADJUSTMENT','INVENTORY_TRANSFER','INVOICE','OPENING_BALANCE')),
        CONSTRAINT [ck_stock_transactions_reversal] CHECK ([transaction_type] NOT IN ('PURCHASE_RECEIPT_REVERSAL','POS_VOID') OR [reverses_transaction_id] IS NOT NULL),
        CONSTRAINT [ck_stock_transactions_type] CHECK ([transaction_type] IN ('OPENING_BALANCE','PURCHASE_RECEIPT','PURCHASE_RECEIPT_REVERSAL','MANUAL_ADJUSTMENT','DAMAGE_WASTAGE','TRANSFER_OUT','TRANSFER_IN','SUPPLIER_RETURN','POS_SALE','POS_VOID','CUSTOMER_RETURN')),
        CONSTRAINT [FK_stock_transactions_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_stock_transactions_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_stock_transactions_stock_transactions_reverses_transaction_id_salon_id_branch_id] FOREIGN KEY ([reverses_transaction_id], [salon_id], [branch_id]) REFERENCES [stock_transactions] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [suppliers] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(200) NOT NULL,
        [name_arabic] nvarchar(200) NOT NULL,
        [contact_person] nvarchar(160) NULL,
        [mobile_normalized] nvarchar(30) NULL,
        [email_normalized] nvarchar(254) NULL,
        [tax_registration_number] nvarchar(80) NULL,
        [address_english] nvarchar(1000) NULL,
        [address_arabic] nvarchar(1000) NULL,
        [payment_terms_days] int NOT NULL,
        [notes] nvarchar(2000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_suppliers] PRIMARY KEY ([id]),
        CONSTRAINT [AK_suppliers_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_suppliers_payment_terms_days] CHECK ([payment_terms_days] BETWEEN 0 AND 3650),
        CONSTRAINT [FK_suppliers_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [inventory_transfers] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [source_branch_id] uniqueidentifier NOT NULL,
        [destination_branch_id] uniqueidentifier NOT NULL,
        [transfer_number] nvarchar(60) NULL,
        [status] nvarchar(30) NOT NULL,
        [local_transfer_date] date NOT NULL,
        [time_zone_id_snapshot] nvarchar(100) NOT NULL,
        [notes] nvarchar(2000) NULL,
        [idempotency_key] nvarchar(160) NULL,
        [cancellation_reason] nvarchar(1000) NULL,
        [approved_at_utc] datetime2(6) NULL,
        [shipped_at_utc] datetime2(6) NULL,
        [received_at_utc] datetime2(6) NULL,
        [cancelled_at_utc] datetime2(6) NULL,
        [outbound_stock_transaction_id] uniqueidentifier NULL,
        [inbound_stock_transaction_id] uniqueidentifier NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_inventory_transfers] PRIMARY KEY ([id]),
        CONSTRAINT [AK_inventory_transfers_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_inventory_transfers_approved] CHECK ([status] NOT IN ('APPROVED','IN_TRANSIT','RECEIVED') OR [approved_at_utc] IS NOT NULL),
        CONSTRAINT [ck_inventory_transfers_branches] CHECK ([source_branch_id] <> [destination_branch_id]),
        CONSTRAINT [ck_inventory_transfers_cancelled] CHECK ([status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0)),
        CONSTRAINT [ck_inventory_transfers_draft_fields] CHECK ([status] <> 'DRAFT' OR ([transfer_number] IS NULL AND [approved_at_utc] IS NULL AND [shipped_at_utc] IS NULL AND [received_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [outbound_stock_transaction_id] IS NULL AND [inbound_stock_transaction_id] IS NULL)),
        CONSTRAINT [ck_inventory_transfers_number] CHECK ([status] IN ('DRAFT','CANCELLED') OR ([transfer_number] IS NOT NULL AND LEN(LTRIM(RTRIM([transfer_number]))) > 0)),
        CONSTRAINT [ck_inventory_transfers_received] CHECK ([status] <> 'RECEIVED' OR ([received_at_utc] IS NOT NULL AND [inbound_stock_transaction_id] IS NOT NULL)),
        CONSTRAINT [ck_inventory_transfers_shipped] CHECK ([status] NOT IN ('IN_TRANSIT','RECEIVED') OR ([shipped_at_utc] IS NOT NULL AND [outbound_stock_transaction_id] IS NOT NULL)),
        CONSTRAINT [ck_inventory_transfers_status] CHECK ([status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')),
        CONSTRAINT [FK_inventory_transfers_branches_destination_branch_id_salon_id] FOREIGN KEY ([destination_branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_inventory_transfers_branches_source_branch_id_salon_id] FOREIGN KEY ([source_branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_inventory_transfers_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_inventory_transfers_stock_transactions_inbound_stock_transaction_id_salon_id_destination_branch_id] FOREIGN KEY ([inbound_stock_transaction_id], [salon_id], [destination_branch_id]) REFERENCES [stock_transactions] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_inventory_transfers_stock_transactions_outbound_stock_transaction_id_salon_id_source_branch_id] FOREIGN KEY ([outbound_stock_transaction_id], [salon_id], [source_branch_id]) REFERENCES [stock_transactions] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [stock_movements] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [stock_transaction_id] uniqueidentifier NOT NULL,
        [product_id] uniqueidentifier NOT NULL,
        [source_line_id] uniqueidentifier NULL,
        [quantity_delta] decimal(19,4) NOT NULL,
        [quantity_before] decimal(19,4) NOT NULL,
        [quantity_after] decimal(19,4) NOT NULL,
        [unit_cost_snapshot] decimal(19,4) NOT NULL,
        [average_cost_before] decimal(19,4) NOT NULL,
        [average_cost_after] decimal(19,4) NOT NULL,
        [occurred_at_utc] datetime2(6) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_stock_movements] PRIMARY KEY ([id]),
        CONSTRAINT [ck_stock_movements_costs] CHECK ([unit_cost_snapshot] >= 0 AND [average_cost_before] >= 0 AND [average_cost_after] >= 0),
        CONSTRAINT [ck_stock_movements_delta] CHECK ([quantity_delta] <> 0),
        CONSTRAINT [ck_stock_movements_quantities] CHECK ([quantity_before] >= 0 AND [quantity_after] >= 0 AND [quantity_after] = [quantity_before] + [quantity_delta]),
        CONSTRAINT [FK_stock_movements_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_stock_movements_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_stock_movements_stock_transactions_stock_transaction_id_salon_id_branch_id] FOREIGN KEY ([stock_transaction_id], [salon_id], [branch_id]) REFERENCES [stock_transactions] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [purchase_orders] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [supplier_id] uniqueidentifier NOT NULL,
        [purchase_order_number] nvarchar(60) NULL,
        [status] nvarchar(30) NOT NULL,
        [supplier_code_snapshot] nvarchar(50) NOT NULL,
        [supplier_name_english_snapshot] nvarchar(200) NOT NULL,
        [supplier_name_arabic_snapshot] nvarchar(200) NOT NULL,
        [supplier_mobile_snapshot] nvarchar(30) NULL,
        [supplier_tax_registration_snapshot] nvarchar(80) NULL,
        [currency_code_snapshot] nvarchar(3) NOT NULL,
        [currency_decimal_digits_snapshot] int NOT NULL,
        [time_zone_id_snapshot] nvarchar(100) NOT NULL,
        [local_order_date] date NOT NULL,
        [expected_delivery_date] date NULL,
        [subtotal_amount] decimal(19,4) NOT NULL,
        [discount_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [total_amount] decimal(19,4) NOT NULL,
        [notes] nvarchar(2000) NULL,
        [rejection_reason] nvarchar(1000) NULL,
        [cancellation_reason] nvarchar(1000) NULL,
        [close_reason] nvarchar(1000) NULL,
        [submitted_at_utc] datetime2(6) NULL,
        [approved_at_utc] datetime2(6) NULL,
        [rejected_at_utc] datetime2(6) NULL,
        [cancelled_at_utc] datetime2(6) NULL,
        [closed_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_purchase_orders] PRIMARY KEY ([id]),
        CONSTRAINT [AK_purchase_orders_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [AK_purchase_orders_id_salon_id_branch_id_supplier_id] UNIQUE ([id], [salon_id], [branch_id], [supplier_id]),
        CONSTRAINT [ck_purchase_orders_amounts] CHECK ([subtotal_amount] >= 0 AND [discount_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0),
        CONSTRAINT [ck_purchase_orders_approved] CHECK ([status] NOT IN ('APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED') OR [approved_at_utc] IS NOT NULL),
        CONSTRAINT [ck_purchase_orders_cancelled] CHECK ([status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0)),
        CONSTRAINT [ck_purchase_orders_closed] CHECK ([status] <> 'CLOSED' OR [closed_at_utc] IS NOT NULL),
        CONSTRAINT [ck_purchase_orders_currency_digits] CHECK ([currency_decimal_digits_snapshot] BETWEEN 0 AND 4),
        CONSTRAINT [ck_purchase_orders_dates] CHECK ([expected_delivery_date] IS NULL OR [expected_delivery_date] >= [local_order_date]),
        CONSTRAINT [ck_purchase_orders_discount_limit] CHECK ([discount_amount] <= [subtotal_amount]),
        CONSTRAINT [ck_purchase_orders_draft_fields] CHECK ([status] <> 'DRAFT' OR ([purchase_order_number] IS NULL AND [submitted_at_utc] IS NULL AND [approved_at_utc] IS NULL AND [rejected_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [closed_at_utc] IS NULL)),
        CONSTRAINT [ck_purchase_orders_number] CHECK ([status] IN ('DRAFT','CANCELLED') OR ([purchase_order_number] IS NOT NULL AND LEN(LTRIM(RTRIM([purchase_order_number]))) > 0)),
        CONSTRAINT [ck_purchase_orders_rejected] CHECK ([status] <> 'REJECTED' OR ([rejected_at_utc] IS NOT NULL AND [rejection_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([rejection_reason]))) > 0)),
        CONSTRAINT [ck_purchase_orders_status] CHECK ([status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')),
        CONSTRAINT [ck_purchase_orders_submitted] CHECK ([status] NOT IN ('SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED') OR [submitted_at_utc] IS NOT NULL),
        CONSTRAINT [FK_purchase_orders_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_purchase_orders_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_purchase_orders_suppliers_supplier_id_salon_id] FOREIGN KEY ([supplier_id], [salon_id]) REFERENCES [suppliers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [inventory_transfer_lines] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [inventory_transfer_id] uniqueidentifier NOT NULL,
        [product_id] uniqueidentifier NOT NULL,
        [product_code_snapshot] nvarchar(50) NOT NULL,
        [product_name_english_snapshot] nvarchar(160) NOT NULL,
        [product_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [unit_of_measure_snapshot] nvarchar(30) NOT NULL,
        [requested_quantity] decimal(19,4) NOT NULL,
        [shipped_quantity] decimal(19,4) NOT NULL,
        [received_quantity] decimal(19,4) NOT NULL,
        [unit_cost_snapshot] decimal(19,4) NOT NULL,
        [display_order] int NOT NULL,
        [notes] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_inventory_transfer_lines] PRIMARY KEY ([id]),
        CONSTRAINT [AK_inventory_transfer_lines_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_inventory_transfer_lines_cost] CHECK ([unit_cost_snapshot] >= 0),
        CONSTRAINT [ck_inventory_transfer_lines_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_inventory_transfer_lines_quantities] CHECK ([requested_quantity] > 0 AND [shipped_quantity] >= 0 AND [received_quantity] >= 0 AND [shipped_quantity] <= [requested_quantity] AND [received_quantity] <= [shipped_quantity]),
        CONSTRAINT [FK_inventory_transfer_lines_inventory_transfers_inventory_transfer_id_salon_id] FOREIGN KEY ([inventory_transfer_id], [salon_id]) REFERENCES [inventory_transfers] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_inventory_transfer_lines_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [inventory_transfer_status_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [inventory_transfer_id] uniqueidentifier NOT NULL,
        [from_status] nvarchar(30) NULL,
        [to_status] nvarchar(30) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [changed_at_utc] datetime2(6) NOT NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [branch_id_snapshot] uniqueidentifier NULL,
        [metadata_json] nvarchar(4000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_inventory_transfer_status_history] PRIMARY KEY ([id]),
        CONSTRAINT [ck_inventory_transfer_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')),
        CONSTRAINT [ck_inventory_transfer_history_to_status] CHECK ([to_status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')),
        CONSTRAINT [FK_inventory_transfer_status_history_inventory_transfers_inventory_transfer_id_salon_id] FOREIGN KEY ([inventory_transfer_id], [salon_id]) REFERENCES [inventory_transfers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [goods_receipts] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [purchase_order_id] uniqueidentifier NOT NULL,
        [supplier_id] uniqueidentifier NOT NULL,
        [receipt_number] nvarchar(60) NULL,
        [status] nvarchar(30) NOT NULL,
        [supplier_invoice_number] nvarchar(100) NULL,
        [supplier_invoice_date] date NULL,
        [local_receipt_date] date NOT NULL,
        [currency_code_snapshot] nvarchar(3) NOT NULL,
        [currency_decimal_digits_snapshot] int NOT NULL,
        [time_zone_id_snapshot] nvarchar(100) NOT NULL,
        [subtotal_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [total_amount] decimal(19,4) NOT NULL,
        [notes] nvarchar(2000) NULL,
        [idempotency_key] nvarchar(160) NULL,
        [posted_at_utc] datetime2(6) NULL,
        [voided_at_utc] datetime2(6) NULL,
        [void_reason] nvarchar(1000) NULL,
        [posted_stock_transaction_id] uniqueidentifier NULL,
        [reversal_stock_transaction_id] uniqueidentifier NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_goods_receipts] PRIMARY KEY ([id]),
        CONSTRAINT [AK_goods_receipts_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [AK_goods_receipts_id_salon_id_purchase_order_id] UNIQUE ([id], [salon_id], [purchase_order_id]),
        CONSTRAINT [ck_goods_receipts_amounts] CHECK ([subtotal_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0),
        CONSTRAINT [ck_goods_receipts_currency_digits] CHECK ([currency_decimal_digits_snapshot] BETWEEN 0 AND 4),
        CONSTRAINT [ck_goods_receipts_draft_fields] CHECK ([status] <> 'DRAFT' OR ([receipt_number] IS NULL AND [posted_at_utc] IS NULL AND [posted_stock_transaction_id] IS NULL AND [voided_at_utc] IS NULL AND [reversal_stock_transaction_id] IS NULL)),
        CONSTRAINT [ck_goods_receipts_posted_fields] CHECK ([status] = 'DRAFT' OR ([receipt_number] IS NOT NULL AND LEN(LTRIM(RTRIM([receipt_number]))) > 0 AND [posted_at_utc] IS NOT NULL AND [posted_stock_transaction_id] IS NOT NULL)),
        CONSTRAINT [ck_goods_receipts_status] CHECK ([status] IN ('DRAFT','POSTED','VOIDED')),
        CONSTRAINT [ck_goods_receipts_void_fields] CHECK ([status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0 AND [reversal_stock_transaction_id] IS NOT NULL)),
        CONSTRAINT [FK_goods_receipts_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_goods_receipts_purchase_orders_purchase_order_id_salon_id_branch_id_supplier_id] FOREIGN KEY ([purchase_order_id], [salon_id], [branch_id], [supplier_id]) REFERENCES [purchase_orders] ([id], [salon_id], [branch_id], [supplier_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_goods_receipts_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_goods_receipts_stock_transactions_posted_stock_transaction_id_salon_id_branch_id] FOREIGN KEY ([posted_stock_transaction_id], [salon_id], [branch_id]) REFERENCES [stock_transactions] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_goods_receipts_stock_transactions_reversal_stock_transaction_id_salon_id_branch_id] FOREIGN KEY ([reversal_stock_transaction_id], [salon_id], [branch_id]) REFERENCES [stock_transactions] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_goods_receipts_suppliers_supplier_id_salon_id] FOREIGN KEY ([supplier_id], [salon_id]) REFERENCES [suppliers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [purchase_order_lines] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [purchase_order_id] uniqueidentifier NOT NULL,
        [product_id] uniqueidentifier NOT NULL,
        [product_code_snapshot] nvarchar(50) NOT NULL,
        [product_name_english_snapshot] nvarchar(160) NOT NULL,
        [product_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [unit_of_measure_snapshot] nvarchar(30) NOT NULL,
        [ordered_quantity] decimal(19,4) NOT NULL,
        [received_quantity] decimal(19,4) NOT NULL,
        [unit_cost_snapshot] decimal(19,4) NOT NULL,
        [discount_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [total_amount] decimal(19,4) NOT NULL,
        [display_order] int NOT NULL,
        [notes] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_purchase_order_lines] PRIMARY KEY ([id]),
        CONSTRAINT [AK_purchase_order_lines_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [AK_purchase_order_lines_id_salon_id_purchase_order_id_product_id] UNIQUE ([id], [salon_id], [purchase_order_id], [product_id]),
        CONSTRAINT [ck_purchase_order_lines_amounts] CHECK ([unit_cost_snapshot] >= 0 AND [discount_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0),
        CONSTRAINT [ck_purchase_order_lines_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_purchase_order_lines_quantities] CHECK ([ordered_quantity] > 0 AND [received_quantity] >= 0 AND [received_quantity] <= [ordered_quantity]),
        CONSTRAINT [FK_purchase_order_lines_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_purchase_order_lines_purchase_orders_purchase_order_id_salon_id] FOREIGN KEY ([purchase_order_id], [salon_id]) REFERENCES [purchase_orders] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [purchase_order_status_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [purchase_order_id] uniqueidentifier NOT NULL,
        [from_status] nvarchar(30) NULL,
        [to_status] nvarchar(30) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [changed_at_utc] datetime2(6) NOT NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [branch_id_snapshot] uniqueidentifier NOT NULL,
        [metadata_json] nvarchar(4000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_purchase_order_status_history] PRIMARY KEY ([id]),
        CONSTRAINT [ck_purchase_order_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')),
        CONSTRAINT [ck_purchase_order_history_to_status] CHECK ([to_status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')),
        CONSTRAINT [FK_purchase_order_status_history_purchase_orders_purchase_order_id_salon_id] FOREIGN KEY ([purchase_order_id], [salon_id]) REFERENCES [purchase_orders] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [goods_receipt_status_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [goods_receipt_id] uniqueidentifier NOT NULL,
        [from_status] nvarchar(30) NULL,
        [to_status] nvarchar(30) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [changed_at_utc] datetime2(6) NOT NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [branch_id_snapshot] uniqueidentifier NOT NULL,
        [metadata_json] nvarchar(4000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_goods_receipt_status_history] PRIMARY KEY ([id]),
        CONSTRAINT [ck_goods_receipt_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')),
        CONSTRAINT [ck_goods_receipt_history_to_status] CHECK ([to_status] IN ('DRAFT','POSTED','VOIDED')),
        CONSTRAINT [FK_goods_receipt_status_history_goods_receipts_goods_receipt_id_salon_id] FOREIGN KEY ([goods_receipt_id], [salon_id]) REFERENCES [goods_receipts] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE TABLE [goods_receipt_lines] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [goods_receipt_id] uniqueidentifier NOT NULL,
        [purchase_order_id] uniqueidentifier NOT NULL,
        [purchase_order_line_id] uniqueidentifier NOT NULL,
        [product_id] uniqueidentifier NOT NULL,
        [product_code_snapshot] nvarchar(50) NOT NULL,
        [product_name_english_snapshot] nvarchar(160) NOT NULL,
        [product_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [unit_of_measure_snapshot] nvarchar(30) NOT NULL,
        [accepted_quantity] decimal(19,4) NOT NULL,
        [rejected_quantity] decimal(19,4) NOT NULL,
        [unit_cost_snapshot] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [total_amount] decimal(19,4) NOT NULL,
        [display_order] int NOT NULL,
        [rejection_reason] nvarchar(1000) NULL,
        [notes] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_goods_receipt_lines] PRIMARY KEY ([id]),
        CONSTRAINT [AK_goods_receipt_lines_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_goods_receipt_lines_amounts] CHECK ([unit_cost_snapshot] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0),
        CONSTRAINT [ck_goods_receipt_lines_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_goods_receipt_lines_quantities] CHECK ([accepted_quantity] >= 0 AND [rejected_quantity] >= 0 AND ([accepted_quantity] + [rejected_quantity]) > 0),
        CONSTRAINT [ck_goods_receipt_lines_rejection_reason] CHECK ([rejected_quantity] = 0 OR ([rejection_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([rejection_reason]))) > 0)),
        CONSTRAINT [FK_goods_receipt_lines_goods_receipts_goods_receipt_id_salon_id_purchase_order_id] FOREIGN KEY ([goods_receipt_id], [salon_id], [purchase_order_id]) REFERENCES [goods_receipts] ([id], [salon_id], [purchase_order_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_goods_receipt_lines_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_goods_receipt_lines_purchase_order_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id] FOREIGN KEY ([purchase_order_line_id], [salon_id], [purchase_order_id], [product_id]) REFERENCES [purchase_order_lines] ([id], [salon_id], [purchase_order_id], [product_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [branch_stock_balances] ADD CONSTRAINT [ck_branch_stock_average_cost] CHECK ([average_cost] >= 0)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipt_lines_goods_receipt_id_salon_id_purchase_order_id] ON [goods_receipt_lines] ([goods_receipt_id], [salon_id], [purchase_order_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipt_lines_product_id_salon_id] ON [goods_receipt_lines] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipt_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id] ON [goods_receipt_lines] ([purchase_order_line_id], [salon_id], [purchase_order_id], [product_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_goods_receipt_lines_salon_id_goods_receipt_id_display_order] ON [goods_receipt_lines] ([salon_id], [goods_receipt_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_goods_receipt_lines_salon_id_goods_receipt_id_purchase_order_line_id] ON [goods_receipt_lines] ([salon_id], [goods_receipt_id], [purchase_order_line_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipt_status_history_goods_receipt_id_salon_id] ON [goods_receipt_status_history] ([goods_receipt_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipt_status_history_salon_id_goods_receipt_id_changed_at_utc] ON [goods_receipt_status_history] ([salon_id], [goods_receipt_id], [changed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipts_branch_id_salon_id] ON [goods_receipts] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipts_posted_stock_transaction_id_salon_id_branch_id] ON [goods_receipts] ([posted_stock_transaction_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipts_purchase_order_id_salon_id_branch_id_supplier_id] ON [goods_receipts] ([purchase_order_id], [salon_id], [branch_id], [supplier_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipts_reversal_stock_transaction_id_salon_id_branch_id] ON [goods_receipts] ([reversal_stock_transaction_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipts_salon_id_branch_id_local_receipt_date_status] ON [goods_receipts] ([salon_id], [branch_id], [local_receipt_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_goods_receipts_salon_id_idempotency_key] ON [goods_receipts] ([salon_id], [idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipts_salon_id_purchase_order_id_status] ON [goods_receipts] ([salon_id], [purchase_order_id], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_goods_receipts_salon_id_receipt_number] ON [goods_receipts] ([salon_id], [receipt_number]) WHERE [receipt_number] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_goods_receipts_salon_id_supplier_id_supplier_invoice_number] ON [goods_receipts] ([salon_id], [supplier_id], [supplier_invoice_number]) WHERE [supplier_invoice_number] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_goods_receipts_supplier_id_salon_id] ON [goods_receipts] ([supplier_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfer_lines_inventory_transfer_id_salon_id] ON [inventory_transfer_lines] ([inventory_transfer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfer_lines_product_id_salon_id] ON [inventory_transfer_lines] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_inventory_transfer_lines_salon_id_inventory_transfer_id_display_order] ON [inventory_transfer_lines] ([salon_id], [inventory_transfer_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_inventory_transfer_lines_salon_id_inventory_transfer_id_product_id] ON [inventory_transfer_lines] ([salon_id], [inventory_transfer_id], [product_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfer_status_history_inventory_transfer_id_salon_id] ON [inventory_transfer_status_history] ([inventory_transfer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfer_status_history_salon_id_inventory_transfer_id_changed_at_utc] ON [inventory_transfer_status_history] ([salon_id], [inventory_transfer_id], [changed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfers_destination_branch_id_salon_id] ON [inventory_transfers] ([destination_branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfers_inbound_stock_transaction_id_salon_id_destination_branch_id] ON [inventory_transfers] ([inbound_stock_transaction_id], [salon_id], [destination_branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfers_outbound_stock_transaction_id_salon_id_source_branch_id] ON [inventory_transfers] ([outbound_stock_transaction_id], [salon_id], [source_branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfers_salon_id_destination_branch_id_local_transfer_date_status] ON [inventory_transfers] ([salon_id], [destination_branch_id], [local_transfer_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_inventory_transfers_salon_id_idempotency_key] ON [inventory_transfers] ([salon_id], [idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfers_salon_id_source_branch_id_local_transfer_date_status] ON [inventory_transfers] ([salon_id], [source_branch_id], [local_transfer_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_inventory_transfers_salon_id_transfer_number] ON [inventory_transfers] ([salon_id], [transfer_number]) WHERE [transfer_number] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_inventory_transfers_source_branch_id_salon_id] ON [inventory_transfers] ([source_branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_order_lines_product_id_salon_id] ON [purchase_order_lines] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_order_lines_purchase_order_id_salon_id] ON [purchase_order_lines] ([purchase_order_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_purchase_order_lines_salon_id_purchase_order_id_display_order] ON [purchase_order_lines] ([salon_id], [purchase_order_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_purchase_order_lines_salon_id_purchase_order_id_product_id] ON [purchase_order_lines] ([salon_id], [purchase_order_id], [product_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_order_status_history_purchase_order_id_salon_id] ON [purchase_order_status_history] ([purchase_order_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_order_status_history_salon_id_purchase_order_id_changed_at_utc] ON [purchase_order_status_history] ([salon_id], [purchase_order_id], [changed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_orders_branch_id_salon_id] ON [purchase_orders] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_orders_salon_id_branch_id_local_order_date_status] ON [purchase_orders] ([salon_id], [branch_id], [local_order_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_purchase_orders_salon_id_purchase_order_number] ON [purchase_orders] ([salon_id], [purchase_order_number]) WHERE [purchase_order_number] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_orders_salon_id_supplier_id_local_order_date] ON [purchase_orders] ([salon_id], [supplier_id], [local_order_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_purchase_orders_supplier_id_salon_id] ON [purchase_orders] ([supplier_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_stock_movements_branch_id_salon_id] ON [stock_movements] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_stock_movements_product_id_salon_id] ON [stock_movements] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_stock_movements_salon_id_branch_id_product_id_occurred_at_utc] ON [stock_movements] ([salon_id], [branch_id], [product_id], [occurred_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_stock_movements_salon_id_stock_transaction_id_product_id] ON [stock_movements] ([salon_id], [stock_transaction_id], [product_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_stock_movements_stock_transaction_id_salon_id_branch_id] ON [stock_movements] ([stock_transaction_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_stock_transactions_branch_id_salon_id] ON [stock_transactions] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_stock_transactions_reverses_transaction_id_salon_id_branch_id] ON [stock_transactions] ([reverses_transaction_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_stock_transactions_salon_id_branch_id_local_business_date_transaction_type] ON [stock_transactions] ([salon_id], [branch_id], [local_business_date], [transaction_type]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_stock_transactions_salon_id_idempotency_key] ON [stock_transactions] ([salon_id], [idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_stock_transactions_salon_id_reverses_transaction_id] ON [stock_transactions] ([salon_id], [reverses_transaction_id]) WHERE [reverses_transaction_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_stock_transactions_salon_id_transaction_number] ON [stock_transactions] ([salon_id], [transaction_number]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_stock_transactions_salon_id_transaction_type_source_reference_type_source_reference_id] ON [stock_transactions] ([salon_id], [transaction_type], [source_reference_type], [source_reference_id]) WHERE [source_reference_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_suppliers_is_active_deleted_at_utc] ON [suppliers] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_suppliers_salon_id_code] ON [suppliers] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_suppliers_salon_id_email_normalized] ON [suppliers] ([salon_id], [email_normalized]) WHERE [email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_suppliers_salon_id_mobile_normalized] ON [suppliers] ([salon_id], [mobile_normalized]) WHERE [mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    CREATE INDEX [IX_suppliers_salon_id_name_english] ON [suppliers] ([salon_id], [name_english]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_suppliers_salon_id_tax_registration_number] ON [suppliers] ([salon_id], [tax_registration_number]) WHERE [tax_registration_number] IS NOT NULL AND [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260718092651_Phase4InventoryPurchaseFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260718092651_Phase4InventoryPurchaseFoundation', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] DROP CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] DROP CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] DROP CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    DROP INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id] ON [membership_subscriptions];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    DROP INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id] ON [loyalty_transactions];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    DROP INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id] ON [loyalty_transactions];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] ADD [purchase_invoice_id] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] ADD [purchase_invoice_line_id] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] ADD [purchase_invoice_line_type] nvarchar(30) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD [invoice_id] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD [invoice_line_id] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD [sales_return_id] uniqueidentifier NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [tax_schemes] ADD CONSTRAINT [AK_tax_schemes_id_salon_id] UNIQUE ([id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [tax_components] ADD CONSTRAINT [AK_tax_components_id_tax_scheme_id] UNIQUE ([id], [tax_scheme_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [service_package_items] ADD CONSTRAINT [AK_service_package_items_id_salon_id] UNIQUE ([id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [service_package_items] ADD CONSTRAINT [AK_service_package_items_id_salon_id_service_package_id] UNIQUE ([id], [salon_id], [service_package_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [service_package_items] ADD CONSTRAINT [AK_service_package_items_id_salon_id_service_package_id_service_id] UNIQUE ([id], [salon_id], [service_package_id], [service_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [salon_payment_methods] ADD CONSTRAINT [AK_salon_payment_methods_id_salon_id_payment_method_id] UNIQUE ([id], [salon_id], [payment_method_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [AK_membership_subscriptions_id_salon_id_customer_id_membership_plan_id] UNIQUE ([id], [salon_id], [customer_id], [membership_plan_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [AK_loyalty_transactions_id_salon_id_loyalty_account_id_customer_id] UNIQUE ([id], [salon_id], [loyalty_account_id], [customer_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_accounts] ADD CONSTRAINT [AK_loyalty_accounts_id_salon_id_customer_id] UNIQUE ([id], [salon_id], [customer_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [appointments] ADD CONSTRAINT [AK_appointments_id_salon_id_branch_id] UNIQUE ([id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [appointment_services] ADD CONSTRAINT [AK_appointment_services_id_salon_id_appointment_id_service_id] UNIQUE ([id], [salon_id], [appointment_id], [service_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [salon_invoices] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [appointment_id] uniqueidentifier NULL,
        [customer_id] uniqueidentifier NULL,
        [invoice_number] nvarchar(60) NULL,
        [source] nvarchar(30) NOT NULL,
        [completion_idempotency_key] nvarchar(160) NULL,
        [completion_request_hash] nvarchar(64) NULL,
        [country_code_snapshot] nvarchar(2) NOT NULL,
        [currency_code_snapshot] nvarchar(3) NOT NULL,
        [currency_decimal_digits_snapshot] int NOT NULL,
        [time_zone_id_snapshot] nvarchar(100) NOT NULL,
        [customer_code_snapshot] nvarchar(50) NULL,
        [customer_name_snapshot] nvarchar(200) NULL,
        [customer_mobile_snapshot] nvarchar(30) NULL,
        [guest_name] nvarchar(160) NULL,
        [guest_mobile_normalized] nvarchar(30) NULL,
        [local_business_date] date NOT NULL,
        [commercial_status] nvarchar(30) NOT NULL,
        [settlement_status] nvarchar(30) NOT NULL,
        [gross_amount] decimal(19,4) NOT NULL,
        [line_adjustment_amount] decimal(19,4) NOT NULL,
        [invoice_adjustment_amount] decimal(19,4) NOT NULL,
        [taxable_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [rounding_amount] decimal(19,4) NOT NULL,
        [grand_total_amount] decimal(19,4) NOT NULL,
        [paid_amount] decimal(19,4) NOT NULL,
        [refunded_amount] decimal(19,4) NOT NULL,
        [balance_due_amount] decimal(19,4) NOT NULL,
        [notes] nvarchar(2000) NULL,
        [posted_at_utc] datetime2(6) NULL,
        [voided_at_utc] datetime2(6) NULL,
        [void_reason] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_salon_invoices] PRIMARY KEY ([id]),
        CONSTRAINT [AK_salon_invoices_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [AK_salon_invoices_id_salon_id_branch_id] UNIQUE ([id], [salon_id], [branch_id]),
        CONSTRAINT [ck_salon_invoices_adjustment_limits] CHECK ([line_adjustment_amount] + [invoice_adjustment_amount] <= [gross_amount]),
        CONSTRAINT [ck_salon_invoices_commercial_status] CHECK ([commercial_status] IN ('DRAFT','POSTED','VOIDED')),
        CONSTRAINT [ck_salon_invoices_completion_idempotency] CHECK (([completion_idempotency_key] IS NULL AND [completion_request_hash] IS NULL) OR ([completion_idempotency_key] IS NOT NULL AND [completion_request_hash] IS NOT NULL)),
        CONSTRAINT [ck_salon_invoices_currency_digits] CHECK ([currency_decimal_digits_snapshot] BETWEEN 0 AND 4),
        CONSTRAINT [ck_salon_invoices_customer_snapshots] CHECK ([customer_id] IS NULL OR ([customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL)),
        CONSTRAINT [ck_salon_invoices_draft_state] CHECK ([commercial_status] <> 'DRAFT' OR ([invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0 AND [settlement_status] = 'UNPAID')),
        CONSTRAINT [ck_salon_invoices_identity] CHECK ([commercial_status] = 'DRAFT' OR [customer_id] IS NOT NULL OR ([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)),
        CONSTRAINT [ck_salon_invoices_payment_totals] CHECK ([refunded_amount] <= [paid_amount] AND [balance_due_amount] = [grand_total_amount] - [paid_amount]),
        CONSTRAINT [ck_salon_invoices_posted_state] CHECK ([commercial_status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [balance_due_amount] = 0)),
        CONSTRAINT [ck_salon_invoices_settlement_status] CHECK ([settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')),
        CONSTRAINT [ck_salon_invoices_settlement_totals] CHECK (([settlement_status] = 'UNPAID' AND [commercial_status] = 'DRAFT' AND [paid_amount] = 0 AND [refunded_amount] = 0) OR ([settlement_status] = 'PAID' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = 0) OR ([settlement_status] = 'PARTIALLY_REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR ([settlement_status] = 'REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = [paid_amount])),
        CONSTRAINT [ck_salon_invoices_source] CHECK ([source] IN ('POS','APPOINTMENT')),
        CONSTRAINT [ck_salon_invoices_totals_nonnegative] CHECK ([gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [balance_due_amount] >= 0),
        CONSTRAINT [ck_salon_invoices_void_state] CHECK (([commercial_status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL) OR ([commercial_status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)),
        CONSTRAINT [ck_salon_invoices_zero_total] CHECK ([grand_total_amount] <> 0 OR ([paid_amount] = 0 AND ([commercial_status] = 'DRAFT' OR [settlement_status] = 'PAID'))),
        CONSTRAINT [FK_salon_invoices_appointments_appointment_id_salon_id_branch_id] FOREIGN KEY ([appointment_id], [salon_id], [branch_id]) REFERENCES [appointments] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_salon_invoices_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_salon_invoices_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_salon_invoices_salons_salon_id] FOREIGN KEY ([salon_id]) REFERENCES [salons] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_lines] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [line_type] nvarchar(30) NOT NULL,
        [service_id] uniqueidentifier NULL,
        [product_id] uniqueidentifier NULL,
        [membership_plan_id] uniqueidentifier NULL,
        [service_package_id] uniqueidentifier NULL,
        [appointment_service_id] uniqueidentifier NULL,
        [item_code_snapshot] nvarchar(50) NOT NULL,
        [item_name_english_snapshot] nvarchar(200) NOT NULL,
        [item_name_arabic_snapshot] nvarchar(200) NOT NULL,
        [unit_of_measure_snapshot] nvarchar(30) NULL,
        [quantity] decimal(19,4) NOT NULL,
        [catalog_unit_price_snapshot] decimal(19,4) NOT NULL,
        [charged_unit_price_snapshot] decimal(19,4) NOT NULL,
        [price_override_reason] nvarchar(1000) NULL,
        [product_unit_cost_snapshot] decimal(19,4) NULL,
        [product_total_cost_snapshot] decimal(19,4) NULL,
        [gross_amount] decimal(19,4) NOT NULL,
        [line_adjustment_amount] decimal(19,4) NOT NULL,
        [allocated_invoice_adjustment_amount] decimal(19,4) NOT NULL,
        [discounted_amount] decimal(19,4) NOT NULL,
        [taxable_base_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [line_total_amount] decimal(19,4) NOT NULL,
        [prices_include_tax_snapshot] bit NOT NULL,
        [display_order] int NOT NULL,
        [item_reference_id] uniqueidentifier NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_invoice_lines] PRIMARY KEY ([id]),
        CONSTRAINT [AK_invoice_lines_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [AK_invoice_lines_id_salon_id_invoice_id] UNIQUE ([id], [salon_id], [invoice_id]),
        CONSTRAINT [AK_invoice_lines_id_salon_id_invoice_id_line_type_item_reference_id] UNIQUE ([id], [salon_id], [invoice_id], [line_type], [item_reference_id]),
        CONSTRAINT [ck_invoice_lines_appointment_service] CHECK ([appointment_service_id] IS NULL OR [line_type] = 'SERVICE'),
        CONSTRAINT [ck_invoice_lines_catalog_reference] CHECK (([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL)),
        CONSTRAINT [ck_invoice_lines_cost_snapshots] CHECK (([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL AND [product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] = [quantity] * [product_unit_cost_snapshot]) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)),
        CONSTRAINT [ck_invoice_lines_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_invoice_lines_formulas] CHECK ([gross_amount] = [quantity] * [charged_unit_price_snapshot] AND [discounted_amount] = [gross_amount] - [line_adjustment_amount] - [allocated_invoice_adjustment_amount] AND (([prices_include_tax_snapshot] = 1 AND [line_total_amount] = [discounted_amount] AND [taxable_base_amount] = [discounted_amount] - [tax_amount]) OR ([prices_include_tax_snapshot] = 0 AND [taxable_base_amount] = [discounted_amount] AND [line_total_amount] = [discounted_amount] + [tax_amount]))),
        CONSTRAINT [ck_invoice_lines_money] CHECK ([catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0),
        CONSTRAINT [ck_invoice_lines_price_override_reason] CHECK ([catalog_unit_price_snapshot] = [charged_unit_price_snapshot] OR ([price_override_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([price_override_reason]))) > 0)),
        CONSTRAINT [ck_invoice_lines_quantity] CHECK ([quantity] > 0 AND ([line_type] NOT IN ('MEMBERSHIP','PACKAGE') OR [quantity] = 1)),
        CONSTRAINT [ck_invoice_lines_type] CHECK ([line_type] IN ('SERVICE','PRODUCT','MEMBERSHIP','PACKAGE')),
        CONSTRAINT [FK_invoice_lines_appointment_services_appointment_service_id_salon_id] FOREIGN KEY ([appointment_service_id], [salon_id]) REFERENCES [appointment_services] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_lines_membership_plans_membership_plan_id_salon_id] FOREIGN KEY ([membership_plan_id], [salon_id]) REFERENCES [membership_plans] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_lines_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_lines_salon_invoices_invoice_id_salon_id] FOREIGN KEY ([invoice_id], [salon_id]) REFERENCES [salon_invoices] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_lines_service_packages_service_package_id_salon_id] FOREIGN KEY ([service_package_id], [salon_id]) REFERENCES [service_packages] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_lines_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_status_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [event_type] nvarchar(20) NOT NULL,
        [from_commercial_status] nvarchar(30) NULL,
        [to_commercial_status] nvarchar(30) NULL,
        [from_settlement_status] nvarchar(30) NULL,
        [to_settlement_status] nvarchar(30) NULL,
        [reason] nvarchar(1000) NULL,
        [changed_at_utc] datetime2(6) NOT NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [metadata_json] nvarchar(4000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_invoice_status_history] PRIMARY KEY ([id]),
        CONSTRAINT [ck_invoice_status_history_commercial_status] CHECK (([from_commercial_status] IS NULL OR [from_commercial_status] IN ('DRAFT','POSTED','VOIDED')) AND ([to_commercial_status] IS NULL OR [to_commercial_status] IN ('DRAFT','POSTED','VOIDED'))),
        CONSTRAINT [ck_invoice_status_history_dimension] CHECK (([event_type] = 'COMMERCIAL' AND [to_commercial_status] IS NOT NULL AND [from_settlement_status] IS NULL AND [to_settlement_status] IS NULL) OR ([event_type] = 'SETTLEMENT' AND [to_settlement_status] IS NOT NULL AND [from_commercial_status] IS NULL AND [to_commercial_status] IS NULL)),
        CONSTRAINT [ck_invoice_status_history_event_type] CHECK ([event_type] IN ('COMMERCIAL','SETTLEMENT')),
        CONSTRAINT [ck_invoice_status_history_settlement_status] CHECK (([from_settlement_status] IS NULL OR [from_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND ([to_settlement_status] IS NULL OR [to_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'))),
        CONSTRAINT [FK_invoice_status_history_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY ([invoice_id], [salon_id], [branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [sales_returns] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [return_number] nvarchar(60) NOT NULL,
        [local_business_date] date NOT NULL,
        [country_code_snapshot] nvarchar(2) NOT NULL,
        [currency_code_snapshot] nvarchar(3) NOT NULL,
        [currency_decimal_digits_snapshot] int NOT NULL,
        [time_zone_id_snapshot] nvarchar(100) NOT NULL,
        [status] nvarchar(20) NOT NULL,
        [gross_amount] decimal(19,4) NOT NULL,
        [adjustment_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [return_total_amount] decimal(19,4) NOT NULL,
        [reason] nvarchar(1000) NOT NULL,
        [idempotency_key] nvarchar(160) NULL,
        [request_hash] nvarchar(64) NULL,
        [posted_at_utc] datetime2(6) NULL,
        [voided_at_utc] datetime2(6) NULL,
        [void_reason] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_sales_returns] PRIMARY KEY ([id]),
        CONSTRAINT [AK_sales_returns_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [AK_sales_returns_id_salon_id_branch_id] UNIQUE ([id], [salon_id], [branch_id]),
        CONSTRAINT [AK_sales_returns_id_salon_id_branch_id_invoice_id] UNIQUE ([id], [salon_id], [branch_id], [invoice_id]),
        CONSTRAINT [ck_sales_returns_amounts] CHECK ([gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]),
        CONSTRAINT [ck_sales_returns_currency_digits] CHECK ([currency_decimal_digits_snapshot] BETWEEN 0 AND 4),
        CONSTRAINT [ck_sales_returns_idempotency] CHECK (([idempotency_key] IS NULL AND [request_hash] IS NULL) OR ([idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL)),
        CONSTRAINT [ck_sales_returns_posted_state] CHECK ([status] <> 'POSTED' OR [posted_at_utc] IS NOT NULL),
        CONSTRAINT [ck_sales_returns_status] CHECK ([status] IN ('DRAFT','POSTED','VOIDED')),
        CONSTRAINT [ck_sales_returns_void_state] CHECK (([status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [posted_at_utc] IS NULL) OR ([status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)),
        CONSTRAINT [FK_sales_returns_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY ([invoice_id], [salon_id], [branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [customer_packages] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [service_package_id] uniqueidentifier NOT NULL,
        [purchase_branch_id] uniqueidentifier NOT NULL,
        [purchase_invoice_id] uniqueidentifier NOT NULL,
        [purchase_invoice_line_id] uniqueidentifier NOT NULL,
        [package_code_snapshot] nvarchar(50) NOT NULL,
        [package_name_english_snapshot] nvarchar(160) NOT NULL,
        [package_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [package_price_snapshot] decimal(19,4) NOT NULL,
        [purchased_price] decimal(19,4) NOT NULL,
        [validity_days_snapshot] int NOT NULL,
        [purchase_date] date NOT NULL,
        [start_date] date NOT NULL,
        [expiry_date] date NOT NULL,
        [status] nvarchar(20) NOT NULL,
        [cancelled_at_utc] datetime2(6) NULL,
        [cancellation_reason] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_packages] PRIMARY KEY ([id]),
        CONSTRAINT [AK_customer_packages_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_customer_packages_cancellation] CHECK (([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL) OR ([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL)),
        CONSTRAINT [ck_customer_packages_prices] CHECK ([package_price_snapshot] >= 0 AND [purchased_price] >= 0),
        CONSTRAINT [ck_customer_packages_status] CHECK ([status] IN ('ACTIVE','CONSUMED','EXPIRED','CANCELLED')),
        CONSTRAINT [ck_customer_packages_validity] CHECK ([validity_days_snapshot] BETWEEN 1 AND 3650 AND [purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]),
        CONSTRAINT [FK_customer_packages_branches_purchase_branch_id_salon_id] FOREIGN KEY ([purchase_branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_packages_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_packages_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id] FOREIGN KEY ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_packages_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id] FOREIGN KEY ([purchase_invoice_id], [salon_id], [purchase_branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_packages_service_packages_service_package_id_salon_id] FOREIGN KEY ([service_package_id], [salon_id]) REFERENCES [service_packages] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_line_employees] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [invoice_line_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [employee_code_snapshot] nvarchar(50) NOT NULL,
        [employee_name_english_snapshot] nvarchar(160) NOT NULL,
        [employee_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [is_primary] bit NOT NULL,
        [contribution_method] nvarchar(30) NOT NULL,
        [contribution_value] decimal(9,4) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_invoice_line_employees] PRIMARY KEY ([id]),
        CONSTRAINT [ck_invoice_line_employees_contribution_method] CHECK ([contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')),
        CONSTRAINT [ck_invoice_line_employees_contribution_value] CHECK (([contribution_method] = 'PERCENTAGE' AND [contribution_value] BETWEEN 0 AND 100) OR ([contribution_method] <> 'PERCENTAGE' AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100))),
        CONSTRAINT [FK_invoice_line_employees_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_line_employees_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_line_tax_components] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [invoice_line_id] uniqueidentifier NOT NULL,
        [source_tax_scheme_id] uniqueidentifier NULL,
        [source_tax_component_id] uniqueidentifier NULL,
        [component_code_snapshot] nvarchar(50) NOT NULL,
        [component_name_english_snapshot] nvarchar(160) NOT NULL,
        [component_name_arabic_snapshot] nvarchar(160) NOT NULL,
        [prices_include_tax_snapshot] bit NOT NULL,
        [tax_rate_percentage] decimal(7,4) NOT NULL,
        [taxable_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [calculation_order] int NOT NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_invoice_line_tax_components] PRIMARY KEY ([id]),
        CONSTRAINT [ck_invoice_line_tax_components_amounts] CHECK ([taxable_amount] >= 0 AND [tax_amount] >= 0),
        CONSTRAINT [ck_invoice_line_tax_components_order] CHECK ([calculation_order] BETWEEN 0 AND 9999 AND [display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_invoice_line_tax_components_rate] CHECK ([tax_rate_percentage] BETWEEN 0 AND 100),
        CONSTRAINT [ck_invoice_line_tax_components_source] CHECK (([source_tax_scheme_id] IS NULL AND [source_tax_component_id] IS NULL) OR ([source_tax_scheme_id] IS NOT NULL AND [source_tax_component_id] IS NOT NULL)),
        CONSTRAINT [FK_invoice_line_tax_components_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_line_tax_components_tax_components_source_tax_component_id_source_tax_scheme_id] FOREIGN KEY ([source_tax_component_id], [source_tax_scheme_id]) REFERENCES [tax_components] ([id], [tax_scheme_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_line_tax_components_tax_schemes_source_tax_scheme_id_salon_id] FOREIGN KEY ([source_tax_scheme_id], [salon_id]) REFERENCES [tax_schemes] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_payments] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [sales_return_id] uniqueidentifier NULL,
        [parent_payment_id] uniqueidentifier NULL,
        [payment_number] nvarchar(60) NOT NULL,
        [salon_payment_method_id] uniqueidentifier NOT NULL,
        [payment_method_id] uniqueidentifier NOT NULL,
        [method_code_snapshot] nvarchar(30) NOT NULL,
        [method_name_snapshot] nvarchar(120) NOT NULL,
        [provider_code_snapshot] nvarchar(80) NULL,
        [direction] nvarchar(20) NOT NULL,
        [status] nvarchar(20) NOT NULL,
        [amount] decimal(19,4) NOT NULL,
        [cash_tendered_amount] decimal(19,4) NULL,
        [cash_change_returned_amount] decimal(19,4) NULL,
        [currency_code_snapshot] nvarchar(3) NOT NULL,
        [currency_decimal_digits_snapshot] int NOT NULL,
        [external_reference] nvarchar(160) NULL,
        [provider_transaction_id] nvarchar(160) NULL,
        [masked_display_value] nvarchar(160) NULL,
        [idempotency_key] nvarchar(160) NOT NULL,
        [request_hash] nvarchar(64) NOT NULL,
        [initiated_at_utc] datetime2(6) NOT NULL,
        [succeeded_at_utc] datetime2(6) NULL,
        [failed_at_utc] datetime2(6) NULL,
        [cancelled_at_utc] datetime2(6) NULL,
        [reason] nvarchar(1000) NULL,
        [failure_reason] nvarchar(1000) NULL,
        [metadata_json] nvarchar(max) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_invoice_payments] PRIMARY KEY ([id]),
        CONSTRAINT [AK_invoice_payments_id_salon_id_branch_id_invoice_id] UNIQUE ([id], [salon_id], [branch_id], [invoice_id]),
        CONSTRAINT [ck_invoice_payments_amount] CHECK ([amount] > 0),
        CONSTRAINT [ck_invoice_payments_cash] CHECK (([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR (NOT ([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL)),
        CONSTRAINT [ck_invoice_payments_cash_status] CHECK ([method_code_snapshot] <> 'CASH' OR [status] = 'SUCCEEDED'),
        CONSTRAINT [ck_invoice_payments_currency_digits] CHECK ([currency_decimal_digits_snapshot] BETWEEN 0 AND 4),
        CONSTRAINT [ck_invoice_payments_direction] CHECK ([direction] IN ('PAYMENT','REFUND')),
        CONSTRAINT [ck_invoice_payments_method_code] CHECK ([method_code_snapshot] IN ('CASH','CARD','UPI','WAMD')),
        CONSTRAINT [ck_invoice_payments_relationship] CHECK (([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL)),
        CONSTRAINT [ck_invoice_payments_status] CHECK ([status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')),
        CONSTRAINT [ck_invoice_payments_status_timestamps] CHECK (([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL)),
        CONSTRAINT [FK_invoice_payments_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([parent_payment_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [invoice_payments] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_payments_payment_method_catalog_payment_method_id] FOREIGN KEY ([payment_method_id]) REFERENCES [payment_method_catalog] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_payments_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([sales_return_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [sales_returns] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_payments_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY ([invoice_id], [salon_id], [branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_payments_salon_payment_methods_salon_payment_method_id_salon_id_payment_method_id] FOREIGN KEY ([salon_payment_method_id], [salon_id], [payment_method_id]) REFERENCES [salon_payment_methods] ([id], [salon_id], [payment_method_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [sales_return_lines] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [sales_return_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [invoice_line_id] uniqueidentifier NOT NULL,
        [returned_quantity] decimal(19,4) NOT NULL,
        [gross_amount] decimal(19,4) NOT NULL,
        [adjustment_amount] decimal(19,4) NOT NULL,
        [tax_amount] decimal(19,4) NOT NULL,
        [return_total_amount] decimal(19,4) NOT NULL,
        [restock_quantity] decimal(19,4) NOT NULL,
        [disposition] nvarchar(30) NOT NULL,
        [reason] nvarchar(1000) NOT NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_sales_return_lines] PRIMARY KEY ([id]),
        CONSTRAINT [ck_sales_return_lines_amounts] CHECK ([gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]),
        CONSTRAINT [ck_sales_return_lines_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_sales_return_lines_disposition] CHECK ([disposition] IN ('RESTOCK','DAMAGED','NO_STOCK_EFFECT')),
        CONSTRAINT [ck_sales_return_lines_quantity] CHECK ([returned_quantity] > 0 AND [restock_quantity] BETWEEN 0 AND [returned_quantity]),
        CONSTRAINT [ck_sales_return_lines_restock] CHECK ([disposition] = 'RESTOCK' OR [restock_quantity] = 0),
        CONSTRAINT [FK_sales_return_lines_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_sales_return_lines_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([sales_return_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [sales_returns] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [sales_return_status_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [sales_return_id] uniqueidentifier NOT NULL,
        [from_status] nvarchar(20) NULL,
        [to_status] nvarchar(20) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [changed_at_utc] datetime2(6) NOT NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [metadata_json] nvarchar(4000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_sales_return_status_history] PRIMARY KEY ([id]),
        CONSTRAINT [ck_sales_return_status_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')),
        CONSTRAINT [ck_sales_return_status_history_to_status] CHECK ([to_status] IN ('DRAFT','POSTED','VOIDED')),
        CONSTRAINT [FK_sales_return_status_history_sales_returns_sales_return_id_salon_id_branch_id] FOREIGN KEY ([sales_return_id], [salon_id], [branch_id]) REFERENCES [sales_returns] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [customer_package_balances] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_package_id] uniqueidentifier NOT NULL,
        [service_package_item_id] uniqueidentifier NOT NULL,
        [service_id] uniqueidentifier NOT NULL,
        [allowed_quantity_snapshot] decimal(19,4) NOT NULL,
        [consumed_quantity] decimal(19,4) NOT NULL,
        [expired_quantity] decimal(19,4) NOT NULL,
        [cancelled_quantity] decimal(19,4) NOT NULL,
        [remaining_quantity] decimal(19,4) NOT NULL,
        [last_transaction_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_package_balances] PRIMARY KEY ([id]),
        CONSTRAINT [AK_customer_package_balances_id_salon_id_customer_package_id] UNIQUE ([id], [salon_id], [customer_package_id]),
        CONSTRAINT [ck_customer_package_balances] CHECK ([allowed_quantity_snapshot] >= 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND [cancelled_quantity] >= 0 AND [remaining_quantity] >= 0 AND [allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]),
        CONSTRAINT [FK_customer_package_balances_customer_packages_customer_package_id_salon_id] FOREIGN KEY ([customer_package_id], [salon_id]) REFERENCES [customer_packages] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_balances_service_package_items_service_package_item_id_salon_id] FOREIGN KEY ([service_package_item_id], [salon_id]) REFERENCES [service_package_items] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_balances_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_adjustments] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [invoice_line_id] uniqueidentifier NULL,
        [scope] nvarchar(20) NOT NULL,
        [adjustment_type] nvarchar(40) NOT NULL,
        [calculation_method] nvarchar(20) NOT NULL,
        [requested_value] decimal(19,4) NOT NULL,
        [calculated_amount] decimal(19,4) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [source_membership_subscription_id] uniqueidentifier NULL,
        [source_loyalty_transaction_id] uniqueidentifier NULL,
        [source_customer_package_id] uniqueidentifier NULL,
        [loyalty_points_snapshot] bigint NULL,
        [loyalty_conversion_rate_snapshot] decimal(19,4) NULL,
        [package_covered_quantity_snapshot] decimal(19,4) NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_invoice_adjustments] PRIMARY KEY ([id]),
        CONSTRAINT [AK_invoice_adjustments_id_salon_id_invoice_id] UNIQUE ([id], [salon_id], [invoice_id]),
        CONSTRAINT [ck_invoice_adjustments_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [ck_invoice_adjustments_method] CHECK ([calculation_method] IN ('AMOUNT','PERCENTAGE')),
        CONSTRAINT [ck_invoice_adjustments_scope] CHECK (([scope] = 'LINE' AND [invoice_line_id] IS NOT NULL) OR ([scope] = 'INVOICE' AND [invoice_line_id] IS NULL)),
        CONSTRAINT [ck_invoice_adjustments_source] CHECK (([adjustment_type] = 'MANUAL_DISCOUNT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [source_membership_subscription_id] IS NOT NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'LOYALTY_REDEMPTION' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NOT NULL AND [source_customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot] > 0) OR ([adjustment_type] = 'PACKAGE_CREDIT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NOT NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot] > 0)),
        CONSTRAINT [ck_invoice_adjustments_type] CHECK ([adjustment_type] IN ('MANUAL_DISCOUNT','MEMBERSHIP_DISCOUNT','LOYALTY_REDEMPTION','PACKAGE_CREDIT')),
        CONSTRAINT [ck_invoice_adjustments_values] CHECK ([requested_value] >= 0 AND [calculated_amount] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100)),
        CONSTRAINT [FK_invoice_adjustments_customer_packages_source_customer_package_id_salon_id] FOREIGN KEY ([source_customer_package_id], [salon_id]) REFERENCES [customer_packages] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_adjustments_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_adjustments_loyalty_transactions_source_loyalty_transaction_id_salon_id] FOREIGN KEY ([source_loyalty_transaction_id], [salon_id]) REFERENCES [loyalty_transactions] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_adjustments_membership_subscriptions_source_membership_subscription_id_salon_id] FOREIGN KEY ([source_membership_subscription_id], [salon_id]) REFERENCES [membership_subscriptions] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_adjustments_salon_invoices_invoice_id_salon_id] FOREIGN KEY ([invoice_id], [salon_id]) REFERENCES [salon_invoices] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_payment_status_history] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [invoice_payment_id] uniqueidentifier NOT NULL,
        [from_status] nvarchar(20) NULL,
        [to_status] nvarchar(20) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [changed_at_utc] datetime2(6) NOT NULL,
        [changed_by_user_id] uniqueidentifier NULL,
        [metadata_json] nvarchar(4000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        CONSTRAINT [PK_invoice_payment_status_history] PRIMARY KEY ([id]),
        CONSTRAINT [ck_invoice_payment_status_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')),
        CONSTRAINT [ck_invoice_payment_status_history_to_status] CHECK ([to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')),
        CONSTRAINT [FK_invoice_payment_status_history_invoice_payments_invoice_payment_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([invoice_payment_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [invoice_payments] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [customer_package_usage_transactions] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_package_id] uniqueidentifier NOT NULL,
        [customer_package_balance_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [service_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NULL,
        [invoice_line_id] uniqueidentifier NULL,
        [sales_return_id] uniqueidentifier NULL,
        [reverses_transaction_id] uniqueidentifier NULL,
        [transaction_type] nvarchar(20) NOT NULL,
        [quantity_delta] decimal(19,4) NOT NULL,
        [balance_before] decimal(19,4) NOT NULL,
        [balance_after] decimal(19,4) NOT NULL,
        [idempotency_key] nvarchar(160) NOT NULL,
        [request_hash] nvarchar(64) NOT NULL,
        [occurred_at_utc] datetime2(6) NOT NULL,
        [reason] nvarchar(1000) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_package_usage_transactions] PRIMARY KEY ([id]),
        CONSTRAINT [AK_customer_package_usage_transactions_id_salon_id_customer_package_id] UNIQUE ([id], [salon_id], [customer_package_id]),
        CONSTRAINT [ck_customer_package_usage_balance] CHECK ([balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta] AND [quantity_delta] <> 0),
        CONSTRAINT [ck_customer_package_usage_delta] CHECK (([transaction_type] IN ('OPENING','REVERSAL') AND [quantity_delta] > 0) OR ([transaction_type] IN ('CONSUME','EXPIRE','CANCEL') AND [quantity_delta] < 0)),
        CONSTRAINT [ck_customer_package_usage_invoice_reference] CHECK ([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL),
        CONSTRAINT [ck_customer_package_usage_return_reference] CHECK ([sales_return_id] IS NULL OR [invoice_id] IS NOT NULL),
        CONSTRAINT [ck_customer_package_usage_reversal] CHECK (([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR ([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)),
        CONSTRAINT [ck_customer_package_usage_type] CHECK ([transaction_type] IN ('OPENING','CONSUME','REVERSAL','EXPIRE','CANCEL')),
        CONSTRAINT [FK_customer_package_usage_transactions_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id] FOREIGN KEY ([customer_package_balance_id], [salon_id], [customer_package_id]) REFERENCES [customer_package_balances] ([id], [salon_id], [customer_package_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id] FOREIGN KEY ([reverses_transaction_id], [salon_id], [customer_package_id]) REFERENCES [customer_package_usage_transactions] ([id], [salon_id], [customer_package_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id] FOREIGN KEY ([customer_package_id], [salon_id]) REFERENCES [customer_packages] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([sales_return_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [sales_returns] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY ([invoice_id], [salon_id], [branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_package_usage_transactions_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE TABLE [invoice_adjustment_allocations] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [invoice_adjustment_id] uniqueidentifier NOT NULL,
        [invoice_line_id] uniqueidentifier NOT NULL,
        [allocated_amount] decimal(19,4) NOT NULL,
        [display_order] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_invoice_adjustment_allocations] PRIMARY KEY ([id]),
        CONSTRAINT [ck_invoice_adjustment_allocations_amount] CHECK ([allocated_amount] >= 0),
        CONSTRAINT [ck_invoice_adjustment_allocations_display_order] CHECK ([display_order] BETWEEN 0 AND 9999),
        CONSTRAINT [FK_invoice_adjustment_allocations_invoice_adjustments_invoice_adjustment_id_salon_id_invoice_id] FOREIGN KEY ([invoice_adjustment_id], [salon_id], [invoice_id]) REFERENCES [invoice_adjustments] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_invoice_adjustment_allocations_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_purchase_invoice_id_salon_id_purchase_branch_id] ON [membership_subscriptions] ([purchase_invoice_id], [salon_id], [purchase_branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id] ON [membership_subscriptions] ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id], [purchase_invoice_line_type], [membership_plan_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] ON [membership_subscriptions] ([renewed_from_subscription_id], [salon_id], [customer_id], [membership_plan_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_membership_subscriptions_salon_id_purchase_invoice_line_id] ON [membership_subscriptions] ([salon_id], [purchase_invoice_line_id]) WHERE [purchase_invoice_line_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [ck_membership_subscriptions_purchase_source] CHECK (([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL AND [purchase_invoice_line_type] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL AND [purchase_invoice_line_type] IS NOT NULL AND [purchase_invoice_line_type] = ''MEMBERSHIP''))');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_invoice_id_salon_id_branch_id] ON [loyalty_transactions] ([invoice_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_invoice_line_id_salon_id_invoice_id] ON [loyalty_transactions] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id] ON [loyalty_transactions] ([loyalty_account_id], [salon_id], [customer_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] ON [loyalty_transactions] ([reverses_transaction_id], [salon_id], [loyalty_account_id], [customer_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_loyalty_transactions_sales_return_id_salon_id_branch_id_invoice_id] ON [loyalty_transactions] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [ck_loyalty_transactions_typed_reference] CHECK (([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [source_type] = ''POS'' AND [transaction_type] = ''REVERSAL'' AND [reverses_transaction_id] IS NOT NULL)))');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [ck_loyalty_transactions_typed_source] CHECK ([source_type] <> ''POS'' OR [invoice_id] IS NOT NULL OR [sales_return_id] IS NOT NULL)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_balances_customer_package_id_salon_id] ON [customer_package_balances] ([customer_package_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_package_balances_salon_id_customer_package_id_service_package_item_id] ON [customer_package_balances] ([salon_id], [customer_package_id], [service_package_item_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_balances_salon_id_service_id_remaining_quantity] ON [customer_package_balances] ([salon_id], [service_id], [remaining_quantity]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_balances_service_id_salon_id] ON [customer_package_balances] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_balances_service_package_item_id_salon_id] ON [customer_package_balances] ([service_package_item_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_branch_id_salon_id] ON [customer_package_usage_transactions] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_customer_id_salon_id] ON [customer_package_usage_transactions] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id] ON [customer_package_usage_transactions] ([customer_package_balance_id], [salon_id], [customer_package_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_customer_package_id_salon_id] ON [customer_package_usage_transactions] ([customer_package_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_invoice_id_salon_id_branch_id] ON [customer_package_usage_transactions] ([invoice_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_invoice_line_id_salon_id_invoice_id] ON [customer_package_usage_transactions] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id] ON [customer_package_usage_transactions] ([reverses_transaction_id], [salon_id], [customer_package_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_sales_return_id_salon_id_branch_id_invoice_id] ON [customer_package_usage_transactions] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_salon_id_branch_id_occurred_at_utc] ON [customer_package_usage_transactions] ([salon_id], [branch_id], [occurred_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_salon_id_customer_id_occurred_at_utc] ON [customer_package_usage_transactions] ([salon_id], [customer_id], [occurred_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_package_usage_transactions_salon_id_customer_package_id_idempotency_key] ON [customer_package_usage_transactions] ([salon_id], [customer_package_id], [idempotency_key]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_customer_package_usage_transactions_salon_id_customer_package_id_reverses_transaction_id] ON [customer_package_usage_transactions] ([salon_id], [customer_package_id], [reverses_transaction_id]) WHERE [reverses_transaction_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_salon_id_invoice_id_invoice_line_id] ON [customer_package_usage_transactions] ([salon_id], [invoice_id], [invoice_line_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_salon_id_sales_return_id] ON [customer_package_usage_transactions] ([salon_id], [sales_return_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_package_usage_transactions_service_id_salon_id] ON [customer_package_usage_transactions] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_packages_customer_id_salon_id] ON [customer_packages] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_packages_purchase_branch_id_salon_id] ON [customer_packages] ([purchase_branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_packages_purchase_invoice_id_salon_id_purchase_branch_id] ON [customer_packages] ([purchase_invoice_id], [salon_id], [purchase_branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_packages_purchase_invoice_line_id_salon_id_purchase_invoice_id] ON [customer_packages] ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_packages_salon_id_customer_id_status_expiry_date] ON [customer_packages] ([salon_id], [customer_id], [status], [expiry_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_packages_salon_id_purchase_branch_id_purchase_date] ON [customer_packages] ([salon_id], [purchase_branch_id], [purchase_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_packages_salon_id_purchase_invoice_line_id] ON [customer_packages] ([salon_id], [purchase_invoice_line_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_customer_packages_service_package_id_salon_id] ON [customer_packages] ([service_package_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustment_allocations_invoice_adjustment_id_salon_id_invoice_id] ON [invoice_adjustment_allocations] ([invoice_adjustment_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustment_allocations_invoice_line_id_salon_id_invoice_id] ON [invoice_adjustment_allocations] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_invoice_adjustment_allocations_salon_id_invoice_adjustment_id_invoice_line_id] ON [invoice_adjustment_allocations] ([salon_id], [invoice_adjustment_id], [invoice_line_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order] ON [invoice_adjustment_allocations] ([salon_id], [invoice_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustments_invoice_id_salon_id] ON [invoice_adjustments] ([invoice_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustments_invoice_line_id_salon_id_invoice_id] ON [invoice_adjustments] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_invoice_adjustments_salon_id_invoice_id_display_order] ON [invoice_adjustments] ([salon_id], [invoice_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustments_salon_id_invoice_line_id] ON [invoice_adjustments] ([salon_id], [invoice_line_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustments_source_customer_package_id_salon_id] ON [invoice_adjustments] ([source_customer_package_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustments_source_loyalty_transaction_id_salon_id] ON [invoice_adjustments] ([source_loyalty_transaction_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_adjustments_source_membership_subscription_id_salon_id] ON [invoice_adjustments] ([source_membership_subscription_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_line_employees_employee_id_salon_id] ON [invoice_line_employees] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_invoice_line_employees_invoice_line_id_is_primary] ON [invoice_line_employees] ([invoice_line_id], [is_primary]) WHERE [is_primary] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_line_employees_invoice_line_id_salon_id_invoice_id] ON [invoice_line_employees] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_invoice_line_employees_salon_id_invoice_line_id_employee_id] ON [invoice_line_employees] ([salon_id], [invoice_line_id], [employee_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_line_tax_components_invoice_line_id_salon_id_invoice_id] ON [invoice_line_tax_components] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_line_tax_components_salon_id_invoice_id_display_order] ON [invoice_line_tax_components] ([salon_id], [invoice_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_invoice_line_tax_components_salon_id_invoice_line_id_component_code_snapshot] ON [invoice_line_tax_components] ([salon_id], [invoice_line_id], [component_code_snapshot]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id] ON [invoice_line_tax_components] ([source_tax_component_id], [source_tax_scheme_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_line_tax_components_source_tax_scheme_id_salon_id] ON [invoice_line_tax_components] ([source_tax_scheme_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_appointment_service_id_salon_id] ON [invoice_lines] ([appointment_service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_invoice_id_salon_id] ON [invoice_lines] ([invoice_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_membership_plan_id_salon_id] ON [invoice_lines] ([membership_plan_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_product_id_salon_id] ON [invoice_lines] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_salon_id_appointment_service_id] ON [invoice_lines] ([salon_id], [appointment_service_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_invoice_lines_salon_id_invoice_id_display_order] ON [invoice_lines] ([salon_id], [invoice_id], [display_order]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_salon_id_membership_plan_id] ON [invoice_lines] ([salon_id], [membership_plan_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_salon_id_product_id] ON [invoice_lines] ([salon_id], [product_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_salon_id_service_id] ON [invoice_lines] ([salon_id], [service_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_salon_id_service_package_id] ON [invoice_lines] ([salon_id], [service_package_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_service_id_salon_id] ON [invoice_lines] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_lines_service_package_id_salon_id] ON [invoice_lines] ([service_package_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payment_status_history_invoice_payment_id_salon_id_branch_id_invoice_id] ON [invoice_payment_status_history] ([invoice_payment_id], [salon_id], [branch_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payment_status_history_salon_id_invoice_payment_id_changed_at_utc] ON [invoice_payment_status_history] ([salon_id], [invoice_payment_id], [changed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_invoice_id_salon_id_branch_id] ON [invoice_payments] ([invoice_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id] ON [invoice_payments] ([parent_payment_id], [salon_id], [branch_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_payment_method_id] ON [invoice_payments] ([payment_method_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_sales_return_id_salon_id_branch_id_invoice_id] ON [invoice_payments] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_external_reference_direction] ON [invoice_payments] ([salon_id], [external_reference], [direction]) WHERE [external_reference] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_idempotency_key] ON [invoice_payments] ([salon_id], [idempotency_key]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_salon_id_invoice_id_status_direction] ON [invoice_payments] ([salon_id], [invoice_id], [status], [direction]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_salon_id_parent_payment_id] ON [invoice_payments] ([salon_id], [parent_payment_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_payment_number] ON [invoice_payments] ([salon_id], [payment_number]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_provider_code_snapshot_provider_transaction_id_direction] ON [invoice_payments] ([salon_id], [provider_code_snapshot], [provider_transaction_id], [direction]) WHERE [provider_transaction_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_salon_id_sales_return_id] ON [invoice_payments] ([salon_id], [sales_return_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_payments_salon_payment_method_id_salon_id_payment_method_id] ON [invoice_payments] ([salon_payment_method_id], [salon_id], [payment_method_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_status_history_invoice_id_salon_id_branch_id] ON [invoice_status_history] ([invoice_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_invoice_status_history_salon_id_invoice_id_changed_at_utc] ON [invoice_status_history] ([salon_id], [invoice_id], [changed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_return_lines_invoice_line_id_salon_id_invoice_id] ON [sales_return_lines] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id] ON [sales_return_lines] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_return_lines_salon_id_invoice_id_invoice_line_id] ON [sales_return_lines] ([salon_id], [invoice_id], [invoice_line_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_sales_return_lines_salon_id_sales_return_id_invoice_line_id] ON [sales_return_lines] ([salon_id], [sales_return_id], [invoice_line_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_return_status_history_sales_return_id_salon_id_branch_id] ON [sales_return_status_history] ([sales_return_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_return_status_history_salon_id_sales_return_id_changed_at_utc] ON [sales_return_status_history] ([salon_id], [sales_return_id], [changed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_returns_invoice_id_salon_id_branch_id] ON [sales_returns] ([invoice_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_returns_salon_id_branch_id_local_business_date_status] ON [sales_returns] ([salon_id], [branch_id], [local_business_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_sales_returns_salon_id_idempotency_key] ON [sales_returns] ([salon_id], [idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_sales_returns_salon_id_invoice_id_status] ON [sales_returns] ([salon_id], [invoice_id], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_sales_returns_salon_id_return_number] ON [sales_returns] ([salon_id], [return_number]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_invoices_appointment_id_salon_id_branch_id] ON [salon_invoices] ([appointment_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_invoices_branch_id_salon_id] ON [salon_invoices] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_invoices_customer_id_salon_id] ON [salon_invoices] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_appointment_id] ON [salon_invoices] ([salon_id], [appointment_id]) WHERE [appointment_id] IS NOT NULL AND [commercial_status] <> ''VOIDED''');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status] ON [salon_invoices] ([salon_id], [branch_id], [local_business_date], [commercial_status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_invoices_salon_id_branch_id_settlement_status_local_business_date] ON [salon_invoices] ([salon_id], [branch_id], [settlement_status], [local_business_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_completion_idempotency_key] ON [salon_invoices] ([salon_id], [completion_idempotency_key]) WHERE [completion_idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    CREATE INDEX [IX_salon_invoices_salon_id_customer_id_local_business_date] ON [salon_invoices] ([salon_id], [customer_id], [local_business_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_invoice_number] ON [salon_invoices] ([salon_id], [invoice_number]) WHERE [invoice_number] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id] FOREIGN KEY ([loyalty_account_id], [salon_id], [customer_id]) REFERENCES [loyalty_accounts] ([id], [salon_id], [customer_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] FOREIGN KEY ([reverses_transaction_id], [salon_id], [loyalty_account_id], [customer_id]) REFERENCES [loyalty_transactions] ([id], [salon_id], [loyalty_account_id], [customer_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([sales_return_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [sales_returns] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY ([invoice_id], [salon_id], [branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~] FOREIGN KEY ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id], [purchase_invoice_line_type], [membership_plan_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id], [line_type], [item_reference_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] FOREIGN KEY ([renewed_from_subscription_id], [salon_id], [customer_id], [membership_plan_id]) REFERENCES [membership_subscriptions] ([id], [salon_id], [customer_id], [membership_plan_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id] FOREIGN KEY ([purchase_invoice_id], [salon_id], [purchase_branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722052041_Phase5PosPaymentFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260722052041_Phase5PosPaymentFoundation', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    ALTER TABLE [invoice_line_employees] ADD CONSTRAINT [AK_invoice_line_employees_id_salon_id_invoice_id_invoice_line_id_employee_id] UNIQUE ([id], [salon_id], [invoice_id], [invoice_line_id], [employee_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE TABLE [attendance_records] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [local_attendance_date] date NOT NULL,
        [status] nvarchar(30) NOT NULL,
        [check_in_at_utc] datetime2(6) NULL,
        [check_out_at_utc] datetime2(6) NULL,
        [scheduled_minutes] int NOT NULL,
        [worked_minutes] int NOT NULL,
        [break_minutes] int NOT NULL,
        [late_minutes] int NOT NULL,
        [overtime_minutes] int NOT NULL,
        [source] nvarchar(30) NOT NULL,
        [notes] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_attendance_records] PRIMARY KEY ([id]),
        CONSTRAINT [ck_attendance_records_minutes] CHECK ([scheduled_minutes] BETWEEN 0 AND 1440 AND [worked_minutes] BETWEEN 0 AND 1440 AND [break_minutes] BETWEEN 0 AND 1440 AND [late_minutes] BETWEEN 0 AND 1440 AND [overtime_minutes] BETWEEN 0 AND 1440),
        CONSTRAINT [ck_attendance_records_source] CHECK ([source] IN ('MANUAL','CLOCK','IMPORT')),
        CONSTRAINT [ck_attendance_records_status] CHECK ([status] IN ('PRESENT','ABSENT','LEAVE','HALF_DAY')),
        CONSTRAINT [ck_attendance_records_times] CHECK ([check_out_at_utc] IS NULL OR ([check_in_at_utc] IS NOT NULL AND [check_out_at_utc] >= [check_in_at_utc])),
        CONSTRAINT [FK_attendance_records_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_attendance_records_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE TABLE [commission_rules] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [employee_id] uniqueidentifier NULL,
        [service_id] uniqueidentifier NULL,
        [product_id] uniqueidentifier NULL,
        [code] nvarchar(50) NOT NULL,
        [name] nvarchar(160) NOT NULL,
        [applies_to] nvarchar(30) NOT NULL,
        [calculation_method] nvarchar(30) NOT NULL,
        [basis] nvarchar(30) NOT NULL,
        [value] decimal(19,4) NOT NULL,
        [effective_from] date NOT NULL,
        [effective_to] date NULL,
        [priority] int NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_commission_rules] PRIMARY KEY ([id]),
        CONSTRAINT [AK_commission_rules_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_commission_rules_applies_to] CHECK ([applies_to] IN ('SERVICE','PRODUCT','ALL')),
        CONSTRAINT [ck_commission_rules_basis] CHECK ([basis] IN ('GROSS','NET_BEFORE_TAX','NET_AFTER_TAX')),
        CONSTRAINT [ck_commission_rules_dates] CHECK ([effective_to] IS NULL OR [effective_to] >= [effective_from]),
        CONSTRAINT [ck_commission_rules_method] CHECK ([calculation_method] IN ('PERCENTAGE','FIXED')),
        CONSTRAINT [ck_commission_rules_target] CHECK (([applies_to] = 'SERVICE' AND [product_id] IS NULL) OR ([applies_to] = 'PRODUCT' AND [service_id] IS NULL) OR ([applies_to] = 'ALL' AND [service_id] IS NULL AND [product_id] IS NULL)),
        CONSTRAINT [ck_commission_rules_value] CHECK ([value] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [value] <= 100)),
        CONSTRAINT [FK_commission_rules_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_commission_rules_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_commission_rules_products_product_id_salon_id] FOREIGN KEY ([product_id], [salon_id]) REFERENCES [products] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_commission_rules_services_service_id_salon_id] FOREIGN KEY ([service_id], [salon_id]) REFERENCES [services] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE TABLE [employee_time_off] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NULL,
        [start_date] date NOT NULL,
        [end_date] date NOT NULL,
        [start_time] time NULL,
        [end_time] time NULL,
        [type] nvarchar(30) NOT NULL,
        [status] nvarchar(30) NOT NULL,
        [reason] nvarchar(1000) NOT NULL,
        [approved_by_user_id] uniqueidentifier NULL,
        [approved_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_employee_time_off] PRIMARY KEY ([id]),
        CONSTRAINT [ck_employee_time_off_approval] CHECK (([status] = 'APPROVED' AND [approved_by_user_id] IS NOT NULL AND [approved_at_utc] IS NOT NULL) OR ([status] <> 'APPROVED')),
        CONSTRAINT [ck_employee_time_off_dates] CHECK ([end_date] >= [start_date]),
        CONSTRAINT [ck_employee_time_off_status] CHECK ([status] IN ('PENDING','APPROVED','REJECTED','CANCELLED')),
        CONSTRAINT [ck_employee_time_off_times] CHECK (([start_time] IS NULL AND [end_time] IS NULL) OR ([start_time] IS NOT NULL AND [end_time] IS NOT NULL AND [start_time] < [end_time])),
        CONSTRAINT [ck_employee_time_off_type] CHECK ([type] IN ('ANNUAL_LEAVE','SICK_LEAVE','UNPAID_LEAVE','OTHER')),
        CONSTRAINT [FK_employee_time_off_branches_branch_id_salon_id] FOREIGN KEY ([branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_time_off_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE TABLE [payroll_periods] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [period_number] nvarchar(60) NOT NULL,
        [start_date] date NOT NULL,
        [end_date] date NOT NULL,
        [status] nvarchar(30) NOT NULL,
        [currency_code_snapshot] nvarchar(3) NOT NULL,
        [currency_decimal_digits_snapshot] int NOT NULL,
        [gross_amount] decimal(19,4) NOT NULL,
        [deduction_amount] decimal(19,4) NOT NULL,
        [commission_amount] decimal(19,4) NOT NULL,
        [net_amount] decimal(19,4) NOT NULL,
        [approved_at_utc] datetime2(6) NULL,
        [approved_by_user_id] uniqueidentifier NULL,
        [paid_at_utc] datetime2(6) NULL,
        [paid_by_user_id] uniqueidentifier NULL,
        [payment_reference] nvarchar(160) NULL,
        [notes] nvarchar(2000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_payroll_periods] PRIMARY KEY ([id]),
        CONSTRAINT [AK_payroll_periods_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_payroll_periods_amounts] CHECK ([gross_amount] >= 0 AND [deduction_amount] >= 0 AND [commission_amount] >= 0 AND [net_amount] >= 0),
        CONSTRAINT [ck_payroll_periods_approval] CHECK (([status] IN ('APPROVED','PAID') AND [approved_at_utc] IS NOT NULL AND [approved_by_user_id] IS NOT NULL) OR ([status] NOT IN ('APPROVED','PAID'))),
        CONSTRAINT [ck_payroll_periods_currency_digits] CHECK ([currency_decimal_digits_snapshot] BETWEEN 0 AND 4),
        CONSTRAINT [ck_payroll_periods_dates] CHECK ([end_date] >= [start_date]),
        CONSTRAINT [ck_payroll_periods_payment] CHECK (([status] = 'PAID' AND [paid_at_utc] IS NOT NULL AND [paid_by_user_id] IS NOT NULL AND [payment_reference] IS NOT NULL) OR ([status] <> 'PAID' AND [paid_at_utc] IS NULL AND [paid_by_user_id] IS NULL)),
        CONSTRAINT [ck_payroll_periods_status] CHECK ([status] IN ('DRAFT','APPROVED','PAID','CANCELLED'))
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE TABLE [employee_commissions] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [invoice_id] uniqueidentifier NOT NULL,
        [invoice_line_id] uniqueidentifier NOT NULL,
        [invoice_line_employee_id] uniqueidentifier NOT NULL,
        [commission_rule_id] uniqueidentifier NULL,
        [reverses_commission_id] uniqueidentifier NULL,
        [local_business_date] date NOT NULL,
        [status] nvarchar(30) NOT NULL,
        [calculation_method_snapshot] nvarchar(30) NOT NULL,
        [basis_snapshot] nvarchar(30) NOT NULL,
        [basis_amount] decimal(19,4) NOT NULL,
        [rule_value] decimal(19,4) NOT NULL,
        [contribution_percentage] decimal(9,4) NOT NULL,
        [commission_amount] decimal(19,4) NOT NULL,
        [earned_at_utc] datetime2(6) NOT NULL,
        [reason] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_employee_commissions] PRIMARY KEY ([id]),
        CONSTRAINT [AK_employee_commissions_id_salon_id] UNIQUE ([id], [salon_id]),
        CONSTRAINT [ck_employee_commissions_amounts] CHECK ([basis_amount] >= 0 AND [rule_value] >= 0 AND [contribution_percentage] BETWEEN 0 AND 100 AND [commission_amount] <> 0),
        CONSTRAINT [ck_employee_commissions_basis] CHECK ([basis_snapshot] IN ('GROSS','NET_BEFORE_TAX','NET_AFTER_TAX')),
        CONSTRAINT [ck_employee_commissions_method] CHECK ([calculation_method_snapshot] IN ('PERCENTAGE','FIXED')),
        CONSTRAINT [ck_employee_commissions_reversal] CHECK (([status] = 'EARNED' AND [reverses_commission_id] IS NULL AND [commission_amount] > 0) OR ([status] = 'REVERSED' AND [reverses_commission_id] IS NOT NULL AND [commission_amount] < 0)),
        CONSTRAINT [ck_employee_commissions_status] CHECK ([status] IN ('EARNED','REVERSED')),
        CONSTRAINT [FK_employee_commissions_commission_rules_commission_rule_id_salon_id] FOREIGN KEY ([commission_rule_id], [salon_id]) REFERENCES [commission_rules] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_commissions_employee_commissions_reverses_commission_id_salon_id] FOREIGN KEY ([reverses_commission_id], [salon_id]) REFERENCES [employee_commissions] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_commissions_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_commissions_invoice_line_employees_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id] FOREIGN KEY ([invoice_line_employee_id], [salon_id], [invoice_id], [invoice_line_id], [employee_id]) REFERENCES [invoice_line_employees] ([id], [salon_id], [invoice_id], [invoice_line_id], [employee_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_commissions_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_employee_commissions_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY ([invoice_id], [salon_id], [branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE TABLE [payroll_entries] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [payroll_period_id] uniqueidentifier NOT NULL,
        [employee_id] uniqueidentifier NOT NULL,
        [employee_code_snapshot] nvarchar(50) NOT NULL,
        [employee_name_snapshot] nvarchar(160) NOT NULL,
        [base_salary_amount] decimal(19,4) NOT NULL,
        [attendance_deduction_amount] decimal(19,4) NOT NULL,
        [commission_amount] decimal(19,4) NOT NULL,
        [adjustment_amount] decimal(19,4) NOT NULL,
        [gross_amount] decimal(19,4) NOT NULL,
        [net_amount] decimal(19,4) NOT NULL,
        [scheduled_minutes] int NOT NULL,
        [worked_minutes] int NOT NULL,
        [absent_days] int NOT NULL,
        [status] nvarchar(30) NOT NULL,
        [notes] nvarchar(1000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_payroll_entries] PRIMARY KEY ([id]),
        CONSTRAINT [ck_payroll_entries_amounts] CHECK ([base_salary_amount] >= 0 AND [attendance_deduction_amount] >= 0 AND [commission_amount] >= 0 AND [gross_amount] >= 0 AND [net_amount] >= 0),
        CONSTRAINT [ck_payroll_entries_minutes] CHECK ([scheduled_minutes] >= 0 AND [worked_minutes] >= 0 AND [absent_days] >= 0),
        CONSTRAINT [ck_payroll_entries_status] CHECK ([status] IN ('DRAFT','APPROVED','PAID','CANCELLED')),
        CONSTRAINT [FK_payroll_entries_employees_employee_id_salon_id] FOREIGN KEY ([employee_id], [salon_id]) REFERENCES [employees] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_payroll_entries_payroll_periods_payroll_period_id_salon_id] FOREIGN KEY ([payroll_period_id], [salon_id]) REFERENCES [payroll_periods] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_attendance_records_branch_id_salon_id] ON [attendance_records] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_attendance_records_employee_id_salon_id] ON [attendance_records] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_attendance_records_salon_id_branch_id_local_attendance_date_status] ON [attendance_records] ([salon_id], [branch_id], [local_attendance_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_attendance_records_salon_id_employee_id_branch_id_local_attendance_date] ON [attendance_records] ([salon_id], [employee_id], [branch_id], [local_attendance_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_commission_rules_branch_id_salon_id] ON [commission_rules] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_commission_rules_employee_id_salon_id] ON [commission_rules] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_commission_rules_is_active_deleted_at_utc] ON [commission_rules] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_commission_rules_product_id_salon_id] ON [commission_rules] ([product_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_commission_rules_salon_id_branch_id_employee_id_applies_to_effective_from] ON [commission_rules] ([salon_id], [branch_id], [employee_id], [applies_to], [effective_from]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_commission_rules_salon_id_code] ON [commission_rules] ([salon_id], [code]) WHERE [deleted_at_utc] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_commission_rules_service_id_salon_id] ON [commission_rules] ([service_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_commissions_commission_rule_id_salon_id] ON [employee_commissions] ([commission_rule_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_commissions_employee_id_salon_id] ON [employee_commissions] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_commissions_invoice_id_salon_id_branch_id] ON [employee_commissions] ([invoice_id], [salon_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_commissions_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id] ON [employee_commissions] ([invoice_line_employee_id], [salon_id], [invoice_id], [invoice_line_id], [employee_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_commissions_invoice_line_id_salon_id_invoice_id] ON [employee_commissions] ([invoice_line_id], [salon_id], [invoice_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_employee_commissions_reverses_commission_id_salon_id] ON [employee_commissions] ([reverses_commission_id], [salon_id]) WHERE [reverses_commission_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_commissions_salon_id_employee_id_local_business_date_status] ON [employee_commissions] ([salon_id], [employee_id], [local_business_date], [status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_employee_commissions_salon_id_invoice_line_employee_id] ON [employee_commissions] ([salon_id], [invoice_line_employee_id]) WHERE [reverses_commission_id] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_time_off_branch_id_salon_id] ON [employee_time_off] ([branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_time_off_employee_id_salon_id] ON [employee_time_off] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_time_off_is_active_deleted_at_utc] ON [employee_time_off] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_employee_time_off_salon_id_employee_id_start_date_end_date] ON [employee_time_off] ([salon_id], [employee_id], [start_date], [end_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_payroll_entries_employee_id_salon_id] ON [payroll_entries] ([employee_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_payroll_entries_payroll_period_id_salon_id] ON [payroll_entries] ([payroll_period_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_payroll_entries_salon_id_payroll_period_id_employee_id] ON [payroll_entries] ([salon_id], [payroll_period_id], [employee_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_payroll_periods_salon_id_period_number] ON [payroll_periods] ([salon_id], [period_number]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    CREATE INDEX [IX_payroll_periods_salon_id_start_date_end_date] ON [payroll_periods] ([salon_id], [start_date], [end_date]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260722070931_Phase6EmployeeOperations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260722070931_Phase6EmployeeOperations', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727120000_AddEmployeeProfilePhotoUrl'
)
BEGIN
    ALTER TABLE [employees] ADD [photo_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727120000_AddEmployeeProfilePhotoUrl'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260727120000_AddEmployeeProfilePhotoUrl', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [customers] ADD [photo_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [salons] ADD [logo_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [branches] ADD [cover_image_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [branches] ADD [gallery_image_urls_json] nvarchar(4000) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [products] ADD [primary_image_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [products] ADD [gallery_image_urls_json] nvarchar(4000) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [services] ADD [image_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [service_packages] ADD [banner_image_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [membership_plans] ADD [artwork_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [app_users] ADD [avatar_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    ALTER TABLE [notification_templates] ADD [banner_image_url] nvarchar(500) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260727143000_AddSharedMediaFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260727143000_AddSharedMediaFields', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730063830_CustomerAppActivation'
)
BEGIN
    CREATE TABLE [customer_activations] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [default_branch_id] uniqueidentifier NOT NULL,
        [token_hash] nvarchar(64) NOT NULL,
        [expires_at_utc] datetime2(6) NOT NULL,
        [redeemed_at_utc] datetime2(6) NULL,
        [revoked_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_activations] PRIMARY KEY ([id]),
        CONSTRAINT [FK_customer_activations_branches_default_branch_id_salon_id] FOREIGN KEY ([default_branch_id], [salon_id]) REFERENCES [branches] ([id], [salon_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_activations_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730063830_CustomerAppActivation'
)
BEGIN
    CREATE INDEX [IX_customer_activations_customer_id_redeemed_at_utc_revoked_at_utc] ON [customer_activations] ([customer_id], [redeemed_at_utc], [revoked_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730063830_CustomerAppActivation'
)
BEGIN
    CREATE INDEX [IX_customer_activations_customer_id_salon_id] ON [customer_activations] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730063830_CustomerAppActivation'
)
BEGIN
    CREATE INDEX [IX_customer_activations_default_branch_id_salon_id] ON [customer_activations] ([default_branch_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730063830_CustomerAppActivation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_activations_token_hash] ON [customer_activations] ([token_hash]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730063830_CustomerAppActivation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260730063830_CustomerAppActivation', N'8.0.13');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_appointment_reviews] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [appointment_id] uniqueidentifier NOT NULL,
        [rating] int NOT NULL,
        [comment] nvarchar(2000) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_appointment_reviews] PRIMARY KEY ([id]),
        CONSTRAINT [CK_customer_appointment_reviews_rating] CHECK ([rating] >= 1 AND [rating] <= 5),
        CONSTRAINT [FK_customer_appointment_reviews_appointments_appointment_id] FOREIGN KEY ([appointment_id]) REFERENCES [appointments] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_appointment_reviews_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_device_registrations] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [installation_id] nvarchar(160) NOT NULL,
        [platform] nvarchar(30) NOT NULL,
        [push_token] nvarchar(500) NOT NULL,
        [app_version] nvarchar(50) NULL,
        [last_seen_at_utc] datetime2(6) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_customer_device_registrations] PRIMARY KEY ([id]),
        CONSTRAINT [FK_customer_device_registrations_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_favourites] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [target_type] nvarchar(20) NOT NULL,
        [target_id] uniqueidentifier NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_favourites] PRIMARY KEY ([id]),
        CONSTRAINT [CK_customer_favourites_target_type] CHECK ([target_type] IN ('SERVICE','EMPLOYEE')),
        CONSTRAINT [FK_customer_favourites_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_notifications] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [type] nvarchar(50) NOT NULL,
        [title] nvarchar(200) NOT NULL,
        [message] nvarchar(1000) NOT NULL,
        [action_type] nvarchar(50) NULL,
        [action_reference_id] nvarchar(100) NULL,
        [occurred_at_utc] datetime2(6) NOT NULL,
        [read_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_notifications] PRIMARY KEY ([id]),
        CONSTRAINT [FK_customer_notifications_customers_customer_id_salon_id] FOREIGN KEY ([customer_id], [salon_id]) REFERENCES [customers] ([id], [salon_id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_offers] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [code] nvarchar(50) NOT NULL,
        [name_english] nvarchar(200) NOT NULL,
        [name_arabic] nvarchar(200) NOT NULL,
        [description_english] nvarchar(1000) NULL,
        [description_arabic] nvarchar(1000) NULL,
        [discount_type] nvarchar(20) NOT NULL,
        [discount_value] decimal(18,3) NOT NULL,
        [maximum_discount] decimal(18,3) NULL,
        [minimum_spend] decimal(18,3) NOT NULL,
        [starts_at_utc] datetime2(6) NOT NULL,
        [ends_at_utc] datetime2(6) NOT NULL,
        [first_booking_only] bit NOT NULL,
        [maximum_uses_per_customer] int NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        [is_active] bit NOT NULL,
        [deleted_at_utc] datetime2(6) NULL,
        CONSTRAINT [PK_customer_offers] PRIMARY KEY ([id]),
        CONSTRAINT [CK_customer_offers_discount_type] CHECK ([discount_type] IN ('PERCENTAGE','FIXED'))
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_password_reset_challenges] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [user_id] uniqueidentifier NOT NULL,
        [login_normalized] nvarchar(255) NOT NULL,
        [code_hash] nvarchar(64) NOT NULL,
        [failed_attempt_count] int NOT NULL,
        [expires_at_utc] datetime2(6) NOT NULL,
        [verified_at_utc] datetime2(6) NULL,
        [reset_token_hash] nvarchar(64) NULL,
        [consumed_at_utc] datetime2(6) NULL,
        [revoked_at_utc] datetime2(6) NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_password_reset_challenges] PRIMARY KEY ([id]),
        CONSTRAINT [FK_customer_password_reset_challenges_app_users_user_id] FOREIGN KEY ([user_id]) REFERENCES [app_users] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_offer_branches] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [offer_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_offer_branches] PRIMARY KEY ([id]),
        CONSTRAINT [FK_customer_offer_branches_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_offer_branches_customer_offers_offer_id] FOREIGN KEY ([offer_id]) REFERENCES [customer_offers] ([id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_offer_redemptions] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [offer_id] uniqueidentifier NOT NULL,
        [customer_id] uniqueidentifier NOT NULL,
        [branch_id] uniqueidentifier NOT NULL,
        [appointment_id] uniqueidentifier NULL,
        [invoice_id] uniqueidentifier NULL,
        [eligible_subtotal_snapshot] decimal(18,3) NOT NULL,
        [discount_amount_snapshot] decimal(18,3) NOT NULL,
        [redeemed_at_utc] datetime2(6) NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_offer_redemptions] PRIMARY KEY ([id]),
        CONSTRAINT [FK_customer_offer_redemptions_branches_branch_id] FOREIGN KEY ([branch_id]) REFERENCES [branches] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_offer_redemptions_customer_offers_offer_id] FOREIGN KEY ([offer_id]) REFERENCES [customer_offers] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_customer_offer_redemptions_customers_customer_id] FOREIGN KEY ([customer_id]) REFERENCES [customers] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE TABLE [customer_offer_services] (
        [id] uniqueidentifier NOT NULL,
        [salon_id] uniqueidentifier NOT NULL,
        [offer_id] uniqueidentifier NOT NULL,
        [service_id] uniqueidentifier NOT NULL,
        [created_at_utc] datetime2(6) NOT NULL,
        [updated_at_utc] datetime2(6) NULL,
        [version_number] bigint NOT NULL,
        [created_by_user_id] uniqueidentifier NULL,
        [updated_by_user_id] uniqueidentifier NULL,
        CONSTRAINT [PK_customer_offer_services] PRIMARY KEY ([id]),
        CONSTRAINT [FK_customer_offer_services_customer_offers_offer_id] FOREIGN KEY ([offer_id]) REFERENCES [customer_offers] ([id]) ON DELETE CASCADE,
        CONSTRAINT [FK_customer_offer_services_services_service_id] FOREIGN KEY ([service_id]) REFERENCES [services] ([id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_appointment_reviews_appointment_id] ON [customer_appointment_reviews] ([appointment_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_appointment_reviews_customer_id_salon_id] ON [customer_appointment_reviews] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_appointment_reviews_salon_id_customer_id_appointment_id] ON [customer_appointment_reviews] ([salon_id], [customer_id], [appointment_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_device_registrations_customer_id_salon_id] ON [customer_device_registrations] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_device_registrations_is_active_deleted_at_utc] ON [customer_device_registrations] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_device_registrations_salon_id_customer_id_installation_id] ON [customer_device_registrations] ([salon_id], [customer_id], [installation_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_device_registrations_salon_id_push_token] ON [customer_device_registrations] ([salon_id], [push_token]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_favourites_customer_id_salon_id] ON [customer_favourites] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_favourites_salon_id_customer_id_target_type_target_id] ON [customer_favourites] ([salon_id], [customer_id], [target_type], [target_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_notifications_customer_id_salon_id] ON [customer_notifications] ([customer_id], [salon_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_notifications_salon_id_customer_id_occurred_at_utc] ON [customer_notifications] ([salon_id], [customer_id], [occurred_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_notifications_salon_id_customer_id_read_at_utc] ON [customer_notifications] ([salon_id], [customer_id], [read_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_offer_branches_branch_id] ON [customer_offer_branches] ([branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_offer_branches_offer_id_branch_id] ON [customer_offer_branches] ([offer_id], [branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_offer_redemptions_branch_id] ON [customer_offer_redemptions] ([branch_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_offer_redemptions_customer_id] ON [customer_offer_redemptions] ([customer_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_customer_offer_redemptions_invoice_id] ON [customer_offer_redemptions] ([invoice_id]) WHERE [invoice_id] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_offer_redemptions_offer_id] ON [customer_offer_redemptions] ([offer_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_offer_redemptions_salon_id_customer_id_offer_id_redeemed_at_utc] ON [customer_offer_redemptions] ([salon_id], [customer_id], [offer_id], [redeemed_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_offer_services_offer_id_service_id] ON [customer_offer_services] ([offer_id], [service_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_offer_services_service_id] ON [customer_offer_services] ([service_id]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_offers_is_active_deleted_at_utc] ON [customer_offers] ([is_active], [deleted_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_customer_offers_salon_id_code] ON [customer_offers] ([salon_id], [code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_password_reset_challenges_salon_id_login_normalized_created_at_utc] ON [customer_password_reset_challenges] ([salon_id], [login_normalized], [created_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    CREATE INDEX [IX_customer_password_reset_challenges_user_id_expires_at_utc] ON [customer_password_reset_challenges] ([user_id], [expires_at_utc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260804084256_CustomerAppCompletion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260804084256_CustomerAppCompletion', N'8.0.13');
END;
GO

COMMIT;
GO

