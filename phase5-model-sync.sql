BEGIN TRANSACTION;
GO

ALTER TABLE [customer_package_balances] DROP CONSTRAINT [FK_customer_package_balances_customer_packages_customer_package_id_salon_id_service_package_id];
GO

ALTER TABLE [customer_package_balances] DROP CONSTRAINT [FK_customer_package_balances_service_package_items_service_package_item_id_salon_id_service_package_id_service_id];
GO

ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id_servi~];
GO

ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id~];
GO

ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id_customer_id];
GO

ALTER TABLE [invoice_adjustment_allocations] DROP CONSTRAINT [FK_invoice_adjustment_allocations_salon_invoices_invoice_id_salon_id];
GO

ALTER TABLE [invoice_adjustments] DROP CONSTRAINT [FK_invoice_adjustments_customer_packages_customer_package_id_salon_id];
GO

ALTER TABLE [invoice_adjustments] DROP CONSTRAINT [FK_invoice_adjustments_loyalty_transactions_loyalty_transaction_id_salon_id];
GO

ALTER TABLE [invoice_adjustments] DROP CONSTRAINT [FK_invoice_adjustments_membership_subscriptions_membership_subscription_id_salon_id];
GO

ALTER TABLE [invoice_line_tax_components] DROP CONSTRAINT [FK_invoice_line_tax_components_tax_components_tax_component_id_tax_scheme_id];
GO

ALTER TABLE [invoice_line_tax_components] DROP CONSTRAINT [FK_invoice_line_tax_components_tax_schemes_tax_scheme_id_salon_id];
GO

ALTER TABLE [loyalty_transactions] DROP CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id];
GO

ALTER TABLE [loyalty_transactions] DROP CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id];
GO

ALTER TABLE [membership_subscriptions] DROP CONSTRAINT [FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id];
GO

ALTER TABLE [membership_subscriptions] DROP CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id];
GO

ALTER TABLE [sales_return_lines] DROP CONSTRAINT [FK_sales_return_lines_sales_returns_sales_return_id_salon_id_invoice_id];
GO

DROP INDEX [IX_salon_invoices_salon_id_appointment_id] ON [salon_invoices];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_balance];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_draft_state];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_nonnegative_totals];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_posted_identity];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_posting];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_settled_posting];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_settlement];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_settlement_amounts];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_status];
GO

ALTER TABLE [salon_invoices] DROP CONSTRAINT [ck_salon_invoices_void_state];
GO

ALTER TABLE [sales_returns] DROP CONSTRAINT [AK_sales_returns_id_salon_id_invoice_id];
GO

DROP INDEX [IX_sales_returns_salon_id_return_number] ON [sales_returns];
GO

ALTER TABLE [sales_returns] DROP CONSTRAINT [ck_sales_returns_amounts];
GO

ALTER TABLE [sales_returns] DROP CONSTRAINT [ck_sales_returns_posting];
GO

ALTER TABLE [sales_returns] DROP CONSTRAINT [ck_sales_returns_void];
GO

ALTER TABLE [sales_return_status_history] DROP CONSTRAINT [ck_sales_return_history_transition];
GO

DROP INDEX [IX_sales_return_lines_sales_return_id_salon_id_invoice_id] ON [sales_return_lines];
GO

ALTER TABLE [sales_return_lines] DROP CONSTRAINT [ck_sales_return_lines_amounts];
GO

ALTER TABLE [sales_return_lines] DROP CONSTRAINT [ck_sales_return_lines_quantities];
GO

DROP INDEX [IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id] ON [membership_subscriptions];
GO

DROP INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id] ON [membership_subscriptions];
GO

ALTER TABLE [membership_subscriptions] DROP CONSTRAINT [ck_membership_subscriptions_purchase_source];
GO

DROP INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id] ON [loyalty_transactions];
GO

DROP INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id] ON [loyalty_transactions];
GO

ALTER TABLE [loyalty_transactions] DROP CONSTRAINT [ck_loyalty_transactions_typed_reference];
GO

ALTER TABLE [invoice_status_history] DROP CONSTRAINT [ck_invoice_status_history_event];
GO

ALTER TABLE [invoice_status_history] DROP CONSTRAINT [ck_invoice_status_history_transition];
GO

DROP INDEX [IX_invoice_payments_salon_id_invoice_id_status] ON [invoice_payments];
GO

DROP INDEX [IX_invoice_payments_salon_id_payment_number] ON [invoice_payments];
GO

DROP INDEX [IX_invoice_payments_salon_id_provider_code_snapshot_provider_reference] ON [invoice_payments];
GO

ALTER TABLE [invoice_payments] DROP CONSTRAINT [ck_invoice_payments_cash];
GO

ALTER TABLE [invoice_payments] DROP CONSTRAINT [ck_invoice_payments_lifecycle];
GO

ALTER TABLE [invoice_payments] DROP CONSTRAINT [ck_invoice_payments_number];
GO

ALTER TABLE [invoice_payments] DROP CONSTRAINT [ck_invoice_payments_pending_method];
GO

ALTER TABLE [invoice_payments] DROP CONSTRAINT [ck_invoice_payments_source];
GO

ALTER TABLE [invoice_payment_status_history] DROP CONSTRAINT [ck_invoice_payment_history_from];
GO

ALTER TABLE [invoice_payment_status_history] DROP CONSTRAINT [ck_invoice_payment_history_to];
GO

ALTER TABLE [invoice_lines] DROP CONSTRAINT [ck_invoice_lines_amounts];
GO

ALTER TABLE [invoice_lines] DROP CONSTRAINT [ck_invoice_lines_product_cost];
GO

