using System;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.WordReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationProfileNestedTemplateCatalogHelperTests
{
    [Fact]
    public void IsVisibleForInstance_UnscopedProfileTemplate_IsVisible()
    {
        var template = ProfileTemplate();
        var app = ViaMinistryApp(new ProjectContract { ID = Guid.NewGuid() });

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, app));
    }

    [Fact]
    public void IsVisibleForInstance_Clonable_StaysOffTheCaseCatalog()
    {
        var template = ProfileTemplate();
        template.CatalogScope = ApplicationProfileTemplateCatalogScope.Clonable;
        var app = ViaMinistryApp(new ProjectContract { ID = Guid.NewGuid() });

        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, app));
    }

    [Fact]
    public void IsVisibleForInstance_ViaMinistry_MatchesProjectContract()
    {
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var template = ProfileTemplate();
        template.ApplicableProjectContract = contract;
        template.ApplicableProjectContractId = contract.ID;

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, ViaMinistryApp(contract)));
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, ViaMinistryApp(new ProjectContract { ID = Guid.NewGuid() })));
    }

    [Fact]
    public void IsVisibleForInstance_ViaMinistry_DepartmentNarrowsProject()
    {
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var department = new Department { ID = Guid.NewGuid() };
        var template = ProfileTemplate();
        template.ApplicableProjectContractId = contract.ID;
        template.ApplicableDepartmentId = department.ID;

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, ViaMinistryApp(contract, department)));
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, ViaMinistryApp(contract, new Department { ID = Guid.NewGuid() })));
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, ViaMinistryApp(contract)));
    }

    [Fact]
    public void IsVisibleForInstance_ViaMinistry_EmptyDepartmentMatchesEveryDepartment()
    {
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var template = ProfileTemplate();
        template.ApplicableProjectContractId = contract.ID;

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, ViaMinistryApp(contract, new Department { ID = Guid.NewGuid() })));
        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, ViaMinistryApp(contract)));
    }

    [Fact]
    public void IsVisibleForInstance_DirectMigration_MatchesMigrationService()
    {
        var service = new MigrationService { ID = Guid.NewGuid() };
        var template = ProfileTemplate();
        template.ApplicableMigrationService = service;
        template.ApplicableMigrationServiceId = service.ID;

        var match = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
            },
            MigrationService = service,
        };
        var other = new ApplicationProfileInstance
        {
            ApplicationProfile = new ApplicationProfile
            {
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
            },
            MigrationService = new MigrationService { ID = Guid.NewGuid() },
        };

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, match));
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, other));
    }

    [Fact]
    public void IsVisibleForInstance_Seretmezlik_MatchesTargetTypeContractorMinistryAndGurama()
    {
        var invitation = new ApplicationProfile { ID = Guid.NewGuid(), Name = "Çakylyk" };
        var visa = new ApplicationProfile { ID = Guid.NewGuid(), Name = "Wiza" };
        var seretmezlik = new ApplicationProfile
        {
            ID = Guid.NewGuid(),
            RequireTargetApplicationProfileInstance = true,
            ProgressRoute = ApplicationProfileInstanceProgressRouteKind.DirectToMigrationService,
        };
        var gurlusyk = new ApprovingMinistry { ID = Guid.NewGuid() };
        var energetika = new ApprovingMinistry { ID = Guid.NewGuid() };

        var template = ProfileTemplate();
        template.ApplicationProfile = seretmezlik;
        template.ApplicableTargetApplicationProfileId = invitation.ID;
        template.ApplicableContractorMinistry = "Energetika";
        template.ApplicableSubmitToApprovingMinistry = gurlusyk;
        template.ApplicableSubmitToApprovingMinistryId = gurlusyk.ID;

        var match = SeretmezlikApp(seretmezlik, invitation, ministry: gurlusyk, contractorMinistry: "Energetika");
        var otherType = SeretmezlikApp(seretmezlik, visa, ministry: gurlusyk, contractorMinistry: "Energetika");
        var otherMinistry = SeretmezlikApp(seretmezlik, invitation, ministry: gurlusyk, contractorMinistry: "Gurluşyk");
        var otherGurama = SeretmezlikApp(seretmezlik, invitation, ministry: energetika, contractorMinistry: "Energetika");

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, match));
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, otherType));
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, otherMinistry));
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(template, otherGurama));
    }

    [Fact]
    public void IsVisibleForInstance_Seretmezlik_EmptyContractorMinistryMatchesEveryMinistry()
    {
        var invitation = new ApplicationProfile { ID = Guid.NewGuid(), Name = "Çakylyk" };
        var seretmezlik = new ApplicationProfile
        {
            ID = Guid.NewGuid(),
            RequireTargetApplicationProfileInstance = true,
        };
        var template = ProfileTemplate();
        template.ApplicationProfile = seretmezlik;
        template.ApplicableTargetApplicationProfileId = invitation.ID;

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, SeretmezlikApp(seretmezlik, invitation, contractorMinistry: "Energetika")));
        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template, SeretmezlikApp(seretmezlik, invitation, contractorMinistry: "Gurluşyk")));
    }

    [Fact]
    public void IsVisibleForInstance_Seretmezlik_EmptyGuramaMatchesEveryOrganization()
    {
        var invitation = new ApplicationProfile { ID = Guid.NewGuid(), Name = "Çakylyk" };
        var seretmezlik = new ApplicationProfile
        {
            ID = Guid.NewGuid(),
            RequireTargetApplicationProfileInstance = true,
        };
        var template = ProfileTemplate();
        template.ApplicationProfile = seretmezlik;
        template.ApplicableTargetApplicationProfileId = invitation.ID;
        template.ApplicableContractorMinistry = "Energetika";

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template,
            SeretmezlikApp(
                seretmezlik,
                invitation,
                ministry: new ApprovingMinistry { ID = Guid.NewGuid() },
                contractorMinistry: "Energetika")));
        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template,
            SeretmezlikApp(
                seretmezlik,
                invitation,
                migration: new MigrationService { ID = Guid.NewGuid() },
                contractorMinistry: "Energetika")));
    }

    [Fact]
    public void IsVisibleForInstance_Seretmezlik_LegacyRowWithoutTypeStaysVisible()
    {
        var seretmezlik = new ApplicationProfile
        {
            ID = Guid.NewGuid(),
            RequireTargetApplicationProfileInstance = true,
        };
        var template = ProfileTemplate();
        template.ApplicationProfile = seretmezlik;

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.IsVisibleForInstance(
            template,
            SeretmezlikApp(seretmezlik, new ApplicationProfile { ID = Guid.NewGuid() }, ministry: null)));
    }

    [Fact]
    public void GetOrderedTemplates_HidesNonMatchingProfileSpecific()
    {
        var contract = new ProjectContract { ID = Guid.NewGuid() };
        var shown = ProfileTemplate();
        shown.TemplateName = "Shown";
        shown.ApplicableProjectContractId = contract.ID;
        var hidden = ProfileTemplate();
        hidden.TemplateName = "Hidden";
        hidden.ApplicableProjectContractId = Guid.NewGuid();
        var category = ProfileTemplate();
        category.TemplateName = "Category";
        category.CatalogScope = ApplicationProfileTemplateCatalogScope.Category;

        var app = ViaMinistryApp(contract);
        app.ApplicationProfile!.NestedTemplates = new ObservableCollection<ApplicationProfileTemplate>
        {
            shown, hidden, category,
        };

        var names = ApplicationProfileNestedTemplateCatalogHelper.GetOrderedTemplates(app)
            .Select(t => t.TemplateName)
            .ToList();

        Assert.Contains("Shown", names);
        Assert.Contains("Category", names);
        Assert.DoesNotContain("Hidden", names);
    }

    [Fact]
    public void GetOrderedTemplates_HidesRecycledProfileSpecific()
    {
        var live = ProfileTemplate();
        live.TemplateName = "Live";
        var recycled = ProfileTemplate();
        recycled.TemplateName = "Recycled";
        recycled.RecycledAtUtc = DateTime.UtcNow;

        var app = ViaMinistryApp(new ProjectContract { ID = Guid.NewGuid() });
        app.ApplicationProfile!.NestedTemplates = new ObservableCollection<ApplicationProfileTemplate>
        {
            live, recycled,
        };

        var names = ApplicationProfileNestedTemplateCatalogHelper.GetOrderedTemplates(app)
            .Select(t => t.TemplateName)
            .ToList();

        Assert.Contains("Live", names);
        Assert.DoesNotContain("Recycled", names);
        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.UsesProfileNestedCatalog(app));
        Assert.Equal("Recycled", ApplicationProfileNestedTemplateCatalogHelper.GetRecycledTemplates(app).Single().TemplateName);
    }

    [Fact]
    public void UsesProfileNestedCatalog_TrueWhenOnlyRecycledRemain()
    {
        var recycled = ProfileTemplate();
        recycled.TemplateName = "SANAW_CLK_013";
        recycled.RecycledAtUtc = DateTime.UtcNow;

        var app = ViaMinistryApp(new ProjectContract { ID = Guid.NewGuid() });
        app.ApplicationProfile!.NestedTemplates = new ObservableCollection<ApplicationProfileTemplate>
        {
            recycled,
        };

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.UsesProfileNestedCatalog(app));
        Assert.Empty(ApplicationProfileNestedTemplateCatalogHelper.GetOrderedTemplates(app));
        Assert.Single(ApplicationProfileNestedTemplateCatalogHelper.GetRecycledTemplates(app));
    }

    [Fact]
    public void UsesProfileNestedCatalog_TrueWhenProfileHasNoNestedTemplates()
    {
        var app = ViaMinistryApp(new ProjectContract { ID = Guid.NewGuid() });
        app.ApplicationProfile!.NestedTemplates = new ObservableCollection<ApplicationProfileTemplate>();

        Assert.True(ApplicationProfileNestedTemplateCatalogHelper.UsesProfileNestedCatalog(app));
        Assert.Empty(ApplicationProfileNestedTemplateCatalogHelper.GetOrderedTemplates(app));
        Assert.Empty(ApplicationProfileNestedTemplateCatalogHelper.GetRecycledTemplates(app));
    }

    [Fact]
    public void UsesProfileNestedCatalog_FalseWhenNoProfile()
    {
        Assert.False(ApplicationProfileNestedTemplateCatalogHelper.UsesProfileNestedCatalog(
            new ApplicationProfileInstance()));
    }

    [Fact]
    public void PickMergeTemplate_same_name_keeps_excel_and_word_apart()
    {
        var wordId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var excelId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var matches = new[]
        {
            new UserReportTemplate
            {
                ID = wordId,
                TemplateName = "DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK",
                TemplateOutputFormat = TemplateOutputFormat.Word,
            },
            new UserReportTemplate
            {
                ID = excelId,
                TemplateName = "DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK",
                TemplateOutputFormat = TemplateOutputFormat.Excel,
            },
        };

        Assert.Equal(excelId, ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
            matches, ApplicationProfileTemplateKind.Excel)!.ID);
        Assert.Equal(wordId, ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
            matches, ApplicationProfileTemplateKind.Word)!.ID);
    }

    [Fact]
    public void PickMergeTemplate_does_not_revive_the_other_format_when_fallback_is_off()
    {
        var word = new UserReportTemplate
        {
            ID = Guid.NewGuid(),
            TemplateName = "SANAW",
            TemplateOutputFormat = TemplateOutputFormat.Word,
        };
        var excel = new UserReportTemplate
        {
            ID = Guid.NewGuid(),
            TemplateName = "SANAW",
            TemplateOutputFormat = TemplateOutputFormat.Excel,
        };

        Assert.Null(ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
            new[] { word },
            ApplicationProfileTemplateKind.Excel,
            allowUnmatchedFallback: false));
        Assert.Null(ApplicationProfileNestedTemplateCatalogHelper.PickMergeTemplate(
            new[] { excel },
            ApplicationProfileTemplateKind.Word,
            allowUnmatchedFallback: false));
    }

    [Fact]
    public void SharedNameKindKey_separates_word_and_excel_with_same_name()
    {
        var wordKey = ApplicationWordReportPackageCatalogService.SharedNameKindKey(
            "Turkmengaz_sanaw_template",
            ApplicationWordReportPackageEntryKind.UserWord);
        var excelKey = ApplicationWordReportPackageCatalogService.SharedNameKindKey(
            "Turkmengaz_sanaw_template",
            ApplicationWordReportPackageEntryKind.UserExcel);

        Assert.NotEqual(wordKey, excelKey);
    }

    [Fact]
    public void WithProfileFile_excel_row_downloads_as_xlsx_when_shared_user_template_is_word()
    {
        var userTemplate = new UserReportTemplate
        {
            ID = Guid.NewGuid(),
            TemplateName = "DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK",
            TemplateOutputFormat = TemplateOutputFormat.Word,
            ExcelMergeMode = ExcelMergeMode.SingleItem,
            TemplateFile = new FileData
            {
                FileName = "DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK.docx",
                Content = new byte[] { 1, 2, 3 },
            },
        };
        var profileTemplate = new ApplicationProfileTemplate
        {
            TemplateName = "DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK",
            TemplateKind = ApplicationProfileTemplateKind.Excel,
            TemplateFile = new FileData
            {
                FileName = "sanaw.xlsx",
                Content = new byte[] { 9, 9, 9, 9 },
            },
        };

        var merge = ApplicationProfileNestedTemplateCatalogHelper.WithProfileFile(userTemplate, profileTemplate);

        Assert.Equal(TemplateOutputFormat.Excel, merge.GetEffectiveOutputFormat());
        Assert.Equal(ExcelMergeMode.ItemList, merge.ExcelMergeMode);
        Assert.EndsWith(".xlsx", merge.TemplateFile.FileName, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(new byte[] { 9, 9, 9, 9 }, merge.TemplateFile.Content);
        Assert.Equal(TemplateOutputFormat.Word, userTemplate.GetEffectiveOutputFormat());
    }

    [Fact]
    public void WithProfileFile_excel_kind_keeps_word_when_the_saved_file_is_a_word_package()
    {
        var userTemplate = new UserReportTemplate
        {
            ID = Guid.NewGuid(),
            TemplateName = "DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK",
            TemplateOutputFormat = TemplateOutputFormat.Word,
            ExcelMergeMode = ExcelMergeMode.ItemList,
            TemplateFile = new FileData
            {
                FileName = "shared.docx",
                Content = MinimalOpenXml("word/document.xml"),
            },
        };
        var profileTemplate = new ApplicationProfileTemplate
        {
            TemplateName = "DASARY_YURT_RAYATLARYNYN_SANAWY_CAKYLYK",
            TemplateKind = ApplicationProfileTemplateKind.Excel,
            TemplateFile = new FileData
            {
                FileName = "Dasary_yurt_rayatlarynyn_sanawy_cakylyk.docx",
                Content = MinimalOpenXml("word/document.xml"),
            },
        };

        var merge = ApplicationProfileNestedTemplateCatalogHelper.WithProfileFile(userTemplate, profileTemplate);

        Assert.Equal(TemplateOutputFormat.Word, merge.GetEffectiveOutputFormat());
        Assert.EndsWith(".docx", merge.TemplateFile.FileName, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(profileTemplate.TemplateFile.Content, merge.TemplateFile.Content);
    }

    private static byte[] MinimalOpenXml(string entryName)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry(entryName);
            using var writer = new StreamWriter(entry.Open());
            writer.Write("<xml/>");
        }

        return stream.ToArray();
    }

    private static ApplicationProfileTemplate ProfileTemplate() =>
        new()
        {
            CatalogScope = ApplicationProfileTemplateCatalogScope.ProfileSpecific,
            TemplateKind = ApplicationProfileTemplateKind.Word,
            TemplateName = "T",
        };

    private static ApplicationProfileInstance ViaMinistryApp(ProjectContract contract, Department? department = null) =>
        new()
        {
            ApplicationProfile = new ApplicationProfile
            {
                ProgressRoute = ApplicationProfileInstanceProgressRouteKind.ViaMinistries,
            },
            ProjectContract = contract,
            Department = department,
        };

    private static ApplicationProfileInstance SeretmezlikApp(
        ApplicationProfile seretmezlik,
        ApplicationProfile targetProfile,
        ApprovingMinistry? ministry = null,
        MigrationService? migration = null,
        string? contractorMinistry = null) =>
        new()
        {
            ApplicationProfile = seretmezlik,
            TargetApplicationProfileInstance = new ApplicationProfileInstance
            {
                ApplicationProfile = targetProfile,
            },
            SubmitToApprovingMinistry = ministry,
            SubmitToApprovingMinistryId = ministry?.ID,
            SubmitToMigrationService = migration,
            SubmitToMigrationServiceId = migration?.ID,
            ContractorMinistry = contractorMinistry,
        };
}