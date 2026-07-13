# Kaifac Salon Management Software — MySQL Database Design

## 1. Purpose

This document defines the approved logical database design for the Kaifac Salon Management Software. The design supports the complete approved scope: customers, appointments, POS, employees, inventory, services, reports, multi-branch operations, marketing, customer booking, owner dashboard, and notifications.

The database is designed for MySQL 8, ASP.NET Core, Entity Framework Core, and a multi-branch salon structure.

## 2. Core Design Rules

1. The approved requirement document remains the single source of truth.
2. Customer identity is central at salon level; visits and transactions remain branch-specific.
3. Every operational record that belongs to a branch must contain `branch_id`.
4. Reports are generated from source transactions; duplicate report tables are not created initially.
5. Transaction records are never hard-deleted. Cancellation or status changes are recorded instead.
6. Master data uses soft deletion or active/inactive flags.
7. All timestamps are stored in UTC using `datetime(6)`.
8. Branch time zone is stored separately and used only for display and business-day calculations.
9. Kuwait currency values use `decimal(18,3)` because KWD uses three decimal places.
10. Tax percentages use `decimal(7,4)` and must be configurable.
11. Identifiers use `Guid` values mapped to MySQL `binary(16)`.
12. MySQL character set must be `utf8mb4` for English and Arabic support.
13. Secrets such as payment, WhatsApp, or SMS credentials must not be stored as plain text in business tables.
14. Important operations use audit logs and idempotency protection.

## 3. Naming and Storage Conventions

- Database: `kaifac_salon`
- Table names: lowercase `snake_case`
- Primary key: `id binary(16)`
- Foreign keys: `<entity>_id binary(16)`
- Money: `decimal(18,3)`
- Quantity: `decimal(18,3)`
- Percent: `decimal(7,4)`
- UTC date/time: `datetime(6)`
- Date only: `date`
- Time only: `time(6)`
- JSON metadata: `json`
- Boolean: `tinyint(1)`
- Text charset: `utf8mb4`

Recommended connection-string option:

```text
GuidFormat=Binary16
```

## 4. Shared Audit Columns

Most master tables should include:

- `id`
- `created_at_utc`
- `created_by_user_id`
- `updated_at_utc`
- `updated_by_user_id`
- `deleted_at_utc` where soft deletion is required
- `is_active`

Operational transaction tables should normally include:

- `id`
- `created_at_utc`
- `created_by_user_id`
- status and status-history records

## 5. Module Table Groups

### A. Salon, Branch, Authentication, and Authorization

#### `salons`

- `id`
- `name`
- `name_ar`
- `business_phone`
- `business_email`
- `default_currency_code` default `KWD`
- `default_time_zone_id`
- `is_active`
- audit columns

#### `branches`

- `id`
- `salon_id`
- `code`
- `name`
- `name_ar`
- `phone`
- `email`
- `address_line_1`
- `address_line_2`
- `area`
- `city`
- `country_code`
- `time_zone_id`
- `is_active`
- audit columns

Indexes and constraints:

- unique `(salon_id, code)`
- index `(salon_id, is_active)`

#### `app_users`

- `id`
- `salon_id`
- `employee_id` nullable
- `customer_id` nullable
- `full_name`
- `email_normalized`
- `phone_normalized`
- `password_hash`
- `user_type`
- `is_active`
- `last_login_at_utc`
- audit columns

Rules:

- email is unique within salon when present
- phone is unique within salon when used for login
- an employee or customer profile can have at most one linked login

#### `user_branch_access`

- `user_id`
- `branch_id`
- `is_default`
- `is_active`

Primary key:

- `(user_id, branch_id)`

#### `roles`

- `id`
- `salon_id` nullable for system roles
- `code`
- `name`
- `is_system_role`
- `is_active`

#### `permissions`

- `id`
- `code`
- `name`
- `module`

#### `role_permissions`

- `role_id`
- `permission_id`

Primary key:

- `(role_id, permission_id)`

#### `user_role_assignments`

- `id`
- `user_id`
- `role_id`
- `salon_id`
- `branch_id` nullable
- `is_active`
- `valid_from_utc` nullable
- `valid_to_utc` nullable

Reason: one user may be Salon Owner for all branches and Branch Manager for only one branch.

Unique active assignment:

- `(user_id, role_id, salon_id, branch_id)`

#### `user_devices`

- `id`
- `user_id`
- `platform`
- `push_token`
- `device_identifier`
- `last_seen_at_utc`
- `is_active`