ALTER TABLE [invoice_lines] DROP CONSTRAINT [ck_invoice_lines_product_cost_amounts];
GO

ALTER TABLE [invoice_lines] DROP CONSTRAINT [ck_invoice_lines_reference];
GO

DROP INDEX [IX_invoice_line_tax_components_tax_component_id_tax_scheme_id] ON [invoice_line_tax_components];
GO

DROP INDEX [IX_invoice_line_tax_components_tax_scheme_id_salon_id] ON [invoice_line_tax_components];
GO

ALTER TABLE [invoice_line_tax_components] DROP CONSTRAINT [ck_invoice_line_tax_components_amounts];
GO

ALTER TABLE [invoice_line_tax_components] DROP CONSTRAINT [ck_invoice_line_tax_components_source];
GO

DROP INDEX [IX_invoice_line_employees_salon_id_invoice_line_id_is_primary] ON [invoice_line_employees];
GO

ALTER TABLE [invoice_line_employees] DROP CONSTRAINT [ck_invoice_line_employees_contribution];
GO

ALTER TABLE [invoice_adjustments] DROP CONSTRAINT [ck_invoice_adjustments_amount];
GO

ALTER TABLE [invoice_adjustments] DROP CONSTRAINT [ck_invoice_adjustments_percentage];
GO

ALTER TABLE [invoice_adjustments] DROP CONSTRAINT [ck_invoice_adjustments_source];
GO

DROP INDEX [IX_invoice_adjustment_allocations_invoice_id_salon_id] ON [invoice_adjustment_allocations];
GO

ALTER TABLE [customer_packages] DROP CONSTRAINT [AK_customer_packages_id_salon_id_customer_id];
GO

ALTER TABLE [customer_packages] DROP CONSTRAINT [AK_customer_packages_id_salon_id_service_package_id];
GO

ALTER TABLE [customer_packages] DROP CONSTRAINT [ck_customer_packages_amounts];
GO

ALTER TABLE [customer_packages] DROP CONSTRAINT [ck_customer_packages_cancellation];
GO

ALTER TABLE [customer_packages] DROP CONSTRAINT [ck_customer_packages_dates];
GO

ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [AK_customer_package_usage_transactions_id_salon_id];
GO

ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [AK_customer_package_usage_transactions_id_salon_id_customer_package_id_customer_package_balance_id_customer_id_service_id];
GO

DROP INDEX [IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id_service_id] ON [customer_package_usage_transactions];
GO

DROP INDEX [IX_customer_package_usage_transactions_customer_package_id_salon_id_customer_id] ON [customer_package_usage_transactions];
GO

DROP INDEX [IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id_customer_package_balance_id_custome~] ON [customer_package_usage_transactions];
GO

DROP INDEX [IX_customer_package_usage_transactions_salon_id_customer_package_id_occurred_at_utc] ON [customer_package_usage_transactions];
GO

DROP INDEX [IX_customer_package_usage_transactions_salon_id_idempotency_key] ON [customer_package_usage_transactions];
GO

DROP INDEX [IX_customer_package_usage_transactions_salon_id_reverses_transaction_id] ON [customer_package_usage_transactions];
GO

ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [ck_customer_package_usage_balance];
GO

ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [ck_customer_package_usage_return_source];
GO

ALTER TABLE [customer_package_balances] DROP CONSTRAINT [AK_customer_package_balances_id_salon_id_customer_package_id_service_id];
GO

DROP INDEX [IX_customer_package_balances_customer_package_id_salon_id_service_package_id] ON [customer_package_balances];
GO

DROP INDEX [IX_customer_package_balances_service_package_item_id_salon_id_service_package_id_service_id] ON [customer_package_balances];
GO

ALTER TABLE [customer_package_balances] DROP CONSTRAINT [ck_customer_package_balances];
GO

DECLARE @var0 sysname;
SELECT @var0 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_status_history]') AND [c].[name] = N'to_status');
IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [invoice_status_history] DROP CONSTRAINT [' + @var0 + '];');
ALTER TABLE [invoice_status_history] DROP COLUMN [to_status];
GO

DECLARE @var1 sysname;
SELECT @var1 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'refund_source_type');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var1 + '];');
ALTER TABLE [invoice_payments] DROP COLUMN [refund_source_type];
GO

DECLARE @var2 sysname;
SELECT @var2 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_lines]') AND [c].[name] = N'notes');
IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [invoice_lines] DROP CONSTRAINT [' + @var2 + '];');
ALTER TABLE [invoice_lines] DROP COLUMN [notes];
GO

DECLARE @var3 sysname;
SELECT @var3 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_line_tax_components]') AND [c].[name] = N'rate_percentage_snapshot');
IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [invoice_line_tax_components] DROP CONSTRAINT [' + @var3 + '];');
ALTER TABLE [invoice_line_tax_components] DROP COLUMN [rate_percentage_snapshot];
GO

DECLARE @var4 sysname;
SELECT @var4 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_line_employees]') AND [c].[name] = N'employee_name_snapshot');
IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [invoice_line_employees] DROP CONSTRAINT [' + @var4 + '];');
ALTER TABLE [invoice_line_employees] DROP COLUMN [employee_name_snapshot];
GO

DECLARE @var5 sysname;
SELECT @var5 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customer_package_balances]') AND [c].[name] = N'service_package_id');
IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [customer_package_balances] DROP CONSTRAINT [' + @var5 + '];');
ALTER TABLE [customer_package_balances] DROP COLUMN [service_package_id];
GO

EXEC sp_rename N'[salon_invoices].[status]', N'commercial_status', N'COLUMN';
GO

EXEC sp_rename N'[salon_invoices].[IX_salon_invoices_salon_id_branch_id_local_business_date_status]', N'IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status', N'INDEX';
GO

