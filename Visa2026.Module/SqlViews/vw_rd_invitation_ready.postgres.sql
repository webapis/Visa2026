-- Report Dashboard: Active Invitation (P)/(V) — PostgreSQL.
-- Population: issued invitation lines that are unused, not yet expired,
-- not cancelled (PROCESS_ISSUED) or changed (Change family after a result invitation exists),
-- including duplicate invitation lines for the same person + invitation number,
-- and linked to an Application Profile Instance.
-- One row per person on the invitation.
DROP VIEW IF EXISTS vw_rd_invitation_ready;
CREATE VIEW vw_rd_invitation_ready AS
SELECT
    ii."ID"                                                                 AS "ID",
    p."ID"                                                                  AS "PersonOid",
    inv."ID"                                                                AS "InvitationOid",
    CONCAT_WS(' ',
        NULLIF(BTRIM(p."FirstName"), ''),
        NULLIF(BTRIM(p."MiddleName"), ''),
        NULLIF(BTRIM(p."LastName"), '')
    )                                                                       AS "PersonName",
    COALESCE(
        NULLIF(BTRIM(apc."NameTm"), ''),
        NULLIF(BTRIM(pc."NameTm"), ''),
        NULLIF(BTRIM(spc."NameTm"), ''),
        '(No project)'
    )                                                                       AS "ProjectName",
    COALESCE(apc."NameTm", pc."NameTm", spc."NameTm", '')                   AS "ProjectNameRaw",
    COALESCE(apc."NameTm", pc."NameTm", spc."NameTm", '')                   AS "ProjectNameTm",
    p."PersonRole"                                                          AS "PersonRoleCode",
    CASE
        WHEN p."PersonRole" = 1 THEN CONCAT_WS(' · ',
            NULLIF(BTRIM(CONCAT_WS(' ',
                NULLIF(BTRIM(sp."FirstName"), ''),
                NULLIF(BTRIM(sp."MiddleName"), ''),
                NULLIF(BTRIM(sp."LastName"), '')
            )), ''),
            NULLIF(COALESCE(NULLIF(BTRIM(visa_pos."NameTm"), ''), NULLIF(BTRIM(visa_pos."Name"), ''), ''), ''),
            NULLIF(COALESCE(NULLIF(BTRIM(rel."NameTm"), ''), NULLIF(BTRIM(rel."Name"), ''), ''), '')
        )
        ELSE COALESCE(NULLIF(BTRIM(visa_pos."NameTm"), ''), NULLIF(BTRIM(visa_pos."Name"), ''), '')
    END                                                                     AS "PositionLabel",
    COALESCE(dept."Name", '')                                               AS "DepartmentLabel",
    COALESCE(
        NULLIF(BTRIM(sub."NameTm"), ''),
        NULLIF(BTRIM(sub."Name"), ''),
        ''
    )                                                                       AS "SubcontractorLabel",
    COALESCE(
        NULLIF(BTRIM(a."FullApplicationNumber"), ''),
        NULLIF(BTRIM(a."ApplicationNumber"), ''),
        ''
    )                                                                       AS "ApplicationNumber",
    CASE
        WHEN a."ApplicationDate" IS NOT NULL AND (a."ApplicationDate")::date > DATE '1900-01-01'
            THEN a."ApplicationDate"
        ELSE NULL
    END                                                                     AS "ApplicationDate",
    COALESCE(NULLIF(BTRIM(inv."InvitationNumber"), ''), '')                 AS "InvitationNumber",
    CASE WHEN (inv."ExpirationDate")::date > DATE '1900-01-01' THEN inv."ExpirationDate" ELSE NULL END AS "ExpirationDate",
    CASE WHEN (inv."StartDate")::date > DATE '1900-01-01' THEN inv."StartDate" ELSE NULL END AS "IssuedDate",
    COALESCE(
        NULLIF(BTRIM(vp."NameTm"), ''),
        NULLIF(BTRIM(vp."Name"), ''),
        '(No period)'
    )                                                                       AS "VisaPeriodLabel",
    COALESCE(
        NULLIF(BTRIM(vc."NameTm"), ''),
        NULLIF(BTRIM(vc."Name"), ''),
        '(No category)'
    )                                                                       AS "VisaCategoryLabel",
    COALESCE(
        NULLIF(BTRIM(vt."NameTm"), ''),
        NULLIF(BTRIM(vt."Name"), ''),
        '(No type)'
    )                                                                       AS "VisaTypeLabel",
    CONCAT_WS(' · ',
        COALESCE(NULLIF(BTRIM(vp."NameTm"), ''), NULLIF(BTRIM(vp."Name"), ''), '(No period)'),
        COALESCE(NULLIF(BTRIM(vc."NameTm"), ''), NULLIF(BTRIM(vc."Name"), ''), '(No category)'),
        COALESCE(NULLIF(BTRIM(vt."NameTm"), ''), NULLIF(BTRIM(vt."Name"), ''), '(No type)')
    )                                                                       AS "PeriodCategoryTypeLabel",
    COALESCE(mig_issued."Date", mig_started."Date")                         AS "MigrationDate",
    COALESCE(mig_issued."ProcessNumber", mig_started."ProcessNumber", '')   AS "MigrationResultNumber",
    CASE
        WHEN COALESCE(mig_issued."Date", mig_started."Date") IS NULL THEN ''
        ELSE to_char(COALESCE(mig_issued."Date", mig_started."Date"), 'DD.MM.YYYY')
            || CASE
                WHEN COALESCE(mig_issued."ProcessNumber", mig_started."ProcessNumber", '') = '' THEN ''
                ELSE chr(10) || '№ ' || COALESCE(mig_issued."ProcessNumber", mig_started."ProcessNumber")
            END
    END                                                                     AS "MigrationLabel",
    COALESCE(apf."ChangeInvitations", FALSE)                                AS "ValidityExtended",
    ministries."Approval1Date"                                              AS "Approval1Date",
    ministries."Approval1Number"                                            AS "Approval1Number",
    ministries."Approval1Ministry"                                          AS "Approval1Ministry",
    ministries."Approval2Date"                                              AS "Approval2Date",
    ministries."Approval2Number"                                            AS "Approval2Number",
    ministries."Approval2Ministry"                                          AS "Approval2Ministry",
    ministries."Approval3Date"                                              AS "Approval3Date",
    ministries."Approval3Number"                                            AS "Approval3Number",
    ministries."Approval3Ministry"                                          AS "Approval3Ministry",
    COALESCE(
        NULLIF(BTRIM(apc."NameTm"), ''),
        NULLIF(BTRIM(pc."NameTm"), ''),
        NULLIF(BTRIM(spc."NameTm"), ''),
        '(No project)'
    )                                                                       AS "StatusLabel",
    'st-cat-1'                                                              AS "StatusCssClass",
    COALESCE(p."IsArchived", FALSE)                                         AS "IsArchived"
