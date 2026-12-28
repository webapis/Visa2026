using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.UserReports;

public class WordListRepeatingHeaderTests
{
    [Fact]
    public void Apply_repeats_only_the_table_header_rows()
    {
        var input = ListDocument(
            titleInTable: true,
            includeNumberRow: true,
            markDataRowAsHeader: true);

        var output = WordListRepeatingHeader.Apply(input);

        using var stream = new MemoryStream(output);
        using var document = WordprocessingDocument.Open(stream, false);
        var rows = document.MainDocumentPart!.Document.Body!.Elements<Table>().Single()
            .Elements<TableRow>()
            .ToList();

        Assert.False(HasRepeatingHeader(rows[0]), "title row");
        Assert.True(HasRepeatingHeader(rows[1]), "column-header row");
        Assert.True(HasRepeatingHeader(rows[2]), "number row");
        Assert.False(HasRepeatingHeader(rows[3]), "person row");
        Assert.False(HasRepeatingHeader(rows[4]), "second person row");
    }

    [Fact]
    public void Apply_leaves_a_form_table_unchanged()
    {
        var input = FormDocument();
        var output = WordListRepeatingHeader.Apply(input);
        Assert.Equal(input, output);
    }

    private static bool HasRepeatingHeader(TableRow row) =>
        row.TableRowProperties?.Elements<TableHeader>().Any() == true;

    private static byte[] ListDocument(bool titleInTable, bool includeNumberRow, bool markDataRowAsHeader)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var table = new Table();
            if (titleInTable)
                table.AppendChild(HeaderRow(["Daşary ýurt raýatlarynyň sanawy"], repeat: true));

            table.AppendChild(HeaderRow(["№", "Familiýasy", "Ady", "Doglan senesi we ýeri"], repeat: true));
            if (includeNumberRow)
                table.AppendChild(HeaderRow(["1", "2", "3", "4"], repeat: false));

            table.AppendChild(HeaderRow(["1", "Aydogan", "Mehmet", "27.06.1981"], repeat: markDataRowAsHeader));
            table.AppendChild(HeaderRow(["2", "Erol", "Hilmi", "05.03.1980"], repeat: markDataRowAsHeader));

            document.AddMainDocumentPart().Document = new Document(new Body(
                new Paragraph(new Run(new Text("Daşary ýurt raýatlarynyň sanawy"))),
                table));
            document.MainDocumentPart!.Document.Save();
        }

        return stream.ToArray();
    }

    private static byte[] FormDocument()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var table = new Table(
                HeaderRow(["Familiýasy", "Aydogan"], repeat: false),
                HeaderRow(["Ady", "Mehmet"], repeat: false));
            document.AddMainDocumentPart().Document = new Document(new Body(table));
            document.MainDocumentPart!.Document.Save();
        }

        return stream.ToArray();
    }

    private static TableRow HeaderRow(IReadOnlyList<string> cells, bool repeat)
    {
        var row = new TableRow();
        if (repeat)
            row.AppendChild(new TableRowProperties(new TableHeader()));

        foreach (var cell in cells)
            row.AppendChild(new TableCell(new Paragraph(new Run(new Text(cell)))));

        return row;
    }
}
