using System;
using System.Text.RegularExpressions;
using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Host-start heal for Report Dashboard PostgreSQL views when ModuleUpdater is skipped
/// (ModuleInfo already current). Recreates missing base views (sentinel column) and
/// missing wrapper views (relation existence). Also heals visa app-progress when
/// ProgressStateCode still ignores ApplicationProfileInstance.LatestPrimaryStateCode
/// (terminal drift), when PassportNumber is missing from Visa dashboard views, and
/// when live views still expose ApplicationOid after the profile-instance cutover.
/// </summary>
public static class ReportDashboardPostgresViewsHealSql
{
    /// <summary>Base views: heal when sentinel column is missing (schema drift).</summary>
    private static readonly (string ViewName, string SentinelColumn, string ResourceLeaf)[] BaseViews =
    {
        ("vw_rd_visa_by_period", "PassportNumber", "vw_rd_visa_by_period.postgres.sql"),
        ("vw_rd_visa_by_category", "CategoryLabel", "vw_rd_visa_by_category.postgres.sql"),
        ("vw_rd_visa_by_type", "TypeLabel", "vw_rd_visa_by_type.postgres.sql"),
        ("vw_rd_visa_app_progress", "PassportNumber", "vw_rd_visa_app_progress.postgres.sql"),
        ("vw_rd_visa_extension_required", "PassportNumber", "vw_rd_visa_extension_required.postgres.sql"),
        ("vw_rd_visa_by_days_remaining", "PassportNumber", "vw_rd_visa_by_days_remaining.postgres.sql"),
    };

    /// <summary>Wrappers: heal when the public view is missing entirely or lacks PassportNumber.</summary>
    private static readonly (string ViewName, string ResourceLeaf)[] WrapperViews =
    {
        ("vw_rd_visa_active_by_project", "vw_rd_visa_active_by_project.postgres.sql"),
        ("vw_rd_visa_aktiv_personeller", "vw_rd_visa_aktiv_personeller.postgres.sql"),
        ("vw_rd_visa_active_by_period_category_type", "vw_rd_visa_active_by_period_category_type.postgres.sql"),
        ("vw_rd_visa_on_extension", "vw_rd_visa_on_extension.postgres.sql"),
        ("vw_rd_visa_uzatilanlar", "vw_rd_visa_uzatilanlar.postgres.sql"),
        ("vw_rd_visa_on_extension_by_period_category_type", "vw_rd_visa_on_extension_by_period_category_type.postgres.sql"),
        ("vw_rd_visa_extension_result", "vw_rd_visa_extension_result.postgres.sql"),
        ("vw_rd_visa_extension_result_by_period_category_type", "vw_rd_visa_extension_result_by_period_category_type.postgres.sql"),
    };

    /// <summary>Standalone dashboard views (no PassportNumber): heal when the relation is missing.
    /// Order: bases before wrappers; invitation on-process (P) before its (V) wrapper.</summary>
    private static readonly (string ViewName, string ResourceLeaf)[] StandaloneViews =
    {
        ("vw_rd_application_via_ministry_invitation_on_process",
            "vw_rd_application_via_ministry_invitation_on_process.postgres.sql"),
        ("vw_rd_application_via_ministry_invitation_on_process_by_period_category_type",
            "vw_rd_application_via_ministry_invitation_on_process_by_period_category_type.postgres.sql"),
        ("vw_rd_application_via_ministry_invitation_completed_base",
            "vw_rd_application_via_ministry_invitation_completed_base.postgres.sql"),
        ("vw_rd_application_via_ministry_invitation_completed",
            "vw_rd_application_via_ministry_invitation_completed.postgres.sql"),
        ("vw_rd_application_via_ministry_invitation_completed_by_period_category_type",
            "vw_rd_application_via_ministry_invitation_completed_by_period_category_type.postgres.sql"),
        ("vw_rd_application_via_ministry_visa_extension_on_process_base",
            "vw_rd_application_via_ministry_visa_extension_on_process_base.postgres.sql"),
        ("vw_rd_application_via_ministry_visa_extension_on_process",
            "vw_rd_application_via_ministry_visa_extension_on_process.postgres.sql"),
        ("vw_rd_application_via_ministry_visa_extension_on_process_by_period_category_type",
            "vw_rd_application_via_ministry_visa_extension_on_process_by_period_category_type.postgres.sql"),
        ("vw_rd_application_via_ministry_visa_extension_completed_base",
            "vw_rd_application_via_ministry_visa_extension_completed_base.postgres.sql"),
        ("vw_rd_application_via_ministry_visa_extension_completed",
            "vw_rd_application_via_ministry_visa_extension_completed.postgres.sql"),
        ("vw_rd_application_via_ministry_visa_extension_completed_by_period_category_type",
            "vw_rd_application_via_ministry_visa_extension_completed_by_period_category_type.postgres.sql"),
        ("vw_rd_application_via_ministry_other_on_process",
            "vw_rd_application_via_ministry_other_on_process.postgres.sql"),
        ("vw_rd_application_via_ministry_other_completed",
            "vw_rd_application_via_ministry_other_completed.postgres.sql"),
        ("vw_rd_application_direct_migration_on_process_a",
            "vw_rd_application_direct_migration_on_process_a.postgres.sql"),
        ("vw_rd_application_direct_migration_process_complete",
            "vw_rd_application_direct_migration_process_complete.postgres.sql"),
    };