### B. Customer Management

#### `customers`

- `id`
- `salon_id`
- `customer_number`
- `full_name`
- `full_name_ar`
- `phone_normalized`
- `email_normalized`
- `date_of_birth`
- `gender`
- `notes`
- `is_active`
- audit columns

Constraints:

- unique `(salon_id, customer_number)`
- unique `(salon_id, phone_normalized)` when phone exists
- index `(salon_id, date_of_birth)` for birthday reminders

Central-customer rule: a customer is created once per salon, not once per branch.

#### `customer_branch_profiles`

- `customer_id`
- `branch_id`
- `first_visit_at_utc`
- `last_visit_at_utc`
- `visit_count`
- `branch_notes`
- `is_active`

Primary key:

- `(customer_id, branch_id)`

#### `loyalty_accounts`

- `id`
- `salon_id`
- `customer_id`
- `points_balance`
- `lifetime_points_earned`
- `lifetime_points_redeemed`
- `updated_at_utc`

Unique:

- `(salon_id, customer_id)`

#### `loyalty_transactions`

- `id`
- `loyalty_account_id`
- `branch_id`
- `sale_id` nullable
- `transaction_type`
- `points`
- `balance_after`
- `expires_at_utc` nullable
- `description`
- `created_at_utc`

This table is an immutable points ledger.

#### `membership_plans`

- `id`
- `salon_id`
- `name`
- `name_ar`
- `price`
- `validity_days`
- `discount_percentage`
- `is_active`
- audit columns

#### `customer_memberships`

- `id`
- `salon_id`
- `customer_id`
- `membership_plan_id`
- `sale_id` nullable
- `start_date`
- `end_date`
- `status`
- `price_paid`
- audit columns

Index:

- `(customer_id, status, end_date)`

### C. Service and Package Management

#### `service_categories`

- `id`
- `salon_id`
- `code`
- `name`
- `name_ar`
- `display_order`
- `is_active`
- audit columns

Initial category examples: Hair, Facial, Spa, Massage, Nails, Waxing.

#### `services`

- `id`
- `salon_id`
- `service_category_id`
- `code`
- `name`
- `name_ar`
- `description`
- `description_ar`
- `default_duration_minutes`
- `default_price`
- `is_active`
- audit columns

#### `service_branch_settings`

- `service_id`
- `branch_id`
- `price`
- `duration_minutes`
- `is_available`
- `tax_setting_id` nullable

Primary key:

- `(service_id, branch_id)`

#### `packages`

- `id`
- `salon_id`
- `code`
- `name`
- `name_ar`
- `description`
- `price`
- `validity_days`
- `is_active`
- audit columns

#### `package_items`

- `id`
- `package_id`
- `service_id`
- `included_quantity`

Unique:

- `(package_id, service_id)`

#### `customer_packages`

- `id`
- `salon_id`
- `customer_id`
- `package_id`
- `sale_id` nullable
- `start_date`
- `expiry_date`
- `status`
- `price_paid`
- audit columns

#### `customer_package_balances`

- `customer_package_id`
- `service_id`
- `included_quantity`
- `used_quantity`
- `remaining_quantity`

Primary key:

- `(customer_package_id, service_id)`

#### `customer_package_usage`

- `id`
- `customer_package_id`
- `service_id`
- `appointment_service_id` nullable
- `sale_item_id` nullable
- `branch_id`
- `quantity_used`
- `used_at_utc`

This table is an immutable usage ledger.

### D. Employee Management

#### `employees`

- `id`
- `salon_id`
- `employee_number`
- `full_name`
- `full_name_ar`
- `phone_normalized`
- `email_normalized`
- `job_title`
- `joining_date`
- `base_salary`
- `is_active`
- audit columns

#### `employee_branches`

- `employee_id`
- `branch_id`
- `is_primary`
- `is_active`

Primary key:

- `(employee_id, branch_id)`

#### `employee_services`

- `employee_id`
- `service_id`
- `is_active`

Primary key:

- `(employee_id, service_id)`

#### `employee_work_schedules`

- `id`
- `employee_id`
- `branch_id`
- `day_of_week`
- `start_time`
- `end_time`
- `effective_from`
- `effective_to` nullable
- `is_active`

#### `employee_time_off`

- `id`
- `employee_id`
- `branch_id`
- `start_at_utc`
- `end_at_utc`
- `reason`
- `status`
- audit columns

#### `attendance_records`

