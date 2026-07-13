# Kaifac Salon Management Software — SQL Server Database Design

## 1. Purpose

This document is the approved database direction for the Kaifac Salon Management Software. The same application and schema must support India and Kuwait, multiple branches, configurable modules, permissions, currencies, decimal digits, time zones, languages, taxes, payments, appointments, walk-in visits, services, employees, POS, inventory, reports, marketing, and mobile applications.

The persistence stack is:

- Microsoft SQL Server
- ASP.NET Core 8
- Entity Framework Core 8
- SQL Server Management Studio for local database management

## 2. Core Rules

1. A salon is the top-level business and data-isolation boundary.
2. Customers are central at salon level; visits, appointments, stock, attendance, and sales are branch-specific.
3. Country defaults, salon settings, and branch overrides are separate.
4. Module entitlement, module enablement, branch override, and user permission are separate checks.
5. Transaction records are never hard-deleted.
6. Master data uses active/inactive and soft-delete fields.
7. All timestamps are stored in UTC.
8. Branch time zone is used to calculate business date and display local time.
9. Money is stored with `decimal(19,4)` precision; currency display digits are snapshotted per transaction.
10. Tax rates use effective dates so new rates do not change old invoices.
11. English, Arabic, Hindi, and future languages use translation tables.
12. External notifications use an outbox.
13. Duplicate booking and billing requests use idempotency protection.
14. Important configuration and security changes are audit logged.
15. Service price, tax, employee assignment, contribution, and commission inputs are snapshotted at billing time.

## 3. SQL Server Storage Conventions

- Database name: `KaifacSalon`
- Default schema: `dbo`
- Table and column naming: lowercase `snake_case`
- Primary keys: `uniqueidentifier`
- Foreign keys: `uniqueidentifier`
- Unicode text: `nvarchar`
- Long Unicode text and JSON payloads: `nvarchar(max)`
- UTC date/time: `datetime2(6)`
- Date only: `date`
- Time only: `time`
- Money and quantity: `decimal(19,4)` unless a narrower precision is explicitly required
- Percentage: `decimal(7,4)`
- Concurrency: integer `version_number`

JSON strings must be validated before persistence. They are used only for extensible settings, integration payloads, and audit metadata; important business fields remain typed columns.

## 4. Shared Entity Fields

Most entities contain:

- `id`
- `created_at_utc`
- `updated_at_utc`
- `version_number`

Auditable entities may also contain:

- `created_by_user_id`
- `updated_by_user_id`

Master entities additionally contain:

- `is_active`
- `deleted_at_utc`

## 5. Configuration Hierarchy

```text
Country Profile
      ↓
Salon Settings
      ↓
Branch Overrides
```

A branch stores only values that differ from the salon. A null branch override means the salon value is inherited.

## 6. Phase 1 Foundation Tables

### 6.1 Country, Salon, Branch, and Languages

#### `country_profiles`

Stores defaults for:

- country code and name
- currency code and symbol
- currency decimal digits
- IANA time-zone ID
- default language
- phone country code and length rules
- date and time formats
- week start day
- fiscal year start
- default tax-system code

Initial countries:

- India (`IN`, `INR`, 2 digits, `Asia/Kolkata`)
- Kuwait (`KW`, `KWD`, 3 digits, `Asia/Kuwait`)

#### `languages`

- code
- name
- native name
- right-to-left flag

Initial language examples:

- English (`en`)
- Arabic (`ar`, RTL)
- Hindi (`hi`)

#### `salons`

- country profile
- salon code
- business name
- phone and email
- active status

#### `salon_settings`

Typed critical settings:

- country code
- currency code and symbol
- currency decimal digits
- time zone
- default language
- date and time formats
- week and fiscal-year settings
- invoice rounding mode and digits
- tax enabled
- prices include tax

Database checks enforce valid decimal digits, week start, fiscal month, and fiscal day ranges.

#### `branches`

- salon
- branch code and name
- phone and email
- flexible address fields
- country code
- time zone

Unique: `(salon_id, code)`

#### `branch_settings`

Nullable overrides for:

- currency
- currency decimal digits
- time zone
- date/time format
- invoice rounding
- tax enablement
- tax-inclusive pricing

Database checks reject invalid branch decimal-digit overrides.

#### `salon_languages`

- salon
- language
- enabled
- default
- required

Unique: `(salon_id, language_id)`

### 6.2 Users, Roles, and Permissions

#### `app_users`

- salon
- optional employee profile
- optional customer profile
- full name
- normalized email
- normalized phone
- password hash
- user type
- last login

SQL Server filtered unique indexes allow multiple null values while blocking duplicate non-null email, phone, employee, or customer links within a salon.

#### `user_branch_access`

- user
- branch
- default branch
- active

Primary key: `(user_id, branch_id)`

#### `roles`

