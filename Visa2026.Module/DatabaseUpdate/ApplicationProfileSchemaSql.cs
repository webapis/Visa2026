using System;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// Idempotent SQL for <see cref="BusinessObjects.ApplicationProfile"/> tables and
/// <see cref="BusinessObjects.ApplicationProfileInstance.ApplicationProfile"/> FK column.
/// Host-start heal when ModuleUpdater is skipped (ModuleInfo already current).
/// </summary>
public static class ApplicationProfileSchemaSql
{
    internal const string EnsureSchemaPostgres = """
        CREATE TABLE IF NOT EXISTS "ApplicationProfiles" (
            "ID" uuid NOT NULL,
            "GCRecord" integer NOT NULL DEFAULT 0,
            "OptimisticLockField" integer NOT NULL DEFAULT 0,
            "Name" character varying(200) NOT NULL DEFAULT '',
            "Description" character varying(1000) NULL,
            "Code" character varying(64) NOT NULL DEFAULT '',
            "SelectionCode" character varying(3) NULL,
            "ProgressRoute" integer NOT NULL DEFAULT 0,
            "ForEmployee" boolean NOT NULL DEFAULT true,
            "ForFamilyMember" boolean NOT NULL DEFAULT false,
            "ForTemporaryVisitor" boolean NOT NULL DEFAULT false,
            "ActionFamily" integer NOT NULL DEFAULT 0,
            "RegistrationKind" integer NOT NULL DEFAULT 0,
            "ProduceInvitation" boolean NOT NULL DEFAULT false,
            "ProduceWorkPermit" boolean NOT NULL DEFAULT false,
            "ProduceVisa" boolean NOT NULL DEFAULT false,
            "ProduceBorderZone" boolean NOT NULL DEFAULT false,
            "ProduceWorkLocation" boolean NOT NULL DEFAULT false,
            "ProduceRejection" boolean NOT NULL DEFAULT false,
            "CancelInvitations" boolean NOT NULL DEFAULT false,
            "CancelWorkPermits" boolean NOT NULL DEFAULT false,
            "CancelVisas" boolean NOT NULL DEFAULT false,
            "CancelBorderZonePermits" boolean NOT NULL DEFAULT false,
            "CancelApplicationProfileInstances" boolean NOT NULL DEFAULT false,
            "ChangeInvitations" boolean NOT NULL DEFAULT false,
            "ChangeWorkPermits" boolean NOT NULL DEFAULT false,
            "ChangeVisas" boolean NOT NULL DEFAULT false,
            "ChangeBorderZonePermits" boolean NOT NULL DEFAULT false,
            "ChangeApplicationProfileInstances" boolean NOT NULL DEFAULT false,
            "RequireVisaType" boolean NOT NULL DEFAULT false,
            "DefaultVisaTypeId" uuid NULL,
            "RequireVisaCategory" boolean NOT NULL DEFAULT false,
            "DefaultVisaCategoryId" uuid NULL,
            "RequireVisaPeriod" boolean NOT NULL DEFAULT false,
            "DefaultVisaPeriodId" uuid NULL,
            "RequireBorderZone" boolean NOT NULL DEFAULT false,
            "DefaultBorderZoneLocation" character varying(500) NULL,
            "RequireMigrationService" boolean NOT NULL DEFAULT false,
            "DefaultMigrationServiceId" uuid NULL,
            "RequireStartDate" boolean NOT NULL DEFAULT false,
            "RequireEndDate" boolean NOT NULL DEFAULT false,
            "RequireRegion" boolean NOT NULL DEFAULT false,
            "DefaultRegionId" uuid NULL,
            "RequireCity" boolean NOT NULL DEFAULT false,
            "DefaultCityId" uuid NULL,
            "RequireRegionCity" boolean NOT NULL DEFAULT false,
            "RequireBusinessTripAddress" boolean NOT NULL DEFAULT false,
            "RequireInvitationAddress" boolean NOT NULL DEFAULT false,
            "RequireInvitationPlace" boolean NOT NULL DEFAULT false,
            "RequireAddress1" boolean NOT NULL DEFAULT false,
            "RequireAddress2" boolean NOT NULL DEFAULT false,
            "SyncPersonSavedDetails" boolean NOT NULL DEFAULT false,
            "DefaultBusinessTripAddressId" uuid NULL,
            "RequirePurpose" boolean NOT NULL DEFAULT false,
            "DefaultPurpose" character varying(700) NULL,
            "RequireProject" boolean NOT NULL DEFAULT false,
            "DefaultProjectContractId" uuid NULL,
            "RequireDepartment" boolean NOT NULL DEFAULT false,
            "DefaultDepartmentId" uuid NULL,
            "RequireUrgency" boolean NOT NULL DEFAULT false,
            "DefaultUrgencyId" uuid NULL,
            "RequireWorkPermitLocation" boolean NOT NULL DEFAULT false,
            "DefaultWorkPermitLocation" character varying(500) NULL,
            "RequireProcessNumber" boolean NOT NULL DEFAULT false,
            "ProgressStepVisibility" text NULL,
            "RequireEntryDate" boolean NOT NULL DEFAULT false,
            "RequireEntryCheckPoint" boolean NOT NULL DEFAULT false,
            "DefaultEntryCheckPointId" uuid NULL,
            "RequireTargetApplicationProfileInstance" boolean NOT NULL DEFAULT false,
            "RequireSubmitToOrganization" boolean NOT NULL DEFAULT false,
            "RequireContractorMinistry" boolean NOT NULL DEFAULT false,
            "DefaultAuthorizedSignatoryId" uuid NULL,
            "DefaultVisaRepresentativeId" uuid NULL,
            "MinistrySlaDays" integer NOT NULL DEFAULT 14,
            "MigrationSlaDays" integer NOT NULL DEFAULT 14,
            "ExpectedTemplateCount" integer NULL,
            "RequirePersonPassport" boolean NOT NULL DEFAULT true,
            "RequirePersonEducation" boolean NOT NULL DEFAULT false,
            "RequirePersonPosition" boolean NOT NULL DEFAULT false,
            "RequirePersonAddressOfResidence" boolean NOT NULL DEFAULT false,
            "RequirePersonVisa" boolean NOT NULL DEFAULT false,
            "RequirePersonInvitationItem" boolean NOT NULL DEFAULT false,
            "RequirePersonWorkPermitItem" boolean NOT NULL DEFAULT false,
            "RequirePersonBorderZoneItem" boolean NOT NULL DEFAULT false,
            "RequirePersonSalary" boolean NOT NULL DEFAULT false,
            "RequirePersonMedical" boolean NOT NULL DEFAULT false,
            "RequirePersonRejectionItem" boolean NOT NULL DEFAULT false,
            "RequirePersonTravelHistory" boolean NOT NULL DEFAULT false,
            "PersonPassportLastCount" integer NOT NULL DEFAULT 1,
            "PersonVisaLastCount" integer NOT NULL DEFAULT 1,
            "PersonInvitationItemLastCount" integer NOT NULL DEFAULT 1,
            "PersonWorkPermitItemLastCount" integer NOT NULL DEFAULT 1,
            "PersonBorderZoneItemLastCount" integer NOT NULL DEFAULT 1,
            "PersonAddressOfResidenceMaxCount" integer NOT NULL DEFAULT 1,
            "ApplicabilityCriteria" text NULL,
            "IsActive" boolean NOT NULL DEFAULT true,
            CONSTRAINT "PK_ApplicationProfiles" PRIMARY KEY ("ID")
        );

        DO $$
        BEGIN
          IF to_regclass('public."ApplicationProfileApprovalLegs"') IS NULL
             AND to_regclass('public."ApplicationProfiles"') IS NOT NULL THEN
            CREATE TABLE "ApplicationProfileApprovalLegs" (
                "ID" uuid NOT NULL,
                "GCRecord" integer NOT NULL DEFAULT 0,
                "OptimisticLockField" integer NOT NULL DEFAULT 0,
                "ApplicationProfileId" uuid NOT NULL,
                "Sequence" integer NULL,
                "ApprovingMinistryId" uuid NULL,
                CONSTRAINT "PK_ApplicationProfileApprovalLegs" PRIMARY KEY ("ID"),
                CONSTRAINT "FK_ApplicationProfileApprovalLegs_ApplicationProfiles_ApplicationProfileId"
                    FOREIGN KEY ("ApplicationProfileId") REFERENCES "ApplicationProfiles" ("ID") ON DELETE CASCADE
            );
            CREATE INDEX "IX_ApplicationProfileApprovalLegs_Profile_Sequence"
                ON "ApplicationProfileApprovalLegs" ("ApplicationProfileId", "Sequence");
          END IF;

          IF to_regclass('public."ApplicationProfileTemplates"') IS NULL
             AND to_regclass('public."ApplicationProfiles"') IS NOT NULL THEN
            CREATE TABLE "ApplicationProfileTemplates" (
                "ID" uuid NOT NULL,
                "GCRecord" integer NOT NULL DEFAULT 0,
                "OptimisticLockField" integer NOT NULL DEFAULT 0,
                "ApplicationProfileId" uuid NOT NULL,
                "TemplateName" character varying(255) NOT NULL DEFAULT '',
                "TemplateKind" integer NOT NULL DEFAULT 0,
                "CatalogScope" integer NOT NULL DEFAULT 0,
                "DataScope" integer NOT NULL DEFAULT 1,
                "CategoryKey" character varying(64) NULL,
                "TemplateFileID" uuid NULL,
                "SourceFileID" uuid NULL,
                "ReviewPlanJson" text NULL,
                "SortOrder" integer NOT NULL DEFAULT 0,
                "ApplicableProjectContractId" uuid NULL,
                "ApplicableDepartmentId" uuid NULL,
                "ApplicableMigrationServiceId" uuid NULL,
                "ApplicableTargetApplicationProfileId" uuid NULL,
                "ApplicableSubmitToApprovingMinistryId" uuid NULL,
                "ApplicableSubmitToMigrationServiceId" uuid NULL,
                "ApplicableContractorMinistry" character varying(200) NULL,
                CONSTRAINT "PK_ApplicationProfileTemplates" PRIMARY KEY ("ID"),
                CONSTRAINT "FK_ApplicationProfileTemplates_ApplicationProfiles_ApplicationProfileId"
                    FOREIGN KEY ("ApplicationProfileId") REFERENCES "ApplicationProfiles" ("ID") ON DELETE CASCADE
            );
          END IF;

          IF to_regclass('public."ApplicationProfileProgressStateSettings"') IS NULL
             AND to_regclass('public."ApplicationProfiles"') IS NOT NULL THEN
            CREATE TABLE "ApplicationProfileProgressStateSettings" (
                "ID" uuid NOT NULL,
                "GCRecord" integer NOT NULL DEFAULT 0,
                "OptimisticLockField" integer NOT NULL DEFAULT 0,
                "ApplicationProfileId" uuid NOT NULL,
                "Track" integer NOT NULL DEFAULT 0,
                "StateCode" character varying(64) NOT NULL DEFAULT '',
                "IsIncluded" boolean NOT NULL DEFAULT true,
                "IsSlaTracked" boolean NOT NULL DEFAULT false,
                CONSTRAINT "PK_ApplicationProfileProgressStateSettings" PRIMARY KEY ("ID"),
                CONSTRAINT "FK_ApplicationProfileProgressStateSettings_ApplicationProfiles_ApplicationProfileId"
                    FOREIGN KEY ("ApplicationProfileId") REFERENCES "ApplicationProfiles" ("ID") ON DELETE CASCADE
            );
            CREATE INDEX "IX_ApplicationProfileProgressStateSettings_Profile_Track_Code"
                ON "ApplicationProfileProgressStateSettings" ("ApplicationProfileId", "Track", "StateCode");
          END IF;

          IF to_regclass('public."ApplicationProfileInstances"') IS NULL THEN
            RETURN;
          END IF;

          ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "ApplicationProfileID" uuid NULL;

          IF NOT EXISTS (
            SELECT 1 FROM pg_indexes
            WHERE schemaname = 'public'
              AND indexname = 'IX_Applications_ApplicationProfileID') THEN
            CREATE INDEX "IX_Applications_ApplicationProfileID"
                ON "ApplicationProfileInstances" ("ApplicationProfileID");
          END IF;

          IF to_regclass('public."ApplicationProfiles"') IS NOT NULL
             AND NOT EXISTS (
               SELECT 1 FROM pg_constraint
               WHERE conname = 'FK_Applications_ApplicationProfiles_ApplicationProfileID') THEN
            ALTER TABLE "ApplicationProfileInstances"
                ADD CONSTRAINT "FK_Applications_ApplicationProfiles_ApplicationProfileID"
                FOREIGN KEY ("ApplicationProfileID") REFERENCES "ApplicationProfiles" ("ID");
          END IF;
        END $$;
        """;

