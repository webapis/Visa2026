-- Report Dashboard: çalışma izni listesi — PostgreSQL.
-- Same people as A. Maglumat. PROJECT is Person Intake Taslama Belgisi. Firması is the subcontractor.
-- Mesleki Görevleri is the visa-report position already on the active view.
-- Mevcut Adresi is Person Address 1 (Address1Text); blank Address 1 stays empty.
DROP VIEW IF EXISTS vw_rd_work_permit_calisma_izni_listesi;
CREATE VIEW vw_rd_work_permit_calisma_izni_listesi AS
SELECT
    a."ID"                                                                  AS "ID",
    a."PersonOid"                                                           AS "PersonOid",
    a."VisaOid"                                                             AS "VisaOid",
    a."PersonName"                                                          AS "PersonName",
    a."DateOfBirth"                                                         AS "DateOfBirth",
    a."PassportNumber"                                                      AS "PassportNumber",
    a."PassportExpirationDate"                                              AS "PassportExpirationDate",
    a."PositionLabel"                                                       AS "PositionLabel",
    COALESCE(NULLIF(BTRIM(pc."NameTm"), ''), '')                            AS "DepartmentLabel",
    COALESCE(
        NULLIF(BTRIM(sub."NameTm"), ''),
        NULLIF(BTRIM(sub."Name"), ''),
        ''
    )                                                                       AS "SubcontractorLabel",
    a."ExpirationDate"                                                      AS "WorkPermitEndDate",
    a."VisaNumber"                                                          AS "VisaNumber",
    a."VisaEndDate"                                                         AS "VisaEndDate",
    ''                                                                      AS "AddressRegionTm",
    ''                                                                      AS "AddressCityTm",
    COALESCE(NULLIF(BTRIM(p."Address1Text"), ''), '')                       AS "AddressStreet",
    a."ProjectName"                                                         AS "ProjectName",
    a."ProjectNameRaw"                                                      AS "ProjectNameRaw",
    a."ProjectNameTm"                                                       AS "ProjectNameTm",
    a."PersonRoleCode"                                                      AS "PersonRoleCode",
    a."StatusLabel"                                                         AS "StatusLabel",
    a."StatusCssClass"                                                      AS "StatusCssClass",
    a."IsArchived"                                                          AS "IsArchived"
FROM vw_rd_work_permit_active a
INNER JOIN "People" p
    ON p."ID" = a."PersonOid" AND COALESCE(p."GCRecord", 0) = 0
LEFT JOIN "ProjectContracts" pc
    ON pc."ID" = p."ProjectContractID" AND COALESCE(pc."GCRecord", 0) = 0
LEFT JOIN "Subcontractors" sub
    ON sub."ID" = p."SubcontractorID" AND COALESCE(sub."GCRecord", 0) = 0;
