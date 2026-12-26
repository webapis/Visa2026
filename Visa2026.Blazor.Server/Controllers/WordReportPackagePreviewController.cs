using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Visa2026.Blazor.Server.Services;
using Visa2026.Module.Services.WordReports;

namespace Visa2026.Blazor.Server.Controllers;

[ApiController]
[Route("api/word-report-packages")]
[Authorize]
public sealed class WordReportPackagePreviewController : ControllerBase
{
    private readonly ApplicationWordReportPackageFileAccess fileAccess;
    private readonly ReportOfficePreviewBroker officePreview;

    public WordReportPackagePreviewController(
        ApplicationWordReportPackageFileAccess fileAccess,
        ReportOfficePreviewBroker officePreview)
    {
        this.fileAccess = fileAccess;
        this.officePreview = officePreview;
    }

    [HttpGet("applications/{applicationId:guid}/preview")]
    public async Task<IActionResult> DownloadPreview(
        Guid applicationId,
        [FromQuery] string entryKey,
        [FromQuery] string? itemIds = null)
    {
        if (string.IsNullOrWhiteSpace(entryKey))
            return BadRequest();

        var applicationItemIds = ParseItemIds(itemIds);
        var bundle = await fileAccess.TryBuildPreviewBundleAsync(applicationId, entryKey, applicationItemIds)
            .ConfigureAwait(false);
        if (bundle == null || bundle.Originals.Count == 0)
            return NotFound();

        if (bundle.PdfContent is { Length: > 0 } pdfContent)
            return File(pdfContent, "application/pdf", bundle.PdfFileName);

        var file = bundle.Original;
        var downloadName = ApplicationWordReportPackagePreviewBundle.BuildTimestampedOfficeDownloadFileName(file.FileName);
        return File(file.Content, file.ContentType, downloadName);
    }

    private static IReadOnlyList<Guid>? ParseItemIds(string? itemIds)
    {
        if (string.IsNullOrWhiteSpace(itemIds))
            return null;

        var parsed = itemIds
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        return parsed.Count == 0 ? null : parsed;
    }

    /// <summary>Start generating the Preview Word/Excel bytes and issue an opener token.</summary>
    [HttpPost("applications/{applicationId:guid}/open-office/prepare")]
    public ActionResult<ReportOfficePreviewLaunch> PrepareOpenOffice(
        Guid applicationId,
        [FromBody] ReportOfficePreviewPrepareRequest request)
    {
        if (applicationId == Guid.Empty || request == null || string.IsNullOrWhiteSpace(request.EntryKey))
            return BadRequest();

        return Ok(officePreview.Prepare(
            HttpContext,
            applicationId,
            request.EntryKey.Trim(),
            ParseItemIds(request.ItemIds),
            ResolveUserName()));
    }

    /// <summary>Development: write the generated files on this PC and start Word or Excel.</summary>
    [HttpPost("open-office/{token}/write-local")]
    public async Task<ActionResult<ReportOfficePreviewWriteResponse>> WriteOpenOfficeLocal(
        string token,
        CancellationToken cancellationToken)
    {
        return Ok(await officePreview
            .WriteOnThisMachineAsync(HttpContext, token, ResolveUserName(), cancellationToken)
            .ConfigureAwait(false));
    }

    [AllowAnonymous]
    [HttpGet("open-office/{token}")]
    public async Task<IActionResult> OpenOfficeFile(string token, CancellationToken cancellationToken)
    {
        if (!officePreview.TryReadStatus(token, out var pending, out var failed, out var error))
            return NotFound();

        if (pending)
            return Accepted(new { pending = true });

        if (failed)
            return BadRequest(new { error = error ?? "The report could not be generated." });

        var payload = await officePreview.ReadReadyFilesAsync(token, cancellationToken).ConfigureAwait(false);
        return payload == null ? NotFound() : Ok(payload);
    }

    [AllowAnonymous]
    [HttpPost("open-office/{token}/complete")]
    public ActionResult OpenOfficeComplete(string token, [FromBody] JsonElement result)
    {
        return officePreview.Complete(token, result) ? Ok() : NotFound();
    }

    [HttpGet("open-office/{token}/result")]
    public ActionResult OpenOfficeResult(string token)
    {
        if (!officePreview.TryReadResult(token, ResolveUserName(), out var completed, out var result))
            return NotFound();

        return Ok(new { completed, result });
    }

    private string ResolveUserName() =>
        User.FindFirstValue(ClaimTypes.Name)
        ?? User.Identity?.Name
        ?? string.Empty;
}