    internal const string EnsureSchemaSqlServer = """
        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.ApplicationProfiles (
                ID uniqueidentifier NOT NULL CONSTRAINT PK_ApplicationProfiles PRIMARY KEY,
                GCRecord int NOT NULL CONSTRAINT DF_ApplicationProfiles_GCRecord DEFAULT (0),
                OptimisticLockField int NOT NULL CONSTRAINT DF_ApplicationProfiles_OLF DEFAULT (0),
                Name nvarchar(200) NOT NULL CONSTRAINT DF_ApplicationProfiles_Name DEFAULT (N''),
                Description nvarchar(1000) NULL,
                Code nvarchar(64) NOT NULL CONSTRAINT DF_ApplicationProfiles_Code DEFAULT (N''),
                SelectionCode nvarchar(3) NULL,
                ProgressRoute int NOT NULL CONSTRAINT DF_ApplicationProfiles_ProgressRoute DEFAULT (0),
                ForEmployee bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ForEmployee DEFAULT (1),
                ForFamilyMember bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ForFamilyMember DEFAULT (0),
                ForTemporaryVisitor bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ForTemporaryVisitor DEFAULT (0),
                ActionFamily int NOT NULL CONSTRAINT DF_ApplicationProfiles_ActionFamily DEFAULT (0),
                RegistrationKind int NOT NULL CONSTRAINT DF_ApplicationProfiles_RegistrationKind DEFAULT (0),
                ProduceInvitation bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ProduceInvitation DEFAULT (0),
                ProduceWorkPermit bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ProduceWorkPermit DEFAULT (0),
                ProduceVisa bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ProduceVisa DEFAULT (0),
                ProduceBorderZone bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ProduceBorderZone DEFAULT (0),
                ProduceWorkLocation bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ProduceWorkLocation DEFAULT (0),
                ProduceRejection bit NOT NULL CONSTRAINT DF_ApplicationProfiles_ProduceRejection DEFAULT (0),
                CancelInvitations bit NOT NULL CONSTRAINT DF_ApplicationProfiles_CancelInvitations DEFAULT (0),
                CancelWorkPermits bit NOT NULL CONSTRAINT DF_ApplicationProfiles_CancelWorkPermits DEFAULT (0),
                CancelVisas bit NOT NULL CONSTRAINT DF_ApplicationProfiles_CancelVisas DEFAULT (0),
                CancelBorderZonePermits bit NOT NULL CONSTRAINT DF_ApplicationProfiles_CancelBorderZonePermits DEFAULT (0),
                CancelApplicationProfileInstances bit NOT NULL CONSTRAINT DF_ApplicationProfiles_CancelApplicationProfileInstances DEFAULT (0),
                RequireVisaType bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireVisaType DEFAULT (0),
                DefaultVisaTypeId uniqueidentifier NULL,
                RequireVisaCategory bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireVisaCategory DEFAULT (0),
                DefaultVisaCategoryId uniqueidentifier NULL,
                RequireVisaPeriod bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireVisaPeriod DEFAULT (0),
                DefaultVisaPeriodId uniqueidentifier NULL,
                RequireBorderZone bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireBorderZone DEFAULT (0),
                DefaultBorderZoneLocation nvarchar(500) NULL,
                RequireMigrationService bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireMigrationService DEFAULT (0),
                DefaultMigrationServiceId uniqueidentifier NULL,
                RequireStartDate bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireStartDate DEFAULT (0),
                RequireEndDate bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireEndDate DEFAULT (0),
                RequireRegion bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireRegion DEFAULT (0),
                DefaultRegionId uniqueidentifier NULL,
                RequireCity bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireCity DEFAULT (0),
                DefaultCityId uniqueidentifier NULL,
                RequireRegionCity bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireRegionCity DEFAULT (0),
                RequireBusinessTripAddress bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireBusinessTripAddress DEFAULT (0),
                RequireInvitationAddress bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireInvitationAddress DEFAULT (0),
                RequireInvitationPlace bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireInvitationPlace DEFAULT (0),
                RequireAddress1 bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireAddress1 DEFAULT (0),
                RequireAddress2 bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireAddress2 DEFAULT (0),
                DefaultBusinessTripAddressId uniqueidentifier NULL,
                RequirePurpose bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePurpose DEFAULT (0),
                DefaultPurpose nvarchar(700) NULL,
                RequireProject bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireProject DEFAULT (0),
                DefaultProjectContractId uniqueidentifier NULL,
                RequireUrgency bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireUrgency DEFAULT (0),
                DefaultUrgencyId uniqueidentifier NULL,
                RequireWorkPermitLocation bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireWorkPermitLocation DEFAULT (0),
                RequireProcessNumber bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireProcessNumber DEFAULT (0),
                ProgressStepVisibility nvarchar(max) NULL,
                DefaultWorkPermitLocation nvarchar(500) NULL,
                RequireEntryDate bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireEntryDate DEFAULT (0),
                RequireEntryCheckPoint bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequireEntryCheckPoint DEFAULT (0),
                DefaultEntryCheckPointId uniqueidentifier NULL,
                DefaultAuthorizedSignatoryId uniqueidentifier NULL,
                DefaultVisaRepresentativeId uniqueidentifier NULL,
                MinistrySlaDays int NOT NULL CONSTRAINT DF_ApplicationProfiles_MinistrySlaDays DEFAULT (14),
                MigrationSlaDays int NOT NULL CONSTRAINT DF_ApplicationProfiles_MigrationSlaDays DEFAULT (14),
                ExpectedTemplateCount int NULL,
                RequirePersonPassport bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonPassport DEFAULT (1),
                RequirePersonEducation bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonEducation DEFAULT (0),
                RequirePersonPosition bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonPosition DEFAULT (0),
                RequirePersonAddressOfResidence bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonAddressOfResidence DEFAULT (0),
                RequirePersonVisa bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonVisa DEFAULT (0),
                RequirePersonInvitationItem bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonInvitationItem DEFAULT (0),
                RequirePersonWorkPermitItem bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonWorkPermitItem DEFAULT (0),
                RequirePersonBorderZoneItem bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonBorderZoneItem DEFAULT (0),
                RequirePersonSalary bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonSalary DEFAULT (0),
                RequirePersonMedical bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonMedical DEFAULT (0),
                RequirePersonRejectionItem bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonRejectionItem DEFAULT (0),
                RequirePersonTravelHistory bit NOT NULL CONSTRAINT DF_ApplicationProfiles_RequirePersonTravelHistory DEFAULT (0),
                PersonPassportLastCount int NOT NULL CONSTRAINT DF_ApplicationProfiles_PersonPassportLastCount DEFAULT (1),
                PersonVisaLastCount int NOT NULL CONSTRAINT DF_ApplicationProfiles_PersonVisaLastCount DEFAULT (1),
                PersonInvitationItemLastCount int NOT NULL CONSTRAINT DF_ApplicationProfiles_PersonInvitationItemLastCount DEFAULT (1),
                PersonWorkPermitItemLastCount int NOT NULL CONSTRAINT DF_ApplicationProfiles_PersonWorkPermitItemLastCount DEFAULT (1),
                PersonBorderZoneItemLastCount int NOT NULL CONSTRAINT DF_ApplicationProfiles_PersonBorderZoneItemLastCount DEFAULT (1),
                PersonAddressOfResidenceMaxCount int NOT NULL CONSTRAINT DF_ApplicationProfiles_PersonAddressOfResidenceMaxCount DEFAULT (1),
                ApplicabilityCriteria nvarchar(max) NULL,
                IsActive bit NOT NULL CONSTRAINT DF_ApplicationProfiles_IsActive DEFAULT (1)
            );
        END;

        IF OBJECT_ID(N'dbo.ApplicationProfileApprovalLegs', N'U') IS NULL
           AND OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
        BEGIN
            CREATE TABLE dbo.ApplicationProfileApprovalLegs (
                ID uniqueidentifier NOT NULL CONSTRAINT PK_ApplicationProfileApprovalLegs PRIMARY KEY,
                GCRecord int NOT NULL CONSTRAINT DF_ApplicationProfileApprovalLegs_GCRecord DEFAULT (0),
                OptimisticLockField int NOT NULL CONSTRAINT DF_ApplicationProfileApprovalLegs_OLF DEFAULT (0),
                ApplicationProfileId uniqueidentifier NOT NULL,
                Sequence int NULL,
                ApprovingMinistryId uniqueidentifier NULL,
                CONSTRAINT FK_ApplicationProfileApprovalLegs_ApplicationProfiles_ApplicationProfileId
                    FOREIGN KEY (ApplicationProfileId) REFERENCES dbo.ApplicationProfiles(ID) ON DELETE CASCADE
            );
            CREATE INDEX IX_ApplicationProfileApprovalLegs_Profile_Sequence
                ON dbo.ApplicationProfileApprovalLegs (ApplicationProfileId, Sequence);
        END;

        IF OBJECT_ID(N'dbo.ApplicationProfileTemplates', N'U') IS NULL
           AND OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
        BEGIN
            CREATE TABLE dbo.ApplicationProfileTemplates (
                ID uniqueidentifier NOT NULL CONSTRAINT PK_ApplicationProfileTemplates PRIMARY KEY,
                GCRecord int NOT NULL CONSTRAINT DF_ApplicationProfileTemplates_GCRecord DEFAULT (0),
                OptimisticLockField int NOT NULL CONSTRAINT DF_ApplicationProfileTemplates_OLF DEFAULT (0),
                ApplicationProfileId uniqueidentifier NOT NULL,
                TemplateName nvarchar(255) NOT NULL CONSTRAINT DF_ApplicationProfileTemplates_TemplateName DEFAULT (N''),
                TemplateKind int NOT NULL CONSTRAINT DF_ApplicationProfileTemplates_TemplateKind DEFAULT (0),
                CatalogScope int NOT NULL CONSTRAINT DF_ApplicationProfileTemplates_CatalogScope DEFAULT (0),
                DataScope int NOT NULL CONSTRAINT DF_ApplicationProfileTemplates_DataScope DEFAULT (1),
                CategoryKey nvarchar(64) NULL,
                TemplateFileID uniqueidentifier NULL,
                SourceFileID uniqueidentifier NULL,
                ReviewPlanJson nvarchar(max) NULL,
                SortOrder int NOT NULL CONSTRAINT DF_ApplicationProfileTemplates_SortOrder DEFAULT (0),
                ApplicableProjectContractId uniqueidentifier NULL,
                ApplicableMigrationServiceId uniqueidentifier NULL,
                ApplicableTargetApplicationProfileId uniqueidentifier NULL,
                ApplicableSubmitToApprovingMinistryId uniqueidentifier NULL,
                ApplicableSubmitToMigrationServiceId uniqueidentifier NULL,
                ApplicableContractorMinistry nvarchar(200) NULL,
                CONSTRAINT FK_ApplicationProfileTemplates_ApplicationProfiles_ApplicationProfileId
                    FOREIGN KEY (ApplicationProfileId) REFERENCES dbo.ApplicationProfiles(ID) ON DELETE CASCADE
            );
        END;

        IF OBJECT_ID(N'dbo.ApplicationProfileProgressStateSettings', N'U') IS NULL
           AND OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
        BEGIN
            CREATE TABLE dbo.ApplicationProfileProgressStateSettings (
                ID uniqueidentifier NOT NULL CONSTRAINT PK_ApplicationProfileProgressStateSettings PRIMARY KEY,
                GCRecord int NOT NULL CONSTRAINT DF_ApplicationProfileProgressStateSettings_GCRecord DEFAULT (0),
                OptimisticLockField int NOT NULL CONSTRAINT DF_ApplicationProfileProgressStateSettings_OLF DEFAULT (0),
                ApplicationProfileId uniqueidentifier NOT NULL,
                Track int NOT NULL CONSTRAINT DF_ApplicationProfileProgressStateSettings_Track DEFAULT (0),
                StateCode nvarchar(64) NOT NULL CONSTRAINT DF_ApplicationProfileProgressStateSettings_StateCode DEFAULT (N''),
                IsIncluded bit NOT NULL CONSTRAINT DF_ApplicationProfileProgressStateSettings_IsIncluded DEFAULT (1),
                IsSlaTracked bit NOT NULL CONSTRAINT DF_ApplicationProfileProgressStateSettings_IsSlaTracked DEFAULT (0),
                CONSTRAINT FK_ApplicationProfileProgressStateSettings_ApplicationProfiles_ApplicationProfileId
                    FOREIGN KEY (ApplicationProfileId) REFERENCES dbo.ApplicationProfiles(ID) ON DELETE CASCADE
            );
            CREATE INDEX IX_ApplicationProfileProgressStateSettings_Profile_Track_Code
                ON dbo.ApplicationProfileProgressStateSettings (ApplicationProfileId, Track, StateCode);
        END;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NULL
            RETURN;

        IF COL_LENGTH(N'dbo.ApplicationProfileInstances', N'ApplicationProfileID') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD ApplicationProfileID uniqueidentifier NULL;

        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE name = N'IX_Applications_ApplicationProfileID'
              AND object_id = OBJECT_ID(N'dbo.ApplicationProfileInstances'))
            CREATE INDEX IX_Applications_ApplicationProfileID ON dbo.ApplicationProfileInstances (ApplicationProfileID);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND NOT EXISTS (
               SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_Applications_ApplicationProfiles_ApplicationProfileID')
            ALTER TABLE dbo.ApplicationProfileInstances WITH CHECK ADD CONSTRAINT FK_Applications_ApplicationProfiles_ApplicationProfileID
                FOREIGN KEY (ApplicationProfileID) REFERENCES dbo.ApplicationProfiles(ID);
        """;