    /// <summary>
    /// Requires <see cref="PersonIncompleteDataSchemaSql"/> columns on People first.
    /// Kept out of <see cref="StandaloneViews"/> so a missing incomplete view does not
    /// force a full via-ministry standalone re-heal.
    /// </summary>
    private const string IncompletePersonsViewName = "vw_rd_incomplete_persons_by_missing_area";
    private const string IncompletePersonsResourceLeaf =
        "vw_rd_incomplete_persons_by_missing_area.postgres.sql";

    /// <summary>
    /// Person search reads only base tables, so it heals on relation existence alone.
    /// Kept out of <see cref="StandaloneViews"/> so it does not trigger a via-ministry re-heal.
    /// </summary>
    private const string PersonSearchViewName = "vw_rd_person_search";
    private const string PersonSearchResourceLeaf = "vw_rd_person_search.postgres.sql";

    /// <summary>
    /// Work-permit dashboard views: heal when missing (ModuleUpdater may be skipped).
    /// Kept separate from <see cref="StandaloneViews"/> to avoid via-ministry bulk re-heal.
    /// </summary>
    private static readonly (string ViewName, string ResourceLeaf)[] WorkPermitViews =
    {
        ("vw_rd_work_permit", "vw_rd_work_permit.postgres.sql"),
        ("vw_rd_work_permit_active", "vw_rd_work_permit_active.postgres.sql"),
        ("vw_rd_work_permit_active_locations", "vw_rd_work_permit_active.postgres.sql"),
        ("vw_rd_work_permit_a_maglumat_3", "vw_rd_work_permit_active.postgres.sql"),
        ("vw_rd_work_permit_sanaw", "vw_rd_work_permit_sanaw.postgres.sql"),
        ("vw_rd_work_permit_calisma_izni_listesi", "vw_rd_work_permit_calisma_izni_listesi.postgres.sql"),
        ("vw_rd_work_permit_kota_oranimiz", "vw_rd_work_permit_kota_oranimiz.postgres.sql"),
        ("vw_rd_work_permit_personel_sayi", "vw_rd_work_permit_personel_sayi.postgres.sql"),
        ("vw_rd_registration_oturum_sayisi", "vw_rd_registration_oturum_sayisi.postgres.sql"),
        ("vw_rd_registration_oturum_sayisi_fm", "vw_rd_registration_oturum_sayisi_fm.postgres.sql"),
        ("vw_rd_work_permit_app_progress", "vw_rd_work_permit_app_progress.postgres.sql"),
    };

    /// <summary>
    /// Invitation-item dashboard views: heal when missing (ModuleUpdater may be skipped).
    /// </summary>
    private static readonly (string ViewName, string ResourceLeaf)[] InvitationViews =
    {
        ("vw_rd_invitation_ready", "vw_rd_invitation_ready.postgres.sql"),
        ("vw_rd_invitation_expired", "vw_rd_invitation_expired.postgres.sql"),
        ("vw_rd_invitation_cancelled", "vw_rd_invitation_cancelled.postgres.sql"),
        ("vw_rd_invitation_in_process", "vw_rd_invitation_in_process.postgres.sql"),
        ("vw_rd_invitation_rejected", "vw_rd_invitation_rejected.postgres.sql"),
        ("vw_rd_invitation_used", "vw_rd_invitation_used.postgres.sql"),
        ("vw_rd_invitation_valid_until", "vw_rd_invitation_valid_until.postgres.sql"),
    };