- `id`
- `employee_id`
- `branch_id`
- `attendance_date`
- `check_in_at_utc` nullable
- `check_out_at_utc` nullable
- `status`
- `notes`
- audit columns

Unique:

- `(employee_id, branch_id, attendance_date)`

#### `commission_rules`

- `id`
- `salon_id`
- `branch_id` nullable
- `employee_id` nullable
- `service_id` nullable
- `product_id` nullable
- `commission_type`
- `commission_value`
- `valid_from`
- `valid_to` nullable
- `is_active`

#### `employee_commissions`

- `id`
- `employee_id`
- `branch_id`
- `sale_id`
- `sale_item_id`
- `commission_rule_id` nullable
- `base_amount`
- `commission_amount`
- `status`
- `earned_at_utc`

This table is generated from completed POS service/product lines and must be auditable.

#### `payroll_periods`

- `id`
- `salon_id`
- `period_start`
- `period_end`
- `status`
- `processed_at_utc` nullable

#### `payroll_entries`

- `id`
- `payroll_period_id`
- `employee_id`
- `branch_id` nullable
- `base_salary_amount`
- `commission_amount`
- `deduction_amount`
- `net_pay_amount`
- `status`
- `notes`

### E. Appointment Booking

#### `appointments`

- `id`
- `salon_id`
- `branch_id`
- `customer_id`
- `appointment_number`
- `booking_source`
- `status`
- `scheduled_start_at_utc`
- `scheduled_end_at_utc`
- `customer_notes`
- `internal_notes`
- `created_by_user_id`
- `created_at_utc`
- `updated_at_utc`

Constraints and indexes:

- unique `(branch_id, appointment_number)`
- index `(branch_id, scheduled_start_at_utc, status)`
- index `(customer_id, scheduled_start_at_utc)`

#### `appointment_services`

- `id`
- `appointment_id`
- `service_id`
- `employee_id`
- `scheduled_start_at_utc`
- `scheduled_end_at_utc`
- `duration_minutes_snapshot`
- `unit_price_snapshot`
- `discount_amount`
- `tax_amount`
- `status`
- `customer_package_id` nullable

Indexes:

- `(employee_id, scheduled_start_at_utc, scheduled_end_at_utc, status)`
- `(appointment_id, status)`

Double-booking prevention must be enforced in an application transaction using employee schedule, time off, and overlapping appointment-service rows.

#### `appointment_status_history`

- `id`
- `appointment_id`
- `old_status` nullable
- `new_status`
- `changed_by_user_id`
- `changed_at_utc`
- `notes`

### F. Product, Supplier, Purchase, and Inventory

#### `product_categories`

- `id`
- `salon_id`
- `code`
- `name`
- `name_ar`
- `is_active`
- audit columns

#### `products`

- `id`
- `salon_id`
- `product_category_id`
- `sku`
- `name`
- `name_ar`
- `purchase_price`
- `selling_price`
- `is_active`
- audit columns

Unique:

- `(salon_id, sku)`

#### `product_barcodes`

- `id`
- `product_id`
- `barcode`
- `is_primary`
- `is_active`

Unique:

- `barcode`

#### `suppliers`

- `id`
- `salon_id`
- `supplier_code`
- `name`
- `phone`
- `email`
- `address`
- `is_active`
- audit columns

#### `purchase_orders`

- `id`
- `salon_id`
- `branch_id`
- `supplier_id`
- `purchase_order_number`
- `status`
- `order_date`
- `expected_date` nullable
- `subtotal_amount`
- `tax_amount`
- `total_amount`
- `notes`
- audit columns

Unique:

- `(branch_id, purchase_order_number)`

#### `purchase_order_items`

- `id`
- `purchase_order_id`
- `product_id`
- `ordered_quantity`
- `received_quantity`
- `unit_cost`
- `tax_amount`
- `line_total`

#### `inventory_balances`

- `branch_id`
- `product_id`
- `quantity_on_hand`
- `minimum_stock_level`
- `average_cost`
- `updated_at_utc`

Primary key:

- `(branch_id, product_id)`

#### `stock_movements`

- `id`
- `salon_id`
- `branch_id`
- `product_id`
- `movement_type`
- `quantity_delta`
- `unit_cost` nullable
- `reference_type`
- `reference_id` nullable
- `balance_after`
- `notes`
- `created_by_user_id`
- `created_at_utc`

This is the immutable inventory ledger. `inventory_balances` is the current snapshot.

### G. POS, Billing, Discounts, Payments, and Tax

#### `payment_method_settings`

