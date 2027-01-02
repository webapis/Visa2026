#nullable enable

using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.UserReports;

public class UserReportMergeHeaderFallbackTests
{
    [Fact]
    public void Item_root_reads_application_number_and_migration_service()
    {
        var application = new ApplicationProfileInstance
        {
            FullApplicationNumber = "10/-12521",
            MigrationService = new MigrationService { NameTm = "Dowlet migrasiya gullugy" },
        };
        var line = new ApplicationRosterMergeLine { ApplicationProfileInstance = application };

        Assert.Null(UserReportMergeDataHelper.GetPropertyValue(line, "AFNUM"));
        Assert.Equal("10/-12521", UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(line, "AFNUM"));
        Assert.Equal(
            "Dowlet migrasiya gullugy",
            UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(line, "MSRV"));
        Assert.Equal(0, Assert.IsType<int>(UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(line, "TPCNT")));
        Assert.Equal(0, Assert.IsType<int>(UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(line, "CVCNT")));
        Assert.Equal(0, Assert.IsType<int>(UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(line, "CWCNT")));
        Assert.Equal(0, Assert.IsType<int>(UserReportMergeDataHelper.GetPropertyValueFromItemOrApplication(line, "CICNT")));
    }

    [Fact]
    public void Header_dictionary_includes_invitation_short_codes()
    {
        var invitation = new Invitation
        {
            InvitationNumber = "COO02058777",
            IssuedDate = new DateTime(2026, 3, 2),
            ExpirationDate = new DateTime(2026, 6, 30),
        };
        var application = new ApplicationProfileInstance();
        application.InvitationItems.Add(new InvitationItem { Invitation = invitation });
        application.InvitationItems.Add(new InvitationItem { Invitation = invitation });

        var data = UserReportMergeDataHelper.BuildApplicationHeaderDictionary(application);

        Assert.Equal("COO02058777", data["Invitation_Number"]);
        Assert.Equal("02.03.2026", data["Invitation_StartDateText"]);
        Assert.Equal("30.06.2026", data["Invitation_ExpirationDateText"]);
        Assert.Equal("COO02058777", data["INVN"]);
        Assert.Equal("02.03.2026", data["INVS"]);
        Assert.Equal("30.06.2026", data["INVE"]);
    }

    [Fact]
    public void Seretmezlik_header_reads_the_source_case()
    {
        var source = new ApplicationProfileInstance
        {
            FullApplicationNumber = "7/637",
            ApplicationDate = new DateTime(2026, 2, 10),
            VisaPeriod = new VisaPeriod { NameTm = "6 (alty) aý" },
        };
        for (var i = 0; i < 16; i++)
            source.People.Add(new Person { FirstName = "Person", LastName = i.ToString() });

        var process = new ApplicationProfileInstanceProgress
        {
            ApplicationProfileInstance = source,
            State = new ApplicationState { Code = "2_REVIEW_APPROVED" },
            Date = new DateTime(2026, 9, 22),
            ResultNumber = "7/3722",
        };
        source.ProgressHistory.Add(process);

        var seretmezlik = new ApplicationProfileInstance
        {
            FullApplicationNumber = "02/-06",
            ApplicationDate = new DateTime(2026, 2, 10),
            TargetApplicationProfileInstance = source,
            TargetApplicationProfileInstanceId = source.ID,
            TargetApplicationProfileInstanceProgress = process,
            TargetApplicationProfileInstanceProgressId = process.ID,
        };
        seretmezlik.People.Add(new Person { FirstName = "Celil", LastName = "Kocaeli" });

        var data = UserReportMergeDataHelper.BuildApplicationHeaderDictionary(seretmezlik);

        Assert.Equal("02/-06", data["AFNUM"]);
        Assert.Equal("10.02.2026", data["ADAT"]);
        Assert.Equal("7/3722", data["SRNUM"]);
        Assert.Equal("22.09.2026", data["SRDAT"]);
        Assert.Equal("6 (alty) aý", data["SRVPR"]);
        Assert.Equal(16, data["SRCNT"]);
        Assert.Equal(1, data["TPCNT"]);
    }

    [Fact]
    public void Yuztutma_ds_tokens_are_application_header_only()
    {
        var template = WordTemplate(
            "Yuztutma-Hasapdan Cykarmak",
            "{{ds.AFNUM}}",
            "{{ds.ADAT}}",
            "{{ds.MSRV}}",
            "{{ds.TPCNT}}",
            "{{ds.ACPOS}}",
            "{{ds.CHFN}}",
            "IMAGE:PPH");

        Assert.True(UserReportMergeDataHelper.IsApplicationHeaderOnlyWordTemplate(template));
    }

    [Fact]
    public void Forma16_row_tokens_are_not_application_header_only()
    {
        var template = WordTemplate("FORMA 16", ".PFN", ".PNAT", "IMAGE:PPH");

        Assert.False(UserReportMergeDataHelper.IsApplicationHeaderOnlyWordTemplate(template));
    }

    [Fact]
    public void Sanaw_row_list_is_not_application_header_only()
    {
        var template = WordTemplate("SANAW-HASABA ALMAK", "#ds.rows", ".PFN");

        Assert.False(UserReportMergeDataHelper.IsApplicationHeaderOnlyWordTemplate(template));
    }

    private static UserReportTemplate WordTemplate(string name, params string[] keys)
    {
        var template = new UserReportTemplate
        {
            TemplateName = name,
            TemplateOutputFormat = TemplateOutputFormat.Word,
            RootBoType = UserReportBoType.ApplicationItem,
        };
        foreach (var key in keys)
        {
            template.Placeholders.Add(new UserReportPlaceholder { PlaceholderKey = key });
        }

        return template;
    }
}