    /// <summary>
    /// Roster-backed views the ApplicationItems drop (Phase B) cascaded away: heal when the relation
    /// is missing so the dashboard survives a skipped ModuleUpdater.
    /// </summary>
    private static readonly (string ViewName, string ResourceLeaf)[] RosterCascadeViews =
    {
        ("vw_rd_visa_state", "vw_rd_visa_state.postgres.sql"),
        ("vw_rd_registration", "vw_rd_registration.postgres.sql"),
        ("vw_rd_application", "vw_rd_application.postgres.sql"),
        ("vw_rd_to_be_checked_in", "vw_rd_to_be_checked_in.postgres.sql"),
        ("vw_rd_to_be_checked_out", "vw_rd_to_be_checked_out.postgres.sql"),
    };

    private static readonly string[] VisaAppProgressDependentViews =
    {
        "vw_rd_visa_app_progress.postgres.sql",
        "vw_rd_visa_on_extension.postgres.sql",
        "vw_rd_visa_uzatilanlar.postgres.sql",
        "vw_rd_visa_on_extension_by_period_category_type.postgres.sql",
        "vw_rd_visa_extension_result.postgres.sql",
        "vw_rd_visa_extension_result_by_period_category_type.postgres.sql",
        "vw_rd_visa_extension_required.postgres.sql",
    };

    private static readonly string[] VisaByPeriodDependentViews =
    {
        "vw_rd_visa_by_period.postgres.sql",
        "vw_rd_visa_active_by_project.postgres.sql",
        "vw_rd_visa_aktiv_personeller.postgres.sql",
        "vw_rd_visa_active_by_period_category_type.postgres.sql",
    };

    public static void ApplyIfMissing(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return;
        if (!DatabaseProviderDetector.IsPostgreSql(connectionString))
            return;

        var cleaned = DatabaseProviderDetector.StripEfCoreProvider(connectionString);
        using var connection = new NpgsqlConnection(cleaned);
        connection.Open();

        // Empty / pre-schema DBs (EasyTest drop+create, --updateDatabase app build): views need base tables.
        if (!RelationExists(connection, "Visas")
            || !RelationExists(connection, "ApplicationProfileInstances")
            || !RelationExists(connection, "People")
            || !RelationExists(connection, "ApplicationProfileInstancePeople"))
            return;

        if (NeedsVisaAppProgressPrimaryCodeHeal(connection))
        {
            foreach (var resourceLeaf in VisaAppProgressDependentViews)
                ExecuteEmbeddedSql(connection, resourceLeaf);
        }

        if (NeedsVisaPassportNumberHeal(connection))
        {
            foreach (var resourceLeaf in VisaByPeriodDependentViews)
                ExecuteEmbeddedSql(connection, resourceLeaf);
            ExecuteEmbeddedSql(connection, "vw_rd_visa_by_days_remaining.postgres.sql");
            foreach (var resourceLeaf in VisaAppProgressDependentViews)
                ExecuteEmbeddedSql(connection, resourceLeaf);
        }

        foreach (var (viewName, sentinelColumn, resourceLeaf) in BaseViews)
        {
            if (ColumnExists(connection, viewName, sentinelColumn)
                && !ViewHasLegacyApplicationOid(connection, viewName))
                continue;

            ExecuteEmbeddedSql(connection, resourceLeaf);
        }

        foreach (var (viewName, resourceLeaf) in WrapperViews)
        {
            if (ViewExists(connection, viewName)
                && ColumnExists(connection, viewName, "PassportNumber")
                && !ViewHasLegacyApplicationOid(connection, viewName)
                && (viewName != "vw_rd_visa_aktiv_personeller"
                    || (ColumnExists(connection, viewName, "VisaStartDate")
                        && ColumnExists(connection, viewName, "VisaPeriodLabel")
                        && ViewDefinitionContains(connection, viewName, "IssuingApplicationProfileInstanceID")
                        && ViewDefinitionContains(connection, viewName, "RegistrationKind")
                        && ViewDefinitionContains(connection, viewName, "Relationships\" rel")
                        && ViewDefinitionContains(connection, viewName, "CONCAT_WS(' · '")
                        && ViewDefinitionContains(connection, viewName, "Address1Text")
                        && !ViewDefinitionContains(connection, viewName, "Departments")
                        && !WorkPermitCancellationStillRequiresIssued(connection, viewName)))
                && (viewName != "vw_rd_visa_uzatilanlar"
                    || (ColumnExists(connection, viewName, "SecondLastApprovalDate")
                        && ViewDefinitionContains(connection, viewName, "Relationships\" rel")
                        && ViewDefinitionContains(connection, viewName, "CONCAT_WS(' · '")
                        && !ViewDefinitionContains(connection, viewName, "Departments")))
                && (viewName != "vw_rd_visa_on_extension"
                    || (ViewDefinitionContains(connection, viewName, "WorkPermitItems")
                        && ViewDefinitionContains(connection, viewName, "TargetApplicationProfileInstanceId")))
                && (viewName != "vw_rd_visa_on_extension_by_period_category_type"
                    || (ViewDefinitionContains(connection, viewName, "WorkPermitItems")
                        && ViewDefinitionContains(connection, viewName, "TargetApplicationProfileInstanceId"))))
                continue;

            ExecuteEmbeddedSql(connection, resourceLeaf);
        }

        if (NeedsViaMinistryStandaloneHeal(connection))
        {
            foreach (var (_, resourceLeaf) in StandaloneViews)
                ExecuteEmbeddedSql(connection, resourceLeaf);
        }
        else
        {
            foreach (var (viewName, resourceLeaf) in StandaloneViews)
            {
                if (ViewExists(connection, viewName))
                    continue;

                ExecuteEmbeddedSql(connection, resourceLeaf);
            }
        }

        HealIncompletePersonsViewIfReady(connection);
        // Invitation before Work Permit: kota oranımız InProcessCount reads vw_rd_invitation_in_process.
        HealInvitationViewsIfNeeded(connection);
        HealWorkPermitViewsIfNeeded(connection);
        HealPersonSearchViewIfNeeded(connection);
        HealRosterCascadeViewsIfNeeded(connection);
    }