- `id`
- `salon_id`
- `branch_id` nullable
- `code`
- `display_name`
- `display_order`
- `is_enabled`
- audit columns

Initial codes:

- `CASH`
- `KNET`
- `VISA`
- `MASTERCARD`
- `APPLE_PAY`

Unique:

- `(salon_id, branch_id, code)`

#### `tax_settings`

- `id`
- `salon_id`
- `branch_id` nullable
- `code`
- `name`
- `percentage`
- `prices_include_tax`
- `effective_from`
- `effective_to` nullable
- `is_enabled`
- audit columns

#### `sales`

- `id`
- `salon_id`
- `branch_id`
- `customer_id` nullable
- `appointment_id` nullable
- `invoice_number`
- `sale_status`
- `sale_date_utc`
- `subtotal_amount`
- `discount_amount`
- `tax_amount`
- `total_amount`
- `paid_amount`
- `balance_amount`
- `created_by_user_id`
- `completed_at_utc` nullable
- `cancelled_at_utc` nullable
- `cancellation_reason` nullable

Unique:

- `(branch_id, invoice_number)`

#### `sale_items`

- `id`
- `sale_id`
- `item_type`
- `service_id` nullable
- `product_id` nullable
- `package_id` nullable
- `membership_plan_id` nullable
- `employee_id` nullable
- `description_snapshot`
- `quantity`
- `unit_price`
- `gross_amount`
- `discount_amount`
- `tax_percentage_snapshot`
- `tax_amount`
- `net_amount`

Rule: exactly one business reference must be populated according to `item_type`.

#### `sale_discounts`

- `id`
- `sale_id`
- `sale_item_id` nullable
- `promotion_id` nullable
- `discount_type`
- `discount_value`
- `discount_amount`
- `reason`
- `approved_by_user_id` nullable

#### `sale_payments`

- `id`
- `sale_id`
- `payment_method_setting_id`
- `amount`
- `provider_reference` nullable
- `payment_status`
- `paid_at_utc`
- `received_by_user_id`

The sum of successful payment rows must equal the completed sale total.

#### `sale_tax_lines`

- `id`
- `sale_id`
- `tax_setting_id` nullable
- `tax_name_snapshot`
- `tax_percentage_snapshot`
- `taxable_amount`
- `tax_amount`

This supports future VAT reporting without relying on mutable tax settings.

### H. Marketing and Notifications

#### `promotions`

- `id`
- `salon_id`
- `branch_id` nullable
- `code` nullable
- `name`
- `description`
- `discount_type`
- `discount_value`
- `start_at_utc`
- `end_at_utc`
- `is_active`
- audit columns

#### `promotion_redemptions`

- `id`
- `promotion_id`
- `customer_id`
- `sale_id`
- `discount_amount`
- `redeemed_at_utc`

#### `marketing_campaigns`

- `id`
- `salon_id`
- `branch_id` nullable
- `name`
- `channel`
- `campaign_type`
- `status`
- `scheduled_at_utc` nullable
- `started_at_utc` nullable
- `completed_at_utc` nullable
- `created_by_user_id`
- audit columns

#### `campaign_recipients`

- `id`
- `campaign_id`
- `customer_id`
- `destination`
- `delivery_status`
- `sent_at_utc` nullable
- `delivered_at_utc` nullable
- `failure_reason` nullable

#### `notification_templates`

- `id`
- `salon_id`
- `branch_id` nullable
- `code`
- `channel`
- `language_code`
- `subject` nullable
- `body`
- `is_active`
- audit columns

#### `notification_messages`

- `id`
- `salon_id`
- `branch_id` nullable
- `user_id` nullable
- `customer_id` nullable
- `appointment_id` nullable
- `campaign_id` nullable
- `channel`
- `destination`
- `template_code` nullable
- `language_code`
- `subject` nullable
- `body_snapshot`
- `status`
- `scheduled_at_utc`
- `sent_at_utc` nullable
- `delivered_at_utc` nullable
- `failure_reason` nullable
- `provider_message_id` nullable
- `created_at_utc`

The same table supports appointment reminders, birthday wishes, campaigns, owner alerts, and push notifications.

### I. System Reliability and Audit

#### `document_sequences`

- `id`
- `salon_id`
- `branch_id` nullable
- `document_type`
- `prefix`
- `current_value`
- `reset_policy`
- `last_reset_date` nullable
- `updated_at_utc`

Used for appointment numbers, invoices, purchase orders, customer numbers, and employee numbers.