FROM "InvitationItems" ii
INNER JOIN "Invitations" inv
    ON inv."ID" = ii."InvitationID" AND COALESCE(inv."GCRecord", 0) = 0
INNER JOIN "People" p
    ON p."ID" = ii."PersonID" AND COALESCE(p."GCRecord", 0) = 0
LEFT JOIN "VisaPeriods" vp
    ON vp."ID" = inv."VisaPeriodID" AND COALESCE(vp."GCRecord", 0) = 0
LEFT JOIN "VisaCategories" vc
    ON vc."ID" = inv."VisaCategoryID" AND COALESCE(vc."GCRecord", 0) = 0
INNER JOIN "ApplicationProfileInstances" a
    ON a."ID" = inv."ApplicationProfileInstanceID" AND COALESCE(a."GCRecord", 0) = 0
LEFT JOIN "ApplicationProfiles" apf
    ON apf."ID" = a."ApplicationProfileID" AND COALESCE(apf."GCRecord", 0) = 0
LEFT JOIN "VisaTypes" vt
    ON vt."ID" = a."VisaTypeID" AND COALESCE(vt."GCRecord", 0) = 0
LEFT JOIN "ProjectContracts" apc
    ON apc."ID" = a."ProjectContractID" AND COALESCE(apc."GCRecord", 0) = 0
LEFT JOIN "ProjectContracts" pc
    ON pc."ID" = p."ProjectContractID" AND COALESCE(pc."GCRecord", 0) = 0
LEFT JOIN "People" sp
    ON sp."ID" = p."SponsoringEmployeeID" AND COALESCE(sp."GCRecord", 0) = 0
LEFT JOIN "ProjectContracts" spc
    ON spc."ID" = sp."ProjectContractID" AND COALESCE(spc."GCRecord", 0) = 0
LEFT JOIN "Subcontractors" sub
    ON sub."ID" = p."SubcontractorID" AND COALESCE(sub."GCRecord", 0) = 0
