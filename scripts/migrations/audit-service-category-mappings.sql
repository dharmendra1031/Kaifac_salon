:ON ERROR EXIT
-- Read-only audit for salon-wide category/service masters in both databases.
-- No base-table updates. Run using a read-only SQL login where possible.
-- Accepts only the two known databases or their isolated Audit_Merge copies.
SET NOCOUNT ON;
SET LOCK_TIMEOUT 10000;
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

IF DB_NAME() NOT IN (N'KeifacSalonDB', N'saloonshams',
                     N'KeifacSalonDB_Audit_Merge', N'saloonshams_Audit_Merge')
    THROW 51100, 'Unexpected database. Recheck the IIS/SQL connection mapping.', 1;
IF OBJECT_ID(N'dbo.services', N'U') IS NULL OR
   OBJECT_ID(N'dbo.service_categories', N'U') IS NULL OR
   OBJECT_ID(N'dbo.branch_service_availability', N'U') IS NULL
    THROW 51101, 'Required service/category/branch master tables are missing.', 1;

SELECT DB_NAME() AS database_name,
       N'READ_ONLY_CATEGORY_SERVICE_AUDIT' AS execution_mode,
       (SELECT COUNT(*) FROM dbo.service_categories
        WHERE deleted_at_utc IS NULL AND is_active = 1) AS active_category_masters,
       (SELECT COUNT(*) FROM dbo.services
        WHERE deleted_at_utc IS NULL AND is_active = 1) AS active_service_masters,
       (SELECT COUNT(*) FROM dbo.branch_service_availability
        WHERE deleted_at_utc IS NULL AND is_active = 1) AS active_branch_service_assignments;

-- Every service must point to a category master in its own salon.
SELECT s.salon_id, s.id AS service_id, s.name_english AS service_name,
       s.service_category_id, c.salon_id AS category_salon_id,
       c.name_english AS category_name, c.is_active AS category_active
FROM dbo.services AS s
LEFT JOIN dbo.service_categories AS c
  ON c.id = s.service_category_id AND c.salon_id = s.salon_id
 AND c.deleted_at_utc IS NULL
WHERE s.deleted_at_utc IS NULL AND s.is_active = 1
  AND (c.id IS NULL OR c.is_active <> 1)
ORDER BY s.salon_id, s.id;

-- Identify actual duplicate CATEGORY MASTERS; distinct category IDs by
-- themselves are not proof of duplicates.
WITH ActiveCategories AS (
    SELECT c.salon_id, c.id, c.code, c.name_english, c.name_arabic,
           LOWER(LTRIM(RTRIM(c.name_english))) AS en_normalized,
           LOWER(LTRIM(RTRIM(c.name_arabic))) AS ar_normalized
    FROM dbo.service_categories AS c
    WHERE c.deleted_at_utc IS NULL AND c.is_active = 1
)
SELECT a.salon_id, a.id AS category_a_id, a.code AS category_a_code,
       a.name_english AS category_a_english, a.name_arabic AS category_a_arabic,
       b.id AS category_b_id, b.code AS category_b_code,
       b.name_english AS category_b_english, b.name_arabic AS category_b_arabic,
       CASE WHEN a.en_normalized = b.en_normalized THEN N'ENGLISH'
            ELSE N'ARABIC' END AS possible_duplicate_by,
       (SELECT COUNT(*) FROM dbo.services s
        WHERE s.salon_id = a.salon_id AND s.service_category_id = a.id
          AND s.deleted_at_utc IS NULL) AS category_a_service_count,
       (SELECT COUNT(*) FROM dbo.services s
        WHERE s.salon_id = b.salon_id AND s.service_category_id = b.id
          AND s.deleted_at_utc IS NULL) AS category_b_service_count
FROM ActiveCategories a
JOIN ActiveCategories b ON b.salon_id = a.salon_id AND b.id > a.id
 AND ((a.en_normalized <> N'' AND a.en_normalized = b.en_normalized)
   OR (a.ar_normalized <> N'' AND a.ar_normalized = b.ar_normalized))
ORDER BY a.salon_id, a.id, b.id;