    // Prefer ADD COLUMN IF NOT EXISTS (outside DO $$) so existing DBs get wizard CatalogScope/DataScope columns.
    internal const string EnsureTemplateCatalogScopePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "CatalogScope" integer NOT NULL DEFAULT 0;""";

    internal const string EnsureTemplateDataScopePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "DataScope" integer NOT NULL DEFAULT 1;""";

    internal const string EnsureTemplateCategoryKeyPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "CategoryKey" character varying(64) NULL;""";

    internal const string EnsureProduceRejectionPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ProduceRejection" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureChangeInvitationsPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ChangeInvitations" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureChangeWorkPermitsPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ChangeWorkPermits" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureChangeVisasPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ChangeVisas" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureChangeBorderZonePermitsPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ChangeBorderZonePermits" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureChangeApplicationProfileInstancesPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ChangeApplicationProfileInstances" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureRegistrationKindPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RegistrationKind" integer NOT NULL DEFAULT 0;""";

    internal const string EnsureRequireRegionPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireRegion" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultRegionIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultRegionId" uuid NULL;""";

    internal const string EnsureRequireCityPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireCity" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultCityIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultCityId" uuid NULL;""";

    internal const string HealRequireRegionCitySplitPostgres = """
        UPDATE "ApplicationProfiles"
        SET "RequireRegion" = TRUE, "RequireCity" = TRUE
        WHERE COALESCE("RequireRegionCity", FALSE) = TRUE
          AND COALESCE("RequireRegion", FALSE) = FALSE
          AND COALESCE("RequireCity", FALSE) = FALSE;
        """;

    internal const string EnsureInstanceRegionIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "RegionId" uuid NULL;""";

    internal const string EnsureInstanceCityIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "CityId" uuid NULL;""";

    internal const string EnsureInstanceFromRegionIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "FromRegionId" uuid NULL;""";

    internal const string EnsureInstanceToRegionIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "ToRegionId" uuid NULL;""";

    internal const string EnsureRequireFromRegionPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireFromRegion" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultFromRegionIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultFromRegionId" uuid NULL;""";

    internal const string EnsureRequireFromCityPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireFromCity" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultFromCityIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultFromCityId" uuid NULL;""";

    internal const string EnsureRequireToRegionPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireToRegion" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultToRegionIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultToRegionId" uuid NULL;""";

    internal const string EnsureRequireToCityPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireToCity" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultToCityIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultToCityId" uuid NULL;""";

    /// <summary>Copy legacy destination Region/City into ToRegion/ToCity; backfill FromRegion from FromCity.</summary>
    internal const string MigrateInstanceRegionCityToFromToPostgres = """
        UPDATE "ApplicationProfileInstances"
        SET "ToRegionId" = "RegionId"
        WHERE "ToRegionId" IS NULL AND "RegionId" IS NOT NULL;

        UPDATE "ApplicationProfileInstances"
        SET "ToCityID" = "CityId"
        WHERE "ToCityID" IS NULL AND "CityId" IS NOT NULL;

        UPDATE "ApplicationProfileInstances" i
        SET "FromRegionId" = c."RegionID"
        FROM "Cities" c
        WHERE i."FromRegionId" IS NULL
          AND i."FromCityID" IS NOT NULL
          AND c."ID" = i."FromCityID"
          AND c."RegionID" IS NOT NULL;

        UPDATE "ApplicationProfiles"
        SET "RequireToRegion" = TRUE,
            "RequireToCity" = TRUE,
            "RequireFromRegion" = TRUE,
            "RequireFromCity" = TRUE
        WHERE "Code" IN ('business_trip_departure', 'business_trip_arrival', 'check_in_internal', 'check_out_internal')
           OR "ActionFamily" = 3;

        UPDATE "ApplicationProfiles"
        SET "RequireToRegion" = COALESCE("RequireToRegion", FALSE) OR COALESCE("RequireRegion", FALSE),
            "RequireToCity" = COALESCE("RequireToCity", FALSE) OR COALESCE("RequireCity", FALSE),
            "DefaultToRegionId" = COALESCE("DefaultToRegionId", "DefaultRegionId"),
            "DefaultToCityId" = COALESCE("DefaultToCityId", "DefaultCityId")
        WHERE COALESCE("RequireRegion", FALSE) = TRUE
           OR COALESCE("RequireCity", FALSE) = TRUE
           OR "DefaultRegionId" IS NOT NULL
           OR "DefaultCityId" IS NOT NULL;
        """;

    internal const string EnsureDefaultBusinessTripAddressIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultBusinessTripAddressId" uuid NULL;""";

    internal const string EnsureInstanceBusinessTripAddressIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "BusinessTripAddressId" uuid NULL;""";

    internal const string EnsureDefaultBusinessTripAddressTypePostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultBusinessTripAddressType" integer NULL;""";

    internal const string EnsureDefaultBusinessTripLodgingIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultBusinessTripLodgingId" uuid NULL;""";

    internal const string EnsureDefaultBusinessTripHotelIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultBusinessTripHotelId" uuid NULL;""";

    internal const string EnsureDefaultBusinessTripHospitalIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultBusinessTripHospitalId" uuid NULL;""";

    internal const string EnsureDefaultBusinessTripOtherSiteIdPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultBusinessTripOtherSiteId" uuid NULL;""";

    internal const string EnsureDefaultBusinessTripPrivateHouseAddressPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultBusinessTripPrivateHouseAddress" character varying(255) NULL;""";