    private static void HealRosterCascadeViewsIfNeeded(NpgsqlConnection connection)
    {
        foreach (var (viewName, resourceLeaf) in RosterCascadeViews)
        {
            if (ViewExists(connection, viewName)
                && !ViewDefinitionContains(connection, viewName, "ApplicationItems")
                && (viewName != "vw_rd_application"
                    || ViewDefinitionContains(connection, viewName, "first_p.\"ProjectContractID\""))
                && (viewName != "vw_rd_visa_state"
                    || (!ViewDefinitionContains(connection, viewName, "StartDate\"::date <= CURRENT_DATE")
                        && !ViewDefinitionContains(connection, viewName, "StartDate\")::date <= CURRENT_DATE")
                        && ViewDefinitionContains(connection, viewName, "latest"))))
                continue;

            ExecuteEmbeddedSql(connection, resourceLeaf);
        }
    }

    private static void HealInvitationViewsIfNeeded(NpgsqlConnection connection)
    {
        if (!RelationExists(connection, "InvitationItems") || !RelationExists(connection, "Invitations"))
            return;

        foreach (var (viewName, resourceLeaf) in InvitationViews)
        {
            if (viewName == "vw_rd_invitation_ready")
            {
                var hasActiveColumns = (ColumnExists(connection, viewName, "PositionLabel")
                        || ColumnExists(connection, viewName, "positionlabel"))
                    && (ColumnExists(connection, viewName, "Approval1Ministry")
                        || ColumnExists(connection, viewName, "approval1ministry"));
                // Letter numbers live in the progress note when ResultNumber is empty.
                var readsApprovalNote = ViewDefinitionContains(connection, viewName, "\"Description\"");
                var stacksMigration = ViewDefinitionContains(connection, viewName, "chr(10)");
                var requiresLinkedInstance = ViewDefinitionContains(
                    connection, viewName, "ApplicationProfileInstanceID\" IS NOT NULL");
                if (ViewExists(connection, viewName)
                    && hasActiveColumns
                    && readsApprovalNote
                    && stacksMigration
                    && requiresLinkedInstance
                    && ViewDefinitionContains(connection, viewName, "DepartmentLabel")
                    && ViewDefinitionContains(connection, viewName, "eph.\"PositionID\"")
                    && ViewDefinitionContains(connection, viewName, "Relationships\" rel")
                    && ViewDefinitionContains(connection, viewName, "CONCAT_WS(' · '")
                    && !ViewDefinitionContains(connection, viewName, "Departments")
                    && !ViewDefinitionContains(connection, viewName, "ApplicationItems"))
                    continue;

                ExecuteEmbeddedSql(connection, resourceLeaf);
                continue;
            }

            if (viewName == "vw_rd_invitation_cancelled")
            {
                if (ViewExists(connection, viewName)
                    && ViewDefinitionContains(connection, viewName, "ActionFamily\" = 1")
                    && ViewDefinitionContains(connection, viewName, "PROCESS_ISSUED")
                    && ViewDefinitionContains(connection, viewName, "DepartmentLabel")
                    && !ViewDefinitionContains(connection, viewName, "Departments")
                    && !ViewDefinitionContains(connection, viewName, "ApplicationItems"))
                    continue;

                ExecuteEmbeddedSql(connection, resourceLeaf);
                continue;
            }

            if (viewName == "vw_rd_invitation_expired")
            {
                if (ViewExists(connection, viewName)
                    && ViewDefinitionContains(connection, viewName, "::date < CURRENT_DATE")
                    && ViewDefinitionContains(connection, viewName, "ApplicationProfileInstanceID\" IS NOT NULL")
                    && ViewDefinitionContains(connection, viewName, "IssuingInvitationItemID")
                    && ViewDefinitionContains(connection, viewName, "DepartmentLabel")
                    && ViewDefinitionContains(connection, viewName, "eph.\"PositionID\"")
                    && ViewDefinitionContains(connection, viewName, "Relationships\" rel")
                    && ViewDefinitionContains(connection, viewName, "CONCAT_WS(' · '")
                    && !ViewDefinitionContains(connection, viewName, "Departments")
                    && !ViewDefinitionContains(connection, viewName, "ApplicationItems"))
                    continue;

                ExecuteEmbeddedSql(connection, resourceLeaf);
                continue;
            }

            if (viewName == "vw_rd_invitation_used")
            {
                var hasVisaColumns = ColumnExists(connection, viewName, "VisaNumber")
                    || ColumnExists(connection, viewName, "visanumber");
                if (ViewExists(connection, viewName)
                    && hasVisaColumns
                    && ViewDefinitionContains(connection, viewName, "IssuingInvitationItemID")
                    && ViewDefinitionContains(connection, viewName, "ApplicationProfileInstanceID\" IS NOT NULL")
                    && ViewDefinitionContains(connection, viewName, "DepartmentLabel")
                    && ViewDefinitionContains(connection, viewName, "eph.\"PositionID\"")
                    && ViewDefinitionContains(connection, viewName, "Relationships\" rel")
                    && ViewDefinitionContains(connection, viewName, "CONCAT_WS(' · '")
                    && !ViewDefinitionContains(connection, viewName, "Departments")
                    && !ViewDefinitionContains(connection, viewName, "ApplicationItems"))
                    continue;

                ExecuteEmbeddedSql(connection, resourceLeaf);
                continue;
            }

            if (viewName == "vw_rd_invitation_in_process")
            {
                var hasProcessColumns = (ColumnExists(connection, viewName, "PositionLabel")
                        || ColumnExists(connection, viewName, "positionlabel"))
                    && (ColumnExists(connection, viewName, "ApplicationOid")
                        || ColumnExists(connection, viewName, "applicationoid"))
                    && (ColumnExists(connection, viewName, "MigrationDate")
                        || ColumnExists(connection, viewName, "migrationdate"));
                if (ViewExists(connection, viewName)
                    && hasProcessColumns
                    && ViewDefinitionContains(connection, viewName, "\"Description\"")
                    && ViewDefinitionContains(connection, viewName, "a.\"ProcessNumber\"")
                    && ViewDefinitionContains(connection, viewName, "DepartmentLabel")
                    && ViewDefinitionContains(connection, viewName, "person_pc")
                    && !ViewDefinitionContains(connection, viewName, "Departments")
                    && ViewDefinitionContains(connection, viewName, "eph.\"PositionID\"")
                    && ViewDefinitionContains(connection, viewName, "MigrationSubmittedDate")
                    && ViewDefinitionContains(connection, viewName, "IsShortVisaPeriod")
                    && ViewDefinitionContains(connection, viewName, "Relationships\" rel")
                    && ViewDefinitionContains(connection, viewName, "CONCAT_WS(' · '")
                    && (ColumnExists(connection, viewName, "Approval5Date")
                        || ColumnExists(connection, viewName, "approval5date"))
                    && (ColumnExists(connection, viewName, "MinistryShortName")
                        || ColumnExists(connection, viewName, "ministryshortname"))
                    && !ViewDefinitionContains(connection, viewName, "ApplicationItems"))
                    continue;

                ExecuteEmbeddedSql(connection, resourceLeaf);
                continue;
            }

            if (ViewExists(connection, viewName)
                && !ViewDefinitionContains(connection, viewName, "ApplicationItems"))
                continue;

            ExecuteEmbeddedSql(connection, resourceLeaf);
        }
    }