-- This is a SERVICE master conflict report, not permission to pick the
-- lower service ID as correct without reviewing the business definition.
WITH ActiveServices AS (
    SELECT s.salon_id, s.id, s.name_english, s.name_arabic,
           s.service_category_id, s.duration_minutes, s.display_order,
           s.description_english, s.description_arabic, s.price,
           LOWER(LTRIM(RTRIM(s.name_english))) AS normalized_name,
           MIN(s.id) OVER (
               PARTITION BY s.salon_id, s.service_category_id, LOWER(LTRIM(RTRIM(s.name_english)))
           ) AS proposed_master_id
    FROM dbo.services s
    WHERE s.deleted_at_utc IS NULL AND s.is_active = 1
      AND NULLIF(LTRIM(RTRIM(s.name_english)), N'') IS NOT NULL
)
SELECT src.salon_id, src.name_english AS service_name,
       src.id AS source_service_id, canon.id AS proposed_canonical_service_id,
       sa.branch_id AS source_branch_id,
       src.service_category_id AS source_category_id, sc.code AS source_category_code,
       sc.name_english AS source_category_name,
       sc.name_arabic AS source_category_arabic,
       canon.service_category_id AS canonical_category_id, cc.code AS canonical_category_code,
       cc.name_english AS canonical_category_name,
       cc.name_arabic AS canonical_category_arabic,
       CASE
         WHEN src.service_category_id = canon.service_category_id
           THEN N'SAME_CATEGORY_ID'
         WHEN LOWER(LTRIM(RTRIM(COALESCE(sc.name_english, N'')))) =
              LOWER(LTRIM(RTRIM(COALESCE(cc.name_english, N''))))
          AND LOWER(LTRIM(RTRIM(COALESCE(sc.name_arabic, N'')))) =
              LOWER(LTRIM(RTRIM(COALESCE(cc.name_arabic, N''))))
          AND sc.id IS NOT NULL AND cc.id IS NOT NULL
           THEN N'CATEGORY_MASTER_DUPLICATE_CANDIDATE_REVIEW'
         ELSE N'DIFFERENT_CATEGORY_MEANING_REQUIRES_REVIEW'
       END AS category_resolution,
       src.duration_minutes AS source_duration_minutes,
       canon.duration_minutes AS canonical_duration_minutes,
       CASE WHEN src.duration_minutes = canon.duration_minutes THEN N'SAME'
            ELSE N'DURATION_CHANGE_REQUIRES_BOOKING_APPROVAL' END AS duration_resolution,
       src.display_order AS source_display_order,
       canon.display_order AS canonical_display_order,
       CASE WHEN src.display_order = canon.display_order THEN N'SAME'
            ELSE N'ORDER_CHANGE_REQUIRES_UX_REVIEW' END AS display_order_resolution,
       CASE WHEN src.name_arabic = canon.name_arabic THEN N'SAME'
            ELSE N'ARABIC_NAME_REQUIRES_REVIEW' END AS arabic_name_resolution,
       src.price AS source_base_price, canon.price AS canonical_base_price,
       CASE WHEN src.price = canon.price THEN N'SAME'
            ELSE N'PRESERVE_AS_BRANCH_PRICE_OVERRIDE' END AS price_resolution
FROM ActiveServices src
JOIN ActiveServices canon
  ON canon.salon_id = src.salon_id AND canon.service_category_id = src.service_category_id
 AND canon.id = src.proposed_master_id
JOIN dbo.service_categories sc
  ON sc.salon_id = src.salon_id AND sc.id = src.service_category_id
JOIN dbo.service_categories cc
  ON cc.salon_id = canon.salon_id AND cc.id = canon.service_category_id
LEFT JOIN dbo.branch_service_availability sa
  ON sa.salon_id = src.salon_id AND sa.service_id = src.id
 AND sa.is_active = 1 AND sa.deleted_at_utc IS NULL
WHERE src.id <> canon.id
ORDER BY src.salon_id, canon.id, src.id, sa.branch_id;

-- Duplicate salon-wide service names remain visible even when their branch
-- assignments are disjoint. No rows are mutated by this audit.
WITH SameName AS (
    SELECT salon_id, service_category_id,
           LOWER(LTRIM(RTRIM(name_english))) AS normalized_name,
           COUNT(*) AS active_master_count, MIN(id) AS smallest_service_id
    FROM dbo.services
    WHERE deleted_at_utc IS NULL AND is_active = 1
    GROUP BY salon_id, service_category_id, LOWER(LTRIM(RTRIM(name_english)))
)
SELECT salon_id, service_category_id, normalized_name, active_master_count, smallest_service_id
FROM SameName WHERE active_master_count > 1
ORDER BY salon_id, service_category_id, normalized_name;

-- Same service name in DIFFERENT categories is a valid catalog distinction.
-- Report it for visibility only. Never merge, rename or treat as a conflict.
SELECT a.salon_id, a.id AS service_a_id, a.name_english AS shared_english_name,
       a.service_category_id AS category_a_id, ca.name_english AS category_a_name,
       b.id AS service_b_id, b.service_category_id AS category_b_id,
       cb.name_english AS category_b_name,
       N'ALLOWED_DIFFERENT_CATEGORY' AS decision
FROM dbo.services a
JOIN dbo.services b ON b.salon_id = a.salon_id AND b.id > a.id
    AND b.service_category_id <> a.service_category_id
    AND LOWER(LTRIM(RTRIM(b.name_english))) = LOWER(LTRIM(RTRIM(a.name_english)))
    AND b.is_active = 1 AND b.deleted_at_utc IS NULL
JOIN dbo.service_categories ca ON ca.id = a.service_category_id AND ca.salon_id = a.salon_id
JOIN dbo.service_categories cb ON cb.id = b.service_category_id AND cb.salon_id = b.salon_id
WHERE a.is_active = 1 AND a.deleted_at_utc IS NULL
ORDER BY a.salon_id, a.name_english, a.id, b.id;
