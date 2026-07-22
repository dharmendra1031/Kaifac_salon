BEGIN TRANSACTION;
GO

ALTER TABLE [loyalty_transactions] DROP CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id];
GO

ALTER TABLE [loyalty_transactions] DROP CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id];
GO

ALTER TABLE [membership_subscriptions] DROP CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id];
GO

DROP INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id] ON [membership_subscriptions];
GO

DROP INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id] ON [loyalty_transactions];
GO

DROP INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id] ON [loyalty_transactions];
GO

ALTER TABLE [membership_subscriptions] ADD [purchase_invoice_id] uniqueidentifier NULL;
GO

ALTER TABLE [membership_subscriptions] ADD [purchase_invoice_line_id] uniqueidentifier NULL;
GO

ALTER TABLE [membership_subscriptions] ADD [purchase_invoice_line_type] nvarchar(30) NULL;
GO

ALTER TABLE [loyalty_transactions] ADD [invoice_id] uniqueidentifier NULL;
GO

ALTER TABLE [loyalty_transactions] ADD [invoice_line_id] uniqueidentifier NULL;
GO

ALTER TABLE [loyalty_transactions] ADD [sales_return_id] uniqueidentifier NULL;
GO

ALTER TABLE [tax_schemes] ADD CONSTRAINT [AK_tax_schemes_id_salon_id] UNIQUE ([id], [salon_id]);
GO

ALTER TABLE [tax_components] ADD CONSTRAINT [AK_tax_components_id_tax_scheme_id] UNIQUE ([id], [tax_scheme_id]);
GO

ALTER TABLE [service_package_items] ADD CONSTRAINT [AK_service_package_items_id_salon_id] UNIQUE ([id], [salon_id]);
GO

ALTER TABLE [service_package_items] ADD CONSTRAINT [AK_service_package_items_id_salon_id_service_package_id] UNIQUE ([id], [salon_id], [service_package_id]);
GO

ALTER TABLE [service_package_items] ADD CONSTRAINT [AK_service_package_items_id_salon_id_service_package_id_service_id] UNIQUE ([id], [salon_id], [service_package_id], [service_id]);
GO

ALTER TABLE [salon_payment_methods] ADD CONSTRAINT [AK_salon_payment_methods_id_salon_id_payment_method_id] UNIQUE ([id], [salon_id], [payment_method_id]);
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [AK_membership_subscriptions_id_salon_id_customer_id_membership_plan_id] UNIQUE ([id], [salon_id], [customer_id], [membership_plan_id]);
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [AK_loyalty_transactions_id_salon_id_loyalty_account_id_customer_id] UNIQUE ([id], [salon_id], [loyalty_account_id], [customer_id]);
GO

ALTER TABLE [loyalty_accounts] ADD CONSTRAINT [AK_loyalty_accounts_id_salon_id_customer_id] UNIQUE ([id], [salon_id], [customer_id]);
GO

ALTER TABLE [appointments] ADD CONSTRAINT [AK_appointments_id_salon_id_branch_id] UNIQUE ([id], [salon_id], [branch_id]);
GO

ALTER TABLE [appointment_services] ADD CONSTRAINT [AK_appointment_services_id_salon_id_appointment_id_service_id] UNIQUE ([id], [salon_id], [appointment_id], [service_id]);
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

CREATE INDEX [IX_membership_subscriptions_purchase_invoice_id_salon_id_purchase_branch_id] ON [membership_subscriptions] ([purchase_invoice_id], [salon_id], [purchase_branch_id]);
GO

CREATE INDEX [IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id] ON [membership_subscriptions] ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id], [purchase_invoice_line_type], [membership_plan_id]);
GO

CREATE INDEX [IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] ON [membership_subscriptions] ([renewed_from_subscription_id], [salon_id], [customer_id], [membership_plan_id]);
GO

