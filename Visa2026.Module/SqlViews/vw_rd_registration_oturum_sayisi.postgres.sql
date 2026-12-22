-- Report Dashboard: Oturum sayısı — PostgreSQL.
-- Employees with active work permit and active valid visa (one person once).
-- Rows = Person Intake Taslama Belgisi. Columns = region + kamp / adres from Person Address 1 text.
-- Kamp when Address 1 contains UÝJ / UYJ. Blank Address 1 is not counted.
DROP VIEW IF EXISTS vw_rd_registration_oturum_sayisi;
CREATE VIEW vw_rd_registration_oturum_sayisi AS
WITH people AS (
    SELECT
        a."PersonOid",
        COALESCE(NULLIF(BTRIM(pc."NameTm"), ''), '') AS "DepartmentLabel",
        CASE
            WHEN COALESCE(p."Address1Text", '') ILIKE '%Balkan%' THEN 'BN'
            WHEN COALESCE(p."Address1Text", '') ILIKE '%Aşgabat%'
              OR COALESCE(p."Address1Text", '') ILIKE '%Asgabat%'
              OR COALESCE(p."Address1Text", '') ILIKE '%Ashgabat%' THEN 'AS'
            WHEN COALESCE(p."Address1Text", '') ILIKE '%Ahal%' THEN 'AH'
            WHEN COALESCE(p."Address1Text", '') ILIKE '%Lebap%' THEN 'LB'
            WHEN COALESCE(p."Address1Text", '') ILIKE '%Mary%' THEN 'MR'
            ELSE NULL
        END AS "RegionCode",
        (BTRIM(COALESCE(p."Address1Text", '')) ~* 'U[ÝY]J') AS "IsKamp"
    FROM vw_rd_work_permit_active a
    INNER JOIN "People" p
        ON p."ID" = a."PersonOid" AND COALESCE(p."GCRecord", 0) = 0
    LEFT JOIN "ProjectContracts" pc
        ON pc."ID" = p."ProjectContractID" AND COALESCE(pc."GCRecord", 0) = 0
    INNER JOIN vw_rd_visa_active_by_project v
        ON v."PersonOid" = a."PersonOid"
       AND COALESCE(v."IsOneLastValidPerPerson", FALSE) = TRUE
       AND COALESCE(v."IsArchived", FALSE) = FALSE
    WHERE COALESCE(a."PersonRoleCode", 0) = 0
      AND COALESCE(a."IsArchived", FALSE) = FALSE
),
counted AS (
    SELECT
        p."DepartmentLabel",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'BN' AND p."IsKamp")::int AS "BalkanKampCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'BN' AND NOT p."IsKamp")::int AS "BalkanAdresCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'AS')::int AS "AsgabatCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'AS' AND p."IsKamp")::int AS "AsgabatKampCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'AS' AND NOT p."IsKamp")::int AS "AsgabatAdresCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'AH')::int AS "AhalCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'AH' AND p."IsKamp")::int AS "AhalKampCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'AH' AND NOT p."IsKamp")::int AS "AhalAdresCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'LB')::int AS "LebapCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'LB' AND p."IsKamp")::int AS "LebapKampCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'LB' AND NOT p."IsKamp")::int AS "LebapAdresCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'MR' AND NOT p."IsKamp")::int AS "MaryAdresCount",
        COUNT(*) FILTER (WHERE p."RegionCode" = 'MR' AND p."IsKamp")::int AS "MaryKampCount"
    FROM people p
    WHERE p."RegionCode" IS NOT NULL
    GROUP BY p."DepartmentLabel"
)
SELECT
    md5(c."DepartmentLabel")::uuid AS "ID",
    c."DepartmentLabel" AS "DepartmentLabel",
    c."BalkanKampCount",
    c."BalkanAdresCount",
    c."AsgabatCount",
    c."AsgabatKampCount",
    c."AsgabatAdresCount",
    c."AhalCount",
    c."AhalKampCount",
    c."AhalAdresCount",
    c."LebapCount",
    c."LebapKampCount",
    c."LebapAdresCount",
    c."MaryAdresCount",
    c."MaryKampCount",
    (c."BalkanKampCount" + c."BalkanAdresCount" + c."AsgabatCount" + c."AhalCount"
        + c."LebapCount" + c."MaryAdresCount" + c."MaryKampCount")::int AS "TotalCount",
    c."DepartmentLabel" AS "ProjectName",
    c."DepartmentLabel" AS "ProjectNameRaw",
    c."DepartmentLabel" AS "ProjectNameTm",
    0 AS "PersonRoleCode",
    c."DepartmentLabel" AS "StatusLabel",
    'st-cat-1' AS "StatusCssClass",
    FALSE AS "IsArchived"
FROM counted c;