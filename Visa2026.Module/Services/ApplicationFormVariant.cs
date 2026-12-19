namespace Visa2026.Module.Services;

/// <summary>
/// Which visa application form to fill. The work-permit variant starts as a copy of the
/// existing form. Field differences are applied later.
/// </summary>
public enum ApplicationFormVariant
{
    /// <summary>Application profile instance does not produce a work permit.</summary>
    Standard = 0,

    /// <summary>Application profile instance produces a work permit.</summary>
    WorkPermit = 1,
}

/// <summary>Embedded XFA templates for <see cref="ApplicationFormVariant"/>.</summary>
public static class ApplicationFormVariants
{
    public static readonly ApplicationFormVariant[] Both =
    {
        ApplicationFormVariant.Standard,
        ApplicationFormVariant.WorkPermit,
    };

    public const string StandardResourceName = "Visa2026.Module.Resources.Visa_Application_TM_QR_08.pdf";

    public const string WorkPermitResourceName = "Visa2026.Module.Resources.Visa_Application_TM_QR_08_WorkPermit.pdf";

    public static string ResourceName(ApplicationFormVariant variant) =>
        variant == ApplicationFormVariant.WorkPermit ? WorkPermitResourceName : StandardResourceName;
}