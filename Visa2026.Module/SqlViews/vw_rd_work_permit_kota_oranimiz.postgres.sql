-- Report Dashboard: kota oranımız — PostgreSQL.
-- One summary row. Foreign = distinct Employees on vw_rd_work_permit_active.
-- InProcess = distinct Employees on Invitation "işlemde olanlar uzun dönem"
-- (vw_rd_invitation_in_process where IsShortVisaPeriod = false). Not FM.
DROP VIEW IF EXISTS vw_rd_work_permit_kota_oranimiz;
CREATE VIEW vw_rd_work_permit_kota_oranimiz AS
SELECT
    'a1000000-0000-4000-8000-000000000001'::uuid AS "ID",
    CURRENT_DATE                                 AS "ReportDate",
    (
        SELECT COUNT(*)::int
        FROM vw_rd_work_permit_active a
        WHERE COALESCE(a."PersonRoleCode", 0) = 0
          AND COALESCE(a."IsArchived", FALSE) = FALSE
    )                                            AS "ForeignPersonnelCount",
    (
        SELECT COUNT(*)::int
        FROM (
            SELECT DISTINCT i."PersonOid"
            FROM vw_rd_invitation_in_process i
            WHERE COALESCE(i."PersonRoleCode", 0) = 0
              AND COALESCE(i."IsShortVisaPeriod", FALSE) = FALSE
        ) uzun_donem_employees
    )                                            AS "InProcessCount";