    private static void HealWorkPermitViewsIfNeeded(NpgsqlConnection connection)
    {
        foreach (var (viewName, resourceLeaf) in WorkPermitViews)
        {
            if (ViewExists(connection, viewName)
                && !ViewHasLegacyApplicationOid(connection, viewName)
                && (viewName != "vw_rd_work_permit"
                    || !WorkPermitCancellationStillRequiresIssued(connection, viewName))
                && (viewName != "vw_rd_work_permit_active"
                    || (ViewDefinitionContains(connection, viewName, "chr(29)")
                        && ViewDefinitionContains(connection, viewName, "eph.\"PositionID\"")
                        && (ColumnExists(connection, viewName, "SpecialtyLabel")
                            || ColumnExists(connection, viewName, "specialtylabel"))
                        && !WorkPermitCancellationStillRequiresIssued(connection, viewName)
                        && !ViewDefinitionContains(connection, viewName, "StartDate\"::date <= CURRENT_DATE")
                        && !ViewDefinitionContains(connection, viewName, "StartDate\")::date <= CURRENT_DATE")))
                && (viewName != "vw_rd_work_permit_a_maglumat_3"
                    || ColumnExists(connection, viewName, "WorkPermitAdditionalLocationsLabel")
                    || ColumnExists(connection, viewName, "workpermitadditionallocationslabel"))
                && (viewName != "vw_rd_work_permit_sanaw"
                    || (ViewDefinitionContains(connection, viewName, "eph.\"PositionID\"")
                        && ViewDefinitionContains(connection, viewName, "fm.\"FirstName\"")
                        && ViewDefinitionContains(connection, viewName, "VisaCategoryLabel")))
                && (viewName != "vw_rd_work_permit_calisma_izni_listesi"
                    || ((ColumnExists(connection, viewName, "DepartmentLabel")
                            || ColumnExists(connection, viewName, "departmentlabel"))
                        && ViewDefinitionContains(connection, viewName, "Address1Text")
                        && !ViewDefinitionContains(connection, viewName, "Departments")))
                && (viewName != "vw_rd_registration_oturum_sayisi"
                    || (ViewDefinitionContains(connection, viewName, "Address1Text")
                        && !ViewDefinitionContains(connection, viewName, "Departments")))
                && (viewName != "vw_rd_registration_oturum_sayisi_fm"
                    || (ViewDefinitionContains(connection, viewName, "Address1Text")
                        && !ViewDefinitionContains(connection, viewName, "Departments")))
                && (viewName != "vw_rd_work_permit_personel_sayi"
                    || !ViewDefinitionContains(connection, viewName, "Departments"))
                && (viewName != "vw_rd_work_permit_kota_oranimiz"
                    || ViewDefinitionContains(connection, viewName, "vw_rd_invitation_in_process")))
                continue;

            ExecuteEmbeddedSql(connection, resourceLeaf);
        }
    }