EXEC sp_rename N'[invoice_status_history].[from_status]', N'to_settlement_status', N'COLUMN';
GO

EXEC sp_rename N'[invoice_payments].[provider_reference]', N'provider_transaction_id', N'COLUMN';
GO

EXEC sp_rename N'[invoice_payments].[masked_display_data]', N'masked_display_value', N'COLUMN';
GO

EXEC sp_rename N'[invoice_line_tax_components].[tax_scheme_id]', N'updated_by_user_id', N'COLUMN';
GO

EXEC sp_rename N'[invoice_line_tax_components].[tax_component_id]', N'source_tax_scheme_id', N'COLUMN';
GO

EXEC sp_rename N'[invoice_adjustments].[membership_subscription_id]', N'source_membership_subscription_id', N'COLUMN';
GO

EXEC sp_rename N'[invoice_adjustments].[loyalty_transaction_id]', N'source_loyalty_transaction_id', N'COLUMN';
GO

EXEC sp_rename N'[invoice_adjustments].[customer_package_id]', N'source_customer_package_id', N'COLUMN';
GO

EXEC sp_rename N'[invoice_adjustments].[IX_invoice_adjustments_membership_subscription_id_salon_id]', N'IX_invoice_adjustments_source_membership_subscription_id_salon_id', N'INDEX';
GO

EXEC sp_rename N'[invoice_adjustments].[IX_invoice_adjustments_loyalty_transaction_id_salon_id]', N'IX_invoice_adjustments_source_loyalty_transaction_id_salon_id', N'INDEX';
GO

EXEC sp_rename N'[invoice_adjustments].[IX_invoice_adjustments_customer_package_id_salon_id]', N'IX_invoice_adjustments_source_customer_package_id_salon_id', N'INDEX';
GO

DECLARE @var6 sysname;
SELECT @var6 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[salon_invoices]') AND [c].[name] = N'source');
IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [salon_invoices] DROP CONSTRAINT [' + @var6 + '];');
ALTER TABLE [salon_invoices] ALTER COLUMN [source] nvarchar(30) NOT NULL;
GO

DECLARE @var7 sysname;
SELECT @var7 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[salon_invoices]') AND [c].[name] = N'guest_name');
IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [salon_invoices] DROP CONSTRAINT [' + @var7 + '];');
ALTER TABLE [salon_invoices] ALTER COLUMN [guest_name] nvarchar(160) NULL;
GO

DROP INDEX [IX_salon_invoices_salon_id_completion_idempotency_key] ON [salon_invoices];
DECLARE @var8 sysname;
SELECT @var8 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[salon_invoices]') AND [c].[name] = N'completion_idempotency_key');
IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [salon_invoices] DROP CONSTRAINT [' + @var8 + '];');
ALTER TABLE [salon_invoices] ALTER COLUMN [completion_idempotency_key] nvarchar(160) NULL;
CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_completion_idempotency_key] ON [salon_invoices] ([salon_id], [completion_idempotency_key]) WHERE [completion_idempotency_key] IS NOT NULL;
GO

DECLARE @var9 sysname;
SELECT @var9 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[sales_returns]') AND [c].[name] = N'return_number');
IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [sales_returns] DROP CONSTRAINT [' + @var9 + '];');
UPDATE [sales_returns] SET [return_number] = N'' WHERE [return_number] IS NULL;
ALTER TABLE [sales_returns] ALTER COLUMN [return_number] nvarchar(60) NOT NULL;
ALTER TABLE [sales_returns] ADD DEFAULT N'' FOR [return_number];
GO

DROP INDEX [IX_sales_returns_salon_id_idempotency_key] ON [sales_returns];
DECLARE @var10 sysname;
SELECT @var10 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[sales_returns]') AND [c].[name] = N'idempotency_key');
IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [sales_returns] DROP CONSTRAINT [' + @var10 + '];');
ALTER TABLE [sales_returns] ALTER COLUMN [idempotency_key] nvarchar(160) NULL;
CREATE UNIQUE INDEX [IX_sales_returns_salon_id_idempotency_key] ON [sales_returns] ([salon_id], [idempotency_key]) WHERE [idempotency_key] IS NOT NULL;
GO

DECLARE @var11 sysname;
SELECT @var11 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[sales_return_lines]') AND [c].[name] = N'reason');
IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [sales_return_lines] DROP CONSTRAINT [' + @var11 + '];');
UPDATE [sales_return_lines] SET [reason] = N'' WHERE [reason] IS NULL;
ALTER TABLE [sales_return_lines] ALTER COLUMN [reason] nvarchar(1000) NOT NULL;
ALTER TABLE [sales_return_lines] ADD DEFAULT N'' FOR [reason];
GO

ALTER TABLE [sales_return_lines] ADD [branch_id] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
GO

ALTER TABLE [sales_return_lines] ADD [created_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [sales_return_lines] ADD [display_order] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [sales_return_lines] ADD [updated_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [membership_subscriptions] ADD [purchase_invoice_line_type] nvarchar(30) NULL;
GO

ALTER TABLE [invoice_status_history] ADD [from_commercial_status] nvarchar(30) NULL;
GO

ALTER TABLE [invoice_status_history] ADD [from_settlement_status] nvarchar(30) NULL;
GO

ALTER TABLE [invoice_status_history] ADD [to_commercial_status] nvarchar(30) NULL;
GO

DECLARE @var12 sysname;
SELECT @var12 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'payment_number');
IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var12 + '];');
UPDATE [invoice_payments] SET [payment_number] = N'' WHERE [payment_number] IS NULL;
ALTER TABLE [invoice_payments] ALTER COLUMN [payment_number] nvarchar(60) NOT NULL;
ALTER TABLE [invoice_payments] ADD DEFAULT N'' FOR [payment_number];
GO