    internal const string EnsureInstanceBusinessTripAddressTypePostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "BusinessTripAddressType" integer NULL;""";

    internal const string EnsureInstanceBusinessTripLodgingIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "BusinessTripLodgingId" uuid NULL;""";

    internal const string EnsureInstanceBusinessTripHotelIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "BusinessTripHotelId" uuid NULL;""";

    internal const string EnsureInstanceBusinessTripHospitalIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "BusinessTripHospitalId" uuid NULL;""";

    internal const string EnsureInstanceBusinessTripOtherSiteIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "BusinessTripOtherSiteId" uuid NULL;""";

    internal const string EnsureInstanceBusinessTripPrivateHouseAddressPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "BusinessTripPrivateHouseAddress" character varying(255) NULL;""";

    internal const string EnsureRequireInvitationAddressPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireInvitationAddress" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureRequireInvitationPlacePostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireInvitationPlace" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureRequirePurposePostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequirePurpose" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultPurposePostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultPurpose" character varying(700) NULL;""";

    internal const string EnsureInstancePurposePostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "Purpose" character varying(700) NULL;""";

    internal const string EnsureOfficePreparationNotesPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "OfficePreparationNotes" text NULL;""";

    internal const string EnsureInstanceSpecialFollowUpPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "IsSpecialFollowUp" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureInstanceEntryCheckPointPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "EntryCheckPointID" uuid NULL;""";

    internal static readonly string[] EnsureInstanceLetterheadPostgresStatements =
    [
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCopied" boolean NOT NULL DEFAULT false;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCompanyName" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCompanyCode" character varying(10) NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCompanyPhone" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCompanyAddress" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCompanyEmail" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCompanyTaxInformation" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadCompanyRegistrationDate" timestamp without time zone NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadSignatoryFullName" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadSignatoryPositionTitleTm" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadSignatoryPassportNumber" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadSignatoryPassportAuthority" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadSignatoryPassportIssueDate" timestamp without time zone NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadSignatoryPassportExpirationDate" timestamp without time zone NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadRepresentativeFullName" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadRepresentativePositionTitleTm" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadRepresentativePhone" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadRepresentativePassportNumber" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadRepresentativePassportAuthority" text NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "LetterheadRepresentativePassportIssueDate" timestamp without time zone NULL;""",
    ];

    internal static string EnsureInstanceLetterheadPostgres =>
        string.Join(Environment.NewLine, EnsureInstanceLetterheadPostgresStatements);

