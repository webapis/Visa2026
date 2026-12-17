-- Visa On Extension (P): unfinished extension apps; StatusLabel = Project · State.
-- Drop a person once they have a result work permit on this case (even if the case
-- is still PROCESS_STARTED). Also drop Seretmezlik-excluded people (same rule as
-- Result / WP+visa chips: reverse-linked Seretmezlik roster + legacy exclusion letters).
-- uzatımlar reads this population.
DROP VIEW IF EXISTS vw_rd_visa_uzatilanlar;
DROP VIEW IF EXISTS vw_rd_visa_on_extension;
CREATE VIEW vw_rd_visa_on_extension AS
SELECT
    b."ID",
    b."ApplicationProfileInstanceOid",
    b."PersonOid",
    b."ExpiringVisaID",
    b."PassportID",
    b."PassportNumber",
    b."CurrentStateID",
    b."PersonName",
    b."ProjectName",
    b."ProjectNameRaw",
    b."ProjectNameTm",
    b."PersonRoleCode",
    b."ApplicationNumber",
    b."ApplicationDate",
    b."StatusDate",
    b."ProgressStateCode",
    b."ProgressStateLabel",
    b."ProgressStateCssClass",
    b."DaysRemainingOnVisa",
    CONCAT(
        COALESCE(NULLIF(BTRIM(b."ProjectName"), ''), '(No project)'),
        ' · ',
        COALESCE(NULLIF(BTRIM(b."ProgressStateLabel"), ''), 'Being Prepared')
    ) AS "StatusLabel",
    b."IsArchived"
FROM vw_rd_visa_app_progress b
WHERE (
        b."ProgressStateCode" IS NULL
        OR BTRIM(b."ProgressStateCode") = ''
        OR (
            b."ProgressStateCode" NOT IN ('PROCESS_ISSUED', 'PROCESS_CANCELLED', 'PROCESS_REJECTED')
            AND RIGHT(BTRIM(b."ProgressStateCode"), 16) <> '_REVIEW_REJECTED'
          )
      )
  AND NOT EXISTS (
        SELECT 1
        FROM "WorkPermits" wp
        INNER JOIN "WorkPermitItems" wpi
            ON wpi."WorkPermitID" = wp."ID"
           AND COALESCE(wpi."GCRecord", 0) = 0
           AND wpi."PersonID" = b."PersonOid"
        WHERE wp."ApplicationProfileInstanceID" = b."ApplicationProfileInstanceOid"
          AND COALESCE(wp."GCRecord", 0) = 0)
  AND NOT EXISTS (
        SELECT 1
        FROM "ApplicationProfileInstances" seret
        INNER JOIN "ApplicationProfileInstancePeople" roster
            ON roster."ApplicationProfileInstanceId" = seret."ID"
           AND roster."PersonId" = b."PersonOid"
        WHERE seret."TargetApplicationProfileInstanceId" = b."ApplicationProfileInstanceOid"
          AND COALESCE(seret."GCRecord", 0) = 0)
  AND NOT EXISTS (
        SELECT 1
        FROM "ApplicationProfileInstanceExclusions" excl
        INNER JOIN "ApplicationProfileInstanceExclusionPeople" ep
            ON ep."ExclusionId" = excl."ID"
           AND COALESCE(ep."GCRecord", 0) = 0
           AND ep."PersonId" = b."PersonOid"
        WHERE excl."ApplicationProfileInstanceId" = b."ApplicationProfileInstanceOid"
          AND COALESCE(excl."GCRecord", 0) = 0);
