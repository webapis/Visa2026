using System;

namespace Visa2026.Module.Services.OfficerShell;

public sealed class OfficerShellCaseProgressResult
{
    public bool Success { get; init; }

    /// <summary>
    /// The chosen step is already the latest saved row. The open dialog was stale.
    /// Callers refresh the case and do not show an error.
    /// </summary>
    public bool AlreadyRecorded { get; init; }

    public string? ErrorMessage { get; init; }

    public string? AdvancedStateCode { get; init; }

    public static OfficerShellCaseProgressResult Succeeded(string? advancedStateCode = null) =>
        new() { Success = true, AdvancedStateCode = advancedStateCode };

    public static OfficerShellCaseProgressResult AlreadyAtStep(string? stateCode = null) =>
        new() { Success = true, AlreadyRecorded = true, AdvancedStateCode = stateCode };

    public static OfficerShellCaseProgressResult Failed(string message) =>
        new() { Success = false, ErrorMessage = message };
}
