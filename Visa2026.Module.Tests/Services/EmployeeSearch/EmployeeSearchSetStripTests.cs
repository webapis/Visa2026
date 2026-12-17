using System.Runtime.CompilerServices;
using Visa2026.Module.Services.EmployeeSearch;
using Xunit;

namespace Visa2026.Module.Tests.Services.EmployeeSearch;

public class EmployeeSearchSetStripTests
{
    [Fact]
    public void Empty_value_uses_the_field_name_only()
    {
        Assert.Equal("Birth dates", EmployeeSearchSetChipText.Body("Birth dates", null));
        Assert.Equal("1. Personal information — Birth dates", EmployeeSearchSetChipText.Title("1. Personal information", "Birth dates", "  "));
    }

    [Fact]
    public void One_chip_shows_field_and_value()
    {
        Assert.Equal("Specialty Gaz turbina", EmployeeSearchSetChipText.Body("Specialty", "Gaz turbina"));
        Assert.Equal(
            "2. Education — Specialty: Gaz turbina",
            EmployeeSearchSetChipText.Title("2. Education", "Specialty", "Gaz turbina"));
    }

    [Fact]
    public void Long_value_stays_complete_in_the_tooltip()
    {
        var value = new string('A', 240) + " turbina";
        var title = EmployeeSearchSetChipText.Title("2. Education", "Specialty", value);

        Assert.Contains(value, title, StringComparison.Ordinal);
        Assert.StartsWith("2. Education — Specialty: ", title, StringComparison.Ordinal);
    }

    [Fact]
    public void Many_chips_keep_every_value()
    {
        var values = new[] { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight" };
        var titles = values.Select(value => EmployeeSearchSetChipText.Title("2. Education", "Institution", value)).ToList();

        Assert.Equal(values.Length, titles.Count);
        Assert.All(values, value => Assert.Contains(titles, title => title.EndsWith(value, StringComparison.Ordinal)));
    }

    [Fact]
    public void Strip_css_keeps_a_fixed_single_line_height()
    {
        var css = File.ReadAllText(RepoFile("Visa2026.Blazor.Server", "wwwroot", "css", "employee-search.css"));
        var block = Rule(css, ".esearch__set {");

        Assert.Contains("height: 92px;", block, StringComparison.Ordinal);
        Assert.Contains("min-height: 92px;", block, StringComparison.Ordinal);
        Assert.Contains("max-height: 92px;", block, StringComparison.Ordinal);
        Assert.Contains("overflow: hidden;", block, StringComparison.Ordinal);

        var row = Rule(css, ".esearch__set-row {");
        Assert.Contains("flex-wrap: nowrap;", row, StringComparison.Ordinal);
        Assert.Contains("overflow-x: auto;", row, StringComparison.Ordinal);
        Assert.Contains("overflow-y: hidden;", row, StringComparison.Ordinal);

        var idle = Rule(css, ".esearch__set-clear.is-idle {");
        Assert.Contains("visibility: hidden;", idle, StringComparison.Ordinal);

        var chip = Rule(css, ".esearch__set-chip {");
        Assert.Contains("animation: esearch-chip-in 140ms ease;", chip, StringComparison.Ordinal);
        Assert.Contains("border-radius: 4px;", chip, StringComparison.Ordinal);
        Assert.Contains("font-weight: 400;", chip, StringComparison.Ordinal);

        var motion = Rule(css, "@keyframes esearch-chip-in {");
        Assert.Contains("opacity:", motion, StringComparison.Ordinal);
        Assert.Contains("transform:", motion, StringComparison.Ordinal);
        Assert.DoesNotContain("height:", motion, StringComparison.Ordinal);
    }

    [Fact]
    public void Strip_markup_reserves_the_empty_state_and_names_the_field()
    {
        var razor = File.ReadAllText(RepoFile("Visa2026.Blazor.Server", "Editors", "EmployeeSearchComponent.razor"));

        Assert.Contains("class=\"esearch__set\"", razor, StringComparison.Ordinal);
        Assert.Contains("role=\"region\"", razor, StringComparison.Ordinal);
        Assert.Contains("role=\"list\"", razor, StringComparison.Ordinal);
        Assert.Contains("aria-live=\"polite\"", razor, StringComparison.Ordinal);
        Assert.Contains("esearch__set-empty", razor, StringComparison.Ordinal);
        Assert.Contains("L(\"NoFilters\")", razor, StringComparison.Ordinal);
        Assert.Contains("L(\"RemoveAll\")", razor, StringComparison.Ordinal);
        Assert.Contains("is-idle", razor, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"@RemoveFilterLabel(item)\"", razor, StringComparison.Ordinal);
        Assert.Contains("class=\"esearch__set-field\"", razor, StringComparison.Ordinal);
        Assert.Contains("class=\"esearch__set-value\"", razor, StringComparison.Ordinal);
        Assert.DoesNotContain("esearch__set-group", razor, StringComparison.Ordinal);
        Assert.DoesNotContain("has-set", razor, StringComparison.Ordinal);
    }

    private static string Rule(string css, string header)
    {
        var start = css.IndexOf(header, StringComparison.Ordinal);
        Assert.True(start >= 0, header);
        var end = css.IndexOf("\n}", start, StringComparison.Ordinal);
        Assert.True(end > start, header);
        return css[start..end];
    }

    private static string RepoFile(params string[] parts) =>
        Path.Combine(new[] { RepoRoot() }.Concat(parts).ToArray());

    private static string RepoRoot([CallerFilePath] string source = "")
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(source)!);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Visa2026.slnx")))
            dir = dir.Parent;

        Assert.NotNull(dir);
        return dir!.FullName;
    }
}
