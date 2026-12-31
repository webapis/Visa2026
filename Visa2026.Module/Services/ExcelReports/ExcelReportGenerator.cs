using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.UserReports;

namespace Visa2026.Module.Services.ExcelReports;

/// <inheritdoc cref="IExcelReportGenerator"/>
public class ExcelReportGenerator : IExcelReportGenerator
{
    private readonly IExcelTemplatePlaceholderExtractor _placeholderExtractor;

    public ExcelReportGenerator(IExcelTemplatePlaceholderExtractor placeholderExtractor)
    {
        _placeholderExtractor = placeholderExtractor;
    }

    public Task GenerateAsync(
        UserReportTemplate template,
        ApplicationProfileInstance application,
        Stream outputStream,
        IList<ApplicationRosterMergeLine>? applicationItems = null)
    {
        if (template.ExcelMergeMode != ExcelMergeMode.ItemList)
            throw new NotSupportedException("Excel list generation requires ExcelMergeMode.ItemList.");

        var content = template.TemplateFile.Content;
        if (content == null || content.Length == 0)
            throw new InvalidOperationException("User report template file has no content.");

        content = ExcelWorksheetColumnOverlapRepair.Repair(content);

        using var templateStream = new MemoryStream(content, 0, content.Length, writable: false, publiclyVisible: true);
        using var workbook = new XLWorkbook(templateStream);
        var worksheet = workbook.Worksheets.First();
        EducationJoinedPlaceholder.RewriteWorksheet(worksheet);
        PassportChangeListGeneration.PrepareWorksheet(worksheet);
        var unnumberCancelBlocks = CancelVisaWorkPermitListGeneration.Applies(application);
        if (CancelVisaWorkPermitListGeneration.RewritesPeriod(application))
            CancelVisaWorkPermitListGeneration.PrepareWorksheet(worksheet);

        var headerData = BuildHeaderData(template, application);
        var items = applicationItems != null && applicationItems.Count > 0
            ? applicationItems.Where(i => i != null).ToList()
            : UserReportMergeDataHelper.GetActiveApplicationItems(application);

        EnsureRowsLoopMarker(worksheet);

        var loopRows = FindRowsContainingToken(worksheet, "{{#ds.rows}}");
        if (loopRows.Count == 0)
            throw new InvalidOperationException("Excel list template must contain a row with {{#ds.rows}}.");

        var prototypeRows = loopRows
            .Concat(FindPassportChangePrototypeRows(worksheet))
            .Distinct()
            .OrderBy(static r => r)
            .ToList();

        prototypeRows = StripOrDeleteCloseRows(worksheet, prototypeRows);
        var firstDataRow = prototypeRows.Count > 0 ? prototypeRows.Min() : 0;

        var cancelVisaColumns = CancelVisaListColumns.Find(application, worksheet, firstDataRow);
        CancelVisaListColumns.FillTypedCoNumber(application, worksheet, firstDataRow);

        var prototypeSet = prototypeRows.ToHashSet();
        foreach (var cell in worksheet.CellsUsed())
        {
            if (prototypeSet.Contains(cell.Address.RowNumber))
                continue;

            MergeCellText(cell, headerData, rowData: null, template: null, item: null);
        }

        foreach (var templateRowIndex in prototypeRows.OrderByDescending(static r => r))
            ExpandPrototypeRow(worksheet, templateRowIndex, template, headerData, items, unnumberCancelBlocks);

        ExcelListSheetFit.ApplyListFontSizes(worksheet);
        ExcelListSheetFit.Apply(worksheet);
        ExcelListSheetFit.ApplyPrintFit(worksheet, cancelVisaColumns);
        ExcelListSheetFit.RepeatHeaderRows(worksheet, firstDataRow);

        // Each prototype row grew by one row per extra person, and pushed the ones below it down.
        var extraPeople = Math.Max(1, items.Count) - 1;
        var lastDataRow = prototypeRows.Count > 0
            ? prototypeRows.Max() + prototypeRows.Count * extraPeople
            : 0;
        var repeatHeader = ExcelListLastPage.Apply(worksheet, lastDataRow - extraPeople, lastDataRow);

        using var saved = new MemoryStream();
        workbook.SaveAs(saved);
        var bytes = repeatHeader
            ? ExcelPrintTitles.MakeAbsolute(saved.ToArray())
            : ExcelPrintTitles.RemoveFromFirstSheet(saved.ToArray());
        outputStream.Write(bytes);
        return Task.CompletedTask;
    }

    public Task GenerateAsync(UserReportTemplate template, ApplicationRosterMergeLine applicationItem, Stream outputStream)
    {
        throw new NotSupportedException("Single-item Excel generation is planned for v1.1.");
    }