    internal static readonly string[] EnsureOrganizationCatalogPostgresStatements =
    [
        """ALTER TABLE "CompanyProfiles" ADD COLUMN IF NOT EXISTS "IsDefault" boolean NOT NULL DEFAULT false;""",
        """ALTER TABLE "AuthorizedSignatories" ADD COLUMN IF NOT EXISTS "IsDefault" boolean NOT NULL DEFAULT false;""",
        """ALTER TABLE "AuthorizedRepresentatives" ADD COLUMN IF NOT EXISTS "IsDefault" boolean NOT NULL DEFAULT false;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "OrganizationCompanyId" uuid NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "OrganizationSignatoryId" uuid NULL;""",
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "OrganizationRepresentativeId" uuid NULL;""",
    ];

    internal static string EnsureOrganizationCatalogPostgres =>
        string.Join(Environment.NewLine, EnsureOrganizationCatalogPostgresStatements);

    internal const string EnsureTemplateApplicableProjectContractPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ApplicableProjectContractId" uuid NULL;""";

    internal const string EnsureTemplateApplicableDepartmentPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ApplicableDepartmentId" uuid NULL;""";

    internal const string EnsureRequireDepartmentPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireDepartment" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureDefaultDepartmentPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultDepartmentId" uuid NULL;""";

    internal const string EnsureInstanceDepartmentPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "DepartmentID" uuid NULL;""";

    internal const string EnsureInstanceRequireLaterSummaryFieldsPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "RequireLaterSummaryFields" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureTemplateApplicableMigrationServicePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ApplicableMigrationServiceId" uuid NULL;""";

    internal const string EnsureTemplateApplicableTargetApplicationProfilePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ApplicableTargetApplicationProfileId" uuid NULL;""";

    internal const string EnsureTemplateApplicableSubmitToApprovingMinistryPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ApplicableSubmitToApprovingMinistryId" uuid NULL;""";

    internal const string EnsureTemplateApplicableSubmitToMigrationServicePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ApplicableSubmitToMigrationServiceId" uuid NULL;""";

    internal const string EnsureTemplateRecycledAtUtcPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "RecycledAtUtc" timestamp with time zone NULL;""";

    internal const string EnsureTemplateRecycledByUserNamePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "RecycledByUserName" character varying(255) NULL;""";

    internal const string EnsureTemplateValidationInheritedPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ValidationInherited" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureTemplateCreatedOnUtcPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "CreatedOnUtc" timestamp with time zone NULL;""";

    internal const string EnsureTemplateCreatedByUserNamePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "CreatedByUserName" character varying(255) NULL;""";

    internal const string EnsureTemplateModifiedOnUtcPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ModifiedOnUtc" timestamp with time zone NULL;""";

    internal const string EnsureTemplateModifiedByUserNamePostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ModifiedByUserName" character varying(255) NULL;""";

    internal const string EnsureTemplateSourceFileIdPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "SourceFileID" uuid NULL;""";

    internal const string EnsureTemplateReviewPlanJsonPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ReviewPlanJson" text NULL;""";

    internal const string EnsureUserReportTemplateCreatedOnUtcPostgres =
        """ALTER TABLE IF EXISTS "UserReportTemplates" ADD COLUMN IF NOT EXISTS "CreatedOnUtc" timestamp with time zone NULL;""";

    internal const string EnsureUserReportTemplateCreatedByUserNamePostgres =
        """ALTER TABLE IF EXISTS "UserReportTemplates" ADD COLUMN IF NOT EXISTS "CreatedByUserName" character varying(255) NULL;""";

    internal const string EnsureUserReportTemplateModifiedOnUtcPostgres =
        """ALTER TABLE IF EXISTS "UserReportTemplates" ADD COLUMN IF NOT EXISTS "ModifiedOnUtc" timestamp with time zone NULL;""";

    internal const string EnsureUserReportTemplateModifiedByUserNamePostgres =
        """ALTER TABLE IF EXISTS "UserReportTemplates" ADD COLUMN IF NOT EXISTS "ModifiedByUserName" character varying(255) NULL;""";

    internal const string EnsureApprovalLegVersionsTablePostgres = """
        CREATE TABLE IF NOT EXISTS "ApplicationProfileApprovalLegVersions" (
            "ID" uuid NOT NULL,
            "GCRecord" integer NOT NULL DEFAULT 0,
            "OptimisticLockField" integer NOT NULL DEFAULT 0,
            "ApplicationProfileId" uuid NOT NULL,
            "Name" character varying(200) NOT NULL DEFAULT 'Version 1',
            "IsDefault" boolean NOT NULL DEFAULT false,
            "Sequence" integer NOT NULL DEFAULT 1,
            CONSTRAINT "PK_ApplicationProfileApprovalLegVersions" PRIMARY KEY ("ID")
        );
        """;

    /// <summary>
    /// Existing DBs created the versions table with nullable <c>GCRecord</c>.
    /// XAF deferred deletion maps that column as non-nullable <c>int</c>; INSERT omits it,
    /// Postgres stores NULL, then RETURNING throws "Column 'GCRecord' is null."
    /// Match sibling Application Profile tables: NOT NULL DEFAULT 0.
    /// </summary>
    internal const string HealApprovalLegVersionsGcRecordPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."ApplicationProfileApprovalLegVersions"') IS NULL THEN
            RETURN;
          END IF;

          UPDATE "ApplicationProfileApprovalLegVersions" SET "GCRecord" = 0 WHERE "GCRecord" IS NULL;
          UPDATE "ApplicationProfileApprovalLegVersions" SET "OptimisticLockField" = 0 WHERE "OptimisticLockField" IS NULL;

          ALTER TABLE "ApplicationProfileApprovalLegVersions" ALTER COLUMN "GCRecord" SET DEFAULT 0;
          ALTER TABLE "ApplicationProfileApprovalLegVersions" ALTER COLUMN "OptimisticLockField" SET DEFAULT 0;
          ALTER TABLE "ApplicationProfileApprovalLegVersions" ALTER COLUMN "GCRecord" SET NOT NULL;
          ALTER TABLE "ApplicationProfileApprovalLegVersions" ALTER COLUMN "OptimisticLockField" SET NOT NULL;
        END $$;
        """;

    internal const string EnsureApprovalLegVersionsFkPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."ApplicationProfileApprovalLegVersions"') IS NULL
             OR to_regclass('public."ApplicationProfiles"') IS NULL THEN
            RETURN;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = 'FK_ApplicationProfileApprovalLegVersions_ApplicationProfiles_ApplicationProfileId') THEN
            ALTER TABLE "ApplicationProfileApprovalLegVersions"
              ADD CONSTRAINT "FK_ApplicationProfileApprovalLegVersions_ApplicationProfiles_ApplicationProfileId"
              FOREIGN KEY ("ApplicationProfileId") REFERENCES "ApplicationProfiles" ("ID") ON DELETE CASCADE;
          END IF;

          IF NOT EXISTS (
            SELECT 1 FROM pg_indexes
            WHERE schemaname = 'public'
              AND indexname = 'IX_ApplicationProfileApprovalLegVersions_Profile_Sequence') THEN
            CREATE INDEX "IX_ApplicationProfileApprovalLegVersions_Profile_Sequence"
              ON "ApplicationProfileApprovalLegVersions" ("ApplicationProfileId", "Sequence");
          END IF;
        END $$;
        """;

    internal const string EnsureApprovalLegVersionIdOnLegsPostgres =
        """ALTER TABLE "ApplicationProfileApprovalLegs" ADD COLUMN IF NOT EXISTS "ApprovalLegVersionId" uuid NULL;""";

    internal const string EnsureInstanceApprovalLegVersionNamePostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "ApprovalLegVersionName" character varying(200) NULL;""";

    internal const string EnsureInstanceApprovalLegVersionIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "ApprovalLegVersionId" uuid NULL;""";


    internal const string EnsureDefaultApprovalLegProfilePostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultApprovalLegProfileId" uuid NULL;""";

    internal const string EnsurePersonPassportLastCountPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "PersonPassportLastCount" integer NOT NULL DEFAULT 1;""";

    internal const string EnsurePersonVisaLastCountPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "PersonVisaLastCount" integer NOT NULL DEFAULT 1;""";

    internal const string EnsurePersonInvitationItemLastCountPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "PersonInvitationItemLastCount" integer NOT NULL DEFAULT 1;""";

    internal const string EnsurePersonWorkPermitItemLastCountPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "PersonWorkPermitItemLastCount" integer NOT NULL DEFAULT 1;""";

    internal const string EnsurePersonBorderZoneItemLastCountPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "PersonBorderZoneItemLastCount" integer NOT NULL DEFAULT 1;""";

    internal const string EnsurePersonAddressOfResidenceMaxCountPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "PersonAddressOfResidenceMaxCount" integer NOT NULL DEFAULT 1;""";

    internal const string EnsureRequireAddress1Postgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireAddress1" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureRequireAddress2Postgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireAddress2" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureSyncPersonSavedDetailsPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "SyncPersonSavedDetails" boolean NOT NULL DEFAULT false;""";

    /// <summary>One-time map from legacy person-step address flags onto RequireAddress1/2 when both new flags are still false. Cancellation (ActionFamily = 1) never collects case Address 1/2. Profiles that intentionally keep case Address 1 off are excluded (see ClearCaseAddress1OffProfilesPostgres).</summary>
    internal const string BackfillRequireAddressFlagsFromLegacyPostgres = """
        UPDATE "ApplicationProfiles"
        SET
            "RequireAddress1" = true,
            "RequireAddress2" = CASE WHEN COALESCE("PersonAddressOfResidenceMaxCount", 1) >= 2 THEN true ELSE false END
        WHERE COALESCE("RequirePersonAddressOfResidence", false) = true
          AND COALESCE("RequireAddress1", false) = false
          AND COALESCE("RequireAddress2", false) = false
          AND COALESCE("ActionFamily", 0) <> 1
          AND lower(COALESCE("Code", '')) NOT IN (
              'extend_visa_wp',
              'pasport_change',
              'visa_category_change',
              'change_workpermit',
              'get_border_zone',
              'get_invitation_according_to_wp',
              'visa_for_new_born_fm',
              'workpermit_extension',
              'check_in_from_abroad',
              'check_in_internal',
              'check_out',
              'check_out_internal',
              'reg_info_change_visa',
              'reg_info_change_passport',
              'change_invitation'
          );
        """;

    /// <summary>Çakylygy üýtgetmek shows Address 1 and Address 2 on the linked person. Case Address 1 and Address 2 stay off.</summary>
    internal const string ClearChangeInvitationCaseAddressPostgres = """
        UPDATE "ApplicationProfiles"
        SET
            "RequireAddress1" = false,
            "RequireAddress2" = false
        WHERE lower(COALESCE("Code", '')) = 'change_invitation'
          AND (COALESCE("RequireAddress1", false) = true
               OR COALESCE("RequireAddress2", false) = true);
        """;

    /// <summary>Wiza we Iş Rugsatnamasyny Uzaltmak: case Address 1 stays off after the legacy person-address backfill.</summary>
    internal const string ClearExtendVisaWpCaseAddressPostgres = """
        UPDATE "ApplicationProfiles"
        SET "RequireAddress1" = false
        WHERE lower(COALESCE("Code", '')) = 'extend_visa_wp'
          AND COALESCE("RequireAddress1", false) = true;
        """;

    /// <summary>Calik seed: case Address 1 off for these profiles (matrix APPLICATION_PROFILE_CASE_FIELDS.md). Keeps legacy person-address backfill from turning it back on.</summary>
    internal const string ClearCaseAddress1OffProfilesPostgres = """
        UPDATE "ApplicationProfiles"
        SET "RequireAddress1" = false
        WHERE lower(COALESCE("Code", '')) IN (
              'pasport_change',
              'visa_category_change',
              'change_workpermit',
              'get_border_zone',
              'get_invitation_according_to_wp',
              'visa_for_new_born_fm',
              'workpermit_extension',
              'check_in_from_abroad',
              'check_in_internal',
              'check_out',
              'check_out_internal',
              'reg_info_change_visa',
              'reg_info_change_passport'
          )
          AND COALESCE("RequireAddress1", false) = true;
        """;

    /// <summary>Salary and Medical Linked Records are hidden on every profile template.</summary>
    internal const string ClearPersonSalaryAndMedicalPostgres = """
        UPDATE "ApplicationProfiles"
        SET
            "RequirePersonSalary" = false,
            "RequirePersonMedical" = false
        WHERE COALESCE("RequirePersonSalary", false) = true
           OR COALESCE("RequirePersonMedical", false) = true;
        """;

    /// <summary>Çakylygy üýtgetmek: keep Case requested BZ / WP location off. Linked Records still shows the person border zone.</summary>
    internal const string ClearChangeInvitationRequestedLocationsPostgres = """
        UPDATE "ApplicationProfiles"
        SET
            "RequireBorderZone" = false,
            "RequireWorkPermitLocation" = false
        WHERE lower(COALESCE("Code", '')) = 'change_invitation'
          AND (COALESCE("RequireBorderZone", false) = true
               OR COALESCE("RequireWorkPermitLocation", false) = true);
        """;

    /// <summary>Wizany KP>Täze Pasporta Geçirmek: hide Case + Linked Records requested BZ / WP location (matrix APPLICATION_PROFILE_CASE_FIELDS.md).</summary>
    internal const string ClearPassportChangeRequestedLocationsPostgres = """
        UPDATE "ApplicationProfiles"
        SET
            "RequireBorderZone" = false,
            "RequireWorkPermitLocation" = false
        WHERE lower(COALESCE("Code", '')) = 'pasport_change'
          AND (COALESCE("RequireBorderZone", false) = true
               OR COALESCE("RequireWorkPermitLocation", false) = true);
        """;

    /// <summary>Cancellation templates do not show case Address 1 or Address 2. ActionFamily 1 = Cancellation.</summary>
    internal const string ClearCancellationRequireAddressPostgres = """
        UPDATE "ApplicationProfiles"
        SET
            "RequireAddress1" = false,
            "RequireAddress2" = false
        WHERE "ActionFamily" = 1
          AND (COALESCE("RequireAddress1", false) = true OR COALESCE("RequireAddress2", false) = true);
        """;

    /// <summary>Cancellation templates do not show Linked person Address, except Wizany Ýatyrmak (<c>cancel_visa</c>), whose list prints it. ActionFamily 1 = Cancellation.</summary>
    internal const string ClearCancellationPersonAddressPostgres = """
        UPDATE "ApplicationProfiles"
        SET "RequirePersonAddressOfResidence" = false
        WHERE "ActionFamily" = 1
          AND lower(COALESCE("Code", '')) <> 'cancel_visa'
          AND COALESCE("RequirePersonAddressOfResidence", false) = true;
        """;

    /// <summary>Çakylyk we Iş Rugsatnamasyny Almak does not link an existing Work permit item.</summary>
    internal const string ClearGetInvitationWpPersonWorkPermitItemPostgres = """
        UPDATE "ApplicationProfiles"
        SET "RequirePersonWorkPermitItem" = false
        WHERE lower(COALESCE("Code", '')) = 'get_invitation_wp'
          AND COALESCE("RequirePersonWorkPermitItem", false) = true;
        """;

    internal const string EnsureInstanceAddress1IdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "Address1Id" uuid NULL;""";

    internal const string EnsureInstanceAddress2IdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "Address2Id" uuid NULL;""";

    internal const string EnsureInstanceAddress1DefaultTextPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "Address1DefaultText" text NULL;""";

    internal const string EnsureInstanceAddress2DefaultTextPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "Address2DefaultText" text NULL;""";

    internal const string EnsureAddressOfResidenceOwningInstancePostgres =
        """ALTER TABLE "AddressesOfResidence" ADD COLUMN IF NOT EXISTS "OwningApplicationProfileInstanceId" uuid NULL;""";

    internal const string EnsureAddressOfResidenceRosterPersonPostgres =
        """ALTER TABLE "AddressesOfResidence" ADD COLUMN IF NOT EXISTS "RosterPersonId" uuid NULL;""";

    /// <summary>Person inventory owner is optional after case-owned addresses.</summary>
    internal const string EnsureAddressOfResidencePersonNullablePostgres = """
        DO $$
        BEGIN
          IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = 'AddressesOfResidence'
              AND column_name = 'PersonID'
              AND is_nullable = 'NO')
          THEN
            ALTER TABLE "AddressesOfResidence" ALTER COLUMN "PersonID" DROP NOT NULL;
          END IF;
        END $$;
        """;

    internal const string EnsureResolvedLinkSlotIndexPostgres =
        """ALTER TABLE "ApplicationProfileInstancePersonResolvedLinks" ADD COLUMN IF NOT EXISTS "LinkSlotIndex" integer NOT NULL DEFAULT 1;""";

    internal const string EnsureBorderZoneItemBorderZoneLocationPostgres =
        """ALTER TABLE "BorderZoneItems" ADD COLUMN IF NOT EXISTS "BorderZoneLocation" character varying(500) NULL;""";
    internal const string EnsureDefaultWorkPermitLocationPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "DefaultWorkPermitLocation" character varying(500) NULL;""";

    internal const string EnsureRequireProcessNumberPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireProcessNumber" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureProgressStepVisibilityPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ProgressStepVisibility" text NULL;""";

    internal const string EnsureRequireTargetApplicationProfileInstancePostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireTargetApplicationProfileInstance" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureRequireSubmitToOrganizationPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireSubmitToOrganization" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureRequireContractorMinistryPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "RequireContractorMinistry" boolean NOT NULL DEFAULT false;""";

    internal const string EnsureExpectedTemplateCountPostgres =
        """ALTER TABLE "ApplicationProfiles" ADD COLUMN IF NOT EXISTS "ExpectedTemplateCount" integer NULL;""";

    internal const string EnsureInstanceContractorMinistryPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "ContractorMinistry" character varying(200) NULL;""";

    internal const string EnsureInstanceExpectedTemplateCountPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "ExpectedTemplateCount" integer NULL;""";

    internal const string EnsureVisibleTemplateExpectedCountTablePostgres = """
        CREATE TABLE IF NOT EXISTS "ApplicationProfileVisibleTemplateExpectedCounts" (
            "ID" uuid NOT NULL,
            "GCRecord" integer NOT NULL DEFAULT 0,
            "OptimisticLockField" integer NOT NULL DEFAULT 0,
            "ApplicationProfileId" uuid NOT NULL,
            "VisibleSetKey" text NOT NULL DEFAULT '',
            "ExpectedTemplateCount" integer NULL,
            CONSTRAINT "PK_ApplicationProfileVisibleTemplateExpectedCounts" PRIMARY KEY ("ID"),
            CONSTRAINT "FK_ApplicationProfileVisibleTemplateExpectedCounts_Profiles"
                FOREIGN KEY ("ApplicationProfileId") REFERENCES "ApplicationProfiles" ("ID") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_ApplicationProfileVisibleTemplateExpectedCounts_Profile_Key"
            ON "ApplicationProfileVisibleTemplateExpectedCounts" ("ApplicationProfileId", "VisibleSetKey")
            WHERE "GCRecord" = 0;
        """;

