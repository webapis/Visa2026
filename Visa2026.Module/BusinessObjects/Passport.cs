using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.ConditionalAppearance;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.Validation;
using DevExpress.ExpressApp.Model;
using System.ComponentModel;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.DC;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.Editors;
using Visa2026.Module.Services.StateEvaluation;
using Visa2026.Module.Services.StateEvaluation.Evaluators;
namespace Visa2026.Module.BusinessObjects
{
    [DefaultClassOptions]
    [NavigationItem("Lookup/Passport/Config")]
    [DefaultProperty(nameof(PassportNumber))]
   // [NavigationItem(false)]
    [RuleCriteria("Passport_DateRange", DefaultContexts.Save, "ExpirationDate > IssueDate", "Expiration Date must be later than Issue Date.")]
    [Appearance("PassportStateWarning", Priority = 200, AppearanceItemType = "ViewItem", TargetItems = "*",
        Criteria = "StateSeverityLevel = 2", Context = "ListView", BackColor = "LightSalmon")]
    [Appearance("PassportStateCritical", Priority = 300, AppearanceItemType = "ViewItem", TargetItems = "*",
        Criteria = "StateSeverityLevel >= 3", Context = "ListView", BackColor = "LightCoral")]
    [Appearance("Passport_NotesHiddenUnlessCancelled", AppearanceItemType = "ViewItem", TargetItems = "Notes",
        Criteria = "!IsCancelled", Context = "DetailView", Visibility = ViewItemVisibility.Hide)]
    [Appearance("Passport_NotesLayoutHiddenUnlessCancelled", AppearanceItemType = "LayoutItem", TargetItems = "Notes",
        Criteria = "!IsCancelled", Context = "DetailView", Visibility = ViewItemVisibility.Hide)]
    [SupportsOptionalDetailFields]
    public class Passport : BaseObject, IExpirationLogic, IOptionalDetailFields
    {
        /// <summary>Default <see cref="PassportType"/> for new passports (national passport — most common officer choice).</summary>
        public const string DefaultPassportTypeCode = "P";

        public Passport()
        {
            Images = new ObservableCollection<PassportImage>();
            Documents = new ObservableCollection<PassportDocument>();
            Visas = new ObservableCollection<Visa>();
        }

        [MaxLength(20)]
        [RuleRequiredField]
        [ModelDefault("CustomCSSClassName", "e2e-passport-passport-number")]
        public virtual string PassportNumber { get; set; }

        /// <summary>
        /// Enforces uniqueness of <see cref="PassportNumber"/> among non-deleted passports (trimmed, case-insensitive).
        /// Replaces <see cref="RuleUniqueValueAttribute"/>, which does not align with soft-delete and exact-string semantics.
        /// </summary>
        [RuleFromBoolProperty("Passport_PassportNumberUniqueAmongActive", DefaultContexts.Save, "Another active passport already uses this passport number.")]
        [Browsable(false)]
        public bool IsPassportNumberUniqueAmongActive
        {
            get
            {
                if (string.IsNullOrWhiteSpace(PassportNumber))
                {
                    return true;
                }

                var objectSpace = ObjectSpaceHelper.Get(this);
                if (objectSpace == null)
                {
                    return true;
                }

                var normalized = PassportNumber.Trim().ToUpperInvariant();
                var currentId = ID;

                return !objectSpace.GetObjectsQuery<Passport>()
                    .Where(p => p.ID != currentId && p.PassportNumber != null)
                    .Any(p => p.PassportNumber.Trim().ToUpper() == normalized);
            }
        }