    private static Dictionary<string, object> BuildItemListRowDictionary(
        UserReportTemplate template,
        ApplicationRosterMergeLine item,
        int rowNumber) =>
        UserReportMergeDataHelper.IsWizaYatyrylmakSanawUserReportTemplate(template)
        || UserReportMergeDataHelper.TemplateUsesWizaYatyrylmakSanawRowPlaceholders(template, template.Placeholders)
            ? UserReportMergeDataHelper.BuildWizaYatyrylmakSanawExcelRowDictionary(item, rowNumber)
            : UserReportMergeDataHelper.BuildExcelItemListRowDictionary(item, rowNumber);

    private Dictionary<string, object> BuildHeaderData(UserReportTemplate template, ApplicationProfileInstance application)
    {
        var data = UserReportMergeDataHelper.BuildApplicationHeaderDictionary(application);

        foreach (var placeholder in template.Placeholders.Where(p => p.IsValid && !p.IsRowProperty && !p.IsCollection))
        {
            var bindKey = UserReportMergeDataHelper.StripDocxModelPrefix(placeholder.PlaceholderKey.TrimStart('#', '/'));
            if (bindKey.StartsWith("rows.", StringComparison.OrdinalIgnoreCase))
                continue;

            var value = UserReportMergeDataHelper.GetPropertyValue(application, placeholder.ResolvedPropertyPath);
            data[bindKey] = value ?? string.Empty;
        }

        UserReportPlaceholderAliasRegistry.EnrichDictionary(data);
        return data;
    }