DECLARE @var13 sysname;
SELECT @var13 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'method_name_snapshot');
IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var13 + '];');
ALTER TABLE [invoice_payments] ALTER COLUMN [method_name_snapshot] nvarchar(120) NOT NULL;
GO

DECLARE @var14 sysname;
SELECT @var14 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'metadata_json');
IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var14 + '];');
ALTER TABLE [invoice_payments] ALTER COLUMN [metadata_json] nvarchar(max) NULL;
GO

DROP INDEX [IX_invoice_payments_salon_id_idempotency_key] ON [invoice_payments];
DECLARE @var15 sysname;
SELECT @var15 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'idempotency_key');
IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var15 + '];');
ALTER TABLE [invoice_payments] ALTER COLUMN [idempotency_key] nvarchar(160) NOT NULL;
CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_idempotency_key] ON [invoice_payments] ([salon_id], [idempotency_key]);
GO

DECLARE @var16 sysname;
SELECT @var16 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'external_reference');
IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var16 + '];');
ALTER TABLE [invoice_payments] ALTER COLUMN [external_reference] nvarchar(160) NULL;
GO

DECLARE @var17 sysname;
SELECT @var17 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'provider_transaction_id');
IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var17 + '];');
ALTER TABLE [invoice_payments] ALTER COLUMN [provider_transaction_id] nvarchar(160) NULL;
GO

DECLARE @var18 sysname;
SELECT @var18 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_payments]') AND [c].[name] = N'masked_display_value');
IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [invoice_payments] DROP CONSTRAINT [' + @var18 + '];');
ALTER TABLE [invoice_payments] ALTER COLUMN [masked_display_value] nvarchar(160) NULL;
GO

ALTER TABLE [invoice_payments] ADD [currency_decimal_digits_snapshot] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [invoice_payments] ADD [initiated_at_utc] datetime2(6) NOT NULL DEFAULT '0001-01-01T00:00:00.000000';
GO

DECLARE @var19 sysname;
SELECT @var19 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_lines]') AND [c].[name] = N'unit_of_measure_snapshot');
IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [invoice_lines] DROP CONSTRAINT [' + @var19 + '];');
ALTER TABLE [invoice_lines] ALTER COLUMN [unit_of_measure_snapshot] nvarchar(30) NULL;
GO

ALTER TABLE [invoice_lines] ADD [item_reference_id] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
GO

