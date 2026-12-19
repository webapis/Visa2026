using System;
using System.Collections.Generic;

namespace Visa2026.Module.Services.ApplicationItemLinkedDocuments;

public sealed class ApplicationItemLinkedDocumentsLineSnapshot
{
    public Guid ApplicationItemId { get; init; }

    public string LineLabel { get; init; } = string.Empty;

    public IReadOnlyList<ApplicationItemLinkedDocumentGroup> Groups { get; init; } =
        Array.Empty<ApplicationItemLinkedDocumentGroup>();

    /// <summary>True when the person has a photo that can be printed on the 3×4 sheet.</summary>
    public bool HasPhoto { get; init; }
}