    internal const string EnsureTemplateApplicableContractorMinistryPostgres =
        """ALTER TABLE "ApplicationProfileTemplates" ADD COLUMN IF NOT EXISTS "ApplicableContractorMinistry" character varying(200) NULL;""";

    internal const string HealSeretmezlikContractorMinistryPostgres = """
        UPDATE "ApplicationProfiles"
        SET "RequireProject" = false,
            "RequireDepartment" = false,
            "RequireContractorMinistry" = true
        WHERE "Code" = 'seretmezlik';
        """;

    internal const string EnsureInstanceTargetApplicationProfileInstanceIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "TargetApplicationProfileInstanceId" uuid NULL;""";

    internal const string EnsureInstanceTargetApplicationProfileInstanceProgressIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "TargetApplicationProfileInstanceProgressId" uuid NULL;""";

    internal const string EnsureInstanceSubmitToApprovingMinistryIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "SubmitToApprovingMinistryId" uuid NULL;""";

    internal const string EnsureInstanceSubmitToMigrationServiceIdPostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "SubmitToMigrationServiceId" uuid NULL;""";

    internal const string EnsureInstanceCreationProgressRoutePostgres =
        """ALTER TABLE "ApplicationProfileInstances" ADD COLUMN IF NOT EXISTS "CreationProgressRoute" integer NULL;""";

    /// <summary>
    /// Stamp Via on instances that already have approval-leg evidence (dual-list Seretmezlik created before the column existed).
    /// </summary>
    internal const string BackfillInstanceCreationProgressRouteViaPostgres = """
        UPDATE "ApplicationProfileInstances" i
        SET "CreationProgressRoute" = 0
        WHERE i."CreationProgressRoute" IS NULL
          AND (
            i."ApprovalLegProfileID" IS NOT NULL
            OR EXISTS (
              SELECT 1
              FROM "ApplicationProfileInstanceApprovalLegSnapshots" s
              WHERE s."ApplicationProfileInstanceId" = i."ID"
                AND COALESCE(TRIM(s."MinistryShortName"), '') <> ''
                AND COALESCE(s."GCRecord", 0) = 0
            )
          );
        """;

    /// <summary>
    /// Converts instance work-permit location from FK (<c>MovementPermitLocationID</c>) to
    /// comma-separated <c>MovementPermitLocation</c> text using <c>WorkPermittedLocationName</c>.
    /// </summary>
    internal const string ConvertInstanceMovementPermitLocationToStringPostgres = """
        DO $$
        DECLARE
          fk_col text;
          rec record;
        BEGIN
          IF to_regclass('public."ApplicationProfileInstances"') IS NULL THEN
            RETURN;
          END IF;

          IF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = 'ApplicationProfileInstances'
              AND column_name = 'MovementPermitLocationID'
              AND data_type = 'uuid') THEN
            fk_col := 'MovementPermitLocationID';
          ELSIF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = 'ApplicationProfileInstances'
              AND column_name = 'MovementPermitLocationId'
              AND data_type = 'uuid') THEN
            fk_col := 'MovementPermitLocationId';
          ELSIF EXISTS (
            SELECT 1 FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = 'ApplicationProfileInstances'
              AND column_name = 'MovementPermitLocation'
              AND udt_name = 'uuid') THEN
            ALTER TABLE "ApplicationProfileInstances" RENAME COLUMN "MovementPermitLocation" TO "MovementPermitLocationID";
            fk_col := 'MovementPermitLocationID';
          END IF;

          ALTER TABLE "ApplicationProfileInstances"
            ADD COLUMN IF NOT EXISTS "MovementPermitLocation" character varying(500) NULL;

          IF fk_col IS NOT NULL AND to_regclass('public."MovementPermitLocations"') IS NOT NULL THEN
            EXECUTE format(
              'UPDATE "ApplicationProfileInstances" a
               SET "MovementPermitLocation" = COALESCE(NULLIF(BTRIM(m."NameTm"), ''''), a."MovementPermitLocation")
               FROM "MovementPermitLocations" m
               WHERE m."ID" = a.%I
                 AND (a."MovementPermitLocation" IS NULL OR BTRIM(a."MovementPermitLocation") = '''')',
              fk_col);

            FOR rec IN
              SELECT c.conname
              FROM pg_constraint c
              JOIN pg_class t ON t.oid = c.conrelid
              JOIN pg_namespace n ON n.oid = t.relnamespace
              JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ANY (c.conkey)
              WHERE n.nspname = 'public'
                AND t.relname = 'ApplicationProfileInstances'
                AND a.attname = fk_col
                AND c.contype = 'f'
            LOOP
              EXECUTE format(
                'ALTER TABLE "ApplicationProfileInstances" DROP CONSTRAINT IF EXISTS %I',
                rec.conname);
            END LOOP;

            EXECUTE format(
              'ALTER TABLE "ApplicationProfileInstances" DROP COLUMN IF EXISTS %I CASCADE',
              fk_col);
          END IF;
        END $$;
        """;

    internal const string BackfillApprovalLegVersionsPostgres = """
        DO $$
        BEGIN
          IF to_regclass('public."ApplicationProfileApprovalLegVersions"') IS NULL
             OR to_regclass('public."ApplicationProfileApprovalLegs"') IS NULL THEN
            RETURN;
          END IF;

          INSERT INTO "ApplicationProfileApprovalLegVersions"
            ("ID", "GCRecord", "OptimisticLockField", "ApplicationProfileId", "Name", "IsDefault", "Sequence")
          SELECT gen_random_uuid(), 0, 0, p."ID", 'Version 1', true, 1
          FROM "ApplicationProfiles" p
          WHERE COALESCE(p."GCRecord", 0) = 0
            AND EXISTS (
              SELECT 1 FROM "ApplicationProfileApprovalLegs" l
              WHERE l."ApplicationProfileId" = p."ID"
                AND l."ApprovalLegVersionId" IS NULL
                AND COALESCE(l."GCRecord", 0) = 0)
            AND NOT EXISTS (
              SELECT 1 FROM "ApplicationProfileApprovalLegVersions" v
              WHERE v."ApplicationProfileId" = p."ID"
                AND COALESCE(v."GCRecord", 0) = 0);

          UPDATE "ApplicationProfileApprovalLegs" l
          SET "ApprovalLegVersionId" = v."ID"
          FROM "ApplicationProfileApprovalLegVersions" v
          WHERE l."ApplicationProfileId" = v."ApplicationProfileId"
            AND l."ApprovalLegVersionId" IS NULL
            AND COALESCE(l."GCRecord", 0) = 0
            AND COALESCE(v."GCRecord", 0) = 0
            AND v."IsDefault" = true;

          IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = 'FK_ApplicationProfileApprovalLegs_Versions_ApprovalLegVersionId') THEN
            ALTER TABLE "ApplicationProfileApprovalLegs"
              ADD CONSTRAINT "FK_ApplicationProfileApprovalLegs_Versions_ApprovalLegVersionId"
              FOREIGN KEY ("ApprovalLegVersionId") REFERENCES "ApplicationProfileApprovalLegVersions" ("ID") ON DELETE SET NULL;
          END IF;
        END $$;
        """;