ALTER TABLE [invoice_line_tax_components] ADD [created_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [invoice_line_tax_components] ADD [source_tax_component_id] uniqueidentifier NULL;
GO

ALTER TABLE [invoice_line_tax_components] ADD [tax_rate_percentage] decimal(7,4) NOT NULL DEFAULT 0.0;
GO

DECLARE @var20 sysname;
SELECT @var20 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[invoice_line_employees]') AND [c].[name] = N'contribution_value');
IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [invoice_line_employees] DROP CONSTRAINT [' + @var20 + '];');
ALTER TABLE [invoice_line_employees] ALTER COLUMN [contribution_value] decimal(9,4) NULL;
GO

ALTER TABLE [invoice_line_employees] ADD [created_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [invoice_line_employees] ADD [employee_name_arabic_snapshot] nvarchar(160) NOT NULL DEFAULT N'';
GO

ALTER TABLE [invoice_line_employees] ADD [employee_name_english_snapshot] nvarchar(160) NOT NULL DEFAULT N'';
GO

ALTER TABLE [invoice_line_employees] ADD [updated_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [invoice_adjustments] ADD [created_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [invoice_adjustments] ADD [updated_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [invoice_adjustment_allocations] ADD [created_by_user_id] uniqueidentifier NULL;
GO

ALTER TABLE [invoice_adjustment_allocations] ADD [updated_by_user_id] uniqueidentifier NULL;
GO

DECLARE @var21 sysname;
SELECT @var21 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customer_packages]') AND [c].[name] = N'package_name_english_snapshot');
IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [customer_packages] DROP CONSTRAINT [' + @var21 + '];');
ALTER TABLE [customer_packages] ALTER COLUMN [package_name_english_snapshot] nvarchar(160) NOT NULL;
GO

DECLARE @var22 sysname;
SELECT @var22 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customer_packages]') AND [c].[name] = N'package_name_arabic_snapshot');
IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [customer_packages] DROP CONSTRAINT [' + @var22 + '];');
ALTER TABLE [customer_packages] ALTER COLUMN [package_name_arabic_snapshot] nvarchar(160) NOT NULL;
GO

ALTER TABLE [customer_packages] ADD [validity_days_snapshot] int NOT NULL DEFAULT 0;
GO

DECLARE @var23 sysname;
SELECT @var23 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customer_package_usage_transactions]') AND [c].[name] = N'idempotency_key');
IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [customer_package_usage_transactions] DROP CONSTRAINT [' + @var23 + '];');
ALTER TABLE [customer_package_usage_transactions] ALTER COLUMN [idempotency_key] nvarchar(160) NOT NULL;
GO

ALTER TABLE [service_package_items] ADD CONSTRAINT [AK_service_package_items_id_salon_id] UNIQUE ([id], [salon_id]);
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [AK_membership_subscriptions_id_salon_id_customer_id_membership_plan_id] UNIQUE ([id], [salon_id], [customer_id], [membership_plan_id]);
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [AK_loyalty_transactions_id_salon_id_loyalty_account_id_customer_id] UNIQUE ([id], [salon_id], [loyalty_account_id], [customer_id]);
GO

ALTER TABLE [loyalty_accounts] ADD CONSTRAINT [AK_loyalty_accounts_id_salon_id_customer_id] UNIQUE ([id], [salon_id], [customer_id]);
GO

ALTER TABLE [invoice_lines] ADD CONSTRAINT [AK_invoice_lines_id_salon_id_invoice_id_line_type_item_reference_id] UNIQUE ([id], [salon_id], [invoice_id], [line_type], [item_reference_id]);
GO

ALTER TABLE [customer_package_usage_transactions] ADD CONSTRAINT [AK_customer_package_usage_transactions_id_salon_id_customer_package_id] UNIQUE ([id], [salon_id], [customer_package_id]);
GO

ALTER TABLE [appointment_services] ADD CONSTRAINT [AK_appointment_services_id_salon_id_appointment_id_service_id] UNIQUE ([id], [salon_id], [appointment_id], [service_id]);
GO

CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_appointment_id] ON [salon_invoices] ([salon_id], [appointment_id]) WHERE [appointment_id] IS NOT NULL AND [commercial_status] <> 'VOIDED';
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_adjustment_limits] CHECK ([line_adjustment_amount] + [invoice_adjustment_amount] <= [gross_amount]);
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_commercial_status] CHECK ([commercial_status] IN ('DRAFT','POSTED','VOIDED'));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_customer_snapshots] CHECK ([customer_id] IS NULL OR ([customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_draft_state] CHECK ([commercial_status] <> 'DRAFT' OR ([invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0 AND [settlement_status] = 'UNPAID'));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_identity] CHECK ([commercial_status] = 'DRAFT' OR [customer_id] IS NOT NULL OR ([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_payment_totals] CHECK ([refunded_amount] <= [paid_amount] AND [balance_due_amount] = [grand_total_amount] - [paid_amount]);
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_posted_state] CHECK ([commercial_status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [balance_due_amount] = 0));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_settlement_status] CHECK ([settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_settlement_totals] CHECK (([settlement_status] = 'UNPAID' AND [commercial_status] = 'DRAFT' AND [paid_amount] = 0 AND [refunded_amount] = 0) OR ([settlement_status] = 'PAID' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = 0) OR ([settlement_status] = 'PARTIALLY_REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR ([settlement_status] = 'REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = [paid_amount]));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_totals_nonnegative] CHECK ([gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [balance_due_amount] >= 0);
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_void_state] CHECK (([commercial_status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL) OR ([commercial_status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL));
GO

ALTER TABLE [salon_invoices] ADD CONSTRAINT [ck_salon_invoices_zero_total] CHECK ([grand_total_amount] <> 0 OR ([paid_amount] = 0 AND ([commercial_status] = 'DRAFT' OR [settlement_status] = 'PAID')));
GO

CREATE INDEX [IX_sales_returns_salon_id_invoice_id_status] ON [sales_returns] ([salon_id], [invoice_id], [status]);
GO

CREATE UNIQUE INDEX [IX_sales_returns_salon_id_return_number] ON [sales_returns] ([salon_id], [return_number]);
GO

ALTER TABLE [sales_returns] ADD CONSTRAINT [ck_sales_returns_amounts] CHECK ([gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]);
GO

ALTER TABLE [sales_returns] ADD CONSTRAINT [ck_sales_returns_idempotency] CHECK (([idempotency_key] IS NULL AND [request_hash] IS NULL) OR ([idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL));
GO

ALTER TABLE [sales_returns] ADD CONSTRAINT [ck_sales_returns_posted_state] CHECK ([status] <> 'POSTED' OR [posted_at_utc] IS NOT NULL);
GO

ALTER TABLE [sales_returns] ADD CONSTRAINT [ck_sales_returns_void_state] CHECK (([status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [posted_at_utc] IS NULL) OR ([status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL));
GO

ALTER TABLE [sales_return_status_history] ADD CONSTRAINT [ck_sales_return_status_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED'));
GO

ALTER TABLE [sales_return_status_history] ADD CONSTRAINT [ck_sales_return_status_history_to_status] CHECK ([to_status] IN ('DRAFT','POSTED','VOIDED'));
GO

CREATE INDEX [IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id] ON [sales_return_lines] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
GO

CREATE INDEX [IX_sales_return_lines_salon_id_invoice_id_invoice_line_id] ON [sales_return_lines] ([salon_id], [invoice_id], [invoice_line_id]);
GO

ALTER TABLE [sales_return_lines] ADD CONSTRAINT [ck_sales_return_lines_amounts] CHECK ([gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]);
GO

ALTER TABLE [sales_return_lines] ADD CONSTRAINT [ck_sales_return_lines_display_order] CHECK ([display_order] BETWEEN 0 AND 9999);
GO

ALTER TABLE [sales_return_lines] ADD CONSTRAINT [ck_sales_return_lines_quantity] CHECK ([returned_quantity] > 0 AND [restock_quantity] BETWEEN 0 AND [returned_quantity]);
GO

ALTER TABLE [sales_return_lines] ADD CONSTRAINT [ck_sales_return_lines_restock] CHECK ([disposition] = 'RESTOCK' OR [restock_quantity] = 0);
GO

CREATE INDEX [IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id] ON [membership_subscriptions] ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id], [purchase_invoice_line_type], [membership_plan_id]);
GO

CREATE INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] ON [membership_subscriptions] ([renewed_from_subscription_id], [salon_id], [customer_id], [membership_plan_id]);
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [ck_membership_subscriptions_purchase_source] CHECK (([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL AND [purchase_invoice_line_type] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL AND [purchase_invoice_line_type] IS NOT NULL AND [purchase_invoice_line_type] = 'MEMBERSHIP'));
GO

CREATE INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id] ON [loyalty_transactions] ([loyalty_account_id], [salon_id], [customer_id]);
GO

CREATE INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] ON [loyalty_transactions] ([reverses_transaction_id], [salon_id], [loyalty_account_id], [customer_id]);
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [ck_loyalty_transactions_typed_reference] CHECK (([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [source_type] = 'POS' AND [transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL)));
GO

ALTER TABLE [invoice_status_history] ADD CONSTRAINT [ck_invoice_status_history_commercial_status] CHECK (([from_commercial_status] IS NULL OR [from_commercial_status] IN ('DRAFT','POSTED','VOIDED')) AND ([to_commercial_status] IS NULL OR [to_commercial_status] IN ('DRAFT','POSTED','VOIDED')));
GO

ALTER TABLE [invoice_status_history] ADD CONSTRAINT [ck_invoice_status_history_dimension] CHECK (([event_type] = 'COMMERCIAL' AND [to_commercial_status] IS NOT NULL AND [from_settlement_status] IS NULL AND [to_settlement_status] IS NULL) OR ([event_type] = 'SETTLEMENT' AND [to_settlement_status] IS NOT NULL AND [from_commercial_status] IS NULL AND [to_commercial_status] IS NULL));
GO

ALTER TABLE [invoice_status_history] ADD CONSTRAINT [ck_invoice_status_history_event_type] CHECK ([event_type] IN ('COMMERCIAL','SETTLEMENT'));
GO

ALTER TABLE [invoice_status_history] ADD CONSTRAINT [ck_invoice_status_history_settlement_status] CHECK (([from_settlement_status] IS NULL OR [from_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND ([to_settlement_status] IS NULL OR [to_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')));
GO

CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_external_reference_direction] ON [invoice_payments] ([salon_id], [external_reference], [direction]) WHERE [external_reference] IS NOT NULL;
GO

CREATE INDEX [IX_invoice_payments_salon_id_invoice_id_status_direction] ON [invoice_payments] ([salon_id], [invoice_id], [status], [direction]);
GO

CREATE INDEX [IX_invoice_payments_salon_id_parent_payment_id] ON [invoice_payments] ([salon_id], [parent_payment_id]);
GO

CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_payment_number] ON [invoice_payments] ([salon_id], [payment_number]);
GO

CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_provider_code_snapshot_provider_transaction_id_direction] ON [invoice_payments] ([salon_id], [provider_code_snapshot], [provider_transaction_id], [direction]) WHERE [provider_transaction_id] IS NOT NULL;
GO

CREATE INDEX [IX_invoice_payments_salon_id_sales_return_id] ON [invoice_payments] ([salon_id], [sales_return_id]);
GO

ALTER TABLE [invoice_payments] ADD CONSTRAINT [ck_invoice_payments_cash] CHECK (([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR (NOT ([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL));
GO

ALTER TABLE [invoice_payments] ADD CONSTRAINT [ck_invoice_payments_cash_status] CHECK ([method_code_snapshot] <> 'CASH' OR [status] = 'SUCCEEDED');
GO

ALTER TABLE [invoice_payments] ADD CONSTRAINT [ck_invoice_payments_currency_digits] CHECK ([currency_decimal_digits_snapshot] BETWEEN 0 AND 4);
GO

ALTER TABLE [invoice_payments] ADD CONSTRAINT [ck_invoice_payments_method_code] CHECK ([method_code_snapshot] IN ('CASH','CARD','UPI','WAMD'));
GO

ALTER TABLE [invoice_payments] ADD CONSTRAINT [ck_invoice_payments_relationship] CHECK (([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL));
GO

ALTER TABLE [invoice_payments] ADD CONSTRAINT [ck_invoice_payments_status_timestamps] CHECK (([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL));
GO

ALTER TABLE [invoice_payment_status_history] ADD CONSTRAINT [ck_invoice_payment_status_history_from_status] CHECK ([from_status] IS NULL OR [from_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED'));
GO

ALTER TABLE [invoice_payment_status_history] ADD CONSTRAINT [ck_invoice_payment_status_history_to_status] CHECK ([to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED'));
GO

CREATE INDEX [IX_invoice_lines_salon_id_appointment_service_id] ON [invoice_lines] ([salon_id], [appointment_service_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_membership_plan_id] ON [invoice_lines] ([salon_id], [membership_plan_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_product_id] ON [invoice_lines] ([salon_id], [product_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_service_id] ON [invoice_lines] ([salon_id], [service_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_service_package_id] ON [invoice_lines] ([salon_id], [service_package_id]);
GO

ALTER TABLE [invoice_lines] ADD CONSTRAINT [ck_invoice_lines_catalog_reference] CHECK (([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL));
GO

ALTER TABLE [invoice_lines] ADD CONSTRAINT [ck_invoice_lines_cost_snapshots] CHECK (([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL AND [product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] = [quantity] * [product_unit_cost_snapshot]) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL));
GO

ALTER TABLE [invoice_lines] ADD CONSTRAINT [ck_invoice_lines_display_order] CHECK ([display_order] BETWEEN 0 AND 9999);
GO

ALTER TABLE [invoice_lines] ADD CONSTRAINT [ck_invoice_lines_formulas] CHECK ([gross_amount] = [quantity] * [charged_unit_price_snapshot] AND [discounted_amount] = [gross_amount] - [line_adjustment_amount] - [allocated_invoice_adjustment_amount] AND (([prices_include_tax_snapshot] = 1 AND [line_total_amount] = [discounted_amount] AND [taxable_base_amount] = [discounted_amount] - [tax_amount]) OR ([prices_include_tax_snapshot] = 0 AND [taxable_base_amount] = [discounted_amount] AND [line_total_amount] = [discounted_amount] + [tax_amount])));
GO

ALTER TABLE [invoice_lines] ADD CONSTRAINT [ck_invoice_lines_money] CHECK ([catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0);
GO

ALTER TABLE [invoice_lines] ADD CONSTRAINT [ck_invoice_lines_price_override_reason] CHECK ([catalog_unit_price_snapshot] = [charged_unit_price_snapshot] OR ([price_override_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([price_override_reason]))) > 0));
GO

CREATE INDEX [IX_invoice_line_tax_components_salon_id_invoice_id_display_order] ON [invoice_line_tax_components] ([salon_id], [invoice_id], [display_order]);
GO

CREATE INDEX [IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id] ON [invoice_line_tax_components] ([source_tax_component_id], [source_tax_scheme_id]);
GO

CREATE INDEX [IX_invoice_line_tax_components_source_tax_scheme_id_salon_id] ON [invoice_line_tax_components] ([source_tax_scheme_id], [salon_id]);
GO

ALTER TABLE [invoice_line_tax_components] ADD CONSTRAINT [ck_invoice_line_tax_components_amounts] CHECK ([taxable_amount] >= 0 AND [tax_amount] >= 0);
GO

ALTER TABLE [invoice_line_tax_components] ADD CONSTRAINT [ck_invoice_line_tax_components_order] CHECK ([calculation_order] BETWEEN 0 AND 9999 AND [display_order] BETWEEN 0 AND 9999);
GO

ALTER TABLE [invoice_line_tax_components] ADD CONSTRAINT [ck_invoice_line_tax_components_rate] CHECK ([tax_rate_percentage] BETWEEN 0 AND 100);
GO

ALTER TABLE [invoice_line_tax_components] ADD CONSTRAINT [ck_invoice_line_tax_components_source] CHECK (([source_tax_scheme_id] IS NULL AND [source_tax_component_id] IS NULL) OR ([source_tax_scheme_id] IS NOT NULL AND [source_tax_component_id] IS NOT NULL));
GO

CREATE UNIQUE INDEX [IX_invoice_line_employees_invoice_line_id_is_primary] ON [invoice_line_employees] ([invoice_line_id], [is_primary]) WHERE [is_primary] = 1;
GO

ALTER TABLE [invoice_line_employees] ADD CONSTRAINT [ck_invoice_line_employees_contribution_method] CHECK ([contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL'));
GO

ALTER TABLE [invoice_line_employees] ADD CONSTRAINT [ck_invoice_line_employees_contribution_value] CHECK (([contribution_method] = 'PERCENTAGE' AND [contribution_value] BETWEEN 0 AND 100) OR ([contribution_method] <> 'PERCENTAGE' AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100)));
GO

CREATE INDEX [IX_invoice_adjustments_salon_id_invoice_line_id] ON [invoice_adjustments] ([salon_id], [invoice_line_id]);
GO

ALTER TABLE [invoice_adjustments] ADD CONSTRAINT [ck_invoice_adjustments_display_order] CHECK ([display_order] BETWEEN 0 AND 9999);
GO

ALTER TABLE [invoice_adjustments] ADD CONSTRAINT [ck_invoice_adjustments_source] CHECK (([adjustment_type] = 'MANUAL_DISCOUNT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [source_membership_subscription_id] IS NOT NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'LOYALTY_REDEMPTION' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NOT NULL AND [source_customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot] > 0) OR ([adjustment_type] = 'PACKAGE_CREDIT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NOT NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot] > 0));
GO

ALTER TABLE [invoice_adjustments] ADD CONSTRAINT [ck_invoice_adjustments_values] CHECK ([requested_value] >= 0 AND [calculated_amount] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100));
GO

CREATE INDEX [IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order] ON [invoice_adjustment_allocations] ([salon_id], [invoice_id], [display_order]);
GO

ALTER TABLE [invoice_adjustment_allocations] ADD CONSTRAINT [ck_invoice_adjustment_allocations_display_order] CHECK ([display_order] BETWEEN 0 AND 9999);
GO

CREATE INDEX [IX_customer_packages_salon_id_purchase_branch_id_purchase_date] ON [customer_packages] ([salon_id], [purchase_branch_id], [purchase_date]);
GO

ALTER TABLE [customer_packages] ADD CONSTRAINT [ck_customer_packages_cancellation] CHECK (([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL) OR ([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL));
GO

ALTER TABLE [customer_packages] ADD CONSTRAINT [ck_customer_packages_prices] CHECK ([package_price_snapshot] >= 0 AND [purchased_price] >= 0);
GO

ALTER TABLE [customer_packages] ADD CONSTRAINT [ck_customer_packages_validity] CHECK ([validity_days_snapshot] BETWEEN 1 AND 3650 AND [purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id] ON [customer_package_usage_transactions] ([customer_package_balance_id], [salon_id], [customer_package_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_customer_package_id_salon_id] ON [customer_package_usage_transactions] ([customer_package_id], [salon_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id] ON [customer_package_usage_transactions] ([reverses_transaction_id], [salon_id], [customer_package_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_salon_id_branch_id_occurred_at_utc] ON [customer_package_usage_transactions] ([salon_id], [branch_id], [occurred_at_utc]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_salon_id_customer_id_occurred_at_utc] ON [customer_package_usage_transactions] ([salon_id], [customer_id], [occurred_at_utc]);
GO

CREATE UNIQUE INDEX [IX_customer_package_usage_transactions_salon_id_customer_package_id_idempotency_key] ON [customer_package_usage_transactions] ([salon_id], [customer_package_id], [idempotency_key]);
GO

CREATE UNIQUE INDEX [IX_customer_package_usage_transactions_salon_id_customer_package_id_reverses_transaction_id] ON [customer_package_usage_transactions] ([salon_id], [customer_package_id], [reverses_transaction_id]) WHERE [reverses_transaction_id] IS NOT NULL;
GO

CREATE INDEX [IX_customer_package_usage_transactions_salon_id_invoice_id_invoice_line_id] ON [customer_package_usage_transactions] ([salon_id], [invoice_id], [invoice_line_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_salon_id_sales_return_id] ON [customer_package_usage_transactions] ([salon_id], [sales_return_id]);
GO

ALTER TABLE [customer_package_usage_transactions] ADD CONSTRAINT [ck_customer_package_usage_balance] CHECK ([balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta] AND [quantity_delta] <> 0);
GO

ALTER TABLE [customer_package_usage_transactions] ADD CONSTRAINT [ck_customer_package_usage_invoice_reference] CHECK ([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL);
GO

ALTER TABLE [customer_package_usage_transactions] ADD CONSTRAINT [ck_customer_package_usage_return_reference] CHECK ([sales_return_id] IS NULL OR [invoice_id] IS NOT NULL);
GO

CREATE INDEX [IX_customer_package_balances_customer_package_id_salon_id] ON [customer_package_balances] ([customer_package_id], [salon_id]);
GO

CREATE INDEX [IX_customer_package_balances_salon_id_service_id_remaining_quantity] ON [customer_package_balances] ([salon_id], [service_id], [remaining_quantity]);
GO

CREATE INDEX [IX_customer_package_balances_service_package_item_id_salon_id] ON [customer_package_balances] ([service_package_item_id], [salon_id]);
GO

ALTER TABLE [customer_package_balances] ADD CONSTRAINT [ck_customer_package_balances] CHECK ([allowed_quantity_snapshot] >= 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND [cancelled_quantity] >= 0 AND [remaining_quantity] >= 0 AND [allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]);
GO

ALTER TABLE [customer_package_balances] ADD CONSTRAINT [FK_customer_package_balances_customer_packages_customer_package_id_salon_id] FOREIGN KEY ([customer_package_id], [salon_id]) REFERENCES [customer_packages] ([id], [salon_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [customer_package_balances] ADD CONSTRAINT [FK_customer_package_balances_service_package_items_service_package_item_id_salon_id] FOREIGN KEY ([service_package_item_id], [salon_id]) REFERENCES [service_package_items] ([id], [salon_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [customer_package_usage_transactions] ADD CONSTRAINT [FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id] FOREIGN KEY ([customer_package_balance_id], [salon_id], [customer_package_id]) REFERENCES [customer_package_balances] ([id], [salon_id], [customer_package_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [customer_package_usage_transactions] ADD CONSTRAINT [FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id] FOREIGN KEY ([reverses_transaction_id], [salon_id], [customer_package_id]) REFERENCES [customer_package_usage_transactions] ([id], [salon_id], [customer_package_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [customer_package_usage_transactions] ADD CONSTRAINT [FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id] FOREIGN KEY ([customer_package_id], [salon_id]) REFERENCES [customer_packages] ([id], [salon_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [invoice_adjustments] ADD CONSTRAINT [FK_invoice_adjustments_customer_packages_source_customer_package_id_salon_id] FOREIGN KEY ([source_customer_package_id], [salon_id]) REFERENCES [customer_packages] ([id], [salon_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [invoice_adjustments] ADD CONSTRAINT [FK_invoice_adjustments_loyalty_transactions_source_loyalty_transaction_id_salon_id] FOREIGN KEY ([source_loyalty_transaction_id], [salon_id]) REFERENCES [loyalty_transactions] ([id], [salon_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [invoice_adjustments] ADD CONSTRAINT [FK_invoice_adjustments_membership_subscriptions_source_membership_subscription_id_salon_id] FOREIGN KEY ([source_membership_subscription_id], [salon_id]) REFERENCES [membership_subscriptions] ([id], [salon_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [invoice_line_tax_components] ADD CONSTRAINT [FK_invoice_line_tax_components_tax_components_source_tax_component_id_source_tax_scheme_id] FOREIGN KEY ([source_tax_component_id], [source_tax_scheme_id]) REFERENCES [tax_components] ([id], [tax_scheme_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [invoice_line_tax_components] ADD CONSTRAINT [FK_invoice_line_tax_components_tax_schemes_source_tax_scheme_id_salon_id] FOREIGN KEY ([source_tax_scheme_id], [salon_id]) REFERENCES [tax_schemes] ([id], [salon_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id] FOREIGN KEY ([loyalty_account_id], [salon_id], [customer_id]) REFERENCES [loyalty_accounts] ([id], [salon_id], [customer_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] FOREIGN KEY ([reverses_transaction_id], [salon_id], [loyalty_account_id], [customer_id]) REFERENCES [loyalty_transactions] ([id], [salon_id], [loyalty_account_id], [customer_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~] FOREIGN KEY ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id], [purchase_invoice_line_type], [membership_plan_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id], [line_type], [item_reference_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] FOREIGN KEY ([renewed_from_subscription_id], [salon_id], [customer_id], [membership_plan_id]) REFERENCES [membership_subscriptions] ([id], [salon_id], [customer_id], [membership_plan_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [sales_return_lines] ADD CONSTRAINT [FK_sales_return_lines_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([sales_return_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [sales_returns] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260722050118_Phase5PosPaymentModelSync', N'8.0.13');
GO

COMMIT;
GO