#### `audit_logs`

- `id`
- `salon_id` nullable
- `branch_id` nullable
- `user_id` nullable
- `action`
- `entity_name`
- `entity_id`
- `metadata_json`
- `ip_address` nullable
- `created_at_utc`

#### `outbox_messages`

- `id`
- `message_type`
- `payload_json`
- `occurred_at_utc`
- `processed_at_utc` nullable
- `retry_count`
- `last_error` nullable

Used for reliable notifications and external integrations after the business transaction commits.

#### `idempotency_records`

- `id`
- `scope`
- `idempotency_key`
- `request_hash`
- `response_status_code`
- `response_body_json` nullable
- `expires_at_utc`
- `created_at_utc`

Unique:

- `(scope, idempotency_key)`

This prevents duplicate mobile bookings and duplicate POS submissions.

## 6. High-Level Relationship Diagram

```mermaid
erDiagram
    SALONS ||--o{ BRANCHES : contains
    SALONS ||--o{ CUSTOMERS : owns
    SALONS ||--o{ EMPLOYEES : employs
    SALONS ||--o{ SERVICES : defines
    SALONS ||--o{ PRODUCTS : owns

    APP_USERS ||--o{ USER_BRANCH_ACCESS : receives
    BRANCHES ||--o{ USER_BRANCH_ACCESS : grants
    APP_USERS ||--o{ USER_ROLE_ASSIGNMENTS : receives
    ROLES ||--o{ USER_ROLE_ASSIGNMENTS : assigns
    ROLES ||--o{ ROLE_PERMISSIONS : contains
    PERMISSIONS ||--o{ ROLE_PERMISSIONS : contains

    CUSTOMERS ||--o{ CUSTOMER_BRANCH_PROFILES : visits
    BRANCHES ||--o{ CUSTOMER_BRANCH_PROFILES : tracks
    CUSTOMERS ||--|| LOYALTY_ACCOUNTS : has
    LOYALTY_ACCOUNTS ||--o{ LOYALTY_TRANSACTIONS : records
    CUSTOMERS ||--o{ CUSTOMER_MEMBERSHIPS : owns
    CUSTOMERS ||--o{ CUSTOMER_PACKAGES : owns

    SERVICE_CATEGORIES ||--o{ SERVICES : groups
    SERVICES ||--o{ SERVICE_BRANCH_SETTINGS : configures
    BRANCHES ||--o{ SERVICE_BRANCH_SETTINGS : offers
    PACKAGES ||--o{ PACKAGE_ITEMS : contains
    SERVICES ||--o{ PACKAGE_ITEMS : included

    EMPLOYEES ||--o{ EMPLOYEE_BRANCHES : assigned
    BRANCHES ||--o{ EMPLOYEE_BRANCHES : staffed
    EMPLOYEES ||--o{ EMPLOYEE_SERVICES : qualified
    SERVICES ||--o{ EMPLOYEE_SERVICES : performed
    EMPLOYEES ||--o{ EMPLOYEE_WORK_SCHEDULES : scheduled
    EMPLOYEES ||--o{ ATTENDANCE_RECORDS : attends

    CUSTOMERS ||--o{ APPOINTMENTS : books
    BRANCHES ||--o{ APPOINTMENTS : receives
    APPOINTMENTS ||--o{ APPOINTMENT_SERVICES : contains
    SERVICES ||--o{ APPOINTMENT_SERVICES : selected
    EMPLOYEES ||--o{ APPOINTMENT_SERVICES : assigned

    PRODUCT_CATEGORIES ||--o{ PRODUCTS : groups
    PRODUCTS ||--o{ PRODUCT_BARCODES : identified
    BRANCHES ||--o{ INVENTORY_BALANCES : stores
    PRODUCTS ||--o{ INVENTORY_BALANCES : balanced
    PRODUCTS ||--o{ STOCK_MOVEMENTS : moves
    SUPPLIERS ||--o{ PURCHASE_ORDERS : receives
    PURCHASE_ORDERS ||--o{ PURCHASE_ORDER_ITEMS : contains
    PRODUCTS ||--o{ PURCHASE_ORDER_ITEMS : ordered

    CUSTOMERS ||--o{ SALES : purchases
    BRANCHES ||--o{ SALES : bills
    APPOINTMENTS ||--o| SALES : converted
    SALES ||--o{ SALE_ITEMS : contains
    SALES ||--o{ SALE_PAYMENTS : paid
    SALES ||--o{ SALE_TAX_LINES : taxed
    SALE_ITEMS ||--o{ EMPLOYEE_COMMISSIONS : generates

    MARKETING_CAMPAIGNS ||--o{ CAMPAIGN_RECIPIENTS : targets
    CUSTOMERS ||--o{ CAMPAIGN_RECIPIENTS : receives
    NOTIFICATION_TEMPLATES ||--o{ NOTIFICATION_MESSAGES : renders
```