Salon-owned roles such as:

- OWNER
- BRANCH_MANAGER
- RECEPTIONIST
- CASHIER
- EMPLOYEE
- INVENTORY_MANAGER

#### `permissions`

Examples:

- `products.view`
- `products.manage`
- `appointments.manage`
- `pos.create_sale`
- `inventory.adjust`
- `modules.manage`
- `settings.currency.manage`
- `settings.tax.manage`

#### `role_permissions`

Primary key: `(role_id, permission_id)`

#### `user_role_assignments`

- user
- role
- salon
- optional branch
- `scope_type`
- `scope_id`
- active

Unique: `(user_id, role_id, scope_type, scope_id)`

A user may be owner at salon scope and manager at one branch scope.

### 6.3 Module Control

#### `module_catalog`

Initial module codes include:

- CUSTOMERS
- SERVICES
- APPOINTMENTS
- POS
- PRODUCTS
- INVENTORY
- PURCHASE
- EMPLOYEES
- ATTENDANCE
- COMMISSION
- PAYROLL
- LOYALTY
- MEMBERSHIP
- PACKAGES
- REPORTS
- MULTI_BRANCH
- MARKETING
- WHATSAPP
- SMS
- CUSTOMER_APP
- OWNER_APP
- ONLINE_BOOKING

#### `module_dependencies`

Examples:

- INVENTORY depends on PRODUCTS
- PAYROLL depends on EMPLOYEES
- ONLINE_BOOKING depends on APPOINTMENTS

#### `salon_module_entitlements`

Platform-level permission for a salon to use a module, optionally with start and end dates.

#### `salon_module_settings`

Salon owner enables or disables an entitled module.

#### `branch_module_overrides`

A branch may override the salon setting only when allowed.

Final authorization requires all of the following:

```text
Module exists
+ Salon is entitled
+ Salon enabled it
+ Branch did not disable it
+ User has permission
= Access allowed
```

### 6.4 Dynamic Settings

#### `setting_definitions`

- key
- data type
- default value
- min/max
- allowed values
- branch-overridable flag
- required permission

#### `salon_setting_values`

Unique: `(salon_id, setting_definition_id)`

#### `branch_setting_values`

Unique: `(branch_id, setting_definition_id)`

Dynamic settings are reserved for optional extensible behavior. Currency, time zone, tax, and other critical settings remain typed.

### 6.5 Payment and Tax

#### `payment_method_catalog`

India examples:

- CASH
- UPI
- CARD
- NET_BANKING
- WALLET

Kuwait examples:

- CASH
- KNET
- VISA
- MASTERCARD
- APPLE_PAY

#### `salon_payment_methods`

- payment method
- display name and order
- enabled
- provider code
- secure secret reference

Payment credentials are never stored in plain text.

#### `branch_payment_method_overrides`

Branch enable/disable and display-order overrides.

#### `tax_schemes`

Salon and country tax scheme, such as India GST or a future Kuwait tax scheme.

#### `tax_components`

Examples:

- CGST
- SGST
- IGST

#### `tax_rates`

- component
- salon/branch scope
- percentage
- effective from/to
- enabled

Unique: `(tax_component_id, scope_type, scope_id, effective_from)`

### 6.6 Notifications and Reliability

#### `notification_templates`

Language-specific templates for WhatsApp, SMS, push, and email.

#### `document_sequences`

Generates branch- or salon-scoped numbers for:

- customer
- employee
- appointment
- invoice
- purchase order

#### `audit_logs`

Tracks important business and security actions.

#### `setting_change_history`

Stores old and new setting values, user, branch, time, IP address, and reason.

#### `outbox_messages`

Reliable asynchronous delivery for notifications and integrations.

#### `idempotency_records`

Prevents duplicate booking, sale, payment, and mobile submissions.

## 7. Business Module Design

These tables are added after the Phase 1 SQL Server migration is verified.

### 7.1 Customers, Loyalty, Membership, and Packages

- `customers`
- `customer_branch_profiles`
- `customer_notes`
- `customer_history`
- `loyalty_accounts`
- `loyalty_transactions`
- `membership_plans`
- `membership_plan_translations`
- `customer_memberships`
- `packages`
- `package_translations`
- `package_items`
- `customer_packages`
- `customer_package_balances`
- `customer_package_usage`

A customer is created once per salon. Branch profiles hold visit count, last visit, branch notes, and branch-level statistics.

### 7.2 Services

- `service_categories`
- `service_category_translations`
- `services`
- `service_translations`
- `service_branch_settings`

Common service fields are stored once. Names and descriptions are stored by language. Price, duration, availability, and tax assignment may vary by branch.

### 7.3 Employees

- `employees`
- `employee_branch_assignments`
- `employee_services`
- `employee_work_schedules`
- `employee_time_off`
- `attendance_records`
- `commission_rules`
- `employee_commissions`
- `payroll_periods`
- `payroll_entries`

