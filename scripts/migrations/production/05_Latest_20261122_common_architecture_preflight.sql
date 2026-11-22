-- READ-ONLY 2026-11-22 latest export parity audit.
-- Separate salon databases; NEVER combine invoices, IDs, users or master rows.
-- Import the user's latest SQL dumps into the two staging databases first.
-- Run: sqlcmd -S "(localdb)\MSSQLLocalDB" -d master -E -b -W -w 300 -i "05_Latest_20261122_common_architecture_preflight.sql"
-- No data or schema writes are performed by this script.
:ON ERROR EXIT
SET NOCOUNT ON;
SET LOCK_TIMEOUT 30000;

IF DB_NAME() <> N'master'
    THROW 52401, 'Run this read-only comparison against master.', 1;
IF DB_ID(N'KeifacSalonDB_Latest_20261122') IS NULL
   OR DB_ID(N'saloonshams_Latest_20261122') IS NULL
    THROW 52402, 'Import BOTH latest snapshots to isolated staging databases first.', 1;

PRINT '1. Source table parity: differences are REVIEW items, not a command to copy tables.';
;WITH Burhan AS (
    SELECT name FROM [KeifacSalonDB_Latest_20261122].sys.tables
    WHERE is_ms_shipped = 0
), Shams AS (
    SELECT name FROM [saloonshams_Latest_20261122].sys.tables
    WHERE is_ms_shipped = 0
)
SELECT COALESCE(b.name, s.name) AS table_name,
       CASE WHEN b.name IS NULL THEN 'SHAMS_ONLY'
            WHEN s.name IS NULL THEN 'BURHAN_ONLY' END AS parity_status
FROM Burhan b FULL OUTER JOIN Shams s ON b.name = s.name
WHERE b.name IS NULL OR s.name IS NULL
ORDER BY table_name;

PRINT '2. Common-table column definition mismatches (must investigate before schema migration).';
;WITH Burhan AS (
    SELECT t.name AS table_name, c.name AS column_name,
           typ.name AS type_name, c.max_length, c.precision, c.scale,
           c.is_nullable, c.is_identity, c.collation_name
    FROM [KeifacSalonDB_Latest_20261122].sys.tables t
    JOIN [KeifacSalonDB_Latest_20261122].sys.columns c ON c.object_id = t.object_id
    JOIN [KeifacSalonDB_Latest_20261122].sys.types typ ON typ.user_type_id = c.user_type_id
), Shams AS (
    SELECT t.name AS table_name, c.name AS column_name,
           typ.name AS type_name, c.max_length, c.precision, c.scale,
           c.is_nullable, c.is_identity, c.collation_name
    FROM [saloonshams_Latest_20261122].sys.tables t
    JOIN [saloonshams_Latest_20261122].sys.columns c ON c.object_id = t.object_id
    JOIN [saloonshams_Latest_20261122].sys.types typ ON typ.user_type_id = c.user_type_id
)
SELECT COALESCE(b.table_name, s.table_name) AS table_name,
       COALESCE(b.column_name, s.column_name) AS column_name,
       b.type_name AS burhan_type, s.type_name AS shams_type,
       b.max_length AS burhan_length, s.max_length AS shams_length,
       b.is_nullable AS burhan_nullable, s.is_nullable AS shams_nullable,
       CASE WHEN b.column_name IS NULL THEN 'SHAMS_ONLY'
            WHEN s.column_name IS NULL THEN 'BURHAN_ONLY'
            ELSE 'DEFINITION_DIFF' END AS parity_status
FROM Burhan b FULL OUTER JOIN Shams s
    ON b.table_name = s.table_name AND b.column_name = s.column_name
WHERE b.column_name IS NULL OR s.column_name IS NULL
   OR b.type_name <> s.type_name
   OR b.max_length <> s.max_length
   OR b.precision <> s.precision
   OR b.scale <> s.scale
   OR b.is_nullable <> s.is_nullable
   OR b.is_identity <> s.is_identity
   OR ISNULL(b.collation_name, N'') <> ISNULL(s.collation_name, N'')
ORDER BY table_name, column_name;

PRINT '3. EF migration history parity (each database owns its own history).';
SELECT COALESCE(b.MigrationId, s.MigrationId) AS migration_id,
       CASE WHEN b.MigrationId IS NULL THEN 'SHAMS_ONLY'
            WHEN s.MigrationId IS NULL THEN 'BURHAN_ONLY'
            WHEN b.ProductVersion <> s.ProductVersion THEN 'EF_VERSION_DIFF'
            ELSE 'MATCH' END AS history_status,
       b.ProductVersion AS burhan_ef_version,
       s.ProductVersion AS shams_ef_version
FROM [KeifacSalonDB_Latest_20261122].dbo.__EFMigrationsHistory b
FULL OUTER JOIN [saloonshams_Latest_20261122].dbo.__EFMigrationsHistory s
 ON b.MigrationId = s.MigrationId
ORDER BY migration_id;

