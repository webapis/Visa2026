namespace Visa2026.Module.Services.RuntimeLogging;

public static class ApplicationErrorReporterExtensions
{
    public static void ReportDocumentCopiesError(
        this IApplicationErrorReporter reporter,
        string message,
        string category,
        Exception? exception = null,
        Guid? relatedBatchId = null)
    {
        reporter.Report(new ApplicationErrorReport
        {
            ErrorCode = ApplicationRuntimeLogErrorCodes.UiDocumentCopies,
            Message = message,
            Category = category,
            Exception = exception,
            RelatedBatchId = relatedBatchId
        });
    }

    public static void ReportReportPackageError(
        this IApplicationErrorReporter reporter,
        string message,
        string category,
        Exception? exception = null,
        Guid? relatedBatchId = null)
    {
        reporter.Report(new ApplicationErrorReport
        {
            ErrorCode = ApplicationRuntimeLogErrorCodes.UiReportPackage,
            Message = message,
            Category = category,
            Exception = exception,
            RelatedBatchId = relatedBatchId
        });
    }

    /// <summary>
    /// Case Workspace Progress Advance threw unexpectedly (not business validation banners).
    /// </summary>
    public static void ReportProgressAdvanceError(
        this IApplicationErrorReporter reporter,
        Exception exception,
        string category,
        Guid? applicationId = null,
        string? stateCode = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var detail = exception.Message?.Trim() ?? "Progress Advance failed unexpectedly.";
        if (applicationId is Guid id && id != Guid.Empty)
            detail = $"ApplicationProfileInstance={id:D}; {detail}";
        if (!string.IsNullOrWhiteSpace(stateCode))
            detail = $"StateCode={stateCode.Trim()}; {detail}";

        reporter.Report(new ApplicationErrorReport
        {
            ErrorCode = ApplicationRuntimeLogErrorCodes.UiProgressAdvance,
            Message = detail,
            Category = category,
            Exception = exception
        });
    }
}
