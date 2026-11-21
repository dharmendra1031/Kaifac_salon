:ON ERROR EXIT
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Before sysname = N'$(BeforeDatabase)', @After sysname = N'$(AfterDatabase)';
IF DB_NAME() <> N'master' OR @Before = @After OR DB_ID(@Before) IS NULL OR DB_ID(@After) IS NULL
    THROW 51000, 'Run from master with two distinct existing databases.', 1;

DECLARE @Tables TABLE (name sysname PRIMARY KEY);
INSERT INTO @Tables VALUES
    (N'salon_invoices'), (N'invoice_lines'), (N'invoice_line_employees'),
    (N'invoice_line_tax_components'), (N'invoice_adjustments'),
    (N'invoice_adjustment_allocations'), (N'invoice_payments'),
    (N'invoice_status_history'), (N'invoice_payment_status_history'),
    (N'employee_commissions');

CREATE TABLE #Differences (
    table_name sysname NOT NULL,
    before_rows bigint NOT NULL,
    after_rows bigint NOT NULL,
    changed_rows bigint NOT NULL
);

DECLARE @Table sysname, @Sql nvarchar(max), @Columns nvarchar(max);
DECLARE tables_to_compare CURSOR LOCAL FAST_FORWARD FOR SELECT name FROM @Tables ORDER BY name;
OPEN tables_to_compare;
FETCH NEXT FROM tables_to_compare INTO @Table;
WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @BeforeTable nvarchar(776) = QUOTENAME(@Before) + N'.dbo.' + QUOTENAME(@Table);
    DECLARE @AfterTable nvarchar(776) = QUOTENAME(@After) + N'.dbo.' + QUOTENAME(@Table);
    IF OBJECT_ID(@BeforeTable, N'U') IS NULL OR OBJECT_ID(@AfterTable, N'U') IS NULL
        THROW 51001, 'A required historical table is missing.', 1;

    SELECT @Columns = STRING_AGG(CONVERT(nvarchar(max), N'r.' + QUOTENAME(name)), N',')
        WITHIN GROUP (ORDER BY column_ordinal)
    FROM sys.dm_exec_describe_first_result_set(N'SELECT * FROM ' + @BeforeTable, NULL, 0)
    WHERE is_hidden = 0;
    IF @Columns IS NULL
        THROW 51002, 'Could not determine historical table columns.', 1;

    -- Compare legacy fields by row ID. Additional columns in the candidate are allowed.
    SET @Sql = N'
        SELECT r.id, HASHBYTES(''SHA2_256'', (SELECT ' + @Columns + N'
            FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER)) AS row_hash
        INTO #BeforeRows FROM ' + @BeforeTable + N' r;
        SELECT r.id, HASHBYTES(''SHA2_256'', (SELECT ' + @Columns + N'
            FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER)) AS row_hash
        INTO #AfterRows FROM ' + @AfterTable + N' r;
        INSERT INTO #Differences
        SELECT @table, (SELECT COUNT_BIG(*) FROM #BeforeRows), (SELECT COUNT_BIG(*) FROM #AfterRows),
            COUNT_BIG(*)
        FROM #BeforeRows b FULL OUTER JOIN #AfterRows a ON a.id = b.id
        WHERE a.id IS NULL OR b.id IS NULL OR a.row_hash <> b.row_hash;';
    EXEC sys.sp_executesql @Sql, N'@table sysname', @table = @Table;

    FETCH NEXT FROM tables_to_compare INTO @Table;
END;
CLOSE tables_to_compare;
DEALLOCATE tables_to_compare;

SELECT table_name, before_rows, after_rows, changed_rows FROM #Differences ORDER BY table_name;
IF EXISTS (SELECT 1 FROM #Differences WHERE changed_rows > 0)
    THROW 51003, 'Historical records changed. Keep the baseline and investigate before rollout.', 1;
