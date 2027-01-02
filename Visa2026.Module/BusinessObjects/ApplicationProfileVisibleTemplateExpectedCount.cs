using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.Validation;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// One Garaşylýan count for an application profile and the templates currently visible together.
/// Instances that see that same template set read this row.
/// </summary>
[Table("ApplicationProfileVisibleTemplateExpectedCounts")]
[DefaultClassOptions]
[NavigationItem(false)]
public class ApplicationProfileVisibleTemplateExpectedCount : BaseObject
{
    [Browsable(false)]
    public virtual Guid ApplicationProfileId { get; set; }

    [RuleRequiredField]
    [ForeignKey(nameof(ApplicationProfileId))]
    public virtual ApplicationProfile ApplicationProfile { get; set; } = null!;

    [Browsable(false)]
    public virtual string VisibleSetKey { get; set; } = string.Empty;

    public virtual int? ExpectedTemplateCount { get; set; }
}