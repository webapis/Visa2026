-- Report Dashboard: Personel sayi — PostgreSQL.
-- One row per Person Intake Taslama Belgisi. Employees only, one person even with several work permits.
-- Aktiv = active work permit and active valid visa (one last per person).
-- Aktiv olmayan = active work permit and no active valid visa.
DROP VIEW IF EXISTS vw_rd_registration_oturum_sayisi;
DROP VIEW IF EXISTS vw_rd_work_permit_personel_sayi;
CREATE VIEW vw_rd_work_permit_personel_sayi AS
WITH people AS (
    SELECT
        a."PersonOid",
        COALESCE(NULLIF(BTRIM(pc."NameTm"), ''), '') AS "DepartmentLabel",
        EXISTS (
            SELECT 1
            FROM vw_rd_visa_active_by_project v
            WHERE v."PersonOid" = a."PersonOid"
              AND COALESCE(v."IsOneLastValidPerPerson", FALSE) = TRUE
              AND COALESCE(v."IsArchived", FALSE) = FALSE
        ) AS "HasActiveVisa"
    FROM vw_rd_work_permit_active a
    INNER JOIN "People" p
        ON p."ID" = a."PersonOid" AND COALESCE(p."GCRecord", 0) = 0
    LEFT JOIN "ProjectContracts" pc
        ON pc."ID" = p."ProjectContractID" AND COALESCE(pc."GCRecord", 0) = 0
    WHERE COALESCE(a."PersonRoleCode", 0) = 0
      AND COALESCE(a."IsArchived", FALSE) = FALSE
)
SELECT
    md5(p."DepartmentLabel")::uuid                                          AS "ID",
    p."DepartmentLabel"                                                     AS "DepartmentLabel",
    COUNT(*) FILTER (WHERE p."HasActiveVisa")::int                          AS "ActiveCount",
    COUNT(*) FILTER (WHERE NOT p."HasActiveVisa")::int                      AS "InactiveCount",
    p."DepartmentLabel"                                                     AS "ProjectName",
    p."DepartmentLabel"                                                     AS "ProjectNameRaw",
    p."DepartmentLabel"                                                     AS "ProjectNameTm",
    0                                                                       AS "PersonRoleCode",
    p."DepartmentLabel"                                                     AS "StatusLabel",
    'st-cat-1'                                                              AS "StatusCssClass",
    FALSE                                                                   AS "IsArchived"
FROM people p
GROUP BY p."DepartmentLabel";