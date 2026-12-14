#nullable enable

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Visa2026.Module.Services.UserReports;
using Xunit;

namespace Visa2026.Module.Tests.Services.UserReports;

public sealed class UserReportPlaceholderExtractorTests
{
    [Fact]
    public async Task Extract_finds_double_brace_tokens_in_body()
    {
        var bytes = BuildDocx("Header {{ds.ANUM}} and person {{.PLN}}.");
        await using var stream = new MemoryStream(bytes);

        var found = await new UserReportPlaceholderExtractor().ExtractPlaceholdersAsync(stream);

        Assert.Contains("ds.ANUM", found);
        Assert.Contains(".PLN", found);
        Assert.Equal(2, found.Count);
    }

    [Fact]
    public async Task Extract_returns_empty_when_no_tokens()
    {
        var bytes = BuildDocx("Printed letter with no merge tokens.");
        await using var stream = new MemoryStream(bytes);

        var found = await new UserReportPlaceholderExtractor().ExtractPlaceholdersAsync(stream);

        Assert.Empty(found);
    }

    private static byte[] BuildDocx(string text)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document(new Body(new Paragraph(new Run(new Text(text)))));
            main.Document.Save();
        }

        return stream.ToArray();
    }
}