    private static void HealPersonSearchViewIfNeeded(NpgsqlConnection connection)
    {
        if (!ViewExists(connection, PersonSearchViewName)
            || NeedsPersonSearchFoldHeal(connection))
        {
            ExecuteEmbeddedSql(connection, PersonSearchResourceLeaf);
        }
    }

    /// <summary>
    /// Recreate when SearchText is not diacritic-folded (pre-fold view body has no translate).
    /// </summary>
    private static bool NeedsPersonSearchFoldHeal(NpgsqlConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT pg_get_viewdef('public.vw_rd_person_search'::regclass, true);
            """;
        var def = command.ExecuteScalar() as string;
        if (string.IsNullOrEmpty(def))
            return true;

        return def.IndexOf("translate(", StringComparison.OrdinalIgnoreCase) < 0;
    }

    private static void HealIncompletePersonsViewIfReady(NpgsqlConnection connection)
    {
        if (ViewExists(connection, IncompletePersonsViewName))
            return;

        // People columns must exist before CREATE VIEW (host schema heal runs first in Startup).
        if (!ColumnExists(connection, "People", "IncompleteMissingPersonalData")
            && !ColumnExists(connection, "People", "incompletemissingpersonaldata"))
            return;

        ExecuteEmbeddedSql(connection, IncompletePersonsResourceLeaf);
    }

    private static bool NeedsViaMinistryStandaloneHeal(NpgsqlConnection connection)
    {
        foreach (var (viewName, _) in StandaloneViews)
        {
            if (!ViewExists(connection, viewName)
                || ViewHasLegacyApplicationOid(connection, viewName))
                return true;
        }

        // Postgres information_schema column names are lowercased unless quoted identifiers preserved.
        if (!ColumnExists(connection, "vw_rd_application_via_ministry_invitation_on_process", "ApplicationItemOid")
            && !ColumnExists(connection, "vw_rd_application_via_ministry_invitation_on_process", "applicationitemoid"))
            return true;
        if (!ColumnExists(connection, "vw_rd_application_via_ministry_invitation_on_process", "VisaPeriodLabel")
            && !ColumnExists(connection, "vw_rd_application_via_ministry_invitation_on_process", "visaperiodlabel"))
            return true;
        if (!ColumnExists(connection, "vw_rd_application_via_ministry_visa_extension_completed", "IssuedVisaNumber")
            && !ColumnExists(connection, "vw_rd_application_via_ministry_visa_extension_completed", "issuedvisanumber"))
            return true;
        if (!ColumnExists(connection, "vw_rd_application_via_ministry_invitation_completed", "InvitationNumber")
            && !ColumnExists(connection, "vw_rd_application_via_ministry_invitation_completed", "invitationnumber"))
            return true;
        if (!ColumnExists(connection, "vw_rd_application_direct_migration_on_process_a", "ApplicationTypeLabel")
            && !ColumnExists(connection, "vw_rd_application_direct_migration_on_process_a", "applicationtypelabel"))
            return true;

        if (ViewDefinitionContains(connection, "vw_rd_application_via_ministry_invitation_on_process", "a.\"ProjectContractID\"")
            || ViewDefinitionContains(connection, "vw_rd_application_direct_migration_on_process_a", "(No project)"))
            return true;

        return false;
    }
    /// <summary>
    /// True when On Extension still contains apps whose LatestPrimaryStateCode is terminal
    /// (ProgressStateCode was taken from a lagging latest progress row), or when the live
    /// view still exposes ApplicationOid after the profile-instance cutover.
    /// </summary>
    private static bool NeedsVisaAppProgressPrimaryCodeHeal(NpgsqlConnection connection)
    {
        if (!ViewExists(connection, "vw_rd_visa_on_extension"))
            return false;

        if (ViewHasLegacyApplicationOid(connection, "vw_rd_visa_on_extension"))
            return true;

        if (!ViewHasApplicationProfileInstanceOid(connection, "vw_rd_visa_on_extension"))
            return true;

        // uzatımlar / on-extension: result WP on case + Seretmezlik exclusions.
        if (!ViewDefinitionContains(connection, "vw_rd_visa_on_extension", "WorkPermitItems")
            || !ViewDefinitionContains(connection, "vw_rd_visa_on_extension", "TargetApplicationProfileInstanceId"))
            return true;

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM vw_rd_visa_on_extension o
            INNER JOIN "ApplicationProfileInstances" a ON a."ID" = o."ApplicationProfileInstanceOid"
            WHERE a."LatestPrimaryStateCode" IN ('PROCESS_ISSUED', 'PROCESS_CANCELLED', 'PROCESS_REJECTED')
               OR RIGHT(BTRIM(COALESCE(a."LatestPrimaryStateCode", '')), 16) = '_REVIEW_REJECTED'
            LIMIT 1;
            """;
        return command.ExecuteScalar() is not null;
    }