CREATE UNIQUE INDEX [IX_membership_subscriptions_salon_id_purchase_invoice_line_id] ON [membership_subscriptions] ([salon_id], [purchase_invoice_line_id]) WHERE [purchase_invoice_line_id] IS NOT NULL;
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [ck_membership_subscriptions_purchase_source] CHECK (([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL AND [purchase_invoice_line_type] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL AND [purchase_invoice_line_type] IS NOT NULL AND [purchase_invoice_line_type] = 'MEMBERSHIP'));
GO

CREATE INDEX [IX_loyalty_transactions_invoice_id_salon_id_branch_id] ON [loyalty_transactions] ([invoice_id], [salon_id], [branch_id]);
GO

CREATE INDEX [IX_loyalty_transactions_invoice_line_id_salon_id_invoice_id] ON [loyalty_transactions] ([invoice_line_id], [salon_id], [invoice_id]);
GO

CREATE INDEX [IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id] ON [loyalty_transactions] ([loyalty_account_id], [salon_id], [customer_id]);
GO

CREATE INDEX [IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] ON [loyalty_transactions] ([reverses_transaction_id], [salon_id], [loyalty_account_id], [customer_id]);
GO

CREATE INDEX [IX_loyalty_transactions_sales_return_id_salon_id_branch_id_invoice_id] ON [loyalty_transactions] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [ck_loyalty_transactions_typed_reference] CHECK (([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [source_type] = 'POS' AND [transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL)));
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [ck_loyalty_transactions_typed_source] CHECK ([source_type] <> 'POS' OR [invoice_id] IS NOT NULL OR [sales_return_id] IS NOT NULL);
GO

CREATE INDEX [IX_customer_package_balances_customer_package_id_salon_id] ON [customer_package_balances] ([customer_package_id], [salon_id]);
GO

CREATE UNIQUE INDEX [IX_customer_package_balances_salon_id_customer_package_id_service_package_item_id] ON [customer_package_balances] ([salon_id], [customer_package_id], [service_package_item_id]);
GO

CREATE INDEX [IX_customer_package_balances_salon_id_service_id_remaining_quantity] ON [customer_package_balances] ([salon_id], [service_id], [remaining_quantity]);
GO

CREATE INDEX [IX_customer_package_balances_service_id_salon_id] ON [customer_package_balances] ([service_id], [salon_id]);
GO

CREATE INDEX [IX_customer_package_balances_service_package_item_id_salon_id] ON [customer_package_balances] ([service_package_item_id], [salon_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_branch_id_salon_id] ON [customer_package_usage_transactions] ([branch_id], [salon_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_customer_id_salon_id] ON [customer_package_usage_transactions] ([customer_id], [salon_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id] ON [customer_package_usage_transactions] ([customer_package_balance_id], [salon_id], [customer_package_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_customer_package_id_salon_id] ON [customer_package_usage_transactions] ([customer_package_id], [salon_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_invoice_id_salon_id_branch_id] ON [customer_package_usage_transactions] ([invoice_id], [salon_id], [branch_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_invoice_line_id_salon_id_invoice_id] ON [customer_package_usage_transactions] ([invoice_line_id], [salon_id], [invoice_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id] ON [customer_package_usage_transactions] ([reverses_transaction_id], [salon_id], [customer_package_id]);
GO

CREATE INDEX [IX_customer_package_usage_transactions_sales_return_id_salon_id_branch_id_invoice_id] ON [customer_package_usage_transactions] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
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

CREATE INDEX [IX_customer_package_usage_transactions_service_id_salon_id] ON [customer_package_usage_transactions] ([service_id], [salon_id]);
GO

CREATE INDEX [IX_customer_packages_customer_id_salon_id] ON [customer_packages] ([customer_id], [salon_id]);
GO

CREATE INDEX [IX_customer_packages_purchase_branch_id_salon_id] ON [customer_packages] ([purchase_branch_id], [salon_id]);
GO

CREATE INDEX [IX_customer_packages_purchase_invoice_id_salon_id_purchase_branch_id] ON [customer_packages] ([purchase_invoice_id], [salon_id], [purchase_branch_id]);
GO

CREATE INDEX [IX_customer_packages_purchase_invoice_line_id_salon_id_purchase_invoice_id] ON [customer_packages] ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id]);
GO

CREATE INDEX [IX_customer_packages_salon_id_customer_id_status_expiry_date] ON [customer_packages] ([salon_id], [customer_id], [status], [expiry_date]);
GO

CREATE INDEX [IX_customer_packages_salon_id_purchase_branch_id_purchase_date] ON [customer_packages] ([salon_id], [purchase_branch_id], [purchase_date]);
GO

CREATE UNIQUE INDEX [IX_customer_packages_salon_id_purchase_invoice_line_id] ON [customer_packages] ([salon_id], [purchase_invoice_line_id]);
GO

CREATE INDEX [IX_customer_packages_service_package_id_salon_id] ON [customer_packages] ([service_package_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_adjustment_allocations_invoice_adjustment_id_salon_id_invoice_id] ON [invoice_adjustment_allocations] ([invoice_adjustment_id], [salon_id], [invoice_id]);
GO

CREATE INDEX [IX_invoice_adjustment_allocations_invoice_line_id_salon_id_invoice_id] ON [invoice_adjustment_allocations] ([invoice_line_id], [salon_id], [invoice_id]);
GO

CREATE UNIQUE INDEX [IX_invoice_adjustment_allocations_salon_id_invoice_adjustment_id_invoice_line_id] ON [invoice_adjustment_allocations] ([salon_id], [invoice_adjustment_id], [invoice_line_id]);
GO

CREATE INDEX [IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order] ON [invoice_adjustment_allocations] ([salon_id], [invoice_id], [display_order]);
GO

CREATE INDEX [IX_invoice_adjustments_invoice_id_salon_id] ON [invoice_adjustments] ([invoice_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_adjustments_invoice_line_id_salon_id_invoice_id] ON [invoice_adjustments] ([invoice_line_id], [salon_id], [invoice_id]);
GO

CREATE UNIQUE INDEX [IX_invoice_adjustments_salon_id_invoice_id_display_order] ON [invoice_adjustments] ([salon_id], [invoice_id], [display_order]);
GO

CREATE INDEX [IX_invoice_adjustments_salon_id_invoice_line_id] ON [invoice_adjustments] ([salon_id], [invoice_line_id]);
GO

CREATE INDEX [IX_invoice_adjustments_source_customer_package_id_salon_id] ON [invoice_adjustments] ([source_customer_package_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_adjustments_source_loyalty_transaction_id_salon_id] ON [invoice_adjustments] ([source_loyalty_transaction_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_adjustments_source_membership_subscription_id_salon_id] ON [invoice_adjustments] ([source_membership_subscription_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_line_employees_employee_id_salon_id] ON [invoice_line_employees] ([employee_id], [salon_id]);
GO

CREATE UNIQUE INDEX [IX_invoice_line_employees_invoice_line_id_is_primary] ON [invoice_line_employees] ([invoice_line_id], [is_primary]) WHERE [is_primary] = 1;
GO

CREATE INDEX [IX_invoice_line_employees_invoice_line_id_salon_id_invoice_id] ON [invoice_line_employees] ([invoice_line_id], [salon_id], [invoice_id]);
GO

CREATE UNIQUE INDEX [IX_invoice_line_employees_salon_id_invoice_line_id_employee_id] ON [invoice_line_employees] ([salon_id], [invoice_line_id], [employee_id]);
GO

CREATE INDEX [IX_invoice_line_tax_components_invoice_line_id_salon_id_invoice_id] ON [invoice_line_tax_components] ([invoice_line_id], [salon_id], [invoice_id]);
GO

CREATE INDEX [IX_invoice_line_tax_components_salon_id_invoice_id_display_order] ON [invoice_line_tax_components] ([salon_id], [invoice_id], [display_order]);
GO

CREATE UNIQUE INDEX [IX_invoice_line_tax_components_salon_id_invoice_line_id_component_code_snapshot] ON [invoice_line_tax_components] ([salon_id], [invoice_line_id], [component_code_snapshot]);
GO

CREATE INDEX [IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id] ON [invoice_line_tax_components] ([source_tax_component_id], [source_tax_scheme_id]);
GO

CREATE INDEX [IX_invoice_line_tax_components_source_tax_scheme_id_salon_id] ON [invoice_line_tax_components] ([source_tax_scheme_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_lines_appointment_service_id_salon_id] ON [invoice_lines] ([appointment_service_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_lines_invoice_id_salon_id] ON [invoice_lines] ([invoice_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_lines_membership_plan_id_salon_id] ON [invoice_lines] ([membership_plan_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_lines_product_id_salon_id] ON [invoice_lines] ([product_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_appointment_service_id] ON [invoice_lines] ([salon_id], [appointment_service_id]);
GO

CREATE UNIQUE INDEX [IX_invoice_lines_salon_id_invoice_id_display_order] ON [invoice_lines] ([salon_id], [invoice_id], [display_order]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_membership_plan_id] ON [invoice_lines] ([salon_id], [membership_plan_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_product_id] ON [invoice_lines] ([salon_id], [product_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_service_id] ON [invoice_lines] ([salon_id], [service_id]);
GO

CREATE INDEX [IX_invoice_lines_salon_id_service_package_id] ON [invoice_lines] ([salon_id], [service_package_id]);
GO

CREATE INDEX [IX_invoice_lines_service_id_salon_id] ON [invoice_lines] ([service_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_lines_service_package_id_salon_id] ON [invoice_lines] ([service_package_id], [salon_id]);
GO

CREATE INDEX [IX_invoice_payment_status_history_invoice_payment_id_salon_id_branch_id_invoice_id] ON [invoice_payment_status_history] ([invoice_payment_id], [salon_id], [branch_id], [invoice_id]);
GO

CREATE INDEX [IX_invoice_payment_status_history_salon_id_invoice_payment_id_changed_at_utc] ON [invoice_payment_status_history] ([salon_id], [invoice_payment_id], [changed_at_utc]);
GO

CREATE INDEX [IX_invoice_payments_invoice_id_salon_id_branch_id] ON [invoice_payments] ([invoice_id], [salon_id], [branch_id]);
GO

CREATE INDEX [IX_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id] ON [invoice_payments] ([parent_payment_id], [salon_id], [branch_id], [invoice_id]);
GO

CREATE INDEX [IX_invoice_payments_payment_method_id] ON [invoice_payments] ([payment_method_id]);
GO

CREATE INDEX [IX_invoice_payments_sales_return_id_salon_id_branch_id_invoice_id] ON [invoice_payments] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
GO

CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_external_reference_direction] ON [invoice_payments] ([salon_id], [external_reference], [direction]) WHERE [external_reference] IS NOT NULL;
GO

CREATE UNIQUE INDEX [IX_invoice_payments_salon_id_idempotency_key] ON [invoice_payments] ([salon_id], [idempotency_key]);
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

CREATE INDEX [IX_invoice_payments_salon_payment_method_id_salon_id_payment_method_id] ON [invoice_payments] ([salon_payment_method_id], [salon_id], [payment_method_id]);
GO

CREATE INDEX [IX_invoice_status_history_invoice_id_salon_id_branch_id] ON [invoice_status_history] ([invoice_id], [salon_id], [branch_id]);
GO

CREATE INDEX [IX_invoice_status_history_salon_id_invoice_id_changed_at_utc] ON [invoice_status_history] ([salon_id], [invoice_id], [changed_at_utc]);
GO

CREATE INDEX [IX_sales_return_lines_invoice_line_id_salon_id_invoice_id] ON [sales_return_lines] ([invoice_line_id], [salon_id], [invoice_id]);
GO

CREATE INDEX [IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id] ON [sales_return_lines] ([sales_return_id], [salon_id], [branch_id], [invoice_id]);
GO

CREATE INDEX [IX_sales_return_lines_salon_id_invoice_id_invoice_line_id] ON [sales_return_lines] ([salon_id], [invoice_id], [invoice_line_id]);
GO

CREATE UNIQUE INDEX [IX_sales_return_lines_salon_id_sales_return_id_invoice_line_id] ON [sales_return_lines] ([salon_id], [sales_return_id], [invoice_line_id]);
GO

CREATE INDEX [IX_sales_return_status_history_sales_return_id_salon_id_branch_id] ON [sales_return_status_history] ([sales_return_id], [salon_id], [branch_id]);
GO

CREATE INDEX [IX_sales_return_status_history_salon_id_sales_return_id_changed_at_utc] ON [sales_return_status_history] ([salon_id], [sales_return_id], [changed_at_utc]);
GO

CREATE INDEX [IX_sales_returns_invoice_id_salon_id_branch_id] ON [sales_returns] ([invoice_id], [salon_id], [branch_id]);
GO

CREATE INDEX [IX_sales_returns_salon_id_branch_id_local_business_date_status] ON [sales_returns] ([salon_id], [branch_id], [local_business_date], [status]);
GO

CREATE UNIQUE INDEX [IX_sales_returns_salon_id_idempotency_key] ON [sales_returns] ([salon_id], [idempotency_key]) WHERE [idempotency_key] IS NOT NULL;
GO

CREATE INDEX [IX_sales_returns_salon_id_invoice_id_status] ON [sales_returns] ([salon_id], [invoice_id], [status]);
GO

CREATE UNIQUE INDEX [IX_sales_returns_salon_id_return_number] ON [sales_returns] ([salon_id], [return_number]);
GO

CREATE INDEX [IX_salon_invoices_appointment_id_salon_id_branch_id] ON [salon_invoices] ([appointment_id], [salon_id], [branch_id]);
GO

CREATE INDEX [IX_salon_invoices_branch_id_salon_id] ON [salon_invoices] ([branch_id], [salon_id]);
GO

CREATE INDEX [IX_salon_invoices_customer_id_salon_id] ON [salon_invoices] ([customer_id], [salon_id]);
GO

CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_appointment_id] ON [salon_invoices] ([salon_id], [appointment_id]) WHERE [appointment_id] IS NOT NULL AND [commercial_status] <> 'VOIDED';
GO

CREATE INDEX [IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status] ON [salon_invoices] ([salon_id], [branch_id], [local_business_date], [commercial_status]);
GO

CREATE INDEX [IX_salon_invoices_salon_id_branch_id_settlement_status_local_business_date] ON [salon_invoices] ([salon_id], [branch_id], [settlement_status], [local_business_date]);
GO

CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_completion_idempotency_key] ON [salon_invoices] ([salon_id], [completion_idempotency_key]) WHERE [completion_idempotency_key] IS NOT NULL;
GO

CREATE INDEX [IX_salon_invoices_salon_id_customer_id_local_business_date] ON [salon_invoices] ([salon_id], [customer_id], [local_business_date]);
GO

CREATE UNIQUE INDEX [IX_salon_invoices_salon_id_invoice_number] ON [salon_invoices] ([salon_id], [invoice_number]) WHERE [invoice_number] IS NOT NULL;
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id] FOREIGN KEY ([invoice_line_id], [salon_id], [invoice_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id] FOREIGN KEY ([loyalty_account_id], [salon_id], [customer_id]) REFERENCES [loyalty_accounts] ([id], [salon_id], [customer_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id] FOREIGN KEY ([reverses_transaction_id], [salon_id], [loyalty_account_id], [customer_id]) REFERENCES [loyalty_transactions] ([id], [salon_id], [loyalty_account_id], [customer_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id] FOREIGN KEY ([sales_return_id], [salon_id], [branch_id], [invoice_id]) REFERENCES [sales_returns] ([id], [salon_id], [branch_id], [invoice_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [loyalty_transactions] ADD CONSTRAINT [FK_loyalty_transactions_salon_invoices_invoice_id_salon_id_branch_id] FOREIGN KEY ([invoice_id], [salon_id], [branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~] FOREIGN KEY ([purchase_invoice_line_id], [salon_id], [purchase_invoice_id], [purchase_invoice_line_type], [membership_plan_id]) REFERENCES [invoice_lines] ([id], [salon_id], [invoice_id], [line_type], [item_reference_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id] FOREIGN KEY ([renewed_from_subscription_id], [salon_id], [customer_id], [membership_plan_id]) REFERENCES [membership_subscriptions] ([id], [salon_id], [customer_id], [membership_plan_id]) ON DELETE NO ACTION;
GO

ALTER TABLE [membership_subscriptions] ADD CONSTRAINT [FK_membership_subscriptions_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id] FOREIGN KEY ([purchase_invoice_id], [salon_id], [purchase_branch_id]) REFERENCES [salon_invoices] ([id], [salon_id], [branch_id]) ON DELETE NO ACTION;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260722052041_Phase5PosPaymentFoundation', N'8.0.13');
GO

COMMIT;
GO

