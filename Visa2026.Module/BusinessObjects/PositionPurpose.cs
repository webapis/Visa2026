using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Model;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.Validation;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// Shared Gelmeginiň maksady (purpose of arrival) text for a visa-report <see cref="Position"/>.
/// Linked Records offers these when the employee has no <see cref="WorkDuty"/> yet.
/// </summary>
[Table("PositionPurposes")]
[DefaultClassOptions]
[NavigationItem(false)]
[XafDisplayName("Position purpose")]
[DefaultProperty(nameof(Description))]
public class PositionPurpose : BaseObject
{
    [Browsable(false)]
    public virtual Guid PositionId { get; set; }

    [RuleRequiredField]
    [ForeignKey(nameof(PositionId))]
    [VisibleInListView(false)]
    [VisibleInDetailView(false)]
    public virtual Position Position { get; set; } = null!;

    [Browsable(false)]
    [MaxLength(450)]
    public virtual string TextKey { get; set; } = string.Empty;

    [RuleRequiredField]
    [FieldSize(FieldSizeAttribute.Unlimited)]
    [XafDisplayName("Gelmeginiň maksady")]
    public virtual string Description { get; set; } = string.Empty;

    public virtual int UseCount { get; set; } = 1;

    public virtual DateTime UsedAtUtc { get; set; }
}