    /// <summary>
    /// Live vw_rd_* still aliased a.ID as ApplicationOid (pre-cutover). Recreate from embedded SQL.
    /// </summary>
    private static bool ViewHasLegacyApplicationOid(NpgsqlConnection connection, string viewName)
    {
        return ColumnExists(connection, viewName, "ApplicationOid")
            || ColumnExists(connection, viewName, "applicationoid");
    }

    private static bool ViewHasApplicationProfileInstanceOid(NpgsqlConnection connection, string viewName)
    {
        return ColumnExists(connection, viewName, "ApplicationProfileInstanceOid")
            || ColumnExists(connection, viewName, "applicationprofileinstanceoid");
    }

    /// <summary>
    /// True when any officer-facing Visa dashboard view lacks PassportNumber.
    /// </summary>
    private static bool NeedsVisaPassportNumberHeal(NpgsqlConnection connection)
    {
        string[] views =
        [
            "vw_rd_visa_active_by_project",
            "vw_rd_visa_by_days_remaining",
            "vw_rd_visa_extension_required",
            "vw_rd_visa_on_extension",
            "vw_rd_visa_extension_result",
        ];

        foreach (var viewName in views)
        {
            if (!ViewExists(connection, viewName))
                continue;
            if (!ColumnExists(connection, viewName, "PassportNumber"))
                return true;
        }

        return false;
    }

