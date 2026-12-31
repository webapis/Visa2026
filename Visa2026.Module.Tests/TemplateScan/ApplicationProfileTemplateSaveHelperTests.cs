#nullable enable

using System;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.TemplateScan;

public class ApplicationProfileTemplateSaveHelperTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Save_rejects_blank_template_name(string? name)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            ApplicationProfileTemplateSaveHelper.Save(new ApplicationProfileTemplateSaveRequest
            {
                ObjectSpace = null!,
                Profile = null!,
                TemplateName = name!,
                DataScope = default,
                CatalogScope = default,
                Content = [1],
            }));

        Assert.Contains("template name", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ApplyCatalogApplicability_SharedCatalog_ClearsContractBinding()
    {
        var contractId = Guid.NewGuid();
        var template = new ApplicationProfileTemplate
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.Global,
            ApplicableProjectContractId = contractId,
            ApplicableDepartmentId = Guid.NewGuid(),
        };

        ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
            template,
            objectSpace: null,
            ApplicationProfileTemplateCatalogScope.Global,
            contractId,
            migrationServiceId: null);

        Assert.Null(template.ApplicableProjectContractId);
        Assert.Null(template.ApplicableDepartmentId);
        Assert.Null(template.ApplicableMigrationServiceId);
    }

    [Fact]
    public void ApplyCatalogApplicability_ProfileSpecific_SetsProjectContract()
    {
        var contractId = Guid.NewGuid();
        var template = new ApplicationProfileTemplate
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
        };

        ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
            template,
            objectSpace: null,
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            contractId,
            migrationServiceId: null);

        Assert.Equal(contractId, template.ApplicableProjectContractId);
        Assert.Null(template.ApplicableMigrationServiceId);
        Assert.Null(template.ApplicableDepartmentId);
    }

    [Fact]
    public void ApplyCatalogApplicability_ProfileSpecific_DepartmentNarrowsProject()
    {
        var contractId = Guid.NewGuid();
        var departmentId = Guid.NewGuid();
        var template = new ApplicationProfileTemplate
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
        };

        ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
            template,
            objectSpace: null,
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            contractId,
            migrationServiceId: null,
            departmentId);

        Assert.Equal(contractId, template.ApplicableProjectContractId);
        Assert.Equal(departmentId, template.ApplicableDepartmentId);
    }

    [Fact]
    public void ApplyCatalogApplicability_DirectMigration_ClearsDepartment()
    {
        var serviceId = Guid.NewGuid();
        var template = new ApplicationProfileTemplate
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            ApplicableDepartmentId = Guid.NewGuid(),
        };

        ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
            template,
            objectSpace: null,
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            projectContractId: null,
            serviceId,
            Guid.NewGuid());

        Assert.Equal(serviceId, template.ApplicableMigrationServiceId);
        Assert.Null(template.ApplicableDepartmentId);
    }

    [Fact]
    public void ApplyCatalogApplicability_ProfileSpecificEmpty_MeansAllInstances()
    {
        var template = new ApplicationProfileTemplate
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            ApplicableProjectContractId = Guid.NewGuid(),
            ApplicableMigrationServiceId = Guid.NewGuid(),
        };

        ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
            template,
            objectSpace: null,
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            projectContractId: null,
            migrationServiceId: null);

        Assert.Null(template.ApplicableProjectContractId);
        Assert.Null(template.ApplicableMigrationServiceId);
    }

    [Fact]
    public void ApplyCatalogApplicability_Seretmezlik_RequiresTargetTypeAndGuramaAndStoresContractorMinistry()
    {
        var profile = new ApplicationProfile { RequireTargetApplicationProfileInstance = true };
        var typeId = Guid.NewGuid();
        var guramaId = Guid.NewGuid();
        var template = new ApplicationProfileTemplate
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            ApplicationProfile = profile,
            ApplicableMigrationServiceId = Guid.NewGuid(),
            ApplicableSubmitToApprovingMinistryId = Guid.NewGuid(),
        };

        var missingType = Assert.Throws<DevExpress.ExpressApp.UserFriendlyException>(() =>
            ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
                template,
                objectSpace: null,
                ApplicationProfileTemplateCatalogScope.ProfileSpecific,
                projectContractId: null,
                migrationServiceId: Guid.NewGuid(),
                profile: profile));
        Assert.Contains("application type", missingType.Message, StringComparison.OrdinalIgnoreCase);

        var missingGurama = Assert.Throws<DevExpress.ExpressApp.UserFriendlyException>(() =>
            ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
                template,
                objectSpace: null,
                ApplicationProfileTemplateCatalogScope.ProfileSpecific,
                projectContractId: null,
                migrationServiceId: Guid.NewGuid(),
                profile: profile,
                targetApplicationProfileId: typeId,
                contractorMinistry: "Energetika"));
        Assert.Contains("Gurama iber", missingGurama.Message, StringComparison.OrdinalIgnoreCase);

        ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
            template,
            objectSpace: null,
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            projectContractId: null,
            migrationServiceId: Guid.NewGuid(),
            profile: profile,
            targetApplicationProfileId: typeId,
            submitToApprovingMinistryId: guramaId,
            contractorMinistry: "Energetika");

        Assert.Equal(typeId, template.ApplicableTargetApplicationProfileId);
        Assert.Equal("Energetika", template.ApplicableContractorMinistry);
        Assert.Null(template.ApplicableMigrationServiceId);
        Assert.Equal(guramaId, template.ApplicableSubmitToApprovingMinistryId);
        Assert.Null(template.ApplicableSubmitToMigrationServiceId);
    }

    [Fact]
    public void ApplyCatalogApplicability_Seretmezlik_EmptyContractorMinistryMeansEveryMinistry()
    {
        var profile = new ApplicationProfile { RequireTargetApplicationProfileInstance = true };
        var typeId = Guid.NewGuid();
        var guramaId = Guid.NewGuid();
        var template = new ApplicationProfileTemplate
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            ApplicationProfile = profile,
        };

        ApplicationProfileTemplateSaveHelper.ApplyCatalogApplicability(
            template,
            objectSpace: null,
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            projectContractId: null,
            migrationServiceId: null,
            profile: profile,
            targetApplicationProfileId: typeId,
            submitToApprovingMinistryId: guramaId);

        Assert.Equal(typeId, template.ApplicableTargetApplicationProfileId);
        Assert.Null(template.ApplicableContractorMinistry);
        Assert.Equal(guramaId, template.ApplicableSubmitToApprovingMinistryId);
        Assert.Null(template.ApplicableSubmitToMigrationServiceId);
    }

    [Fact]
    public void SaveRequest_omits_source_so_convert_does_not_require_yellow_bytes()
    {
        var request = new ApplicationProfileTemplateSaveRequest
        {
            ObjectSpace = null!,
            Profile = null!,
            TemplateName = "Converted",
            DataScope = ApplicationProfileTemplateDataScope.Both,
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            Content = [1],
        };

        Assert.Null(request.SourceContent);
        Assert.Null(request.SourceFileName);
    }

    [Fact]
    public void ShouldWriteLinkedMasterFile_ThisProfile_SkipsExistingSharedName()
    {
        Assert.True(ApplicationProfileTemplateSaveHelper.ShouldWriteLinkedMasterFile(
            ApplicationProfileTemplateCatalogScope.Global,
            nameIsUsedAsSharedInclude: true));
        Assert.True(ApplicationProfileTemplateSaveHelper.ShouldWriteLinkedMasterFile(
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            nameIsUsedAsSharedInclude: false));
        Assert.False(ApplicationProfileTemplateSaveHelper.ShouldWriteLinkedMasterFile(
            ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            nameIsUsedAsSharedInclude: true));
        Assert.True(ApplicationProfileTemplateSaveHelper.ShouldWriteLinkedMasterFile(
            ApplicationProfileTemplateCatalogScope.Clonable,
            nameIsUsedAsSharedInclude: false));
        Assert.False(ApplicationProfileTemplateSaveHelper.ShouldWriteLinkedMasterFile(
            ApplicationProfileTemplateCatalogScope.Clonable,
            nameIsUsedAsSharedInclude: true));
    }

    [Fact]
    public void AllocateUniqueTemplateName_WordRosterNameTaken_Appends_2()
    {
        var unique = ApplicationProfileTemplateSaveHelper.AllocateUniqueTemplateName(
            "Dasary_yurt_rayatlarynyn_sanawy_cakylyk",
            ["DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK", "YUZTUTMA"]);

        Assert.Equal("Dasary_yurt_rayatlarynyn_sanawy_cakylyk_2", unique);
    }

    [Fact]
    public void AllocateUniqueTemplateName_SecondCopy_Appends_3()
    {
        var unique = ApplicationProfileTemplateSaveHelper.AllocateUniqueTemplateName(
            "Sanaw",
            ["Sanaw", "Sanaw_2"]);

        Assert.Equal("Sanaw_3", unique);
    }

    [Fact]
    public void AllocateUniqueTemplateName_FreeName_Unchanged()
    {
        Assert.Equal(
            "New_sanaw",
            ApplicationProfileTemplateSaveHelper.AllocateUniqueTemplateName(
                "New_sanaw",
                ["Other"]));
    }

    [Fact]
    public void CollectExistingTemplateNames_AllowsSameNameAcrossWordAndExcel()
    {
        var profile = new ApplicationProfile();
        profile.NestedTemplates.Add(new ApplicationProfileTemplate
        {
            ID = Guid.NewGuid(),
            TemplateName = "Turkmengaz_sanaw_template",
            TemplateKind = ApplicationProfileTemplateKind.Excel,
        });

        var wordNames = ApplicationProfileTemplateSaveHelper.CollectExistingTemplateNames(
            objectSpace: null,
            profile,
            ApplicationProfileTemplateKind.Word);
        var excelNames = ApplicationProfileTemplateSaveHelper.CollectExistingTemplateNames(
            objectSpace: null,
            profile,
            ApplicationProfileTemplateKind.Excel);

        Assert.Empty(wordNames);
        Assert.Equal(["Turkmengaz_sanaw_template"], excelNames);
        Assert.Equal(
            "Turkmengaz_sanaw_template",
            ApplicationProfileTemplateSaveHelper.AllocateUniqueTemplateName("Turkmengaz_sanaw_template", wordNames));
    }
}