    internal static readonly string[] EnsureTemplateCatalogColumnsPostgresStatements =
    [
        EnsureTemplateCatalogScopePostgres,
        EnsureTemplateDataScopePostgres,
        EnsureTemplateCategoryKeyPostgres,
        EnsureProduceRejectionPostgres,
        EnsureChangeInvitationsPostgres,
        EnsureChangeWorkPermitsPostgres,
        EnsureChangeVisasPostgres,
        EnsureChangeBorderZonePermitsPostgres,
        EnsureChangeApplicationProfileInstancesPostgres,
        EnsureRegistrationKindPostgres,
        EnsureRequireRegionPostgres,
        EnsureDefaultRegionIdPostgres,
        EnsureRequireCityPostgres,
        EnsureDefaultCityIdPostgres,
        HealRequireRegionCitySplitPostgres,
        EnsureInstanceRegionIdPostgres,
        EnsureInstanceCityIdPostgres,
        EnsureInstanceFromRegionIdPostgres,
        EnsureInstanceToRegionIdPostgres,
        EnsureRequireFromRegionPostgres,
        EnsureDefaultFromRegionIdPostgres,
        EnsureRequireFromCityPostgres,
        EnsureDefaultFromCityIdPostgres,
        EnsureRequireToRegionPostgres,
        EnsureDefaultToRegionIdPostgres,
        EnsureRequireToCityPostgres,
        EnsureDefaultToCityIdPostgres,
        MigrateInstanceRegionCityToFromToPostgres,
        EnsureDefaultBusinessTripAddressIdPostgres,
        EnsureInstanceBusinessTripAddressIdPostgres,
        EnsureDefaultBusinessTripAddressTypePostgres,
        EnsureDefaultBusinessTripLodgingIdPostgres,
        EnsureDefaultBusinessTripHotelIdPostgres,
        EnsureDefaultBusinessTripHospitalIdPostgres,
        EnsureDefaultBusinessTripOtherSiteIdPostgres,
        EnsureDefaultBusinessTripPrivateHouseAddressPostgres,
        EnsureInstanceBusinessTripAddressTypePostgres,
        EnsureInstanceBusinessTripLodgingIdPostgres,
        EnsureInstanceBusinessTripHotelIdPostgres,
        EnsureInstanceBusinessTripHospitalIdPostgres,
        EnsureInstanceBusinessTripOtherSiteIdPostgres,
        EnsureInstanceBusinessTripPrivateHouseAddressPostgres,
        EnsureRequireInvitationAddressPostgres,
        EnsureRequireInvitationPlacePostgres,
        EnsureRequirePurposePostgres,
        EnsureDefaultPurposePostgres,
        EnsureInstancePurposePostgres,
        EnsureOfficePreparationNotesPostgres,
        EnsureInstanceSpecialFollowUpPostgres,
        EnsureInstanceEntryCheckPointPostgres,
        ..EnsureInstanceLetterheadPostgresStatements,
        ..EnsureOrganizationCatalogPostgresStatements,
        EnsureTemplateApplicableProjectContractPostgres,
        EnsureTemplateApplicableDepartmentPostgres,
        EnsureRequireDepartmentPostgres,
        EnsureDefaultDepartmentPostgres,
        EnsureInstanceDepartmentPostgres,
        EnsureInstanceRequireLaterSummaryFieldsPostgres,
        EnsureTemplateApplicableMigrationServicePostgres,
        EnsureTemplateApplicableTargetApplicationProfilePostgres,
        EnsureTemplateApplicableSubmitToApprovingMinistryPostgres,
        EnsureTemplateApplicableSubmitToMigrationServicePostgres,
        EnsureTemplateRecycledAtUtcPostgres,
        EnsureTemplateRecycledByUserNamePostgres,
        EnsureTemplateValidationInheritedPostgres,
        EnsureTemplateCreatedOnUtcPostgres,
        EnsureTemplateCreatedByUserNamePostgres,
        EnsureTemplateModifiedOnUtcPostgres,
        EnsureTemplateModifiedByUserNamePostgres,
        EnsureTemplateSourceFileIdPostgres,
        EnsureTemplateReviewPlanJsonPostgres,
        EnsureUserReportTemplateCreatedOnUtcPostgres,
        EnsureUserReportTemplateCreatedByUserNamePostgres,
        EnsureUserReportTemplateModifiedOnUtcPostgres,
        EnsureUserReportTemplateModifiedByUserNamePostgres,
        EnsureApprovalLegVersionsTablePostgres,
        HealApprovalLegVersionsGcRecordPostgres,
        EnsureApprovalLegVersionsFkPostgres,
        EnsureApprovalLegVersionIdOnLegsPostgres,
        EnsureInstanceApprovalLegVersionNamePostgres,
        EnsureInstanceApprovalLegVersionIdPostgres,
        BackfillApprovalLegVersionsPostgres,
        EnsureDefaultWorkPermitLocationPostgres,
        EnsureBorderZoneItemBorderZoneLocationPostgres,
        EnsureRequireProcessNumberPostgres,
        EnsureProgressStepVisibilityPostgres,
        EnsureRequireTargetApplicationProfileInstancePostgres,
        EnsureRequireSubmitToOrganizationPostgres,
        EnsureRequireContractorMinistryPostgres,
        EnsureInstanceContractorMinistryPostgres,
        EnsureTemplateApplicableContractorMinistryPostgres,
        HealSeretmezlikContractorMinistryPostgres,
        EnsureInstanceTargetApplicationProfileInstanceIdPostgres,
        EnsureInstanceTargetApplicationProfileInstanceProgressIdPostgres,
        EnsureInstanceSubmitToApprovingMinistryIdPostgres,
        EnsureInstanceSubmitToMigrationServiceIdPostgres,
        EnsureInstanceCreationProgressRoutePostgres,
        BackfillInstanceCreationProgressRouteViaPostgres,
        EnsureDefaultApprovalLegProfilePostgres,
        EnsurePersonPassportLastCountPostgres,
        EnsurePersonVisaLastCountPostgres,
        EnsurePersonInvitationItemLastCountPostgres,
        EnsurePersonWorkPermitItemLastCountPostgres,
        EnsurePersonBorderZoneItemLastCountPostgres,
        EnsurePersonAddressOfResidenceMaxCountPostgres,
        EnsureRequireAddress1Postgres,
        EnsureRequireAddress2Postgres,
        EnsureSyncPersonSavedDetailsPostgres,
        BackfillRequireAddressFlagsFromLegacyPostgres,
        ClearChangeInvitationCaseAddressPostgres,
        ClearExtendVisaWpCaseAddressPostgres,
        ClearCaseAddress1OffProfilesPostgres,
        ClearPersonSalaryAndMedicalPostgres,
        ClearChangeInvitationRequestedLocationsPostgres,
        ClearPassportChangeRequestedLocationsPostgres,
        ClearCancellationRequireAddressPostgres,
        ClearCancellationPersonAddressPostgres,
        ClearGetInvitationWpPersonWorkPermitItemPostgres,
        EnsureInstanceAddress1IdPostgres,
        EnsureInstanceAddress2IdPostgres,
        EnsureInstanceAddress1DefaultTextPostgres,
        EnsureInstanceAddress2DefaultTextPostgres,
        EnsureAddressOfResidenceOwningInstancePostgres,
        EnsureAddressOfResidenceRosterPersonPostgres,
        EnsureAddressOfResidencePersonNullablePostgres,
        EnsureResolvedLinkSlotIndexPostgres,
        ConvertInstanceMovementPermitLocationToStringPostgres,
        EnsureExpectedTemplateCountPostgres,
        EnsureInstanceExpectedTemplateCountPostgres,
        EnsureVisibleTemplateExpectedCountTablePostgres,
    ];