    private static void ExecuteEmbeddedSql(NpgsqlConnection connection, string resourceLeaf)
    {
        var sql = ReportDashboardSqlViewResource.Load(resourceLeaf);
        if (string.IsNullOrWhiteSpace(sql))
            return;

        using var command = connection.CreateCommand();
        command.CommandText = sql;
        try
        {
            command.ExecuteNonQuery();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Report Dashboard SQL heal failed for " + resourceLeaf + ".", ex);
        }
    }

    private static bool RelationExists(NpgsqlConnection connection, string tableName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT to_regclass(@qualified) IS NOT NULL;
            """;
        // Quoted identifiers match XAF/EF table names (e.g. public."Visas").
        command.Parameters.AddWithValue("qualified", "public.\"" + tableName + "\"");
        var result = command.ExecuteScalar();
        return result is true || (result is bool b && b);
    }

    private static bool ViewExists(NpgsqlConnection connection, string viewName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT to_regclass(@qualified) IS NOT NULL;
            """;
        command.Parameters.AddWithValue("qualified", "public." + viewName);
        var result = command.ExecuteScalar();
        return result is true || (result is bool b && b);
    }

    private static bool ColumnExists(NpgsqlConnection connection, string viewName, string columnName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = @viewName
              AND column_name = @columnName
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("viewName", viewName);
        command.Parameters.AddWithValue("columnName", columnName);
        return command.ExecuteScalar() is not null;
    }

    private static bool ViewDefinitionContains(NpgsqlConnection connection, string viewName, string needle)
    {
        if (!ViewExists(connection, viewName) || string.IsNullOrEmpty(needle))
            return false;

        var def = GetViewDefinition(connection, viewName);
        return !string.IsNullOrEmpty(def)
            && def.Contains(needle, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A cancellation link on a work permit used to require PROCESS_ISSUED.
    /// The link alone now closes the permit. Visa and change-permit clauses in the
    /// same script may still mention PROCESS_ISSUED, so match only the permit predicate.
    /// </summary>
    private static bool WorkPermitCancellationStillRequiresIssued(NpgsqlConnection connection, string viewName)
    {
        var def = GetViewDefinition(connection, viewName);
        if (string.IsNullOrEmpty(def))
            return true;

        var compact = Regex.Replace(def, @"\s+", " ");
        foreach (Match match in Regex.Matches(
            compact,
            "ActionFamily\"\\s*=\\s*1",
            RegexOptions.IgnoreCase))
        {
            var start = Math.Max(0, match.Index - 250);
            var before = compact.Substring(start, match.Index - start);
            if (before.IndexOf("WorkPermitItemId", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            var afterLength = Math.Min(160, compact.Length - match.Index);
            var after = compact.Substring(match.Index, afterLength);
            if (after.IndexOf("PROCESS_ISSUED", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private static string GetViewDefinition(NpgsqlConnection connection, string viewName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT pg_get_viewdef(('public.' || quote_ident(@viewName))::regclass, true);
            """;
        command.Parameters.AddWithValue("viewName", viewName);
        return command.ExecuteScalar() as string ?? string.Empty;
    }
}