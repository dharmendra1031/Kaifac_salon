-- Prepared for KeifacSalonDB_MigrationTest only. Not an EF migration.
-- Run with sqlcmd -b after reviewing the POS draft remapping and taking a backup.
-- Change @Apply to 1 only for an approved cutover on a fresh test copy.
-- POS/service reads must filter both services.is_active and active branch
-- availability, or the retired shared rows may still appear in the UI.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

DECLARE @Apply bit = 0;
IF DB_NAME() <> N'KeifacSalonDB_MigrationTest'
    THROW 51000, 'Wrong database: only KeifacSalonDB_MigrationTest is allowed.', 1;
IF @Apply <> 1
    THROW 51001, 'Dry-run guard: set @Apply = 1 after reviewing the blockers.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.branch_service_id_map', N'U') IS NOT NULL
        THROW 51002, 'Branch service mapping already exists; refusing a second cutover.', 1;
    IF (SELECT COUNT(*) FROM dbo.services WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 19
       OR (SELECT COUNT(*) FROM dbo.branches WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 10
       OR (SELECT COUNT(*) FROM dbo.branch_service_availability WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 190
       OR (SELECT COUNT(*) FROM dbo.employee_skills WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 475
       OR (SELECT COUNT(*) FROM dbo.salon_invoices) <> 137
       OR (SELECT COUNT(*) FROM dbo.invoice_lines WHERE service_id IS NOT NULL) <> 174
        THROW 51003, 'Source counts changed; rebuild and review the migration.', 1;

    IF (SELECT COUNT(*) FROM dbo.pos_held_bills WHERE status = N'ACTIVE') <> 1
       OR (SELECT COUNT(*) FROM dbo.invoice_lines_temp) <> 13
       OR EXISTS (SELECT 1 FROM dbo.pos_held_bills WHERE status = N'ACTIVE'
           AND (ISJSON(draft_json) <> 1 OR ISJSON(context_json) <> 1))
       OR EXISTS (SELECT 1 FROM dbo.invoice_lines_temp
           WHERE ISJSON(line_json) <> 1 OR ISJSON(draft_context_json) <> 1)
        THROW 51004, 'POS draft count or JSON validity changed.', 1;
    IF EXISTS (
        SELECT 1 FROM dbo.pos_held_bills h CROSS APPLY OPENJSON(h.draft_json, '$.lines') l
        WHERE h.status = N'ACTIVE' AND JSON_VALUE(l.value, '$.type') = N'SERVICE'
          AND (TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id')) IS NULL
               OR NOT EXISTS (SELECT 1 FROM dbo.branch_service_availability a
                   WHERE a.branch_id = h.branch_id
                     AND a.service_id = TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id'))
                     AND a.is_active = 1 AND a.deleted_at_utc IS NULL))
    ) OR EXISTS (
        SELECT 1 FROM dbo.invoice_lines_temp t
        WHERE JSON_VALUE(t.line_json, '$.type') <> N'SERVICE'
           OR TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id')) IS NULL
           OR t.line_key <> CONCAT(N'SERVICE:', JSON_VALUE(t.line_json, '$.id'))
           OR NOT EXISTS (SELECT 1 FROM dbo.branch_service_availability a
               WHERE a.branch_id = t.branch_id
                 AND a.service_id = TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id'))
                 AND a.is_active = 1 AND a.deleted_at_utc IS NULL)
    ) OR EXISTS (
        SELECT 1 FROM dbo.pos_held_bills h WHERE h.status = N'ACTIVE'
          AND (TRY_CONVERT(bigint, JSON_VALUE(h.draft_json, '$.branchId')) <> h.branch_id
               OR JSON_QUERY(h.draft_json, '$.lines') IS NULL)
    )
        THROW 51015, 'POS draft shape, branch, line key or service assignment is inconsistent.', 1;

    SELECT id, draft_json, context_json INTO #held_before
    FROM dbo.pos_held_bills WHERE status = N'ACTIVE';
    SELECT id, line_key, line_json, draft_context_json INTO #temp_before
    FROM dbo.invoice_lines_temp;

    IF EXISTS (
        SELECT 1 FROM dbo.branches b CROSS JOIN dbo.services s
        LEFT JOIN dbo.branch_service_availability a
            ON a.branch_id = b.id AND a.service_id = s.id
           AND a.salon_id = s.salon_id AND a.is_active = 1 AND a.deleted_at_utc IS NULL
        WHERE b.is_active = 1 AND b.deleted_at_utc IS NULL
          AND s.is_active = 1 AND s.deleted_at_utc IS NULL
          AND b.salon_id = s.salon_id AND a.id IS NULL
    ) OR EXISTS (
        SELECT 1 FROM dbo.branch_service_availability
        WHERE is_active = 1 AND deleted_at_utc IS NULL
        GROUP BY salon_id, branch_id, service_id HAVING COUNT(*) <> 1
    )
        THROW 51005, 'Expected exactly one active assignment for each service and branch.', 1;

    IF EXISTS (
        SELECT 1 FROM dbo.employee_skills sk
        LEFT JOIN dbo.employee_branch_assignments ea
            ON ea.employee_id = sk.employee_id AND ea.salon_id = sk.salon_id
           AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
        WHERE sk.is_active = 1 AND sk.deleted_at_utc IS NULL
        GROUP BY sk.id HAVING COUNT(ea.id) <> 1
    )
        THROW 51006, 'Every active skill needs exactly one active employee branch.', 1;

    -- Other live service references need a separate mapping decision.
    IF EXISTS (SELECT 1 FROM dbo.appointment_services WHERE service_id IS NOT NULL)
       OR EXISTS (SELECT 1 FROM dbo.service_package_items WHERE service_id IS NOT NULL)
       OR EXISTS (SELECT 1 FROM dbo.customer_offer_services WHERE service_id IS NOT NULL)
       OR EXISTS (SELECT 1 FROM dbo.commission_rules WHERE service_id IS NOT NULL)
       OR EXISTS (SELECT 1 FROM dbo.branch_service_price_overrides WHERE service_id IS NOT NULL)
       OR EXISTS (SELECT 1 FROM dbo.customer_package_balances WHERE service_id IS NOT NULL)
       OR EXISTS (SELECT 1 FROM dbo.customer_package_usage_transactions WHERE service_id IS NOT NULL)
        THROW 51007, 'Other service references appeared; review them before cutover.', 1;

    CREATE TABLE dbo.branch_service_id_map (
        old_service_id bigint NOT NULL,
        branch_id bigint NOT NULL,
        new_service_id bigint NOT NULL,
        salon_id bigint NOT NULL,
        mapped_at_utc datetime2(7) NOT NULL
            CONSTRAINT DF_branch_service_id_map_mapped_at_utc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_branch_service_id_map PRIMARY KEY (old_service_id, branch_id),
        CONSTRAINT UQ_branch_service_id_map_new_service_id UNIQUE (new_service_id),
        CONSTRAINT FK_branch_service_id_map_old_service FOREIGN KEY (old_service_id)
            REFERENCES dbo.services(id),
        CONSTRAINT FK_branch_service_id_map_new_service FOREIGN KEY (new_service_id)
            REFERENCES dbo.services(id),
        CONSTRAINT FK_branch_service_id_map_branch FOREIGN KEY (branch_id)
            REFERENCES dbo.branches(id)
    );

    -- IDs make codes salon-wide unique and keep them within the 50-character limit.
    IF EXISTS (
        SELECT 1 FROM dbo.branch_service_availability a
        JOIN dbo.services s ON s.id = a.service_id AND s.salon_id = a.salon_id
        WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL
          AND EXISTS (SELECT 1 FROM dbo.services existing
              WHERE existing.salon_id = s.salon_id
                AND existing.code = CONCAT(N'BS', a.branch_id, N'-S', s.id)
                AND existing.deleted_at_utc IS NULL)
    )
        THROW 51008, 'Generated service code already exists.', 1;

    -- SQL Server does not allow MERGE OUTPUT directly into a table with FKs.
    CREATE TABLE #new_service_ids (
        old_service_id bigint NOT NULL,
        branch_id bigint NOT NULL,
        new_service_id bigint NOT NULL,
        salon_id bigint NOT NULL
    );

    MERGE dbo.services AS target
    USING (
        SELECT s.*, a.branch_id
        FROM dbo.services s
        JOIN dbo.branch_service_availability a
            ON a.service_id = s.id AND a.salon_id = s.salon_id
           AND a.is_active = 1 AND a.deleted_at_utc IS NULL
        JOIN dbo.branches b ON b.id = a.branch_id AND b.salon_id = s.salon_id
           AND b.is_active = 1 AND b.deleted_at_utc IS NULL
        WHERE s.is_active = 1 AND s.deleted_at_utc IS NULL
    ) AS source
    ON 1 = 0
    WHEN NOT MATCHED THEN INSERT (
        salon_id, service_category_id, code, name_english, name_arabic,
        image_url, description_english, description_arabic, duration_minutes,
        price, display_order, created_at_utc, updated_at_utc, version_number,
        created_by_user_id, updated_by_user_id, is_active, deleted_at_utc
    ) VALUES (
        source.salon_id, source.service_category_id,
        CONCAT(N'BS', source.branch_id, N'-S', source.id),
        source.name_english, source.name_arabic, source.image_url,
        source.description_english, source.description_arabic,
        source.duration_minutes, source.price, source.display_order,
        source.created_at_utc, source.updated_at_utc, source.version_number,
        source.created_by_user_id, source.updated_by_user_id,
        source.is_active, source.deleted_at_utc
    )
    OUTPUT source.id, source.branch_id, inserted.id, source.salon_id
        INTO #new_service_ids
            (old_service_id, branch_id, new_service_id, salon_id);

    INSERT INTO dbo.branch_service_id_map
        (old_service_id, branch_id, new_service_id, salon_id)
    SELECT old_service_id, branch_id, new_service_id, salon_id
    FROM #new_service_ids;

    IF (SELECT COUNT(*) FROM dbo.branch_service_id_map) <> 190
        THROW 51009, 'Expected 190 mapped services.', 1;

    INSERT INTO dbo.branch_service_availability (
        salon_id, branch_id, service_id, created_at_utc, updated_at_utc,
        version_number, created_by_user_id, updated_by_user_id, is_active, deleted_at_utc
    )
    SELECT a.salon_id, a.branch_id, m.new_service_id, a.created_at_utc,
           a.updated_at_utc, a.version_number, a.created_by_user_id,
           a.updated_by_user_id, a.is_active, a.deleted_at_utc
    FROM dbo.branch_service_availability a
    JOIN dbo.branch_service_id_map m
      ON m.old_service_id = a.service_id AND m.branch_id = a.branch_id
    WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL;
    IF @@ROWCOUNT <> 190 THROW 51010, 'Expected 190 new branch assignments.', 1;

    UPDATE sk SET service_id = m.new_service_id,
                  updated_at_utc = SYSUTCDATETIME(), version_number = sk.version_number + 1
    FROM dbo.employee_skills sk
    JOIN dbo.employee_branch_assignments ea
      ON ea.employee_id = sk.employee_id AND ea.salon_id = sk.salon_id
     AND ea.is_active = 1 AND ea.deleted_at_utc IS NULL
    JOIN dbo.branch_service_id_map m
      ON m.old_service_id = sk.service_id AND m.branch_id = ea.branch_id
     AND m.salon_id = sk.salon_id
    WHERE sk.is_active = 1 AND sk.deleted_at_utc IS NULL;
    IF @@ROWCOUNT <> 475 THROW 51011, 'Expected 475 remapped employee skills.', 1;

    -- POS serializes cart lines with numeric id and catalog code. Keep every
    -- price, quantity, discount and other property by changing only these paths.
    DECLARE @heldId bigint, @branchId bigint, @draft nvarchar(max),
            @lineIndex int, @oldId bigint, @newId bigint, @newCode nvarchar(50);
    DECLARE held_cursor CURSOR LOCAL STATIC FOR
        SELECT id, branch_id, draft_json FROM dbo.pos_held_bills WHERE status = N'ACTIVE';
    OPEN held_cursor;
    FETCH NEXT FROM held_cursor INTO @heldId, @branchId, @draft;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        DECLARE held_line_cursor CURSOR LOCAL STATIC FOR
            SELECT TRY_CONVERT(int, l.[key]), TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id'))
            FROM OPENJSON(@draft, '$.lines') l
            WHERE JSON_VALUE(l.value, '$.type') = N'SERVICE';
        OPEN held_line_cursor;
        FETCH NEXT FROM held_line_cursor INTO @lineIndex, @oldId;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SELECT @newId = NULL, @newCode = NULL;
            SELECT @newId = m.new_service_id, @newCode = s.code
            FROM dbo.branch_service_id_map m JOIN dbo.services s ON s.id = m.new_service_id
            WHERE m.old_service_id = @oldId AND m.branch_id = @branchId;
            IF @newId IS NULL OR @lineIndex IS NULL
                THROW 51016, 'Held service line has no branch-specific mapping.', 1;
            SET @draft = JSON_MODIFY(@draft, CONCAT('$.lines[', @lineIndex, '].id'), @newId);
            SET @draft = JSON_MODIFY(@draft, CONCAT('$.lines[', @lineIndex, '].code'), @newCode);
            FETCH NEXT FROM held_line_cursor INTO @lineIndex, @oldId;
        END;
        CLOSE held_line_cursor;
        DEALLOCATE held_line_cursor;
        UPDATE dbo.pos_held_bills SET draft_json = @draft WHERE id = @heldId;
        IF @@ROWCOUNT <> 1 THROW 51017, 'Held bill changed during remapping.', 1;
        FETCH NEXT FROM held_cursor INTO @heldId, @branchId, @draft;
    END;
    CLOSE held_cursor;
    DEALLOCATE held_cursor;

    DECLARE @tempId bigint, @line nvarchar(max), @oldKey nvarchar(160);
    DECLARE temp_line_cursor CURSOR LOCAL STATIC FOR
        SELECT id, branch_id, line_json, line_key FROM dbo.invoice_lines_temp;
    OPEN temp_line_cursor;
    FETCH NEXT FROM temp_line_cursor INTO @tempId, @branchId, @line, @oldKey;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @oldId = TRY_CONVERT(bigint, JSON_VALUE(@line, '$.id'));
        SELECT @newId = NULL, @newCode = NULL;
        SELECT @newId = m.new_service_id, @newCode = s.code
        FROM dbo.branch_service_id_map m JOIN dbo.services s ON s.id = m.new_service_id
        WHERE m.old_service_id = @oldId AND m.branch_id = @branchId;
        IF @newId IS NULL OR @oldKey <> CONCAT(N'SERVICE:', @oldId)
            THROW 51018, 'Temp service line has no valid branch-specific mapping.', 1;
        SET @line = JSON_MODIFY(@line, '$.id', @newId);
        SET @line = JSON_MODIFY(@line, '$.code', @newCode);
        UPDATE dbo.invoice_lines_temp
        SET line_json = @line, line_key = CONCAT(N'SERVICE:', @newId)
        WHERE id = @tempId;
        IF @@ROWCOUNT <> 1 THROW 51019, 'Temp line changed during remapping.', 1;
        FETCH NEXT FROM temp_line_cursor INTO @tempId, @branchId, @line, @oldKey;
    END;
    CLOSE temp_line_cursor;
    DEALLOCATE temp_line_cursor;

    -- Checkout maps use the same SERVICE:id key as POS posItemKey(). Rename
    -- keys through JSON paths; their numeric employee IDs and discount/override
    -- objects are copied as JSON values, without text replacement.
    DECLARE @kind char(1), @recordId bigint, @context nvarchar(max),
            @root nvarchar(30), @property nvarchar(30), @path nvarchar(100),
            @key nvarchar(160), @value nvarchar(max), @valueType int,
            @oldPath nvarchar(200), @newPath nvarchar(200);
    DECLARE context_cursor CURSOR LOCAL STATIC FOR
        SELECT 'H', id, branch_id, context_json FROM dbo.pos_held_bills WHERE status = N'ACTIVE'
        UNION ALL
        SELECT 'T', id, branch_id, draft_context_json FROM dbo.invoice_lines_temp;
    OPEN context_cursor;
    FETCH NEXT FROM context_cursor INTO @kind, @recordId, @branchId, @context;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @root = CASE WHEN @kind = 'H' THEN '$.' ELSE '$.checkout.' END;
        IF @kind = 'T' AND JSON_QUERY(@context, '$.checkout') IS NULL
            THROW 51020, 'Temp checkout context is missing.', 1;
        DECLARE property_cursor CURSOR LOCAL STATIC FOR
            SELECT property_name FROM (VALUES
                (N'lineEmployeeIds'), (N'lineDiscounts'), (N'lineOverrides')) v(property_name);
        OPEN property_cursor;
        FETCH NEXT FROM property_cursor INTO @property;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @path = CONCAT(@root, @property);
            IF JSON_QUERY(@context, @path) IS NULL
               OR LEFT(JSON_QUERY(@context, @path), 1) <> N'{'
                THROW 51021, 'Checkout line map is missing or not an object.', 1;
            DECLARE key_cursor CURSOR LOCAL STATIC FOR
                SELECT j.[key], j.value, j.[type] FROM OPENJSON(@context, @path) j
                WHERE j.[key] LIKE N'SERVICE:%' OR TRY_CONVERT(bigint, j.[key]) IS NOT NULL;
            OPEN key_cursor;
            FETCH NEXT FROM key_cursor INTO @key, @value, @valueType;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                IF @key NOT LIKE N'SERVICE:%'
                    THROW 51022, 'Legacy numeric checkout key needs manual review.', 1;
                SET @oldId = TRY_CONVERT(bigint, SUBSTRING(@key, 9, 152));
                SELECT @newId = NULL;
                SELECT @newId = new_service_id FROM dbo.branch_service_id_map
                WHERE old_service_id = @oldId AND branch_id = @branchId;
                IF @oldId IS NULL OR @newId IS NULL
                    THROW 51023, 'Checkout map has an unmapped service key.', 1;
                IF (@kind = 'H' AND NOT EXISTS (
                    SELECT 1 FROM #held_before h CROSS APPLY OPENJSON(h.draft_json, '$.lines') l
                    WHERE h.id = @recordId AND JSON_VALUE(l.value, '$.type') = N'SERVICE'
                      AND TRY_CONVERT(bigint, JSON_VALUE(l.value, '$.id')) = @oldId))
                   OR (@kind = 'T' AND NOT EXISTS (
                    SELECT 1 FROM dbo.invoice_lines_temp t
                    JOIN #temp_before b ON b.id = t.id
                    WHERE t.branch_id = @branchId AND t.pos_no =
                          (SELECT pos_no FROM dbo.invoice_lines_temp WHERE id = @recordId)
                      AND t.user_id = (SELECT user_id FROM dbo.invoice_lines_temp WHERE id = @recordId)
                      AND TRY_CONVERT(bigint, JSON_VALUE(b.line_json, '$.id')) = @oldId))
                    THROW 51024, 'Checkout key has no matching draft service line.', 1;
                SET @oldPath = CONCAT(@path, '."', @key, '"');
                SET @newPath = CONCAT(@path, '."SERVICE:', @newId, '"');
                IF EXISTS (SELECT 1 FROM OPENJSON(@context, @path)
                    WHERE [key] = CONCAT(N'SERVICE:', @newId))
                    THROW 51025, 'Checkout key would collide with an existing key.', 1;
                IF @property = N'lineEmployeeIds' AND @valueType = 2
                    SET @context = JSON_MODIFY(@context, @newPath, TRY_CONVERT(bigint, @value));
                ELSE IF @property <> N'lineEmployeeIds' AND @valueType = 5
                    SET @context = JSON_MODIFY(@context, @newPath, JSON_QUERY(@value));
                ELSE THROW 51026, 'Checkout map value has an unexpected JSON type.', 1;
                SET @context = JSON_MODIFY(@context, @oldPath, NULL);
                FETCH NEXT FROM key_cursor INTO @key, @value, @valueType;
            END;
            CLOSE key_cursor;
            DEALLOCATE key_cursor;
            FETCH NEXT FROM property_cursor INTO @property;
        END;
        CLOSE property_cursor;
        DEALLOCATE property_cursor;
        IF @kind = 'H'
            UPDATE dbo.pos_held_bills SET context_json = @context WHERE id = @recordId;
        ELSE
            UPDATE dbo.invoice_lines_temp SET draft_context_json = @context WHERE id = @recordId;
        IF @@ROWCOUNT <> 1 THROW 51027, 'Checkout context changed during remapping.', 1;
        FETCH NEXT FROM context_cursor INTO @kind, @recordId, @branchId, @context;
    END;
    CLOSE context_cursor;
    DEALLOCATE context_cursor;

    IF (SELECT COUNT(*) FROM #held_before h CROSS APPLY OPENJSON(h.draft_json, '$.lines') l
        WHERE JSON_VALUE(l.value, '$.type') = N'SERVICE') <> 1
       OR (SELECT COUNT(*) FROM #temp_before) <> 13
       OR EXISTS (
           SELECT 1 FROM #held_before b
           JOIN dbo.pos_held_bills h ON h.id = b.id
           CROSS APPLY OPENJSON(b.draft_json, '$.lines') old_line
           CROSS APPLY OPENJSON(h.draft_json, '$.lines') new_line
           WHERE old_line.[key] = new_line.[key]
             AND (EXISTS (SELECT [key], value, [type] FROM OPENJSON(old_line.value)
                          WHERE [key] NOT IN (N'id', N'code')
                         EXCEPT
                         SELECT [key], value, [type] FROM OPENJSON(new_line.value)
                          WHERE [key] NOT IN (N'id', N'code'))
               OR EXISTS (SELECT [key], value, [type] FROM OPENJSON(new_line.value)
                          WHERE [key] NOT IN (N'id', N'code')
                         EXCEPT
                         SELECT [key], value, [type] FROM OPENJSON(old_line.value)
                          WHERE [key] NOT IN (N'id', N'code')))
       )
       OR EXISTS (
           SELECT 1 FROM #temp_before b JOIN dbo.invoice_lines_temp t ON t.id = b.id
           WHERE EXISTS (SELECT [key], value, [type] FROM OPENJSON(b.line_json)
                         WHERE [key] NOT IN (N'id', N'code')
                         EXCEPT
                         SELECT [key], value, [type] FROM OPENJSON(t.line_json)
                         WHERE [key] NOT IN (N'id', N'code'))
              OR EXISTS (SELECT [key], value, [type] FROM OPENJSON(t.line_json)
                         WHERE [key] NOT IN (N'id', N'code')
                         EXCEPT
                         SELECT [key], value, [type] FROM OPENJSON(b.line_json)
                         WHERE [key] NOT IN (N'id', N'code'))
       )
        THROW 51028, 'A POS line property other than service id or code changed.', 1;

    -- Check every remapped draft ID, line key and checkout map value.
    IF EXISTS (
        SELECT 1 FROM #held_before b JOIN dbo.pos_held_bills h ON h.id = b.id
        CROSS APPLY OPENJSON(b.draft_json, '$.lines') old_line
        CROSS APPLY OPENJSON(h.draft_json, '$.lines') new_line
        LEFT JOIN dbo.branch_service_id_map m
          ON m.old_service_id = TRY_CONVERT(bigint, JSON_VALUE(old_line.value, '$.id'))
         AND m.branch_id = h.branch_id
        WHERE old_line.[key] = new_line.[key]
          AND JSON_VALUE(old_line.value, '$.type') = N'SERVICE'
          AND (m.new_service_id IS NULL
               OR TRY_CONVERT(bigint, JSON_VALUE(new_line.value, '$.id')) <> m.new_service_id)
    ) OR EXISTS (
        SELECT 1 FROM #temp_before b JOIN dbo.invoice_lines_temp t ON t.id = b.id
        LEFT JOIN dbo.branch_service_id_map m
          ON m.old_service_id = TRY_CONVERT(bigint, JSON_VALUE(b.line_json, '$.id'))
         AND m.branch_id = t.branch_id
        WHERE m.new_service_id IS NULL
           OR TRY_CONVERT(bigint, JSON_VALUE(t.line_json, '$.id')) <> m.new_service_id
           OR t.line_key <> CONCAT(N'SERVICE:', m.new_service_id)
    )
        THROW 51029, 'POS draft service IDs or temp line keys were not mapped.', 1;

    SELECT 'H' AS kind, b.id, h.branch_id, b.context_json AS old_json,
           h.context_json AS new_json INTO #context_check
    FROM #held_before b JOIN dbo.pos_held_bills h ON h.id = b.id
    UNION ALL
    SELECT 'T', b.id, t.branch_id, b.draft_context_json, t.draft_context_json
    FROM #temp_before b JOIN dbo.invoice_lines_temp t ON t.id = b.id;

    IF EXISTS (
        SELECT 1 FROM #context_check c
        CROSS APPLY (VALUES (N'lineEmployeeIds'), (N'lineDiscounts'),
                            (N'lineOverrides')) p(property_name)
        CROSS APPLY (VALUES (CONCAT(CASE WHEN c.kind = 'H' THEN N'$.'
            ELSE N'$.checkout.' END, p.property_name))) path(json_path)
        CROSS APPLY OPENJSON(c.old_json, path.json_path) old_entry
        LEFT JOIN dbo.branch_service_id_map m
          ON m.branch_id = c.branch_id
         AND m.old_service_id = TRY_CONVERT(bigint, SUBSTRING(old_entry.[key], 9, 152))
        OUTER APPLY (SELECT [key], value, [type] FROM OPENJSON(c.new_json, path.json_path)
          WHERE [key] = CASE WHEN old_entry.[key] LIKE N'SERVICE:%'
            THEN CONCAT(N'SERVICE:', m.new_service_id) ELSE old_entry.[key] END) new_entry
        WHERE new_entry.[key] IS NULL OR new_entry.[type] <> old_entry.[type]
           OR new_entry.value <> old_entry.value
    ) OR EXISTS (
        SELECT 1 FROM #context_check c
        CROSS APPLY (VALUES (N'lineEmployeeIds'), (N'lineDiscounts'),
                            (N'lineOverrides')) p(property_name)
        CROSS APPLY (VALUES (CONCAT(CASE WHEN c.kind = 'H' THEN N'$.'
            ELSE N'$.checkout.' END, p.property_name))) path(json_path)
        WHERE (SELECT COUNT(*) FROM OPENJSON(c.old_json, path.json_path)) <>
              (SELECT COUNT(*) FROM OPENJSON(c.new_json, path.json_path))
    ) OR EXISTS (
        SELECT 1 FROM #context_check c
        WHERE EXISTS (SELECT [key], value, [type] FROM OPENJSON(c.old_json)
                      WHERE [key] NOT IN (N'lineEmployeeIds',N'lineDiscounts',N'lineOverrides',N'checkout')
                     EXCEPT
                     SELECT [key], value, [type] FROM OPENJSON(c.new_json)
                      WHERE [key] NOT IN (N'lineEmployeeIds',N'lineDiscounts',N'lineOverrides',N'checkout'))
    ) OR EXISTS (
        SELECT 1 FROM #context_check c
        WHERE c.kind = 'T' AND EXISTS (
            SELECT [key], value, [type] FROM OPENJSON(c.old_json, '$.checkout')
            WHERE [key] NOT IN (N'lineEmployeeIds',N'lineDiscounts',N'lineOverrides')
            EXCEPT
            SELECT [key], value, [type] FROM OPENJSON(c.new_json, '$.checkout')
            WHERE [key] NOT IN (N'lineEmployeeIds',N'lineDiscounts',N'lineOverrides'))
    ) OR EXISTS (
        SELECT 1 FROM #held_before b JOIN dbo.pos_held_bills h ON h.id = b.id
        WHERE EXISTS (SELECT [key], value, [type] FROM OPENJSON(b.draft_json)
                      WHERE [key] <> N'lines'
                     EXCEPT
                     SELECT [key], value, [type] FROM OPENJSON(h.draft_json)
                      WHERE [key] <> N'lines')
    )
        THROW 51030, 'Checkout context values or unrelated JSON fields changed.', 1;

    -- Keep old service IDs for the 174 historical invoice lines.
    UPDATE a SET is_active = 0, updated_at_utc = SYSUTCDATETIME(),
                 version_number = a.version_number + 1
    FROM dbo.branch_service_availability a
    JOIN dbo.branch_service_id_map m
      ON m.old_service_id = a.service_id AND m.branch_id = a.branch_id
    WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL;
    IF @@ROWCOUNT <> 190 THROW 51012, 'Expected 190 retired shared assignments.', 1;

    UPDATE s SET is_active = 0, updated_at_utc = SYSUTCDATETIME(),
                 version_number = s.version_number + 1
    FROM dbo.services s
    WHERE EXISTS (SELECT 1 FROM dbo.branch_service_id_map m WHERE m.old_service_id = s.id)
      AND s.is_active = 1 AND s.deleted_at_utc IS NULL;
    IF @@ROWCOUNT <> 19 THROW 51013, 'Expected 19 retired shared services.', 1;

    IF (SELECT COUNT(*) FROM dbo.services WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 190
       OR (SELECT COUNT(*) FROM dbo.branch_service_availability WHERE is_active = 1 AND deleted_at_utc IS NULL) <> 190
       OR (SELECT COUNT(*) FROM dbo.employee_skills sk JOIN dbo.branch_service_id_map m
            ON m.new_service_id = sk.service_id WHERE sk.is_active = 1 AND sk.deleted_at_utc IS NULL) <> 475
       OR (SELECT COUNT(*) FROM dbo.salon_invoices) <> 137
       OR (SELECT COUNT(*) FROM dbo.invoice_lines WHERE service_id IS NOT NULL) <> 174
       OR EXISTS (
           SELECT 1 FROM dbo.branch_service_availability a
           JOIN dbo.branch_service_id_map m ON m.old_service_id = a.service_id
           WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL)
        THROW 51014, 'Cutover verification failed; transaction will roll back.', 1;

    COMMIT TRANSACTION;
    SELECT 'PASS' AS result, COUNT(*) AS mapped_services FROM dbo.branch_service_id_map;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Rollback after commit (separate reviewed operation; do not run automatically):
-- 1. Stop writes and back up this test DB. Require DB_NAME() to match the
--    target, and require zero NEW transactional references to mapped IDs in
--    invoices, appointments, packages, offers, commission rules,
--    price overrides, and customer package balances/usage.
-- 2. BEGIN TRANSACTION with XACT_ABORT ON. Reverse skills with:
--    UPDATE sk SET service_id=m.old_service_id FROM dbo.employee_skills sk
--    JOIN dbo.branch_service_id_map m ON m.new_service_id=sk.service_id;
--    Require @@ROWCOUNT=475.
-- 3. Set old branch_service_availability rows active and new rows inactive,
--    using (old_service_id,branch_id) and new_service_id from the map;
--    require 190 rows each. Set 19 old services active and 190 new services
--    inactive. Keep all IDs and the permanent mapping table for audit.
-- 4. Reverse held/temp draft service ids, codes, temp line_keys and the three
--    checkout map key sets using new_service_id -> old_service_id. Preserve
--    their values and recheck counts, validity and every non-ID JSON field.
-- 5. Verify 19 active services, 190 active old assignments, 475 old skills,
--    137 invoices and 174 service lines before COMMIT; otherwise ROLLBACK.
-- Never delete historical invoices or rewrite their service IDs.
