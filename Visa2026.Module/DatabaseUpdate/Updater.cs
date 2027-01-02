using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.EF;
using DevExpress.ExpressApp.EFCore;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.ExpressApp.Updating;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using DevExpress.Persistent.BaseImpl.EFCore.AuditTrail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.BusinessObjects.EmployeeSearch;
using Visa2026.Module.BusinessObjects.Feedback;
using Visa2026.Module.BusinessObjects.Operations;
using Visa2026.Module.BusinessObjects.StateNotifications;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ReportDashboard;

namespace Visa2026.Module.DatabaseUpdate
{
    public class Updater : ModuleUpdater
    {
        /// <summary>Read, Write, and Create without Delete (Users role education lookups).</summary>
        private static readonly string ReadWriteCreateWithoutDelete =
            $"{SecurityOperations.Read};{SecurityOperations.Write};{SecurityOperations.Create}";

        /// <summary>Read, Write, Create, and Delete (user-managed catalogs in multi-select popup).</summary>
        private static readonly string ReadWriteCreateDelete =
            $"{SecurityOperations.Read};{SecurityOperations.Write};{SecurityOperations.Create};{SecurityOperations.Delete}";

        public Updater(IObjectSpace objectSpace, Version currentDBVersion) :
            base(objectSpace, currentDBVersion)
        {
        }

        public override void UpdateDatabaseAfterUpdateSchema()
        {
            // Orphan cleanup again if EF added columns; FK trust is handled by EF after it recreates constraints.
            RunVisaApplicationItemOrphanCleanupSql();

            base.UpdateDatabaseAfterUpdateSchema();

            var defaultRole = CreateDefaultRole();
            var adminRole = CreateAdminRole();
            var userRole = CreateUserRole();
            _ = CreateUsersReadOnlyRole();
            var visaOfficeRole = CreateVisaOfficeRole();
            EnsurePreferredCultureSelfWritePermission(defaultRole);
            ApplicationUserThemePreferencePermissions.EnsureSelfWrite(defaultRole);
            ApplicationUserCaseWorkspaceLayoutPermissions.EnsureSelfWrite(defaultRole);

            ObjectSpace.CommitChanges();

            UserManager userManager = ObjectSpace.ServiceProvider.GetRequiredService<UserManager>();

            if (userManager.FindUserByName<ApplicationUser>(ObjectSpace, "User") == null)
            {
                string EmptyPassword = "";
                _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, "User", EmptyPassword, (user) =>
                {
                    user.Roles.Add(defaultRole);
                    user.Roles.Add(userRole);
                });
            }

            if (userManager.FindUserByName<ApplicationUser>(ObjectSpace, "Admin") == null)
            {
                string EmptyPassword = "";
                _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, "Admin", EmptyPassword, (user) =>
                {
                    user.Roles.Add(adminRole);
                });
            }