## 7. Transaction Boundaries

### Completing a POS Sale

The following operations must run in one database transaction:

1. create or finalize `sales`
2. create `sale_items`
3. create `sale_payments`
4. create `sale_tax_lines`
5. reduce stock through `stock_movements`
6. update `inventory_balances`
7. create loyalty transactions
8. update package usage when applicable
9. create employee commission rows
10. update customer branch visit information
11. create outbox messages for receipts or notifications

If any required step fails, the entire transaction must roll back.

### Creating an Appointment

The appointment transaction must:

1. validate branch access
2. validate employee-service qualification
3. validate employee schedule and time off
4. check overlapping active appointment-service rows
5. create appointment and service rows
6. create status history
7. create reminder outbox message

### Receiving a Purchase Order

The purchase receiving transaction must:

1. update received quantities
2. create positive stock movements
3. update inventory balances and average cost
4. update purchase order status
5. write audit information

## 8. Reporting Strategy

No duplicate report tables are required initially.

Reports will query transactional data:

- Daily/Monthly Sales: `sales`, `sale_items`, `sale_payments`
- VAT: `sale_tax_lines`
- Profit and Loss: sales, purchases, payroll data available within approved scope
- Employee Commission: `employee_commissions`
- Inventory: `inventory_balances`, `stock_movements`, purchase data
- Branch Reports: branch-filtered transactions
- Owner Dashboard: aggregated branch data

If reporting volume becomes high later, read models or summary tables can be added without changing source transaction tables.

## 9. Required Indexes

Minimum important indexes:

- all foreign-key columns
- `customers(salon_id, phone_normalized)` unique
- `customers(salon_id, date_of_birth)`
- `appointments(branch_id, scheduled_start_at_utc, status)`
- `appointment_services(employee_id, scheduled_start_at_utc, scheduled_end_at_utc, status)`
- `sales(branch_id, sale_date_utc, sale_status)`
- `sales(customer_id, sale_date_utc)`
- `sale_payments(payment_method_setting_id, paid_at_utc, payment_status)`
- `inventory_balances(branch_id, product_id)` primary
- `stock_movements(branch_id, product_id, created_at_utc)`
- `attendance_records(employee_id, attendance_date)`
- `employee_commissions(employee_id, earned_at_utc, status)`
- `notification_messages(status, scheduled_at_utc)`
- `audit_logs(branch_id, created_at_utc)`

## 10. Delete Rules

Use `Restrict` for business master-to-transaction relationships.

Examples:

- a customer with appointments or sales cannot be physically deleted
- a service used in appointment or sale history cannot be physically deleted
- a product with stock or sale history cannot be physically deleted
- a branch with transactions cannot be physically deleted

Master records should become inactive instead.

Join or temporary records may use cascade delete only where no business history is lost.

## 11. Phase-Wise Implementation

### Phase 1

- salons
- branches
- app_users
- user_branch_access
- roles
- permissions
- role_permissions
- user_role_assignments
- payment_method_settings
- tax_settings
- notification_templates
- audit_logs
- document_sequences
- outbox_messages
- idempotency_records

### Phase 2

- customers and loyalty foundation
- service categories and services
- packages and memberships
- employees, branch assignments, skills, and schedules
- products and branch inventory foundation

### Phase 3 onward

- appointments
- purchase and stock movement
- POS transactions
- attendance, commission, payroll
- reports
- campaigns and notifications
- mobile device and push-notification records

## 12. Corrections Required in Current Foundation

The current Phase 1 foundation should be adjusted before the first migration:

1. replace global `UserRole` with scoped `UserRoleAssignment`
2. add `salon_id` to `app_users`
3. optionally link users to employee or customer profiles
4. configure Guid storage as MySQL `binary(16)`
5. use lowercase snake_case table and column names
6. add document sequences for safe branch-wise numbers
7. add outbox and idempotency tables
8. add created/updated user audit fields
9. add explicit foreign keys for payment, tax, notification, and audit records
10. configure money fields as `decimal(18,3)`

No production migration should be generated until these corrections are implemented.