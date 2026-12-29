using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class VisaFamilyMemberLinesHelperTests
{
    [Fact]
    public void Parse_manualOnly_noFallbackToMaster()
    {
        const string manual = "Ayşe Yılmaz; 12.10.1989; aýaly; TUR";

        var rows = VisaFamilyMemberLinesHelper.Parse(manual);

        Assert.Single(rows);
        Assert.Equal("Ayşe Yılmaz", rows[0].FullName);
    }

    [Fact]
    public void IsManualVisaFamilyEmpty_treatsYokAsEmpty()
    {
        Assert.True(VisaFamilyMemberLinesHelper.IsManualVisaFamilyEmpty(VisaFamilyMemberLinesHelper.NoneValue));
        Assert.True(VisaFamilyMemberLinesHelper.IsManualVisaFamilyEmpty(null));
        Assert.False(VisaFamilyMemberLinesHelper.IsManualVisaFamilyEmpty("Name; 01.01.2000; gyzy; TUR"));
    }

    [Fact]
    public void FindSpouseLine_matchesSpouseRelationshipName()
    {
        const string manual =
            "Child One; 01.01.2010; gyzy; TUR" + "\n" +
            "Spouse Person; 12.10.1989; aýaly; TUR";

        var spouse = VisaFamilyMemberLinesHelper.FindSpouseLine(manual, objectSpace: null);

        Assert.NotNull(spouse);
        Assert.Equal("Spouse Person", spouse!.FullName);
    }

    [Fact]
    public void SplitFullNameForPdf_splitsFirstTokenAndRemainder()
    {
        VisaFamilyMemberLinesHelper.SplitFullNameForPdf("John Smith Doe", out var first, out var last);

        Assert.Equal("John", first);
        Assert.Equal("Smith Doe", last);
    }

    [Fact]
    public void FormatSahsyKagyzFamilyStatus_returnsNullWhenManualIsYok()
    {
        Assert.Null(VisaFamilyMemberLinesHelper.FormatSahsyKagyzFamilyStatus(VisaFamilyMemberLinesHelper.NoneValue));
    }

    [Fact]
    public void FormatForVisaPdfMaritalFamilyBlock_includesCitizenshipOnEveryMember()
    {
        const string manual =
            "Esra Aksoy; 12.10.1989; aýaly; TUR" + "\n" +
            "Yusuf Mete Aksoy; 06.12.2012; ogly; TUR" + "\n" +
            "Asya Aksoy; 26.03.2016; gyzy; BGR";

        var text = VisaFamilyMemberLinesHelper.FormatForVisaPdfMaritalFamilyBlock(manual);

        Assert.Equal(
            "AÝALY Esra Aksoy 12.10.1989 TUR., OGLY Yusuf Mete Aksoy 06.12.2012 TUR., GYZY Asya Aksoy 26.03.2016 BGR.",
            text);
    }

    [Fact]
    public void FormatForVisaPdfMaritalFamilyBlock_returnsNullWhenManualIsYok()
    {
        Assert.Null(VisaFamilyMemberLinesHelper.FormatForVisaPdfMaritalFamilyBlock(VisaFamilyMemberLinesHelper.NoneValue));
    }

    [Fact]
    public void SplitVisaPdfMaritalFamilyLines_keepsThreeMembersOnTheFirstLineWhenTheyFit()
    {
        const string manual =
            "Maya Bhimrao Hanvate; 01.01.1994; aýaly; IND" + "\n" +
            "Kririka Bhimrao Hanvate; 26.12.2014; gyzy; IND" + "\n" +
            "Advika Bhimrao Hanvate; 04.10.2017; ogly; IND";

        var lines = VisaFamilyMemberLinesHelper.SplitVisaPdfMaritalFamilyLines(
            VisaFamilyMemberLinesHelper.Parse(manual));

        Assert.Equal(
            "AÝALY Maya Bhimrao Hanvate 01.01.1994 IND., GYZY Kririka Bhimrao Hanvate 26.12.2014 IND., OGLY Advika Bhimrao Hanvate 04.10.2017 IND.",
            lines.line1);
        Assert.Null(lines.line2);
        Assert.Null(lines.line3);
    }

    [Fact]
    public void SplitVisaPdfMaritalFamilyLines_startsTheNextLineWhenTheCurrentLineIsFull()
    {
        const string manual =
            "Maya Bhimrao Hanvate; 01.01.1994; aýaly; IND" + "\n" +
            "Kririka Bhimrao Hanvate; 26.12.2014; gyzy; IND" + "\n" +
            "Advika Bhimrao Hanvate; 04.10.2017; ogly; IND" + "\n" +
            "Rohan Bhimrao Hanvate; 12.03.2019; ogly; IND" + "\n" +
            "Sana Bhimrao Hanvate; 08.08.2021; gyzy; IND";

        var lines = VisaFamilyMemberLinesHelper.SplitVisaPdfMaritalFamilyLines(
            VisaFamilyMemberLinesHelper.Parse(manual));

        Assert.False(string.IsNullOrWhiteSpace(lines.line1));
        Assert.Contains("AÝALY Maya Bhimrao Hanvate", lines.line1);
        Assert.True(PdfMappingHelper.ToPrintedPdfText(lines.line1!).Length <= VisaFamilyMemberLinesHelper.VisaPdfMaritalFamilyLineCapacity);
        Assert.False(string.IsNullOrWhiteSpace(lines.line2));
        Assert.DoesNotContain(lines.line2, lines.line1);
    }
}