            if (userManager.FindUserByName<ApplicationUser>(ObjectSpace, "StandardUser") == null)
            {
                string EmptyPassword = "";
                _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, "StandardUser", EmptyPassword, (user) =>
                {
                    user.Roles.Add(defaultRole);
                    user.Roles.Add(userRole);
                });
            }

            if (userManager.FindUserByName<ApplicationUser>(ObjectSpace, "VisaOffice") == null)
            {
                string EmptyPassword = "";
                _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, "VisaOffice", EmptyPassword, (user) =>
                {
                    user.Roles.Add(defaultRole);
                    user.Roles.Add(visaOfficeRole);
                });
            }

            var existingUser = userManager.FindUserByName<ApplicationUser>(ObjectSpace, "User");
            if (existingUser != null && existingUser.Roles.All(r => r.Name != "Users"))
            {
                existingUser.Roles.Add(userRole);
            }

            TenantUserCatalogSync.Sync(ObjectSpace, userManager);

            EnsureEasyTestActualPositionSeed();
            EnsureEasyTestEmployeeRosterSeed();

            ObjectSpace.CommitChanges();
        }

        /// <summary>
        /// <see cref="ActualPosition"/> has no lookup catalog seed. EasyTest PositionHistory needs one stable row
        /// on the <c>Visa2026EasyTest</c> database only.
        /// </summary>
        private void EnsureEasyTestActualPositionSeed()
        {
            if (!IsEasyTestDatabase())
                return;

            const string name = E2ETestPositionHistoryCreateValues.ActualPositionDisplay;
            if (ObjectSpace.GetObjectsQuery<ActualPosition>().Any(p => p.Name == name))
                return;

            var actualPosition = ObjectSpace.CreateObject<ActualPosition>();
            actualPosition.Name = name;
        }

        /// <summary>
        /// Find-and-open needs more than one employee row. Seed decoys on the EasyTest database only.
        /// </summary>
        private void EnsureEasyTestEmployeeRosterSeed()
        {
            if (!IsEasyTestDatabase())
                return;

            EasyTestEmployeeRosterSeed.Ensure(ObjectSpace);
        }

        private bool IsEasyTestDatabase()
        {
            try
            {
                if (IsEasyTestEnvironmentFlag())
                    return true;

                if (ObjectSpace is not EFCoreObjectSpace efObjectSpace)
                    return false;

                var connectionString = efObjectSpace.DbContext.Database.GetConnectionString();
                if (string.IsNullOrEmpty(connectionString))
                    return false;

                return connectionString.Contains("Visa2026EasyTest", StringComparison.OrdinalIgnoreCase)
                    || connectionString.Contains("visa2026_easytest", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsEasyTestEnvironmentFlag()
        {
            var value = Environment.GetEnvironmentVariable("VISA2026_EASYTEST");
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "1", StringComparison.Ordinal);
        }

        public override void UpdateDatabaseBeforeUpdateSchema()
        {
            base.UpdateDatabaseBeforeUpdateSchema();

            if (CurrentDBVersion < new Version("1.1.0.5"))
            {
                // ExecuteNonQueryCommand("EXEC sp_rename 'MyTable.OldColumnName', 'NewColumnName', 'COLUMN'", true);
            }

            RunVisaApplicationItemOrphanCleanupSql();
            // Drop all ApplicationItems → Visas FKs so EF can recreate with stable HasConstraintName values (avoids legacy/ambiguous names like FK_ApplicationItems_Visas_ID).
            DropAllApplicationItemsForeignKeysToVisas();
        }

        /// <summary>
        /// Clears FK columns that point at missing rows (dynamic SQL from metadata — see fix for Invalid column name batch compile).
        /// Includes disabled FK definitions so we still clear known orphan columns.
        /// </summary>
        private void RunVisaApplicationItemOrphanCleanupSql()
        {
            if (DatabaseProviderDetector.IsPostgreSql(ObjectSpace))
                return;

            const string sql = @"
IF OBJECT_ID(N'dbo.ApplicationItems', N'U') IS NULL OR OBJECT_ID(N'dbo.Visas', N'U') IS NULL
    RETURN;

DECLARE @sql nvarchar(max);

SELECT @sql = STRING_AGG(
    CAST(
        N'UPDATE ai SET ' + QUOTENAME(c.name) + N' = NULL FROM dbo.ApplicationItems ai WHERE ai.' + QUOTENAME(c.name)
        + N' IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Visas v WHERE v.ID = ai.' + QUOTENAME(c.name) + N')'
        AS nvarchar(max)),
    N'; ')
WITHIN GROUP (ORDER BY c.name)
FROM sys.columns c
INNER JOIN sys.foreign_key_columns fkc ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
INNER JOIN sys.foreign_keys fk ON fk.object_id = fkc.constraint_object_id
WHERE fk.parent_object_id = OBJECT_ID(N'dbo.ApplicationItems')
  AND fk.referenced_object_id = OBJECT_ID(N'dbo.Visas');

IF @sql IS NOT NULL AND LEN(@sql) > 0
    EXEC sys.sp_executesql @sql;

IF OBJECT_ID(N'dbo.Visas', N'U') IS NULL OR OBJECT_ID(N'dbo.ApplicationItems', N'U') IS NULL
    RETURN;

SELECT @sql = STRING_AGG(
    CAST(
        N'UPDATE v SET ' + QUOTENAME(c.name) + N' = NULL FROM dbo.Visas v WHERE v.' + QUOTENAME(c.name)
        + N' IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ApplicationItems ai WHERE ai.ID = v.' + QUOTENAME(c.name) + N')'
        AS nvarchar(max)),
    N'; ')
WITHIN GROUP (ORDER BY c.name)
FROM sys.columns c
INNER JOIN sys.foreign_key_columns fkc ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
INNER JOIN sys.foreign_keys fk ON fk.object_id = fkc.constraint_object_id
WHERE fk.parent_object_id = OBJECT_ID(N'dbo.Visas')
  AND fk.referenced_object_id = OBJECT_ID(N'dbo.ApplicationItems');

IF @sql IS NOT NULL AND LEN(@sql) > 0
    EXEC sys.sp_executesql @sql;
";
            ExecuteNonQueryCommand(sql, false);
        }

        /// <summary>
        /// Drops every ApplicationItems → Visas FK before schema sync so migrations are not blocked by disabled,
        /// untrusted, or ambiguously named constraints (e.g. FK_ApplicationItems_Visas_ID from older EF snapshots).
        /// </summary>
        private void DropAllApplicationItemsForeignKeysToVisas()
        {
            if (DatabaseProviderDetector.IsPostgreSql(ObjectSpace))
                return;

            const string sql = @"
IF OBJECT_ID(N'dbo.ApplicationItems', N'U') IS NULL OR OBJECT_ID(N'dbo.Visas', N'U') IS NULL
    RETURN;

DECLARE @sql nvarchar(max);

SELECT @sql = STRING_AGG(
    CAST(N'ALTER TABLE dbo.ApplicationItems DROP CONSTRAINT ' + QUOTENAME(fk.name) AS nvarchar(max)),
    N'; ')
WITHIN GROUP (ORDER BY fk.name)
FROM sys.foreign_keys fk
WHERE fk.parent_object_id = OBJECT_ID(N'dbo.ApplicationItems')
  AND fk.referenced_object_id = OBJECT_ID(N'dbo.Visas');

IF @sql IS NOT NULL AND LEN(@sql) > 0
    EXEC sys.sp_executesql @sql;
";
            ExecuteNonQueryCommand(sql, false);
        }

        /// <summary>Super administrator — full access bypass (<see cref="PermissionPolicyRole.IsAdministrative"/>).</summary>
        PermissionPolicyRole CreateAdminRole()
        {
            PermissionPolicyRole adminRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(r => r.Name == "Administrators");
            if (adminRole == null)
            {
                adminRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
                adminRole.Name = "Administrators";
                adminRole.IsAdministrative = true;
            }
            return adminRole;
        }

        /// <summary>
        /// Visa office configuration: organization singletons, project contracts, ministries, and Resminamalar templates.
        /// Complements <see cref="CreateUserRole"/> (case officers). Assign together with <see cref="CreateDefaultRole"/>.
        /// </summary>
        PermissionPolicyRole CreateVisaOfficeRole()
        {
            PermissionPolicyRole visaOfficeRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(r => r.Name == "VisaOffice");
            if (visaOfficeRole == null)
            {
                visaOfficeRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
                visaOfficeRole.Name = "VisaOffice";
            }

            EnsureVisaOfficeConfigurationPermissions(visaOfficeRole);
            EnsureUserReportTemplateOfficerPermissions(visaOfficeRole);
            EnsureVisaOfficeNavigationPermissions(visaOfficeRole);
            EnsureReportDashboardOfficerPermissions(visaOfficeRole);
            EnsureAdminOnlyOperationsDeny(visaOfficeRole);

            return visaOfficeRole;
        }

     PermissionPolicyRole CreateUserRole()
{
    PermissionPolicyRole userRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(r => r.Name == "Users");
    if (userRole == null)
    {
        userRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
        userRole.Name = "Users";

        // =====================================================================
        // FULL ACCESS — Core operational objects
        // =====================================================================
        userRole.AddTypePermissionsRecursively<Person>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileInstance>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        // Linked records dialog writes the case pin (Join / Save). Readers stay read-only via EnsureUsersReadOnly.
        userRole.AddTypePermissionsRecursively<ApplicationProfileInstancePersonResolvedLink>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        // ApplicationItem / ApplicationProfileInstancePerson BOs removed — roster is skip-navigation People
        userRole.AddTypePermissionsRecursively<Passport>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Visa>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        // Report Dashboard host + all vw_rd_* views (also synced every startup via EnsureReportDashboardOfficerPermissions).
        ReportDashboardOfficerPermissions.Ensure(userRole);
        // Diplomas / file copies live on Education (+ aggregated EducationDocument); not always covered by Person recursive grants alone (same pattern as Passport).
        userRole.AddTypePermissionsRecursively<Education>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        // Position / salary / duty / travel are person aggregates the dialog links. Left nav stays denied.
        userRole.AddTypePermissionsRecursively<EmployeePositionHistory>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<EmployeePositionHistoryDocument>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<EmployeeSalary>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<WorkDuty>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<TravelHistory>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        // Medical records on Person (+ aggregated document/image rows + FileData); same gap as EducationDocument.
        userRole.AddTypePermissionsRecursively<MedicalRecord>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<MedicalRecordDocument>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<MedicalRecordImage>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Invitation>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<InvitationItem>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<BorderZone>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<BorderZoneItem>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<EducationInstitution>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Specialty>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Lodging>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Hotel>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Hospital>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<OtherSite>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Rejection>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<RejectionItem>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<WorkPermit>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<WorkPermitItem>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        // File uploads persist FileData as its own row; EF Core Security does not treat it as covered by Person/Passport recursive grants alone.
        userRole.AddTypePermissionsRecursively<FileData>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);

        // =====================================================================
        // USER-DEFINED REPORT TEMPLATES — Users with Report role can create templates
        // =====================================================================
        userRole.AddTypePermissionsRecursively<UserReportTemplate>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        // Extract placeholders replaces all rows — delete required (read/write/create alone is not enough).
        userRole.AddTypePermissionsRecursively<UserReportPlaceholder>(ReadWriteCreateDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<UserReportTemplateApplicationType>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<UserReportTemplateApplicationTypeGroup>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<UserReportTemplateProjectContract>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationTypeGroup>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationTypeGroupMember>(SecurityOperations.Read, SecurityPermissionState.Allow);

        // =====================================================================
        // READ ONLY — Lookup objects (can be referenced but not modified)
        // =====================================================================
        userRole.AddTypePermissionsRecursively<ApplicationTypeFilter>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationType>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationState>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationLocation>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<CheckPoint>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Country>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Department>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<EducationLevel>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Gender>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<MaritalStatus>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<MigrationService>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<PassportType>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Position>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ActualPosition>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<PurposeOfTravel>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Region>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<City>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Relationship>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Subcontractor>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<Urgency>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ValidityDuration>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<VisaCategory>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<VisaIssuedPlace>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<VisaPeriod>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<VisaType>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<WorkPermitLocation>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<MovementPermitLocation>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<BorderZoneLocation>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<BorderZoneName>(ReadWriteCreateDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<WorkPermittedLocationName>(ReadWriteCreateDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ProjectContract>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApprovingMinistry>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApprovalLegProfile>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfile>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfilePickerShelf>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileApprovalLeg>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileApprovalLegVersion>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileTemplate>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileProgressStateSetting>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApprovalLegProfileMinistryLeg>(SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileInstanceApprovalLegSnapshot>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileInstanceExclusion>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileInstanceExclusionPerson>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<ApplicationProfileInstanceExclusionTemplate>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
        // ApplicationProfileInstance number generation reads prefix/format/seed on save; officers must not create or edit org settings.
        userRole.AddTypePermissionsRecursively<ApplicationNumberingProfile>(SecurityOperations.Read, SecurityPermissionState.Allow);
        // Per-BO expiration alert thresholds — read at runtime; configuration UI is VisaOffice only.
        userRole.AddTypePermissionsRecursively<ExpirationAlertRule>(SecurityOperations.Read, SecurityPermissionState.Allow);
        {
            var expirationAlertPerm = userRole.TypePermissions.First(p => p.TargetType == typeof(ExpirationAlertRule));
            expirationAlertPerm.WriteState = SecurityPermissionState.Deny;
            expirationAlertPerm.CreateState = SecurityPermissionState.Deny;
            expirationAlertPerm.DeleteState = SecurityPermissionState.Deny;
        }

        // =====================================================================
        // NAVIGATION — Only explicitly allowed items are visible
        // Everything not listed here is denied by default.
        // =====================================================================

        // ApplicationProfileInstance group — only list views, no Progress or BusinessTrip
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/Application_Staged", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/Application_InProcess", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/Application_ViaMinistries", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/Application_DirectMigration", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(ApplicationProfileInstanceTemplateReadinessNavigation.PermissionPath, SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(ApplicationProfileInstanceTemplateReadinessNavigation.LegacyPermissionPath, SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/InvitationItem_Cakylyklar", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Invitations", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Invitations/Items/Employee", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Invitations/Items/FamilyMember", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/WorkPermits", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/WorkPermits/Items/Employee", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(
            @"Application/NavigationItems/Items/Application/Items/Application_ViaMinistries/Items/ApplicationItem_ViaMinistries",
            SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(
            @"Application/NavigationItems/Items/Application/Items/Application_DirectMigration/Items/ApplicationItem_DirectMigration",
            SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/Application", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/ApplicationItem", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/OfficerShell", SecurityPermissionState.Deny);

        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Configuration", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Configuration/Items/ApplicationProfileCatalog", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Configuration/Items/OrganizationCatalogs", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/ApplicationProfileCatalog", SecurityPermissionState.Deny);

        // Explicitly DENY ApplicationProfileInstance Progress, Business Trip and Pdf Generation Batch
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/ApplicationProfileInstanceProgress", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/BusinessTrip", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/PdfGenerationBatch", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/WordReportGenerationBatch", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Application/Items/PersonExportBatch", SecurityPermissionState.Deny);

        // Left nav hidden. Type grants above still allow these records from a person or application.
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Rejection", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Rejection/Items/Rejection", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Rejection/Items/RejectionItem", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Invitation", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Invitation/Items/Invitation", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Invitation/Items/InvitationItem", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/BorderZone", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/BorderZone/Items/BorderZone", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/BorderZone/Items/BorderZoneItem", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Visa Tracking", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Work Permit Tracking", SecurityPermissionState.Deny);

        // Operations — UserFeedback only (see EnsureUserFeedbackOfficerPermissions); runtime log + state inbox are admin-only.
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Operations", SecurityPermissionState.Allow);

        // Reports group stays; User Report Template list is Resminamalar-only (no left nav item).
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Reports", SecurityPermissionState.Allow);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Reports/Items/UserReportTemplate", SecurityPermissionState.Deny);

        userRole.AddTypePermissionsRecursively<BusinessObjects.ApplicationItemDocumentCopiesListHost>(
            SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<BusinessObjects.ApplicationReportPackageListHost>(
            SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<BusinessObjects.ApplicationItemReportPackageListHost>(
            SecurityOperations.Read, SecurityPermissionState.Allow);
        userRole.AddTypePermissionsRecursively<PersonIncompleteMarkOptions>(
            ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);

        // User feedback — officers: create via header; read own rows under Operations (see EnsureUserFeedbackOfficerPermissions).

        // MyDetails only from Default group
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/MyDetails", SecurityPermissionState.Allow);

        // Explicitly DENY everything else in Default group (screenshot 3)
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/AddressOfResidenceDocument", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/EmployeePositionHistoryDocument", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/BorderZoneItem", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/BusinessTripAddress", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/BusinessTripPlan", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/AuthorizedSignatory", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/ContractTemplate", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/Role", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/AuthorizedRepresentative", SecurityPermissionState.Deny);

        // Explicitly DENY entire Documents group (screenshot 1)
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Documents", SecurityPermissionState.Deny);

        // Explicitly DENY entire Employee group (screenshot 1)
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Employee", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Employee/Items/EmployeePositionHistory", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Employee/Items/EmployeeSalary", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Employee/Items/LocalEmployee", SecurityPermissionState.Deny);

        // Explicitly DENY entire Images group (screenshot 1)
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Images", SecurityPermissionState.Deny);

        // Explicitly DENY entire Lookup group — admin-only navigation (including all its sub-groups)
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup", SecurityPermissionState.Deny);

        // Explicitly DENY all Lookup navigation groups
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/Application/Config", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/Education/Config", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/General/Geography", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/Organization/Config", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/Passport/Config", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/Person/Config", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/Visa/Config", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/WorkPermit/Config", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Lookup/Invitation", SecurityPermissionState.Deny);
        userRole.AddNavigationPermission(@"Application/NavigationItems/Items/Auth", SecurityPermissionState.Deny);
    }

    // Keep report read permission available even for existing "Users" roles created before this rule.
    EnsureTypePermission<ReportDataV2>(userRole, SecurityOperations.Read, SecurityPermissionState.Allow);
    EnsureTypePermission<ReportVisibility>(userRole, SecurityOperations.Read, SecurityPermissionState.Allow);

    // Resminamalar user templates (seeded from Resources/Templates) — existing "Users" roles need read/write/create + navigation too.
    EnsureUserReportTemplateOfficerPermissions(userRole);

    // PDF filling relies on database-driven mappings (PdfFormMapping). Users must be able to read them.
    EnsureReadOnlyPermission<PdfFormMapping>(userRole);

    EnsureUsersOfficerNavigationPermissions(userRole);
    EnsureReportDashboardOfficerPermissions(userRole);

    // Users: EducationInstitution, Specialty, Position & Lodging — read/write/create only (no delete), including existing roles.
    EnsureReadWriteCreatePermission<EducationInstitution>(userRole);
    EnsureReadWriteCreatePermission<Specialty>(userRole);
    EnsureReadWriteCreatePermission<Position>(userRole);
    EnsureReadWriteCreatePermission<ActualPosition>(userRole);
    // Person.Subcontractor lookup: officers create/select subcontractors without Lookup navigation.
    EnsureReadWriteCreatePermission<Subcontractor>(userRole);
    EnsureReadWriteCreatePermission<Lodging>(userRole);
    EnsureReadWriteCreatePermission<Hotel>(userRole);
    EnsureReadWriteCreatePermission<AlternativeAddressesForInvitation>(userRole);
    EnsureReadWriteCreatePermission<InvitationAddress>(userRole);
    EnsureReadWriteCreatePermission<Hospital>(userRole);
    EnsureReadWriteCreatePermission<OtherSite>(userRole);
    EnsureReadWriteCreatePermission<Rejection>(userRole);
    EnsureReadWriteCreatePermission<RejectionItem>(userRole);
    EnsureReadWriteCreatePermission<Invitation>(userRole);
    EnsureReadWriteCreatePermission<InvitationItem>(userRole);
    EnsureReadWriteCreatePermission<BorderZone>(userRole);
    EnsureReadWriteCreatePermission<BorderZoneItem>(userRole);
    EnsureReadWriteCreatePermission<WorkPermit>(userRole);
    EnsureReadWriteCreatePermission<WorkPermitItem>(userRole);
    EnsureReadOnlyPermission<ForeignWorkerMaglumat>(userRole);
    EnsureReadWriteCreatePermission<FileData>(userRole);
    // Application.VisaPeriod lookup popup — officers add/edit periods without Lookup navigation.
    EnsureReadWriteCreatePermission<VisaPeriod>(userRole);
    EnsureReadWriteCreatePermission<CompanyProfile>(userRole);
    EnsureReadWriteCreatePermission<AuthorizedSignatory>(userRole);
    EnsureReadWriteCreatePermission<AuthorizedRepresentative>(userRole);
    EnsureTypePermission<BusinessObjects.OrganizationCatalogs.OrganizationCatalogsHost>(
        userRole, SecurityOperations.Read, SecurityPermissionState.Allow);
    EnsureTypePermission<BusinessObjects.PersonIntake.PersonIntakeWizardHost>(
        userRole, SecurityOperations.Read, SecurityPermissionState.Allow);
    // Address of residence: allow adding supporting documents inline (no Documents navigation group access needed).
    EnsureFullAccessRecursivePermission<AddressOfResidence>(userRole);
    EnsureFullAccessRecursivePermission<AddressOfResidenceDocument>(userRole);
    // Comma-separated multi-select popup catalogs — existing "Users" roles need CRUD (not only on first role create).
    EnsureCatalogManagePermission<BorderZoneName>(userRole);
    EnsureCatalogManagePermission<WorkPermittedLocationName>(userRole);
    // Visa family manual editor (Person.VisaApplicationFamilyMembersText): combo sources + employee save.
    EnsureFullAccessRecursivePermission<Person>(userRole);
    PersonIncompleteDataOfficerPermissions.Ensure(userRole);
    // Existing "Users" roles: allow diploma rows and aggregated documents (EducationDocument + File) like Passport.
    EnsureFullAccessRecursivePermission<Education>(userRole);
    // Linked records dialog: create and edit the person record, then pin it on the case.
    EnsureFullAccessRecursivePermission<Passport>(userRole);
    EnsureFullAccessRecursivePermission<Visa>(userRole);
    EnsureFullAccessRecursivePermission<EmployeePositionHistory>(userRole);
    EnsureFullAccessRecursivePermission<EmployeePositionHistoryDocument>(userRole);
    EnsureFullAccessRecursivePermission<EmployeeSalary>(userRole);
    // Person intake wizard: CV & files step and family relation documents (Other records).
    EnsureFullAccessRecursivePermission<PersonDocument>(userRole);
    EnsureFullAccessRecursivePermission<PersonFamilyRelationDocument>(userRole);
    EnsureFullAccessRecursivePermission<WorkDuty>(userRole);
    EnsureFullAccessRecursivePermission<TravelHistory>(userRole);
    EnsureReadOnlyPermission<City>(userRole);
    EnsureReadWriteCreatePermission<Department>(userRole);
    EnsureReadOnlyPermission<Region>(userRole);
    // Same for medical records under Person (MedicalRecordDocument / FileData not always covered by Person recursive grants in EF security).
    EnsureFullAccessRecursivePermission<MedicalRecord>(userRole);
    EnsureFullAccessRecursivePermission<MedicalRecordDocument>(userRole);
    EnsureFullAccessRecursivePermission<MedicalRecordImage>(userRole);

    // Users: lookup types — read only (explicit deny on Write/Create/Delete), including existing roles.
    EnsureReadOnlyPermission<EducationLevel>(userRole);
    EnsureReadOnlyPermission<Country>(userRole);
    EnsureReadOnlyPermission<Relationship>(userRole);
    EnsureReadOnlyPermission<Gender>(userRole);
    EnsureReadOnlyPermission<MaritalStatus>(userRole);
    EnsureReadOnlyPermission<PassportType>(userRole);
    EnsureReadOnlyPermission<VisaType>(userRole);
    EnsureReadOnlyPermission<VisaCategory>(userRole);
    EnsureReadOnlyPermission<VisaIssuedPlace>(userRole);
    EnsureReadOnlyPermission<ApplicationTypeFilter>(userRole);
    EnsureReadOnlyPermission<ApplicationType>(userRole);
    EnsureReadOnlyPermission<Urgency>(userRole);
    EnsureReadOnlyPermission<ApplicationNumberingProfile>(userRole);
    EnsureReadOnlyPermission<ExpirationAlertRule>(userRole);
    EnsureReadOnlyPermission<VisaIssueWindowSettings>(userRole);

    // ApplicationProfileInstance ListView process-tracking columns (status, approval/migration SLA).
    EnsureApplicationProcessTrackingReadPermissions(userRole, officerCanWriteProgress: true);

    EnsureUserFeedbackOfficerPermissions(userRole);
    EmailDocumentCopiesOfficerPermissions.Ensure(userRole);
    EnsureAdminOnlyOperationsDeny(userRole);

    return userRole;
}

        /// <summary>
        /// Parallel-period officers: same navigation as <see cref="CreateUserRole"/> but read-only on business data.
        /// Used while legacy VISA2015 remains system of record (see ON_PREM_IIS_MIGRATION_RUNBOOK).
        /// </summary>
        PermissionPolicyRole CreateUsersReadOnlyRole()
        {
            PermissionPolicyRole role = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(r => r.Name == "UsersReadOnly");
            if (role == null)
            {
                role = ObjectSpace.CreateObject<PermissionPolicyRole>();
                role.Name = "UsersReadOnly";
            }

            EnsureUsersOfficerNavigationPermissions(role);
            EnsureReportDashboardOfficerPermissions(role);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Operations", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Reports", SecurityPermissionState.Deny);
            EnsureUsersReadOnlyTypePermissions(role);
            EnsureAdminOnlyOperationsDeny(role);

            return role;
        }

        /// <summary>
        /// Report Dashboard home + all <c>vw_rd_*</c> view BOs for Users / UsersReadOnly / VisaOffice.
        /// Upgrades existing permission rows (Read + Navigate) via <see cref="ReportDashboardOfficerPermissions"/>.
        /// </summary>
        static void EnsureReportDashboardOfficerPermissions(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            ReportDashboardOfficerPermissions.Ensure(role);
            EnsureReportDashboardNavigation(role);
        }

        static void EnsureReportDashboardNavigation(PermissionPolicyRole role)
        {
            EnsureNavigationPermission(
                role,
                @"Application/NavigationItems/Items/ReportDashboard",
                SecurityPermissionState.Allow);
            foreach (var category in ReportDashboardCatalog.Categories)
            {
                EnsureNavigationPermission(
                    role,
                    ReportDashboardNavigationItems.PermissionPath(category),
                    SecurityPermissionState.Allow);
            }
        }

        /// <summary>Shared case-officer navigation for <c>Users</c> and <c>UsersReadOnly</c> roles.</summary>
        static void EnsureUsersOfficerNavigationPermissions(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            EnsureNavigationPermission(
                role,
                @"Application/NavigationItems/Items/ReportDashboard",
                SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_Staged", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_InProcess", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_ViaMinistries", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_DirectMigration", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, ApplicationProfileInstanceTemplateReadinessNavigation.PermissionPath, SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, ApplicationProfileInstanceTemplateReadinessNavigation.LegacyPermissionPath, SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/InvitationItem_Cakylyklar", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Invitations", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Invitations/Items/Employee", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Invitations/Items/FamilyMember", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/WorkPermits", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/WorkPermits/Items/Employee", SecurityPermissionState.Allow);
            EnsureNavigationPermission(
                role,
                @"Application/NavigationItems/Items/Application/Items/Application_ViaMinistries/Items/ApplicationItem_ViaMinistries",
                SecurityPermissionState.Allow);
            EnsureNavigationPermission(
                role,
                @"Application/NavigationItems/Items/Application/Items/Application_DirectMigration/Items/ApplicationItem_DirectMigration",
                SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/ApplicationItem", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/OfficerShell", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ApplicationProfileCatalog", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/OrganizationCatalogs", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ProjectContract", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/ApplicationProfileCatalog", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/ApplicationProfileInstanceProgress", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/BusinessTrip", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/PdfGenerationBatch", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/WordReportGenerationBatch", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/PersonExportBatch", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Rejection", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Rejection/Items/Rejection", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Rejection/Items/RejectionItem", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Invitation", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Invitation/Items/Invitation", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Invitation/Items/InvitationItem", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/BorderZone", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/BorderZone/Items/BorderZone", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/BorderZone/Items/BorderZoneItem", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Visa Tracking", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Work Permit Tracking", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/WorkPermit", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/WorkPermit/Items/WorkPermit", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/WorkPermit/Items/WorkPermitItem", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/WorkPermit/Items/ForeignWorkerMaglumat", SecurityPermissionState.Allow);

            // Top-level person lists (legacy-style; not under People). Temporary visitors stay off the left menu.
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employees", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employees/Items/Addresses", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employees/Items/Travel", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, EmployeeSearchViewIds.PermissionPath, SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/FamilyMembers", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/FamilyMembers/Items/Addresses", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/FamilyMembers/Items/Travel", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/TemporaryVisitors", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/People", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Operations", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Reports", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Reports/Items/UserReportTemplate", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/MyDetails", SecurityPermissionState.Allow);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/AddressOfResidenceDocument", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/EmployeePositionHistoryDocument", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/BorderZoneItem", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/BusinessTripAddress", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/BusinessTripPlan", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/AuthorizedSignatory", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/ContractTemplate", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/Role", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/AuthorizedRepresentative", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Documents", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employee", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employee/Items/EmployeePositionHistory", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employee/Items/EmployeeSalary", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employee/Items/LocalEmployee", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Images", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Application/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Education/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/General/Geography", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Organization/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Passport/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Person/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Visa/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/WorkPermit/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Invitation", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Auth", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/System/Items/ExpirationAlertRule", SecurityPermissionState.Deny);
        }

        static void EnsureUsersReadOnlyTypePermissions(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            EnsureReadOnlyPermission<Person>(role);
            EnsureReadOnlyPermission<ApplicationProfileInstance>(role);
            // ApplicationItem BO removed
            EnsureReadOnlyPermission<Passport>(role);
            EnsureReadOnlyPermission<Visa>(role);
            EnsureReadOnlyPermission<Education>(role);
            EnsureReadOnlyPermission<MedicalRecord>(role);
            EnsureReadOnlyPermission<MedicalRecordDocument>(role);
            EnsureReadOnlyPermission<MedicalRecordImage>(role);
            EnsureReadOnlyPermission<Invitation>(role);
            EnsureReadOnlyPermission<InvitationItem>(role);
            EnsureReadOnlyPermission<BorderZone>(role);
            EnsureReadOnlyPermission<BorderZoneItem>(role);
            EnsureReadOnlyPermission<EducationInstitution>(role);
            EnsureReadOnlyPermission<Specialty>(role);
            EnsureReadOnlyPermission<Lodging>(role);
            EnsureReadOnlyPermission<Hotel>(role);
            EnsureReadOnlyPermission<Hospital>(role);
            EnsureReadOnlyPermission<OtherSite>(role);
            EnsureReadOnlyPermission<Rejection>(role);
            EnsureReadOnlyPermission<RejectionItem>(role);
            EnsureReadOnlyPermission<WorkPermit>(role);
            EnsureReadOnlyPermission<WorkPermitItem>(role);
            EnsureReadOnlyPermission<ForeignWorkerMaglumat>(role);
            EnsureReadOnlyPermission<FileData>(role);
            EnsureReadOnlyPermission<Position>(role);
            EnsureReadOnlyPermission<ActualPosition>(role);
            EnsureReadOnlyPermission<Subcontractor>(role);
            EnsureReadOnlyPermission<AddressOfResidence>(role);
            EnsureReadOnlyPermission<AddressOfResidenceDocument>(role);
            EnsureReadOnlyPermission<EmployeePositionHistoryDocument>(role);
            EnsureReadOnlyPermission<EmployeePositionHistory>(role);
            EnsureReadOnlyPermission<EmployeeSalary>(role);
            EnsureReadOnlyPermission<WorkDuty>(role);
            EnsureReadOnlyPermission<TravelHistory>(role);
            EnsureReadOnlyPermission<City>(role);
            EnsureReadOnlyPermission<BorderZoneName>(role);
            EnsureReadOnlyPermission<WorkPermittedLocationName>(role);
            EnsureReadOnlyPermission<UserReportTemplate>(role);
            EnsureReadOnlyPermission<UserReportPlaceholder>(role);
            EnsureReadOnlyPermission<UserReportTemplateApplicationType>(role);
            EnsureReadOnlyPermission<UserReportTemplateApplicationTypeGroup>(role);
            EnsureReadOnlyPermission<UserReportTemplateProjectContract>(role);
            EnsureReadOnlyPermission<ApplicationTypeGroup>(role);
            EnsureReadOnlyPermission<ApplicationTypeGroupMember>(role);
            EnsureReadOnlyPermission<PdfGenerationBatch>(role);
            EnsureReadOnlyPermission<WordReportGenerationBatch>(role);
            EnsureReadOnlyPermission<PersonExportBatch>(role);

            EnsureReadOnlyPermission<ApplicationTypeFilter>(role);
            EnsureReadOnlyPermission<ApplicationType>(role);
            EnsureReadOnlyPermission<CheckPoint>(role);
            EnsureReadOnlyPermission<Country>(role);
            EnsureReadOnlyPermission<Department>(role);
            EnsureReadOnlyPermission<EducationLevel>(role);
            EnsureReadOnlyPermission<Gender>(role);
            EnsureReadOnlyPermission<MaritalStatus>(role);
            EnsureReadOnlyPermission<PassportType>(role);
            EnsureReadOnlyPermission<PurposeOfTravel>(role);
            EnsureReadOnlyPermission<Region>(role);
            EnsureReadOnlyPermission<Relationship>(role);
            EnsureReadOnlyPermission<Urgency>(role);
            EnsureReadOnlyPermission<ValidityDuration>(role);
            EnsureReadOnlyPermission<VisaCategory>(role);
            EnsureReadOnlyPermission<VisaIssuedPlace>(role);
            EnsureReadOnlyPermission<VisaPeriod>(role);
            EnsureReadOnlyPermission<VisaType>(role);
            EnsureReadOnlyPermission<WorkPermitLocation>(role);
            EnsureReadOnlyPermission<MovementPermitLocation>(role);
            EnsureReadOnlyPermission<BorderZoneLocation>(role);
            EnsureReadOnlyPermission<ApplicationNumberingProfile>(role);
            EnsureReadOnlyPermission<CompanyProfile>(role);
            EnsureReadOnlyPermission<AuthorizedSignatory>(role);
            EnsureReadOnlyPermission<AuthorizedRepresentative>(role);
            EnsureTypePermission<BusinessObjects.OrganizationCatalogs.OrganizationCatalogsHost>(
                role, SecurityOperations.Read, SecurityPermissionState.Allow);
            // Person intake wizard opens view-only for readers (no Write on Person); child steps need Read.
            EnsureTypePermission<BusinessObjects.PersonIntake.PersonIntakeWizardHost>(
                role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureReadOnlyPermission<PersonPendingItem>(role);
            EnsureReadOnlyPermission<PersonDocument>(role);
            EnsureReadOnlyPermission<PersonFamilyRelationDocument>(role);
            EnsureReadOnlyPermission<ExpirationAlertRule>(role);
            EnsureReadOnlyPermission<VisaIssueWindowSettings>(role);
            EnsureReadOnlyPermission<PdfFormMapping>(role);

            // Same process-tracking reads as Users (status + approval/migration SLA columns); no write.
            EnsureApplicationProcessTrackingReadPermissions(role, officerCanWriteProgress: false);

            EnsureTypePermission<ReportDataV2>(role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureTypePermission<ReportVisibility>(role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureTypePermission<BusinessObjects.ApplicationItemDocumentCopiesListHost>(role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureTypePermission<BusinessObjects.ApplicationReportPackageListHost>(role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureTypePermission<BusinessObjects.ApplicationItemReportPackageListHost>(role, SecurityOperations.Read, SecurityPermissionState.Allow);

            EnsureDenyTypeAccess<UserFeedback>(role);
        }

        /// <summary>
        /// Grants types needed to display ApplicationProfileInstance ListView process-tracking columns
        /// (Current status, Approval/Migration working days &amp; deadlines). No Configuration navigation.
        /// Shared by <c>Users</c> and <c>UsersReadOnly</c> (reader officers).
        /// </summary>
        /// <param name="officerCanWriteProgress">
        /// When true (Users): officers may create/update progress, approval snapshots, and <c>ProjectContract</c>.
        /// When false (UsersReadOnly): progress, snapshots, and <c>ProjectContract</c> are read-only.
        /// </param>
        static void EnsureApplicationProcessTrackingReadPermissions(PermissionPolicyRole role, bool officerCanWriteProgress)
        {
            if (role == null)
                return;

            EnsureReadOnlyPermission<ApplicationState>(role);
            EnsureReadOnlyPermission<ApplicationLocation>(role);
            EnsureReadOnlyPermission<MigrationService>(role);
            // Approval deadline / working days — Application.ApprovalLegSnapshots
            EnsureReadOnlyPermission<ApprovingMinistry>(role);
            EnsureReadOnlyPermission<ApprovalLegProfile>(role);
            EnsureReadOnlyPermission<ApplicationProfile>(role);
            EnsureFullAccessRecursivePermission<ApplicationProfilePickerShelf>(role);
            EnsureReadOnlyPermission<ApplicationProfileApprovalLeg>(role);
            EnsureReadOnlyPermission<ApplicationProfileApprovalLegVersion>(role);
            EnsureReadOnlyPermission<ApplicationProfileTemplate>(role);
            EnsureReadOnlyPermission<ApplicationProfileProgressStateSetting>(role);
            EnsureReadOnlyPermission<ApprovalLegProfileMinistryLeg>(role);

            if (officerCanWriteProgress)
            {
                // Join / Save on Linked records rewrites the pinned record. Readers stay read-only.
                EnsureFullAccessRecursivePermission<ApplicationProfileInstancePersonResolvedLink>(role);
                // Process-tracking still needs Read; officers also edit contract title, note, and active flag.
                EnsureOfficerCanAssignApplicationProfile(role);
                // Create template (yellow marks) checks Write on ApplicationProfileTemplate.
                EnsureReadWriteCreatePermission<ApplicationProfileTemplate>(role);
                EnsureReadWriteCreatePermission<ProjectContract>(role);
                EnsureFullAccessRecursivePermission<ApplicationProfileInstanceProgress>(role);
                EnsureReadWriteCreatePermission<ApplicationProfileInstanceApprovalLegSnapshot>(role);
                EnsureReadWriteCreatePermission<ApplicationProfileInstanceExclusion>(role);
                EnsureReadWriteCreatePermission<ApplicationProfileInstanceExclusionPerson>(role);
                EnsureFullAccessRecursivePermission<ApplicationProfileInstanceExclusionTemplate>(role);
            }
            else
            {
                EnsureReadOnlyPermission<ApplicationProfileInstancePersonResolvedLink>(role);
                EnsureReadOnlyPermission<ProjectContract>(role);
                EnsureReadOnlyPermission<ApplicationProfileInstanceProgress>(role);
                EnsureReadOnlyPermission<ApplicationProfileInstanceApprovalLegSnapshot>(role);
                EnsureReadOnlyPermission<ApplicationProfileInstanceExclusion>(role);
                EnsureReadOnlyPermission<ApplicationProfileInstanceExclusionPerson>(role);
                EnsureReadOnlyPermission<ApplicationProfileInstanceExclusionTemplate>(role);
            }
        }

        /// <summary>
        /// Officers set <see cref="ApplicationProfileInstance.ApplicationProfile"/> on create.
        /// That updates <see cref="ApplicationProfile.Instances"/>. A type-level Write Deny on the profile
        /// blocks the save. Keep the catalog read-only except that collection.
        /// Member Write must use an empty criteria: <c>AssociationPermissionsMode.Auto</c> does not
        /// apply a criteria-based grant to the other side of the association, so the instance property stays denied.
        /// </summary>
        static void EnsureOfficerCanAssignApplicationProfile(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            var typePerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == typeof(ApplicationProfile));
            if (typePerm == null)
            {
                role.AddTypePermissionsRecursively<ApplicationProfile>(SecurityOperations.Read, SecurityPermissionState.Allow);
                typePerm = role.TypePermissions.First(p => p.TargetType == typeof(ApplicationProfile));
            }

            typePerm.ReadState = SecurityPermissionState.Allow;
            // Explicit Write Deny wins over a member Allow (IsAllowPermissionPriority is false).
            typePerm.WriteState = null;
            typePerm.CreateState = SecurityPermissionState.Deny;
            typePerm.DeleteState = SecurityPermissionState.Deny;

            EnsureAssociationMemberWrite<ApplicationProfile>(role, nameof(ApplicationProfile.Instances));
            // Create from yellow marks appends the new row to this collection.
            EnsureAssociationMemberWrite<ApplicationProfile>(role, nameof(ApplicationProfile.NestedTemplates));
            EnsureAssociationMemberWrite<ApplicationProfile>(role, nameof(ApplicationProfile.PickerShelves));
            // The property named in the security error. Both sides are required when a criteria was involved.
            EnsureAssociationMemberWrite<ApplicationProfileInstance>(role, nameof(ApplicationProfileInstance.ApplicationProfile));
        }

        static void EnsureAssociationMemberWrite<T>(PermissionPolicyRole role, string memberName) where T : class
        {
            var typePerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == typeof(T));
            if (typePerm == null)
                return;

            var matches = typePerm.MemberPermissions
                .Where(mp => string.Equals(mp.Members, memberName, StringComparison.Ordinal))
                .ToList();
            if (matches.Count == 0)
            {
                role.AddMemberPermission<T>(
                    SecurityOperations.Write,
                    memberName,
                    string.Empty,
                    SecurityPermissionState.Allow);
                return;
            }

            foreach (var memberPerm in matches)
            {
                memberPerm.WriteState = SecurityPermissionState.Allow;
                // A lambda criteria ("True") blocks automatic permission on the other association end.
                if (!string.IsNullOrEmpty(memberPerm.Criteria))
                    memberPerm.Criteria = string.Empty;
            }
        }

        static void EnsureDenyTypeAccess<T>(PermissionPolicyRole role) where T : class
        {
            if (role == null)
                return;

            var targetType = typeof(T);
            var existing = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (existing != null)
            {
                existing.ReadState = SecurityPermissionState.Deny;
                existing.WriteState = SecurityPermissionState.Deny;
                existing.CreateState = SecurityPermissionState.Deny;
                existing.DeleteState = SecurityPermissionState.Deny;
            }
            else
            {
                role.AddTypePermissionsRecursively<T>(SecurityOperations.Read, SecurityPermissionState.Deny);
            }
        }

        private static void EnsureNavigationPermission(PermissionPolicyRole role, string itemPath, SecurityPermissionState state)
        {
            var existingPermission = role.NavigationPermissions.FirstOrDefault(p => p.ItemPath == itemPath);
            if (existingPermission == null)
            {
                role.AddNavigationPermission(itemPath, state);
            }
            else
            {
                existingPermission.NavigateState = state;
            }
        }

        private static void EnsureTypePermission<T>(PermissionPolicyRole role, string operation, SecurityPermissionState state) where T : class
        {
            var targetType = typeof(T);
            var existingPermission = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (existingPermission == null)
            {
                role.AddTypePermission<T>(operation, state);
            }
        }

        private static void EnsureReadOnlyPermission<T>(PermissionPolicyRole role) where T : class
        {
            var targetType = typeof(T);
            var existingPerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (existingPerm != null)
            {
                existingPerm.ReadState = SecurityPermissionState.Allow;
                existingPerm.WriteState = SecurityPermissionState.Deny;
                existingPerm.CreateState = SecurityPermissionState.Deny;
                existingPerm.DeleteState = SecurityPermissionState.Deny;
            }
            else
            {
                role.AddTypePermissionsRecursively<T>(SecurityOperations.Read, SecurityPermissionState.Allow);
                var newPerm = role.TypePermissions.First(p => p.TargetType == typeof(T));
                newPerm.WriteState = SecurityPermissionState.Deny;
                newPerm.CreateState = SecurityPermissionState.Deny;
                newPerm.DeleteState = SecurityPermissionState.Deny;
            }
        }

        private static void EnsureReadWriteOnlyPermission<T>(PermissionPolicyRole role) where T : class
        {
            var targetType = typeof(T);
            var existingPerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (existingPerm != null)
            {
                existingPerm.ReadState = SecurityPermissionState.Allow;
                existingPerm.WriteState = SecurityPermissionState.Allow;
                existingPerm.CreateState = SecurityPermissionState.Deny;
                existingPerm.DeleteState = SecurityPermissionState.Deny;
            }
            else
            {
                role.AddTypePermissionsRecursively<T>(SecurityOperations.Read, SecurityPermissionState.Allow);
                var newPerm = role.TypePermissions.First(p => p.TargetType == targetType);
                newPerm.WriteState = SecurityPermissionState.Allow;
                newPerm.CreateState = SecurityPermissionState.Deny;
                newPerm.DeleteState = SecurityPermissionState.Deny;
            }
        }

        private static void EnsureReadWriteCreatePermission<T>(PermissionPolicyRole role) where T : class
        {
            var targetType = typeof(T);
            var existingPerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (existingPerm != null)
            {
                existingPerm.ReadState = SecurityPermissionState.Allow;
                existingPerm.WriteState = SecurityPermissionState.Allow;
                existingPerm.CreateState = SecurityPermissionState.Allow;
                existingPerm.DeleteState = null;
                existingPerm.NavigateState = SecurityPermissionState.Allow;
            }
            else
            {
                role.AddTypePermissionsRecursively<T>(ReadWriteCreateWithoutDelete, SecurityPermissionState.Allow);
                var newPerm = role.TypePermissions.First(p => p.TargetType == targetType);
                newPerm.NavigateState = SecurityPermissionState.Allow;
            }
        }

        /// <summary>Read, Write, Create, Delete for user-managed comma-separated catalog BOs (multi-select popup).</summary>
        private static void EnsureCatalogManagePermission<T>(PermissionPolicyRole role) where T : class
        {
            var targetType = typeof(T);
            var existingPerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (existingPerm != null)
            {
                existingPerm.ReadState = SecurityPermissionState.Allow;
                existingPerm.WriteState = SecurityPermissionState.Allow;
                existingPerm.CreateState = SecurityPermissionState.Allow;
                existingPerm.DeleteState = SecurityPermissionState.Allow;
            }
            else
            {
                role.AddTypePermissionsRecursively<T>(ReadWriteCreateDelete, SecurityPermissionState.Allow);
            }
        }

        /// <summary>Matches new-role grants for <see cref="Passport"/> / <see cref="Visa"/> — full recursive access for existing roles.</summary>
        private static void EnsureFullAccessRecursivePermission<T>(PermissionPolicyRole role) where T : class
        {
            var targetType = typeof(T);
            var existingPerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (existingPerm != null)
            {
                existingPerm.ReadState = SecurityPermissionState.Allow;
                existingPerm.WriteState = SecurityPermissionState.Allow;
                existingPerm.CreateState = SecurityPermissionState.Allow;
                existingPerm.DeleteState = SecurityPermissionState.Allow;
            }
            else
            {
                role.AddTypePermissionsRecursively<T>(SecurityOperations.FullAccess, SecurityPermissionState.Allow);
            }
        }

        PermissionPolicyRole CreateDefaultRole()
        {
            PermissionPolicyRole defaultRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(role => role.Name == "Default");
            if (defaultRole == null)
            {
                defaultRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
                defaultRole.Name = "Default";

                defaultRole.AddObjectPermissionFromLambda<ApplicationUser>(SecurityOperations.Read, cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
                defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/MyDetails", SecurityPermissionState.Allow);
                defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, "ChangePasswordOnFirstLogon", cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
                defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, "StoredPassword", cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
                defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, "PreferredCulture", cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
                ApplicationUserThemePreferencePermissions.EnsureSelfWrite(defaultRole);
            ApplicationUserCaseWorkspaceLayoutPermissions.EnsureSelfWrite(defaultRole);
                defaultRole.AddTypePermissionsRecursively<PermissionPolicyRole>(SecurityOperations.Read, SecurityPermissionState.Deny);
                defaultRole.AddObjectPermission<ModelDifference>(SecurityOperations.ReadWriteAccess, "UserId = ToStr(CurrentUserId())", SecurityPermissionState.Allow);
                defaultRole.AddObjectPermission<ModelDifferenceAspect>(SecurityOperations.ReadWriteAccess, "Owner.UserId = ToStr(CurrentUserId())", SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<ModelDifference>(SecurityOperations.Create, SecurityPermissionState.Allow);
                defaultRole.AddTypePermissionsRecursively<ModelDifferenceAspect>(SecurityOperations.Create, SecurityPermissionState.Allow);
                defaultRole.AddTypePermission<AuditDataItemPersistent>(SecurityOperations.Read, SecurityPermissionState.Deny);
                defaultRole.AddObjectPermissionFromLambda<AuditDataItemPersistent>(SecurityOperations.Read, a => a.UserObject.Key == CurrentUserIdOperator.CurrentUserId().ToString(), SecurityPermissionState.Allow);
                defaultRole.AddTypePermission<AuditEFCoreWeakReference>(SecurityOperations.Read, SecurityPermissionState.Allow);
            }
            return defaultRole;
        }

        static void EnsurePreferredCultureSelfWritePermission(PermissionPolicyRole defaultRole)
        {
            if (defaultRole == null)
            {
                return;
            }

            const string memberName = nameof(ApplicationUser.PreferredCulture);
            bool alreadyGranted = defaultRole.TypePermissions
                .SelectMany(tp => tp.MemberPermissions)
                .Any(mp => string.Equals(mp.Members, memberName, StringComparison.Ordinal));
            if (alreadyGranted)
            {
                return;
            }

            defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(
                SecurityOperations.Write,
                memberName,
                cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(),
                SecurityPermissionState.Allow);
        }

        /// <summary>
        /// Tenant JSON organization catalogs + project contracts (not global Lookup catalogs).
        /// Company / Signatory / Representative allow Create; numbering stays a singleton (no create/delete).
        /// </summary>
        static void EnsureVisaOfficeConfigurationPermissions(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            EnsureReadWriteCreatePermission<CompanyProfile>(role);
            EnsureReadWriteCreatePermission<AuthorizedSignatory>(role);
            EnsureReadWriteCreatePermission<AuthorizedRepresentative>(role);
            EnsureReadWriteOnlyPermission<ApplicationNumberingProfile>(role);
            EnsureReadWriteCreatePermission<ProjectContract>(role);
            EnsureReadWriteCreatePermission<ApprovingMinistry>(role);
            EnsureReadWriteCreatePermission<ApprovalLegProfile>(role);
            EnsureFullAccessRecursivePermission<ApplicationProfile>(role);
            EnsureFullAccessRecursivePermission<ApplicationProfileApprovalLeg>(role);
            EnsureFullAccessRecursivePermission<ApplicationProfileApprovalLegVersion>(role);
            EnsureFullAccessRecursivePermission<ApplicationProfileTemplate>(role);
            EnsureFullAccessRecursivePermission<ApplicationProfileProgressStateSetting>(role);
            EnsureReadWriteCreatePermission<FileData>(role);
            EnsureTypePermission<BusinessObjects.OrganizationCatalogs.OrganizationCatalogsHost>(
                role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureTypePermission<ReportDataV2>(role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureTypePermission<ReportVisibility>(role, SecurityOperations.Read, SecurityPermissionState.Allow);
            EnsureReadOnlyPermission<PdfFormMapping>(role);
            EnsureFullAccessRecursivePermission<SystemSettings>(role);
            EnsureFullAccessRecursivePermission<MinistryReviewSlaSettings>(role);
            EnsureFullAccessRecursivePermission<WorkPermitQuotaSettings>(role);
            EnsureFullAccessRecursivePermission<VisaIssueWindowSettings>(role);
            EnsureFullAccessRecursivePermission<Visa2026.Module.BusinessObjects.Email.EmailSmtpSettings>(role);
            EnsureReadWriteOnlyPermission<ExpirationAlertRule>(role);
            // Link types on Configuration screens that still need ApplicationType read.
            EnsureTypePermission<ApplicationType>(role, SecurityOperations.Read, SecurityPermissionState.Allow);
        }

        /// <summary>Navigation for visa office — Configuration screens, Resminamalar templates; not case processing.</summary>
        static void EnsureVisaOfficeNavigationPermissions(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/CompanyProfile", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/AuthorizedSignatory", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/AuthorizedRepresentative", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ApplicationNumberingProfile", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/MinistryReviewSlaSettings", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/WorkPermitQuotaSettings", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/VisaIssueWindowSettings", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/EmailSmtpSettings", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ExpirationAlertRule", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/SystemSettings", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ProjectContract", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ApprovingMinistry", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ApprovalLegProfile", SecurityPermissionState.Allow);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Education", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Housing", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Medical", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Person", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Passport", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Visa", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Application/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Education/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/General/Geography", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Organization/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Passport/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Person/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Visa/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/WorkPermit/Config", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Lookup/Invitation", SecurityPermissionState.Deny);

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/ApplicationProfileCatalog", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_Staged", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_InProcess", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_ViaMinistries", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/Application_DirectMigration", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, ApplicationProfileInstanceTemplateReadinessNavigation.PermissionPath, SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, ApplicationProfileInstanceTemplateReadinessNavigation.LegacyPermissionPath, SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Application/Items/OfficerShell", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/ApplicationProfileCatalog", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Configuration/Items/OrganizationCatalogs", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employees", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, EmployeeSearchViewIds.PermissionPath, SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/FamilyMembers", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/TemporaryVisitors", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/People", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Employee", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Documents", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Images", SecurityPermissionState.Deny);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Auth", SecurityPermissionState.Deny);
        }

        /// <summary>
        /// Officers maintain Resminamalar custom templates. The left-nav list stays hidden.
        /// </summary>
        static void EnsureUserReportTemplateOfficerPermissions(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            EnsureReadWriteCreatePermission<UserReportTemplate>(role);
            EnsureFullAccessRecursivePermission<UserReportPlaceholder>(role);
            EnsureReadWriteCreatePermission<UserReportTemplateApplicationType>(role);
            EnsureReadWriteCreatePermission<UserReportTemplateApplicationTypeGroup>(role);
            EnsureReadWriteCreatePermission<UserReportTemplateProjectContract>(role);
            EnsureReadOnlyPermission<ApplicationTypeGroup>(role);
            EnsureReadOnlyPermission<ApplicationTypeGroupMember>(role);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Reports", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Reports/Items/UserReportTemplate", SecurityPermissionState.Deny);
        }

        /// <summary>
        /// Officers submit feedback from the header dialog; they may read only their own rows (read-only list/detail).
        /// Administrators retain full access via <see cref="PermissionPolicyRole.IsAdministrative"/>.
        /// </summary>
        static void EnsureUserFeedbackOfficerPermissions(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            var targetType = typeof(UserFeedback);
            var typePerm = role.TypePermissions.FirstOrDefault(p => p.TargetType == targetType);
            if (typePerm == null)
            {
                role.AddTypePermissionsRecursively<UserFeedback>(SecurityOperations.Create, SecurityPermissionState.Allow);
                typePerm = role.TypePermissions.First(p => p.TargetType == targetType);
            }
            else
            {
                typePerm.CreateState = SecurityPermissionState.Allow;
            }

            typePerm.ReadState = SecurityPermissionState.Deny;
            typePerm.WriteState = SecurityPermissionState.Deny;
            typePerm.DeleteState = SecurityPermissionState.Deny;

            if (!typePerm.ObjectPermissions.Any(op => op.ReadState == SecurityPermissionState.Allow))
            {
                role.AddObjectPermissionFromLambda<UserFeedback>(
                    SecurityOperations.Read,
                    f => f.SubmittedBy.ID == (Guid)CurrentUserIdOperator.CurrentUserId(),
                    SecurityPermissionState.Allow);
            }

            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Operations/Items/UserFeedback", SecurityPermissionState.Allow);
            EnsureNavigationPermission(role, @"Application/NavigationItems/Items/Default/Items/UserFeedback", SecurityPermissionState.Deny);
        }

        /// <summary>
        /// ApplicationProfileInstance runtime log, state-notification inbox, and Import reimport history —
        /// super administrators only (<see cref="PermissionPolicyRole.IsAdministrative"/>).
        /// </summary>
        static void EnsureAdminOnlyOperationsDeny(PermissionPolicyRole role)
        {
            if (role == null)
                return;

            DenyTypeRead<ApplicationRuntimeLog>(role);
            DenyTypeRead<BoStateNotificationInboxHost>(role);
            DenyTypeRead<ImportReimportHistoryHost>(role);

            EnsureNavigationPermission(
                role,
                @"Application/NavigationItems/Items/Operations/Items/ApplicationRuntimeLog",
                SecurityPermissionState.Deny);
            EnsureNavigationPermission(
                role,
                @"Application/NavigationItems/Items/Operations/Items/StateNotifications",
                SecurityPermissionState.Deny);
            EnsureNavigationPermission(
                role,
                @"Application/NavigationItems/Items/Operations/Items/ImportReimportHistory",
                SecurityPermissionState.Deny);
        }

        static void DenyTypeRead<T>(PermissionPolicyRole role) where T : class
        {
            var targetType = typeof(T);
            var existing = role.TypePermissions.FirstOrDefault(tp => tp.TargetType == targetType);
            if (existing != null)
                existing.ReadState = SecurityPermissionState.Deny;
            else
                role.AddTypePermissionsRecursively<T>(SecurityOperations.Read, SecurityPermissionState.Deny);
        }
    }
}