    internal const string EnsureTemplateCatalogColumnsSqlServer = """
        IF OBJECT_ID(N'dbo.ApplicationProfileTemplates', N'U') IS NULL
            RETURN;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'CatalogScope') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD CatalogScope int NOT NULL
                CONSTRAINT DF_ApplicationProfileTemplates_CatalogScope DEFAULT (0);

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'DataScope') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD DataScope int NOT NULL
                CONSTRAINT DF_ApplicationProfileTemplates_DataScope DEFAULT (1);

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'CategoryKey') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD CategoryKey nvarchar(64) NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ApplicableProjectContractId') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ApplicableProjectContractId uniqueidentifier NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ApplicableMigrationServiceId') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ApplicableMigrationServiceId uniqueidentifier NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ApplicableTargetApplicationProfileId') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ApplicableTargetApplicationProfileId uniqueidentifier NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ApplicableSubmitToApprovingMinistryId') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ApplicableSubmitToApprovingMinistryId uniqueidentifier NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ApplicableSubmitToMigrationServiceId') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ApplicableSubmitToMigrationServiceId uniqueidentifier NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'RecycledAtUtc') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD RecycledAtUtc datetime2 NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'RecycledByUserName') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD RecycledByUserName nvarchar(255) NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ValidationInherited') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ValidationInherited bit NOT NULL
                CONSTRAINT DF_ApplicationProfileTemplates_ValidationInherited DEFAULT (0);

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'CreatedOnUtc') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD CreatedOnUtc datetime2 NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'CreatedByUserName') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD CreatedByUserName nvarchar(255) NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ModifiedOnUtc') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ModifiedOnUtc datetime2 NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ModifiedByUserName') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ModifiedByUserName nvarchar(255) NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'SourceFileID') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD SourceFileID uniqueidentifier NULL;

        IF COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ReviewPlanJson') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ReviewPlanJson nvarchar(max) NULL;

        IF OBJECT_ID(N'dbo.UserReportTemplates', N'U') IS NOT NULL
        BEGIN
            IF COL_LENGTH(N'dbo.UserReportTemplates', N'CreatedOnUtc') IS NULL
                ALTER TABLE dbo.UserReportTemplates ADD CreatedOnUtc datetime2 NULL;
            IF COL_LENGTH(N'dbo.UserReportTemplates', N'CreatedByUserName') IS NULL
                ALTER TABLE dbo.UserReportTemplates ADD CreatedByUserName nvarchar(255) NULL;
            IF COL_LENGTH(N'dbo.UserReportTemplates', N'ModifiedOnUtc') IS NULL
                ALTER TABLE dbo.UserReportTemplates ADD ModifiedOnUtc datetime2 NULL;
            IF COL_LENGTH(N'dbo.UserReportTemplates', N'ModifiedByUserName') IS NULL
                ALTER TABLE dbo.UserReportTemplates ADD ModifiedByUserName nvarchar(255) NULL;
        END

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'ProduceRejection') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD ProduceRejection bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_ProduceRejection DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RegistrationKind') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RegistrationKind int NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RegistrationKind DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'OfficePreparationNotes') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD OfficePreparationNotes nvarchar(max) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultBusinessTripAddressId') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultBusinessTripAddressId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'BusinessTripAddressId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD BusinessTripAddressId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultBusinessTripAddressType') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultBusinessTripAddressType int NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultBusinessTripLodgingId') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultBusinessTripLodgingId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultBusinessTripHotelId') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultBusinessTripHotelId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultBusinessTripHospitalId') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultBusinessTripHospitalId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultBusinessTripOtherSiteId') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultBusinessTripOtherSiteId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultBusinessTripPrivateHouseAddress') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultBusinessTripPrivateHouseAddress nvarchar(255) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'BusinessTripAddressType') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD BusinessTripAddressType int NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'BusinessTripLodgingId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD BusinessTripLodgingId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'BusinessTripHotelId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD BusinessTripHotelId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'BusinessTripHospitalId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD BusinessTripHospitalId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'BusinessTripOtherSiteId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD BusinessTripOtherSiteId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'BusinessTripPrivateHouseAddress') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD BusinessTripPrivateHouseAddress nvarchar(255) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequirePurpose') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequirePurpose bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequirePurpose DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultPurpose') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD DefaultPurpose nvarchar(700) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'Purpose') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD Purpose nvarchar(700) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'PersonPassportLastCount') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD PersonPassportLastCount int NOT NULL
                CONSTRAINT DF_ApplicationProfiles_PersonPassportLastCount DEFAULT (1);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'PersonVisaLastCount') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD PersonVisaLastCount int NOT NULL
                CONSTRAINT DF_ApplicationProfiles_PersonVisaLastCount DEFAULT (1);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'PersonInvitationItemLastCount') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD PersonInvitationItemLastCount int NOT NULL
                CONSTRAINT DF_ApplicationProfiles_PersonInvitationItemLastCount DEFAULT (1);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'PersonWorkPermitItemLastCount') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD PersonWorkPermitItemLastCount int NOT NULL
                CONSTRAINT DF_ApplicationProfiles_PersonWorkPermitItemLastCount DEFAULT (1);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'PersonBorderZoneItemLastCount') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD PersonBorderZoneItemLastCount int NOT NULL
                CONSTRAINT DF_ApplicationProfiles_PersonBorderZoneItemLastCount DEFAULT (1);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'PersonAddressOfResidenceMaxCount') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD PersonAddressOfResidenceMaxCount int NOT NULL
                CONSTRAINT DF_ApplicationProfiles_PersonAddressOfResidenceMaxCount DEFAULT (1);

        IF OBJECT_ID(N'dbo.ApplicationProfileInstancePersonResolvedLinks', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstancePersonResolvedLinks', N'LinkSlotIndex') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstancePersonResolvedLinks ADD LinkSlotIndex int NOT NULL
                CONSTRAINT DF_ApplicationProfileInstancePersonResolvedLinks_LinkSlotIndex DEFAULT (1);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireProcessNumber') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireProcessNumber bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireProcessNumber DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'ProgressStepVisibility') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD ProgressStepVisibility nvarchar(max) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireTargetApplicationProfileInstance') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireTargetApplicationProfileInstance bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireTargetApplicationProfileInstance DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireSubmitToOrganization') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireSubmitToOrganization bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireSubmitToOrganization DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireContractorMinistry') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireContractorMinistry bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireContractorMinistry DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'ExpectedTemplateCount') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD ExpectedTemplateCount int NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'ContractorMinistry') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD ContractorMinistry nvarchar(200) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'ExpectedTemplateCount') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD ExpectedTemplateCount int NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND OBJECT_ID(N'dbo.ApplicationProfileVisibleTemplateExpectedCounts', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.ApplicationProfileVisibleTemplateExpectedCounts (
                ID uniqueidentifier NOT NULL CONSTRAINT PK_ApplicationProfileVisibleTemplateExpectedCounts PRIMARY KEY,
                GCRecord int NOT NULL CONSTRAINT DF_ApplicationProfileVisibleTemplateExpectedCounts_GCRecord DEFAULT (0),
                OptimisticLockField int NOT NULL CONSTRAINT DF_ApplicationProfileVisibleTemplateExpectedCounts_OLF DEFAULT (0),
                ApplicationProfileId uniqueidentifier NOT NULL,
                VisibleSetKey nvarchar(max) NOT NULL CONSTRAINT DF_ApplicationProfileVisibleTemplateExpectedCounts_Key DEFAULT (N''),
                ExpectedTemplateCount int NULL,
                CONSTRAINT FK_ApplicationProfileVisibleTemplateExpectedCounts_Profiles
                    FOREIGN KEY (ApplicationProfileId) REFERENCES dbo.ApplicationProfiles(ID) ON DELETE CASCADE
            );
        END;

        IF OBJECT_ID(N'dbo.ApplicationProfileTemplates', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileTemplates', N'ApplicableContractorMinistry') IS NULL
            ALTER TABLE dbo.ApplicationProfileTemplates ADD ApplicableContractorMinistry nvarchar(200) NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'TargetApplicationProfileInstanceId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD TargetApplicationProfileInstanceId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'TargetApplicationProfileInstanceProgressId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD TargetApplicationProfileInstanceProgressId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'SubmitToApprovingMinistryId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD SubmitToApprovingMinistryId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'SubmitToMigrationServiceId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD SubmitToMigrationServiceId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'CreationProgressRoute') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD CreationProgressRoute int NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'CreationProgressRoute') IS NOT NULL
        BEGIN
            UPDATE i
            SET CreationProgressRoute = 0
            FROM dbo.ApplicationProfileInstances i
            WHERE i.CreationProgressRoute IS NULL
              AND (
                i.ApprovalLegProfileID IS NOT NULL
                OR EXISTS (
                  SELECT 1
                  FROM dbo.ApplicationProfileInstanceApprovalLegSnapshots s
                  WHERE s.ApplicationProfileInstanceId = i.ID
                    AND NULLIF(LTRIM(RTRIM(s.MinistryShortName)), N'') IS NOT NULL
                    AND ISNULL(s.GCRecord, 0) = 0
                )
              );
        END

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireInvitationAddress') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireInvitationAddress bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireInvitationAddress DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireInvitationPlace') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireInvitationPlace bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireInvitationPlace DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'FromRegionId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD FromRegionId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'ToRegionId') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD ToRegionId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
        BEGIN
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireFromRegion') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD RequireFromRegion bit NOT NULL
                    CONSTRAINT DF_ApplicationProfiles_RequireFromRegion DEFAULT (0);
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultFromRegionId') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD DefaultFromRegionId uniqueidentifier NULL;
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireFromCity') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD RequireFromCity bit NOT NULL
                    CONSTRAINT DF_ApplicationProfiles_RequireFromCity DEFAULT (0);
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultFromCityId') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD DefaultFromCityId uniqueidentifier NULL;
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireToRegion') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD RequireToRegion bit NOT NULL
                    CONSTRAINT DF_ApplicationProfiles_RequireToRegion DEFAULT (0);
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultToRegionId') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD DefaultToRegionId uniqueidentifier NULL;
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireToCity') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD RequireToCity bit NOT NULL
                    CONSTRAINT DF_ApplicationProfiles_RequireToCity DEFAULT (0);
            IF COL_LENGTH(N'dbo.ApplicationProfiles', N'DefaultToCityId') IS NULL
                ALTER TABLE dbo.ApplicationProfiles ADD DefaultToCityId uniqueidentifier NULL;
        END

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
        BEGIN
            UPDATE dbo.ApplicationProfileInstances
            SET ToRegionId = RegionId
            WHERE ToRegionId IS NULL AND RegionId IS NOT NULL;

            UPDATE dbo.ApplicationProfileInstances
            SET ToCityID = CityId
            WHERE ToCityID IS NULL AND CityId IS NOT NULL;

            UPDATE i
            SET FromRegionId = c.RegionID
            FROM dbo.ApplicationProfileInstances i
            INNER JOIN dbo.Cities c ON c.ID = i.FromCityID
            WHERE i.FromRegionId IS NULL AND c.RegionID IS NOT NULL;
        END

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
        BEGIN
            UPDATE dbo.ApplicationProfiles
            SET RequireToRegion = 1, RequireToCity = 1, RequireFromRegion = 1, RequireFromCity = 1
            WHERE Code IN (N'business_trip_departure', N'business_trip_arrival', N'check_in_internal', N'check_out_internal')
               OR ActionFamily = 3;

            UPDATE dbo.ApplicationProfiles
            SET RequireToRegion = CASE WHEN RequireToRegion = 1 OR RequireRegion = 1 THEN 1 ELSE 0 END,
                RequireToCity = CASE WHEN RequireToCity = 1 OR RequireCity = 1 THEN 1 ELSE 0 END,
                DefaultToRegionId = COALESCE(DefaultToRegionId, DefaultRegionId),
                DefaultToCityId = COALESCE(DefaultToCityId, DefaultCityId)
            WHERE RequireRegion = 1 OR RequireCity = 1
               OR DefaultRegionId IS NOT NULL OR DefaultCityId IS NOT NULL;
        END

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireAddress1') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireAddress1 bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireAddress1 DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireAddress2') IS NULL
            ALTER TABLE dbo.ApplicationProfiles ADD RequireAddress2 bit NOT NULL
                CONSTRAINT DF_ApplicationProfiles_RequireAddress2 DEFAULT (0);

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
        BEGIN
            UPDATE dbo.ApplicationProfiles
            SET RequireAddress1 = 1,
                RequireAddress2 = CASE WHEN COALESCE(PersonAddressOfResidenceMaxCount, 1) >= 2 THEN 1 ELSE 0 END
            WHERE COALESCE(RequirePersonAddressOfResidence, 0) = 1
              AND COALESCE(RequireAddress1, 0) = 0
              AND COALESCE(RequireAddress2, 0) = 0
              AND COALESCE(ActionFamily, 0) <> 1
              AND LOWER(COALESCE(Code, N'')) <> N'extend_visa_wp';

            UPDATE dbo.ApplicationProfiles
            SET RequireAddress1 = 0
            WHERE LOWER(COALESCE(Code, N'')) = N'extend_visa_wp'
              AND COALESCE(RequireAddress1, 0) = 1;
            UPDATE dbo.ApplicationProfiles
            SET RequireBorderZone = 0,
                RequireWorkPermitLocation = 0
            WHERE LOWER(COALESCE(Code, N'')) = N'change_invitation'
              AND (COALESCE(RequireBorderZone, 0) = 1 OR COALESCE(RequireWorkPermitLocation, 0) = 1);

            UPDATE dbo.ApplicationProfiles
            SET RequireAddress1 = 0,
                RequireAddress2 = 0
            WHERE ActionFamily = 1
              AND (COALESCE(RequireAddress1, 0) = 1 OR COALESCE(RequireAddress2, 0) = 1);

            UPDATE dbo.ApplicationProfiles
            SET RequirePersonAddressOfResidence = 0
            WHERE ActionFamily = 1
              AND COALESCE(RequirePersonAddressOfResidence, 0) = 1;
        END

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'Address1Id') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD Address1Id uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'Address2Id') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD Address2Id uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
        IF OBJECT_ID(N'dbo.ApplicationProfileInstances', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'Address1DefaultText') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD Address1DefaultText nvarchar(max) NULL;

           AND COL_LENGTH(N'dbo.ApplicationProfileInstances', N'Address2DefaultText') IS NULL
            ALTER TABLE dbo.ApplicationProfileInstances ADD Address2DefaultText nvarchar(max) NULL;

        IF OBJECT_ID(N'dbo.AddressesOfResidence', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.AddressesOfResidence', N'OwningApplicationProfileInstanceId') IS NULL
            ALTER TABLE dbo.AddressesOfResidence ADD OwningApplicationProfileInstanceId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.AddressesOfResidence', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.AddressesOfResidence', N'RosterPersonId') IS NULL
            ALTER TABLE dbo.AddressesOfResidence ADD RosterPersonId uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.AddressesOfResidence', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.AddressesOfResidence', N'PersonID') IS NOT NULL
           AND EXISTS (
               SELECT 1 FROM sys.columns
               WHERE object_id = OBJECT_ID(N'dbo.AddressesOfResidence')
                 AND name = N'PersonID'
                 AND is_nullable = 0)
            ALTER TABLE dbo.AddressesOfResidence ALTER COLUMN PersonID uniqueidentifier NULL;

        IF OBJECT_ID(N'dbo.ApplicationProfiles', N'U') IS NOT NULL
           AND COL_LENGTH(N'dbo.ApplicationProfiles', N'RequireContractorMinistry') IS NOT NULL
            UPDATE dbo.ApplicationProfiles
            SET RequireProject = 0,
                RequireDepartment = 0,
                RequireContractorMinistry = 1
            WHERE Code = N'seretmezlik';
        """;

    public static void ApplyIfMissing(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        // Greenfield: CREATE TABLE IF NOT EXISTS would poison an empty DB so EF EnsureCreated no-ops.
        if (DatabaseProviderDetector.IsPostgreSql(connectionString)
            && !PostgresRelationExists.All(connectionString, "People"))
            return;

        var cleaned = DatabaseProviderDetector.StripEfCoreProvider(connectionString);
        if (DatabaseProviderDetector.IsPostgreSql(connectionString))
        {
            using var connection = new NpgsqlConnection(cleaned);
            connection.Open();
            Execute(connection, EnsureSchemaPostgres);
            foreach (var sql in EnsureTemplateCatalogColumnsPostgresStatements)
                Execute(connection, sql);
            return;
        }

        using var sqlConnection = new SqlConnection(cleaned);
        sqlConnection.Open();
        Execute(sqlConnection, EnsureSchemaSqlServer);
        Execute(sqlConnection, EnsureTemplateCatalogColumnsSqlServer);
    }

    private static void Execute(System.Data.Common.DbConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