    private void ExpandPrototypeRow(
        IXLWorksheet worksheet,
        int templateRowIndex,
        UserReportTemplate template,
        IReadOnlyDictionary<string, object> headerData,
        IList<ApplicationRosterMergeLine> items,
        bool unnumberCancelBlocks = false)
    {
        var overlayPrevious = PassportChangeSanawSection.IsPreviousBand(worksheet, templateRowIndex);
        var templateRow = worksheet.Row(templateRowIndex);
        var prototypeRow = CaptureRowSnapshot(worksheet, templateRowIndex);

        UnmergeRangesCrossingInsert(worksheet, templateRowIndex);
        for (int i = items.Count - 1; i >= 1; i--)
            templateRow.InsertRowsBelow(1);

        for (int i = 0; i < items.Count; i++)
        {
            var row = worksheet.Row(templateRowIndex + i);
            if (i > 0)
                ApplyRowSnapshot(row, prototypeRow);

            var rowData = BuildItemListRowDictionary(template, items[i], i + 1);
            if (overlayPrevious)
                PassportChangeSanawSection.OverlayCurrentPassportFromPrevious(rowData);
            MergeRow(worksheet, row, headerData, rowData, template, items[i], unnumberCancelBlocks);
        }

        if (items.Count == 0)
            MergeRow(
                worksheet,
                templateRow,
                headerData,
                new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase),
                template,
                items.FirstOrDefault(),
                unnumberCancelBlocks);
    }

    private static void EnsureRowsLoopMarker(IXLWorksheet worksheet)
    {
        if (FindRowsContainingToken(worksheet, "{{#ds.rows}}").Count > 0)
            return;

        var counts = new Dictionary<int, int>();
        foreach (var cell in worksheet.CellsUsed())
        {
            var text = cell.GetFormattedString();
            if (string.IsNullOrEmpty(text) || !text.Contains("{{.", StringComparison.Ordinal))
                continue;

            var row = cell.Address.RowNumber;
            counts[row] = counts.GetValueOrDefault(row) + 1;
        }

        if (counts.Count == 0)
            return;

        var templateRow = counts.OrderByDescending(static p => p.Value).ThenBy(static p => p.Key).First().Key;
        var start = FirstWritableCellOnRow(worksheet, templateRow);
        if (start == null)
            return;
        var existing = start.GetFormattedString() ?? string.Empty;
        if (!existing.Contains("{{#ds.rows}}", StringComparison.Ordinal))
            start.Value = "{{#ds.rows}}" + existing;

        var endRow = templateRow + 1;
        for (var column = 1; column <= 26; column++)
        {
            var end = worksheet.Cell(endRow, column);
            if (end.IsMerged() || !string.IsNullOrEmpty(end.FormulaA1))
                continue;
            if (!string.IsNullOrWhiteSpace(end.GetFormattedString()))
                continue;

            end.Value = "{{/ds.rows}}";
            return;
        }
    }

    private static IXLCell? FirstWritableCellOnRow(IXLWorksheet worksheet, int row)
    {
        var used = worksheet.Row(row).FirstCellUsed();
        if (used != null)
        {
            var master = used.IsMerged() ? used.MergedRange()?.FirstCell() ?? used : used;
            if (master.Address.RowNumber == row && string.IsNullOrEmpty(master.FormulaA1))
                return master;
        }

        var last = worksheet.Row(row).LastCellUsed()?.Address.ColumnNumber ?? 26;
        for (var column = 1; column <= Math.Max(last, 26); column++)
        {
            var cell = worksheet.Cell(row, column);
            if (!string.IsNullOrEmpty(cell.FormulaA1))
                continue;
            if (cell.IsMerged())
            {
                var master = cell.MergedRange()?.FirstCell();
                if (master != null && master.Address.RowNumber == row)
                    return master;
                continue;
            }

            return cell;
        }

        return null;
    }

    private static void UnmergeRangesCrossingInsert(IXLWorksheet worksheet, int insertAfterRow)
    {
        foreach (var range in worksheet.MergedRanges.ToList())
        {
            var first = range.RangeAddress.FirstAddress.RowNumber;
            var last = range.RangeAddress.LastAddress.RowNumber;
            if (first <= insertAfterRow && last > insertAfterRow)
                range.Unmerge();
        }
    }

    private static List<int> FindRowsContainingToken(IXLWorksheet worksheet, string token)
    {
        var rows = new SortedSet<int>();
        foreach (var cell in worksheet.CellsUsed())
        {
            if (cell.GetFormattedString().Contains(token, StringComparison.Ordinal))
                rows.Add(cell.Address.RowNumber);
        }

        return rows.ToList();
    }

    private static List<int> FindPassportChangePrototypeRows(IXLWorksheet worksheet)
    {
        var rows = new SortedSet<int>();
        foreach (var cell in worksheet.CellsUsed())
        {
            var text = cell.GetFormattedString();
            if (string.IsNullOrEmpty(text) || !text.Contains("{{.", StringComparison.Ordinal))
                continue;

            var row = cell.Address.RowNumber;
            if (!PassportChangeSanawSection.IsRosterBand(worksheet, row))
                continue;
            if (!PassportChangeSanawSection.LooksLikeStackedRosterToken(text))
                continue;

            rows.Add(row);
        }

        return rows.ToList();
    }

    private static List<int> StripOrDeleteCloseRows(IXLWorksheet worksheet, IReadOnlyList<int> prototypeRows)
    {
        var list = prototypeRows.OrderByDescending(static r => r).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var next = list[i] + 1;
            if (RowIsOnlyLoopClose(worksheet, next))
            {
                worksheet.Row(next).Delete();
                for (var j = 0; j < i; j++)
                {
                    if (list[j] > next)
                        list[j]--;
                }
            }
            else
            {
                StripLoopCloseOnRow(worksheet, next);
            }
        }

        return list.OrderBy(static r => r).ToList();
    }

    private static bool RowIsOnlyLoopClose(IXLWorksheet worksheet, int rowNumber)
    {
        if (rowNumber < 1)
            return false;

        var last = worksheet.LastColumnUsed()?.ColumnNumber() ?? 1;
        var sawClose = false;
        for (var column = 1; column <= last; column++)
        {
            var text = worksheet.Cell(rowNumber, column).GetFormattedString();
            if (string.IsNullOrWhiteSpace(text))
                continue;

            if (!text.Contains("{{/ds.rows}}", StringComparison.Ordinal))
                return false;

            var stripped = text.Replace("{{/ds.rows}}", string.Empty, StringComparison.Ordinal).Trim();
            if (stripped.Length > 0)
                return false;

            sawClose = true;
        }

        return sawClose;
    }

    private static void StripLoopCloseOnRow(IXLWorksheet worksheet, int rowNumber)
    {
        if (rowNumber < 1)
            return;

        var last = worksheet.LastColumnUsed()?.ColumnNumber() ?? 1;
        for (var column = 1; column <= last; column++)
        {
            var cell = worksheet.Cell(rowNumber, column);
            var text = cell.GetFormattedString();
            if (string.IsNullOrEmpty(text) || !text.Contains("{{/ds.rows}}", StringComparison.Ordinal))
                continue;

            var stripped = text.Replace("{{/ds.rows}}", string.Empty, StringComparison.Ordinal).Trim();
            cell.Value = stripped;
        }
    }

    private static void MergeRow(
        IXLWorksheet worksheet,
        IXLRow row,
        IReadOnlyDictionary<string, object> headerData,
        IReadOnlyDictionary<string, object> rowData,
        UserReportTemplate template,
        ApplicationRosterMergeLine? item,
        bool unnumberCancelBlocks = false)
    {
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber()
            ?? row.LastCellUsed()?.Address.ColumnNumber
            ?? 1;

        for (int column = 1; column <= lastColumn; column++)
            MergeCellText(row.Cell(column), headerData, rowData, template, item, unnumberCancelBlocks);
    }

    private static void MergeCellText(
        IXLCell cell,
        IReadOnlyDictionary<string, object> headerData,
        IReadOnlyDictionary<string, object>? rowData,
        UserReportTemplate? template,
        ApplicationRosterMergeLine? item = null,
        bool unnumberCancelBlocks = false)
    {
        var text = cell.GetFormattedString();
        if (string.IsNullOrEmpty(text) || !text.Contains("{{", StringComparison.Ordinal))
            return;

        text = ReplaceTokens(text, token =>
        {
            var value = Resolve(token);
            return unnumberCancelBlocks && CancelVisaWorkPermitListGeneration.IsCancelBlock(token)
                ? CancelVisaWorkPermitListGeneration.Unnumber(value)
                : value;
        });

        cell.Value = text;

        string Resolve(string token)
        {
            if (token.StartsWith("/", StringComparison.Ordinal)
                || string.Equals(token, "#ds.rows", StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, "ds.rows", StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            if (token.StartsWith(".", StringComparison.Ordinal))
            {
                var key = token.TrimStart('.');
                if (TryResolveRowToken(key, rowData, item) is { } dotResolved)
                    return dotResolved;

                if (TryResolveHeaderToken(key, headerData) is { } headerFromDot)
                    return headerFromDot;

                return string.Empty;
            }

            var bindKey = UserReportMergeDataHelper.StripDocxModelPrefix(token);
            if (bindKey.StartsWith("rows.", StringComparison.OrdinalIgnoreCase) && bindKey.Length > 5)
            {
                var rowKey = bindKey.Substring(5);
                if (TryResolveRowToken(rowKey, rowData, item) is { } rowResolved)
                    return rowResolved;
            }

            if (string.Equals(bindKey, "rows", StringComparison.OrdinalIgnoreCase))
                return string.Empty;
            if (TryResolveHeaderToken(bindKey, headerData) is { } headerResolved)
                return headerResolved;

            if (item != null)
                return FormatValue(UserReportMergeDataHelper.GetPropertyValue(item, bindKey));

            return string.Empty;
        }
    }

    private static string ReplaceTokens(string text, Func<string, string> resolve)
    {
        return UserReportPlaceholderPatterns.PlaceholderRegex.Replace(
            text,
            match =>
            {
                var token = match.Groups[1].Value;
                return resolve(token);
            });
    }

    private static string? TryResolveRowToken(
        string key,
        IReadOnlyDictionary<string, object>? rowData,
        ApplicationRosterMergeLine? item)
    {
        if (rowData != null && rowData.TryGetValue(key, out var rowValue))
            return FormatValue(rowValue);

        var canonicalKey = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(key);
        if (!string.Equals(canonicalKey, key, StringComparison.OrdinalIgnoreCase)
            && rowData != null
            && rowData.TryGetValue(canonicalKey, out rowValue))
        {
            return FormatValue(rowValue);
        }

        if (item != null)
            return FormatValue(UserReportMergeDataHelper.GetPropertyValue(item, key));

        return null;
    }

    private static string? TryResolveHeaderToken(string key, IReadOnlyDictionary<string, object> headerData)
    {
        if (headerData.TryGetValue(key, out var headerValue))
            return FormatValue(headerValue);

        var canonicalKey = UserReportPlaceholderAliasRegistry.ResolveCanonicalPropertyPath(key);
        if (!string.Equals(canonicalKey, key, StringComparison.OrdinalIgnoreCase)
            && headerData.TryGetValue(canonicalKey, out headerValue))
        {
            return FormatValue(headerValue);
        }

        return null;
    }

    private static string FormatValue(object? value) => value?.ToString() ?? string.Empty;

    private static Dictionary<int, string> CaptureRowSnapshot(IXLWorksheet worksheet, int rowNumber)
    {
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber()
            ?? worksheet.Row(rowNumber).LastCellUsed()?.Address.ColumnNumber
            ?? 1;

        var cells = new Dictionary<int, string>();
        for (int column = 1; column <= lastColumn; column++)
        {
            var text = worksheet.Cell(rowNumber, column).GetFormattedString();
            if (!string.IsNullOrEmpty(text))
                cells[column] = text;
        }

        return cells;
    }

    private static void ApplyRowSnapshot(IXLRow row, IReadOnlyDictionary<int, string> prototypeCells)
    {
        foreach (var (column, text) in prototypeCells)
            row.Cell(column).Value = text;
    }
}