Employee availability checks consider branch assignment, skill, schedule, time off, and overlapping services.

### 7.4 Customer Visit and Appointment

#### `customer_visits`

A visit represents one customer checkout session. It may originate from an appointment or walk-in.

- salon
- branch
- customer, optional for walk-in
- appointment, optional
- visit status
- opened and closed timestamps
- opened by user

#### `appointments`

- salon
- branch
- customer
- appointment number
- source
- scheduled start/end
- status
- notes

#### `appointment_services`

Each appointment may contain multiple services.

- appointment
- service
- visit service link, optional
- scheduled start/end
- price snapshot
- status

#### `appointment_service_employees`

Supports one or multiple employees for one service:

- appointment service
- employee
- role (`PRIMARY`, `ASSISTANT`, or configurable role)
- contribution percentage
- commission-rule reference

Unique: `(appointment_service_id, employee_id)`

When contribution-based allocation is used, active contribution percentages must total 100 percent.

#### `appointment_status_history`

Immutable appointment status changes.

#### `visit_services`

The actual services delivered during the customer visit.

- visit
- service
- branch price snapshot
- duration
- discount
- tax
- status
- started/completed times

#### `visit_service_employees`

The employees who actually performed the service:

- visit service
- employee
- role
- contribution percentage
- commission method and inputs
- started/completed times

This supports:

- one service by one employee
- one service by two or more employees
- primary and assistant roles
- percentage-based contribution
- individual fixed or percentage commission rules

Manager permission and audit history are required to change employee assignments after service completion.

### 7.5 Products, Inventory, and Purchase

- `product_categories`
- `product_category_translations`
- `products`
- `product_translations`
- `product_barcodes`
- `suppliers`
- `purchase_orders`
- `purchase_order_items`
- `inventory_balances`
- `stock_movements`
- `stock_transfers`
- `stock_transfer_items`

`inventory_balances` stores the current snapshot. `stock_movements` is the immutable ledger. Stock is never corrected by silently editing history; adjustments create movements.

### 7.6 POS and Combined Billing

#### `sales`

One customer visit normally creates one invoice header.

- salon and branch
- visit and customer
- invoice number
- business date
- UTC sale time
- currency code and decimal-digit snapshot
- subtotal
- discount
- tax
- tip
- rounding adjustment
- total
- paid and balance amounts
- status

#### `sale_items`

One invoice contains multiple lines:

- service
- product
- package
- membership
- tip or adjustment when required

Each line stores description, price, quantity, discount, tax, and total snapshots.

#### `sale_item_employees`

Snapshots every employee attached to a service sale item:

- sale item
- employee
- role
- contribution percentage
- commission calculation method
- commission base and amount

Example:

```text
Hair Cut — Ram 100%
Manicure — Sita 70%, Neha 30%
Hair Serum — product line
```

The customer receives one combined invoice while employee reports and commissions remain service-specific.

#### `sale_payments`

Supports one or multiple payments for a single invoice. The final successful payment total must equal the invoice amount after approved rounding.

#### Additional POS tables

- `sale_tax_lines`
- `sale_discounts`
- `sale_tips`
- `refunds`
- `refund_items`
- `refund_payments`

Completed billing must run in one SQL Server transaction:

1. sale header
2. sale items
3. employee snapshots
4. tax and discount lines
5. payments
6. stock movements
7. loyalty/package usage
8. commissions
9. customer visit updates
10. outbox messages

Any failure rolls back the entire operation.

### 7.7 Marketing and Notifications

- `marketing_campaigns`
- `campaign_recipients`
- `notification_messages`

Used for appointment reminders, birthday messages, loyalty promotions, WhatsApp, SMS, push, and email.

## 8. Reporting Strategy

Initial reports are generated from source transactions; duplicate report tables are not created.

Examples:

- daily/monthly sales from sales and sale items
- payment report from sale payments
- tax report from sale tax lines
- employee service and commission report from sale item employees and employee commissions
- inventory report from balances and movements
- customer history from visits, appointments, and sales
- branch comparison using branch-owned transactions

Read models or summary tables may be added later only when performance measurements justify them.

## 9. Required Validation Before Business Modules

1. Restore and build with .NET 8.
2. Generate the `InitialFoundation` migration using the SQL Server provider.
3. Review every created table, foreign key, delete behavior, index, filtered unique index, check constraint, precision, and nullable column.
4. Apply the migration to a local SQL Server instance.
5. Verify the database in SSMS.
6. Test English, Arabic, and Hindi Unicode storage.
7. Test India and Kuwait settings.
8. Test salon and branch isolation.
9. Test module and permission denial at backend level.
10. Test optimistic concurrency, audit, outbox, and idempotency behavior.

The foundation is considered locked only after these checks pass.