PRINT '4. Isolated business row counts (DIFFERENT counts are expected).';
SELECT 'Burhan' AS salon,
  (SELECT COUNT_BIG(*) FROM [KeifacSalonDB_Latest_20261122].dbo.salons) AS salons,
  (SELECT COUNT_BIG(*) FROM [KeifacSalonDB_Latest_20261122].dbo.branches) AS branches,
  (SELECT COUNT_BIG(*) FROM [KeifacSalonDB_Latest_20261122].dbo.services) AS services,
  (SELECT COUNT_BIG(*) FROM [KeifacSalonDB_Latest_20261122].dbo.salon_invoices) AS invoices,
  (SELECT COUNT_BIG(*) FROM [KeifacSalonDB_Latest_20261122].dbo.invoice_lines) AS invoice_lines,
  (SELECT COUNT_BIG(*) FROM [KeifacSalonDB_Latest_20261122].dbo.invoice_payments) AS payments,
  (SELECT COUNT_BIG(*) FROM [KeifacSalonDB_Latest_20261122].dbo.invoice_lines_temp) AS pos_drafts
UNION ALL
SELECT 'Shams',
  (SELECT COUNT_BIG(*) FROM [saloonshams_Latest_20261122].dbo.salons),
  (SELECT COUNT_BIG(*) FROM [saloonshams_Latest_20261122].dbo.branches),
  (SELECT COUNT_BIG(*) FROM [saloonshams_Latest_20261122].dbo.services),
  (SELECT COUNT_BIG(*) FROM [saloonshams_Latest_20261122].dbo.salon_invoices),
  (SELECT COUNT_BIG(*) FROM [saloonshams_Latest_20261122].dbo.invoice_lines),
  (SELECT COUNT_BIG(*) FROM [saloonshams_Latest_20261122].dbo.invoice_payments),
  (SELECT COUNT_BIG(*) FROM [saloonshams_Latest_20261122].dbo.invoice_lines_temp);

PRINT '5. Orphan invoices/payments and branch-service membership (all counts should be zero).';
SELECT 'Burhan' AS salon, 'orphan_invoice_lines' AS check_name, COUNT_BIG(*) AS issue_count
FROM [KeifacSalonDB_Latest_20261122].dbo.invoice_lines l
LEFT JOIN [KeifacSalonDB_Latest_20261122].dbo.salon_invoices i
  ON i.id = l.invoice_id AND i.salon_id = l.salon_id WHERE i.id IS NULL
UNION ALL
SELECT 'Shams','orphan_invoice_lines',COUNT_BIG(*)
FROM [saloonshams_Latest_20261122].dbo.invoice_lines l
LEFT JOIN [saloonshams_Latest_20261122].dbo.salon_invoices i
  ON i.id = l.invoice_id AND i.salon_id = l.salon_id WHERE i.id IS NULL
UNION ALL
SELECT 'Burhan','orphan_invoice_payments',COUNT_BIG(*)
FROM [KeifacSalonDB_Latest_20261122].dbo.invoice_payments p
LEFT JOIN [KeifacSalonDB_Latest_20261122].dbo.salon_invoices i
  ON i.id = p.invoice_id AND i.salon_id = p.salon_id
WHERE p.invoice_id IS NOT NULL AND i.id IS NULL
UNION ALL
SELECT 'Shams','orphan_invoice_payments',COUNT_BIG(*)
FROM [saloonshams_Latest_20261122].dbo.invoice_payments p
LEFT JOIN [saloonshams_Latest_20261122].dbo.salon_invoices i
  ON i.id = p.invoice_id AND i.salon_id = p.salon_id
WHERE p.invoice_id IS NOT NULL AND i.id IS NULL
UNION ALL
SELECT 'Burhan','orphan_branch_service',COUNT_BIG(*)
FROM [KeifacSalonDB_Latest_20261122].dbo.branch_service_availability a
LEFT JOIN [KeifacSalonDB_Latest_20261122].dbo.services s
  ON s.id=a.service_id AND s.salon_id=a.salon_id
LEFT JOIN [KeifacSalonDB_Latest_20261122].dbo.branches b
  ON b.id=a.branch_id AND b.salon_id=a.salon_id
WHERE s.id IS NULL OR b.id IS NULL
UNION ALL
SELECT 'Shams','orphan_branch_service',COUNT_BIG(*)
FROM [saloonshams_Latest_20261122].dbo.branch_service_availability a
LEFT JOIN [saloonshams_Latest_20261122].dbo.services s
  ON s.id=a.service_id AND s.salon_id=a.salon_id
LEFT JOIN [saloonshams_Latest_20261122].dbo.branches b
  ON b.id=a.branch_id AND b.salon_id=a.salon_id
WHERE s.id IS NULL OR b.id IS NULL;

PRINT 'DONE. This is only a structural and basic referential preflight.';
PRINT 'Also check FK/index/default/check constraints, finance reconciliation, branch prices,';
PRINT 'employee permissions, draft references, and matching EF migrations in CLONES.';
PRINT 'The Burhan-only branch_service_id_map may be migration provenance, not shared app schema.';
