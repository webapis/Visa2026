using ClosedXML.Excel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class PersonAddressAktivExportTests
{
    [Fact]
    public void FromPeople_MarksLeaveAsAbroadAndUsesAddress1()
    {
        var abroad = new Person
        {
            FirstName = "Burak",
            LastName = "Üstündağ",
            DateOfBirth = new DateTime(1998, 11, 12),
            Address1Text = "  Ahal kamp  ",
            LastTravelMovement = MovementType.Exit,
        };
        var home = new Person
        {
            FirstName = "Nurullah",
            LastName = "Polat",
            DateOfBirth = new DateTime(2001, 1, 11),
            Address1Text = "Mary kamp",
            LastTravelMovement = MovementType.Entry,
        };

        var rows = PersonAddressAktivExport.FromPeople([home, abroad]);

        Assert.Equal(2, rows.Count);
        Assert.Equal(1, rows[0].Serial);
        Assert.Equal("Burak Üstündağ", rows[0].FullName);
        Assert.Equal("12.11.1998", rows[0].BirthDate);
        Assert.Equal("Ahal kamp", rows[0].Address);
        Assert.Equal(PersonAddressAktivExport.AbroadNote, rows[0].Note);
        Assert.True(rows[0].Abroad);
        Assert.Equal("Nurullah Polat", rows[1].FullName);
        Assert.Equal(string.Empty, rows[1].Note);
        Assert.False(rows[1].Abroad);
    }

    [Fact]
    public void Build_WritesScreenshotHeadersAndYellowAbroadNote()
    {
        var bytes = PersonAddressAktivExport.BuildBoth(
            [
                new Person
                {
                    FirstName = "Burak",
                    LastName = "Üstündağ",
                    DateOfBirth = new DateTime(1998, 11, 12),
                    Address1Text = "Ahal kamp",
                    LastTravelMovement = MovementType.Exit,
                },
            ],
            [
                new Person
                {
                    FirstName = "Aýna",
                    LastName = "Annayeva",
                    DateOfBirth = new DateTime(2000, 2, 3),
                    Address1Text = "Mary kamp",
                    LastTravelMovement = MovementType.Entry,
                },
            ]);
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet("aktiv personeller");
        var familySheet = workbook.Worksheet("aktiv aile üyeleri");

        for (var column = 0; column < PersonAddressAktivExport.Headers.Length; column++)
            Assert.Equal(PersonAddressAktivExport.Headers[column], sheet.Cell(1, column + 1).GetString());

        Assert.Equal("Times New Roman", sheet.Cell(1, 1).Style.Font.FontName);
        Assert.Equal(11, sheet.Cell(1, 1).Style.Font.FontSize);
        Assert.Equal(11, sheet.Cell(2, 2).Style.Font.FontSize);
        Assert.Equal("Burak Üstündağ", sheet.Cell(2, 2).GetString());
        Assert.Equal("12.11.1998", sheet.Cell(2, 3).GetString());
        Assert.Equal("Ahal kamp", sheet.Cell(2, 11).GetString());
        Assert.Equal(PersonAddressAktivExport.AbroadNote, sheet.Cell(2, 12).GetString());
        Assert.Equal(XLColor.Yellow, sheet.Cell(2, 12).Style.Fill.BackgroundColor);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Left);
        Assert.Equal(0.25, sheet.PageSetup.Margins.Right);
        Assert.Equal("Aýna Annayeva", familySheet.Cell(2, 2).GetString());
        Assert.Equal("Mary kamp", familySheet.Cell(2, 11).GetString());
        Assert.Equal(string.Empty, familySheet.Cell(2, 12).GetString());
        Assert.StartsWith("aktiv personeller ", PersonAddressAktivExport.FileName(), StringComparison.Ordinal);
    }
}