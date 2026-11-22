-- Shams-only post-merge verification. READ ONLY; safe for SSMS.
-- Correct expected branch-4 prices from successful 2026-11-22 preview.
USE [saloonshams];
GO
SET NOCOUNT ON;
IF DB_NAME() <> N'saloonshams'
    THROW 52840, 'Wrong DB; run only on saloonshams.', 1;

DECLARE @Expected TABLE
(
  historical_service_id bigint NOT NULL PRIMARY KEY,
  current_service_id bigint NOT NULL,
  original_branch_price decimal(18,4) NOT NULL
);
INSERT @Expected(historical_service_id,current_service_id,original_branch_price)
VALUES
(69,1,2.0000),(71,3,1.5000),(73,5,1.0000),(74,6,3.0000),
(75,7,1.0000),(76,8,1.0000),(77,10,2.5000),(89,19,1.5000),
(94,22,2.0000),(97,30,1.0000),(92,58,2.0000);

SELECT
  DB_NAME() AS database_name,
  (SELECT COUNT(*) FROM @Expected) AS expected_mappings,
  (SELECT COUNT(*) FROM dbo.service_report_aliases a
   JOIN @Expected e ON e.historical_service_id=a.HistoricalServiceId
    AND e.current_service_id=a.CurrentServiceId
   WHERE a.SalonId=1 AND a.BranchId=4) AS verified_report_aliases,
  (SELECT COUNT(*) FROM dbo.services s
   JOIN @Expected e ON e.historical_service_id=s.id
   WHERE s.salon_id=1 AND s.is_active=1 AND s.deleted_at_utc IS NULL)
     AS old_services_still_active,
  (SELECT COUNT(*) FROM dbo.employee_skills sk
   JOIN @Expected e ON e.historical_service_id=sk.service_id
   WHERE sk.salon_id=1 AND sk.deleted_at_utc IS NULL) AS old_skills_not_moved,
  (SELECT COUNT(*) FROM dbo.branch_service_availability a
   JOIN @Expected e ON e.current_service_id=a.service_id
   WHERE a.salon_id=1 AND a.branch_id=4 AND a.is_active=1 AND a.deleted_at_utc IS NULL)
     AS active_new_branch_assignments;

SELECT
    e.historical_service_id,
    e.current_service_id,
    e.original_branch_price,
    COALESCE(p.price, s.price) AS effective_branch_4_price,
    CASE
      WHEN ra.HistoricalServiceId IS NULL THEN 'MISSING_REPORT_ALIAS'
      WHEN a.id IS NULL THEN 'MISSING_BRANCH_ASSIGNMENT'
      WHEN s.id IS NULL THEN 'MISSING_CANONICAL_SERVICE'
      WHEN COALESCE(p.price,s.price) <> e.original_branch_price THEN 'PRICE_MISMATCH'
      ELSE 'OK'
    END AS verification_status
FROM @Expected e
LEFT JOIN dbo.services s ON s.salon_id=1 AND s.id=e.current_service_id
    AND s.is_active=1 AND s.deleted_at_utc IS NULL
LEFT JOIN dbo.branch_service_availability a ON a.salon_id=1 AND a.branch_id=4
    AND a.service_id=e.current_service_id
    AND a.is_active=1 AND a.deleted_at_utc IS NULL
LEFT JOIN dbo.service_report_aliases ra ON ra.SalonId=1 AND ra.BranchId=4
    AND ra.HistoricalServiceId=e.historical_service_id
    AND ra.CurrentServiceId=e.current_service_id
OUTER APPLY (
    SELECT TOP (1) bp.price
    FROM dbo.branch_service_price_overrides bp
    WHERE bp.salon_id=1 AND bp.branch_id=4 AND bp.service_id=e.current_service_id
      AND bp.is_active=1 AND bp.deleted_at_utc IS NULL
      AND bp.effective_from <= CONVERT(date,DATEADD(hour,3,SYSUTCDATETIME()))
      AND (bp.effective_to IS NULL OR bp.effective_to >= CONVERT(date,DATEADD(hour,3,SYSUTCDATETIME())))
    ORDER BY bp.effective_from DESC
) p
ORDER BY e.current_service_id;
