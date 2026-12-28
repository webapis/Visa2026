using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.UserReports;

public class WordListLastPageTests
{
    [Fact]
    public void Only_the_last_person_is_kept_with_the_signatory()
    {
        using var document = Open(WordListLastPage.Apply(List(people: 3, "", "Müdir", "M.Arçaýew")));
        var body = document.MainDocumentPart!.Document.Body!;
        var rows = body.Elements<Table>().Single().Elements<TableRow>().ToList();

        // The template row had Keep with next, so every copied person had it too.
        Assert.False(Keeps(rows[1]));
        Assert.False(Keeps(rows[2]));
        Assert.True(Keeps(rows[3]));
        Assert.NotNull(rows[3].TableRowProperties?.GetFirstChild<CantSplit>());
        Assert.Equal([true, true, false], body.Elements<Paragraph>().Select(Keeps));
        Assert.Empty(new OpenXmlValidator().Validate(document));
    }

    [Fact]
    public void Signatory_in_its_own_table_is_kept_with_the_last_person()
    {
        var input = List(people: 2, "");
        using var stream = new MemoryStream();
        stream.Write(input);
        using (var edit = WordprocessingDocument.Open(stream, true))
        {
            edit.MainDocumentPart!.Document.Body!.AppendChild(new Table(Row("Müdir", "M.Arçaýew")));
            edit.MainDocumentPart.Document.Save();
        }

        using var document = Open(WordListLastPage.Apply(stream.ToArray()));
        var body = document.MainDocumentPart!.Document.Body!;
        Assert.True(Keeps(body.Elements<Table>().First().Elements<TableRow>().Last()));
        Assert.True(Keeps(body.Elements<Paragraph>().Single()));
        Assert.False(Keeps(body.Elements<Table>().Last().Elements<TableRow>().Single()));
    }

    [Fact]
    public void One_person_or_no_signatory_leaves_the_file_unchanged()
    {
        var one = List(people: 1, "M.Arçaýew");
        Assert.Same(one, WordListLastPage.Apply(one));

        var unsigned = List(people: 3, "", " ");
        Assert.Same(unsigned, WordListLastPage.Apply(unsigned));
    }

    [Fact]
    public void Long_text_below_the_table_keeps_only_its_first_line()
    {
        var text = Enumerable.Range(1, 12).Select(static number => "Setir " + number).ToArray();
        using var document = Open(WordListLastPage.Apply(List(people: 2, text)));
        var body = document.MainDocumentPart!.Document.Body!;
        Assert.True(Keeps(body.Elements<Table>().Single().Elements<TableRow>().Last()));
        Assert.DoesNotContain(true, body.Elements<Paragraph>().Select(Keeps));
    }

    private static bool Keeps(OpenXmlElement element) => element.Descendants<KeepNext>().Any();

    private static WordprocessingDocument Open(byte[] content) =>
        WordprocessingDocument.Open(new MemoryStream(content), false);

    private static byte[] List(int people, params string[] below)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var table = new Table(
                new TableProperties(),
                new TableGrid(new GridColumn(), new GridColumn(), new GridColumn()),
                Row("№", "Familiýasy", "Ady"));
            for (var number = 1; number <= people; number++)
            {
                var row = Row(number.ToString(), "Aydogan", "Mehmet");
                foreach (var paragraph in row.Descendants<Paragraph>())
                    paragraph.ParagraphProperties = new ParagraphProperties(new KeepNext());
                table.AppendChild(row);
            }

            var body = new Body(table);
            foreach (var line in below)
                body.AppendChild(new Paragraph(new Run(new Text(line))));
            document.AddMainDocumentPart().Document = new Document(body);
            document.MainDocumentPart!.Document.Save();
        }

        return stream.ToArray();
    }

    private static TableRow Row(params string[] cells) =>
        new(cells.Select(static cell => new TableCell(new Paragraph(new Run(new Text(cell))))));
}