LEFT JOIN LATERAL (
    SELECT eph."PositionID"
    FROM "EmployeePositionHistories" eph
    WHERE eph."PersonID" = CASE
            WHEN p."PersonRole" = 1 AND sp."ID" IS NOT NULL THEN sp."ID"
            ELSE p."ID"
        END
      AND COALESCE(eph."GCRecord", 0) = 0
    ORDER BY
        CASE
            WHEN eph."EndDate" IS NULL OR (eph."EndDate")::date >= CURRENT_DATE THEN 0
            ELSE 1
        END,
        eph."StartDate" DESC NULLS LAST,
        eph."ID" DESC
    LIMIT 1
) cur_pos ON TRUE
LEFT JOIN "Positions" visa_pos
    ON visa_pos."ID" = cur_pos."PositionID" AND COALESCE(visa_pos."GCRecord", 0) = 0
LEFT JOIN "Relationships" rel
    ON rel."ID" = p."RelationshipID" AND COALESCE(rel."GCRecord", 0) = 0
LEFT JOIN LATERAL (
    SELECT COALESCE(NULLIF(BTRIM(dep."NameTm"), ''), NULLIF(BTRIM(dep."Name"), ''), '') AS "Name"
    FROM "People" dept_person
    LEFT JOIN "People" dept_sponsor
        ON dept_sponsor."ID" = dept_person."SponsoringEmployeeID"
       AND COALESCE(dept_sponsor."GCRecord", 0) = 0
    INNER JOIN "EmployeePositionHistories" dept_eph
        ON dept_eph."PersonID" = CASE
            WHEN dept_person."PersonRole" = 1 AND dept_sponsor."ID" IS NOT NULL THEN dept_sponsor."ID"
            ELSE dept_person."ID"
        END
       AND COALESCE(dept_eph."GCRecord", 0) = 0
    LEFT JOIN "Departments" dep
        ON dep."ID" = dept_eph."DepartmentID"
       AND COALESCE(dep."GCRecord", 0) = 0
    WHERE dept_person."ID" = p."ID"
    ORDER BY
        CASE
            WHEN dept_eph."EndDate" IS NULL OR (dept_eph."EndDate")::date >= CURRENT_DATE THEN 0
            ELSE 1
        END,
        dept_eph."StartDate" DESC NULLS LAST,
        dept_eph."ID" DESC
    LIMIT 1
) dept ON TRUE
LEFT JOIN LATERAL (
    SELECT pr."Date" AS "Date", NULLIF(BTRIM(pr."ProcessNumber"), '') AS "ProcessNumber"
    FROM "ApplicationProfileInstanceProgresses" pr
    INNER JOIN "ApplicationStates" st
        ON st."ID" = pr."StateID" AND COALESCE(st."GCRecord", 0) = 0
    WHERE a."ID" IS NOT NULL
      AND pr."ApplicationProfileInstanceID" = a."ID"
      AND COALESCE(pr."GCRecord", 0) = 0
      AND BTRIM(COALESCE(st."Code", '')) = 'PROCESS_ISSUED'
    ORDER BY pr."Date" DESC NULLS LAST, pr."ID" DESC
    LIMIT 1
) mig_issued ON TRUE
LEFT JOIN LATERAL (
    SELECT pr."Date" AS "Date", NULLIF(BTRIM(pr."ProcessNumber"), '') AS "ProcessNumber"
    FROM "ApplicationProfileInstanceProgresses" pr
    INNER JOIN "ApplicationStates" st
        ON st."ID" = pr."StateID" AND COALESCE(st."GCRecord", 0) = 0
    WHERE a."ID" IS NOT NULL
      AND pr."ApplicationProfileInstanceID" = a."ID"
      AND COALESCE(pr."GCRecord", 0) = 0
      AND BTRIM(COALESCE(st."Code", '')) = 'PROCESS_STARTED'
    ORDER BY pr."Date" DESC NULLS LAST, pr."ID" DESC
    LIMIT 1
) mig_started ON TRUE
LEFT JOIN LATERAL (
    SELECT
        MAX(dec.d) FILTER (WHERE legs.seq = 1) AS "Approval1Date",
        MAX(dec.n) FILTER (WHERE legs.seq = 1) AS "Approval1Number",
        MAX(legs.name) FILTER (WHERE legs.seq = 1) AS "Approval1Ministry",
        MAX(dec.d) FILTER (WHERE legs.seq = 2) AS "Approval2Date",
        MAX(dec.n) FILTER (WHERE legs.seq = 2) AS "Approval2Number",
        MAX(legs.name) FILTER (WHERE legs.seq = 2) AS "Approval2Ministry",
        MAX(dec.d) FILTER (WHERE legs.seq = 3) AS "Approval3Date",
        MAX(dec.n) FILTER (WHERE legs.seq = 3) AS "Approval3Number",
        MAX(legs.name) FILTER (WHERE legs.seq = 3) AS "Approval3Ministry"
    FROM (
        SELECT snap."Sequence" AS seq, BTRIM(snap."MinistryShortName") AS name
        FROM "ApplicationProfileInstanceApprovalLegSnapshots" snap
        WHERE a."ID" IS NOT NULL
          AND snap."ApplicationProfileInstanceId" = a."ID"
          AND COALESCE(snap."GCRecord", 0) = 0
        UNION ALL
        SELECT leg."Sequence", BTRIM(m."ShortNameTm")
        FROM "ApprovalLegProfileMinistryLegs" leg
        INNER JOIN "ApprovingMinistries" m
            ON m."ID" = leg."ApprovingMinistryId" AND COALESCE(m."GCRecord", 0) = 0
        WHERE a."ApprovalLegProfileID" IS NOT NULL
          AND leg."ApprovalLegProfileId" = a."ApprovalLegProfileID"
          AND COALESCE(leg."GCRecord", 0) = 0
          AND NOT EXISTS (
              SELECT 1
              FROM "ApplicationProfileInstanceApprovalLegSnapshots" snap2
              WHERE snap2."ApplicationProfileInstanceId" = a."ID"
                AND COALESCE(snap2."GCRecord", 0) = 0
          )
    ) legs
    LEFT JOIN LATERAL (
        SELECT pr."Date" AS d,
               COALESCE(
                   NULLIF(BTRIM(pr."ResultNumber"), ''),
                   CASE
                       WHEN position(':' IN COALESCE(pr."Description", '')) > 0
                            AND BTRIM(substring(pr."Description" FROM position(':' IN pr."Description") + 1)) ~ '[0-9]'
                       THEN BTRIM(substring(pr."Description" FROM position(':' IN pr."Description") + 1))
                       ELSE NULL
                   END
               ) AS n
        FROM "ApplicationProfileInstanceProgresses" pr
        INNER JOIN "ApplicationStates" st
            ON st."ID" = pr."StateID" AND COALESCE(st."GCRecord", 0) = 0
        WHERE a."ID" IS NOT NULL
          AND pr."ApplicationProfileInstanceID" = a."ID"
          AND COALESCE(pr."GCRecord", 0) = 0
          AND legs.seq BETWEEN 1 AND 5
          AND BTRIM(COALESCE(st."Code", '')) IN (
              legs.seq::text || '_REVIEW_APPROVED',
              legs.seq::text || '_REVIEW_REJECTED')
        ORDER BY pr."Date" DESC NULLS LAST, pr."ID" DESC
        LIMIT 1
    ) dec ON TRUE
) ministries ON TRUE
WHERE COALESCE(ii."GCRecord", 0) = 0
  AND inv."ApplicationProfileInstanceID" IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM "Visas" vis
      WHERE vis."IssuingInvitationItemID" = ii."ID"
        AND COALESCE(vis."GCRecord", 0) = 0)
  AND NOT EXISTS (
      SELECT 1
      FROM "InvitationItems" ii_closed
      INNER JOIN "Invitations" inv_closed
          ON inv_closed."ID" = ii_closed."InvitationID"
         AND COALESCE(inv_closed."GCRecord", 0) = 0
      INNER JOIN "ApplicationProfileInstanceInvitationItems" j
          ON j."InvitationItemId" = ii_closed."ID"
      INNER JOIN "ApplicationProfileInstances" api ON api."ID" = j."ApplicationProfileInstanceId"
      INNER JOIN "ApplicationProfiles" ap ON ap."ID" = api."ApplicationProfileID"
      WHERE COALESCE(ii_closed."GCRecord", 0) = 0
        AND COALESCE(api."GCRecord", 0) = 0
        AND COALESCE(ap."GCRecord", 0) = 0
        AND ii_closed."PersonID" = ii."PersonID"
        AND (
            ii_closed."ID" = ii."ID"
            OR (
                BTRIM(COALESCE(inv."InvitationNumber", '')) <> ''
                AND BTRIM(COALESCE(inv_closed."InvitationNumber", ''))
                    = BTRIM(COALESCE(inv."InvitationNumber", ''))
            )
        )
        AND (
            (ap."ActionFamily" = 1
             AND BTRIM(COALESCE(api."LatestPrimaryStateCode", '')) = 'PROCESS_ISSUED')
            OR (ap."ActionFamily" = 4
                AND EXISTS (
                    SELECT 1
                    FROM "Invitations" inv_result
                    WHERE inv_result."ApplicationProfileInstanceID" = api."ID"
                      AND COALESCE(inv_result."GCRecord", 0) = 0))
        ))
  AND ii."PersonID" IS NOT NULL
  AND inv."ExpirationDate" IS NOT NULL
  AND (inv."ExpirationDate")::date >= CURRENT_DATE;