        /// <summary>
        /// Legacy per-document copy; prefer <see cref="Person.PersonalNumber"/>. Hidden — use Person for edits.
        /// </summary>
        [MaxLength(50)]
        [Browsable(false)]
        public virtual string PersonalNumber { get; set; }
        [RuleRequiredField]
        [ModelDefault("CustomCSSClassName", "e2e-passport-passport-type")]
        public virtual PassportType PassportType { get; set; }
        [RuleRequiredField]
        [ImmediatePostData]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("EditMask", "dd.MM.yyyy")]
        [ModelDefault("CustomCSSClassName", "e2e-passport-issue-date")]
        public virtual DateTime? IssueDate { get; set; }
        [RuleRequiredField]
        [ImmediatePostData]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("EditMask", "dd.MM.yyyy")]
        [ModelDefault("CustomCSSClassName", "e2e-passport-expiration-date")]
        public virtual DateTime? ExpirationDate { get; set; }

        [MaxLength(100)]
        [RuleRequiredField]
        [ModelDefault("CustomCSSClassName", "e2e-passport-authority")]
        public virtual string Authority { get; set; }
        [RuleRequiredField]
        [ModelDefault("CustomCSSClassName", "e2e-passport-issued-country")]
        public virtual Country IssuedCountry { get; set; }

        [RuleRequiredField]
        public virtual Person Person { get; set; }

        [NotMapped]
        [ImmediatePostData]
        [Index(-1000)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [EditorAlias(OptionalDetailFieldsEditorAliases.Toggle)]
        [ModelDefault("CustomCSSClassName", "xaf-optional-fields-toggle")]
        [XafDisplayName(" ")]
        public bool ShowOptionalFields { get; set; }

        [InverseProperty(nameof(PassportImage.Passport))]
        [Aggregated]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual IList<PassportImage> Images { get; set; }

        /// <summary>Scanned passport files (detail tab <c>Documents</c>); each row is a <see cref="PassportDocument"/> with <see cref="DocumentBase.File"/>.</summary>
        [InverseProperty(nameof(PassportDocument.Passport))]
        [Aggregated]
        public virtual IList<PassportDocument> Documents { get; set; }

        [InverseProperty(nameof(Visa.Passport))]
        [Aggregated]
        public virtual IList<Visa> Visas { get; set; }

        /// <summary>
        /// Skip-navigation M2M with <see cref="ApplicationProfileInstance"/> (same pattern as Person). Not aggregated.
        /// Hidden on DetailView — officers link Person on the case; child reverse lists are not an officer surface.
        /// </summary>
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual IList<ApplicationProfileInstance> ApplicationProfileInstances { get; set; } = new ObservableCollection<ApplicationProfileInstance>();

        public int DaysRemaining => ExpirationLogicHelper.CalculateDaysRemaining(ExpirationDate, IsCancelled);

        /// <summary>
        /// Officer marks the passport withdrawn, including when it was replaced before <see cref="ExpirationDate"/>.
        /// Always on the detail form. <see cref="Notes"/> records the reason and is required while this is set.
        /// </summary>
        [ExcludeFromOptionalDetailFields]
        [ImmediatePostData]
        [VisibleInListView(false)]
        public virtual bool IsCancelled { get; set; }

        /// <summary>Reason the passport was replaced or withdrawn. Shown only while <see cref="IsCancelled"/> is set.</summary>
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [RuleRequiredField("Passport_NotesRequiredWhenCancelled", DefaultContexts.Save, TargetCriteria = "IsCancelled = True")]
        [ModelDefault("RowCount", "3")]
        [VisibleInLookupListView(false)]
        public virtual string Notes { get; set; }


        [NotMapped]
        [Browsable(false)]
        public int StateSeverityLevel
        {
            get
            {
                var objectSpace = ObjectSpaceHelper.Get(this);
                return objectSpace != null
                    ? (int)PassportStateEvaluator.Evaluate(
                        this,
                        StateEvaluationSettings.FromObjectSpace(objectSpace)
                      ).Severity
                    : 0;
            }
        }

        public override void OnCreated()
        {
            base.OnCreated();
            var objectSpace = ObjectSpaceHelper.Get(this);
            if (objectSpace != null)
            {
                PassportType = ResolveDefaultPassportType(objectSpace);
                IssuedCountry = objectSpace.GetObjectsQuery<Country>().FirstOrDefault(c => c.IsDefault);
            }
        }

        private static PassportType? ResolveDefaultPassportType(IObjectSpace objectSpace)
        {
            var query = objectSpace.GetObjectsQuery<PassportType>();
            return query.FirstOrDefault(pt => pt.IsDefault)
                ?? query.FirstOrDefault(pt =>
                    string.Equals(pt.PdfForm_Code, DefaultPassportTypeCode, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(pt.LocalizationKey, DefaultPassportTypeCode, StringComparison.OrdinalIgnoreCase));
        }
    }
}
