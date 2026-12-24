using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.WordReports;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class ApplicationWordReportPackageCaseReadinessTests
{
    [Fact]
    public void Template_with_file_is_ready_even_without_validated_placeholders()
    {
        var (level, messageKey) = ApplicationWordReportPackageCatalogService.EvaluateCaseReadiness(
            new UserReportTemplate(), profileFileSize: 100, userFileSize: 0);

        Assert.Equal(ApplicationWordReportPackageReadinessLevel.Ready, level);
        Assert.Null(messageKey);
    }

    [Fact]
    public void Template_with_invalid_placeholder_is_ready()
    {
        var template = new UserReportTemplate();
        template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = "ds.Unknown", IsValid = false });

        var (level, _) = ApplicationWordReportPackageCatalogService.EvaluateCaseReadiness(template, 0, 100);

        Assert.Equal(ApplicationWordReportPackageReadinessLevel.Ready, level);
    }

    [Fact]
    public void Template_without_file_or_link_is_still_flagged()
    {
        var noFile = ApplicationWordReportPackageCatalogService.EvaluateCaseReadiness(new UserReportTemplate(), 0, 0);
        var unlinked = ApplicationWordReportPackageCatalogService.EvaluateCaseReadiness(null, 100, 0);

        Assert.Equal("ApplicationReportPackage.Readiness.NoTemplateFile", noFile.MessageKey);
        Assert.Equal("ApplicationReportPackage.Readiness.ProfileTemplateUnlinked", unlinked.MessageKey);
    }
}