using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.ConditionalAppearance;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.EFCore;
using DevExpress.ExpressApp.Model;
using Microsoft.EntityFrameworkCore;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.Validation;
using Visa2026.Module.Localization;
using Visa2026.Module.Documentation;

namespace Visa2026.Module.BusinessObjects;

/// <summary>
/// Reusable application configuration (replaces deprecated <see cref="ApplicationType"/>).
/// Applications hold a live FK; configuration-related fields apply to all linked Applications
/// until progress lock state A. See docs/APPLICATION_PROFILE_PLAN.md.
/// </summary>
[UserDocumentation("administration/configuration/application-profiles", Category = "Configuration")]
[DefaultClassOptions]
[NavigationItem(false)]
[DefaultProperty(nameof(DisplayName))]
[XafDisplayName("Application Profile")]
[ImageName("BO_List")]
[Appearance(
    "ApplicationProfileConfigLockedReadOnly",
    AppearanceItemType = "ViewItem",
    TargetItems = "*",
    Criteria = "IsConfigLocked",
    Enabled = false,
    Context = "DetailView")]
[Appearance(
    "ApplicationProfilePickerShelfAlwaysEditable",
    AppearanceItemType = "ViewItem",
    TargetItems = nameof(PickerShelves),
    Enabled = true,
    Context = "DetailView",
    Priority = 100)]
public class ApplicationProfile : BaseObject
{
    public ApplicationProfile()
    {
        ApprovalLegs = new ObservableCollection<ApplicationProfileApprovalLeg>();
        ApprovalLegVersions = new ObservableCollection<ApplicationProfileApprovalLegVersion>();
        NestedTemplates = new ObservableCollection<ApplicationProfileTemplate>();
        ProgressStateSettings = new ObservableCollection<ApplicationProfileProgressStateSetting>();
        Instances = new ObservableCollection<ApplicationProfileInstance>();
        PickerShelves = new ObservableCollection<ApplicationProfilePickerShelf>();
    }

    [RuleRequiredField]
    [MaxLength(200)]
    [XafDisplayName("Application Profile name")]
    public virtual string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    [XafDisplayName("Description")]
    public virtual string? Description { get; set; }

    [RuleRequiredField]
    [MaxLength(64)]
    [XafDisplayName("Code")]
    public virtual string Code { get; set; } = string.Empty;

    /// <summary>Optional 3-digit quick pick (legacy SelectionCode role).</summary>
    [MaxLength(3)]
    [XafDisplayName("Selection / quick code")]
    [RuleRegularExpression(
        "ApplicationProfileSelectionCodeFormat",
        DefaultContexts.Save,
        @"^(\d{3})?$",
        CustomMessageTemplate = "Selection code must be empty or exactly three digits.")]
    public virtual string? SelectionCode { get; set; }

    [ImmediatePostData]
    [XafDisplayName("Directed to")]
    public virtual ApplicationProfileInstanceProgressRouteKind ProgressRoute { get; set; }
        = ApplicationProfileInstanceProgressRouteKind.ViaMinistries;

    [XafDisplayName("For employee")]
    public virtual bool ForEmployee { get; set; } = true;

    [XafDisplayName("For family member")]
    public virtual bool ForFamilyMember { get; set; }

    [XafDisplayName("For temporary visitor")]
    public virtual bool ForTemporaryVisitor { get; set; }

    [ImmediatePostData]
    [XafDisplayName("Related to")]
    public virtual ApplicationProfileActionFamily ActionFamily { get; set; }
        = ApplicationProfileActionFamily.Issuance;

    /// <summary>
    /// When <see cref="ActionFamily"/> is Registration: Check in, Check out, Info change, or Reg extension.
    /// Report Dashboard will filter registration queries on this value.
    /// </summary>
    [ImmediatePostData]
    [XafDisplayName("Registration is")]
    public virtual ApplicationProfileRegistrationKind RegistrationKind { get; set; }
        = ApplicationProfileRegistrationKind.None;

    // --- Produce / cancel (configuration-related, live) ---

    [XafDisplayName("May produce invitation")]
    public virtual bool ProduceInvitation { get; set; }

    [XafDisplayName("May produce work permit")]
    public virtual bool ProduceWorkPermit { get; set; }

    [XafDisplayName("May produce visa")]
    public virtual bool ProduceVisa { get; set; }

    [XafDisplayName("May produce border zone")]
    public virtual bool ProduceBorderZone { get; set; }

    [XafDisplayName("May produce work location")]
    public virtual bool ProduceWorkLocation { get; set; }

    [XafDisplayName("May produce rejection")]
    public virtual bool ProduceRejection { get; set; }

    [XafDisplayName("May cancel invitation(s)")]
    public virtual bool CancelInvitations { get; set; }

    [XafDisplayName("May cancel work permit(s)")]
    public virtual bool CancelWorkPermits { get; set; }

    [XafDisplayName("May cancel visa(s)")]
    public virtual bool CancelVisas { get; set; }

    [XafDisplayName("May cancel border zone permit(s)")]
    public virtual bool CancelBorderZonePermits { get; set; }

    [XafDisplayName("May cancel application(s)")]
    public virtual bool CancelApplicationProfileInstances { get; set; }

    [XafDisplayName("May change invitation(s)")]
    public virtual bool ChangeInvitations { get; set; }

    [XafDisplayName("May change work permit(s)")]
    public virtual bool ChangeWorkPermits { get; set; }

    [XafDisplayName("May change visa(s)")]
    public virtual bool ChangeVisas { get; set; }

    [XafDisplayName("May change border zone permit(s)")]
    public virtual bool ChangeBorderZonePermits { get; set; }

    [XafDisplayName("May change application(s)")]
    public virtual bool ChangeApplicationProfileInstances { get; set; }

    // --- Per-application field catalog: required + defaults ---

    public virtual bool RequireVisaType { get; set; }
    public virtual VisaType? DefaultVisaType { get; set; }
    public virtual Guid? DefaultVisaTypeId { get; set; }

    public virtual bool RequireVisaCategory { get; set; }
    public virtual VisaCategory? DefaultVisaCategory { get; set; }
    public virtual Guid? DefaultVisaCategoryId { get; set; }

    public virtual bool RequireVisaPeriod { get; set; }
    public virtual VisaPeriod? DefaultVisaPeriod { get; set; }
    public virtual Guid? DefaultVisaPeriodId { get; set; }

    public virtual bool RequireBorderZone { get; set; }
    [MaxLength(500)]
    public virtual string? DefaultBorderZoneLocation { get; set; }

    public virtual bool RequireMigrationService { get; set; }
    public virtual MigrationService? DefaultMigrationService { get; set; }
    public virtual Guid? DefaultMigrationServiceId { get; set; }

    public virtual bool RequireStartDate { get; set; }
    public virtual bool RequireEndDate { get; set; }

    /// <summary>Legacy destination region require. Prefer <see cref="RequireToRegion"/>.</summary>
    [Obsolete("Use RequireToRegion / RequireFromRegion. Retained for dual-read of seed JSON.")]
    public virtual bool RequireRegion { get; set; }
    /// <summary>Legacy destination region default. Prefer <see cref="DefaultToRegion"/>.</summary>
    [Obsolete("Use DefaultToRegion.")]
    public virtual Region? DefaultRegion { get; set; }
    [Obsolete("Use DefaultToRegionId.")]
    public virtual Guid? DefaultRegionId { get; set; }

    /// <summary>Legacy destination city require. Prefer <see cref="RequireToCity"/>.</summary>
    [Obsolete("Use RequireToCity / RequireFromCity.")]
    public virtual bool RequireCity { get; set; }
    /// <summary>Legacy destination city default. Prefer <see cref="DefaultToCity"/>.</summary>
    [Obsolete("Use DefaultToCity.")]
    public virtual City? DefaultCity { get; set; }
    [Obsolete("Use DefaultToCityId.")]
    public virtual Guid? DefaultCityId { get; set; }

    /// <summary>Legacy From city / To city visibility. Prefer From*/To* Require flags.</summary>
    [Obsolete("Use RequireFromRegion/City and RequireToRegion/City.")]
    public virtual bool RequireRegionCity { get; set; }

    public virtual bool RequireFromRegion { get; set; }
    public virtual Region? DefaultFromRegion { get; set; }
    public virtual Guid? DefaultFromRegionId { get; set; }

    public virtual bool RequireFromCity { get; set; }
    public virtual City? DefaultFromCity { get; set; }
    public virtual Guid? DefaultFromCityId { get; set; }

    public virtual bool RequireToRegion { get; set; }
    public virtual Region? DefaultToRegion { get; set; }
    public virtual Guid? DefaultToRegionId { get; set; }

    public virtual bool RequireToCity { get; set; }
    public virtual City? DefaultToCity { get; set; }
    public virtual Guid? DefaultToCityId { get; set; }

    public virtual bool RequireBusinessTripAddress { get; set; }

    /// <summary>Deprecated — use <see cref="RequireAddress1"/> / <see cref="RequireAddress2"/>.</summary>
    [Obsolete("Use RequireAddress1 / RequireAddress2. Invitation region/city/type/place removed from case summary.")]
    [Browsable(false)]
    [XafDisplayName("Invitation address")]
    public virtual bool RequireInvitationAddress { get; set; }

    /// <summary>Deprecated — use <see cref="RequireAddress1"/> / <see cref="RequireAddress2"/>.</summary>
    [Obsolete("Use RequireAddress1 / RequireAddress2. Invitation stay type/site removed from case summary.")]
    [Browsable(false)]
    [XafDisplayName("Invitation place")]
    public virtual bool RequireInvitationPlace { get; set; }

    public virtual ResidenceType? DefaultBusinessTripAddressType { get; set; }
    public virtual Lodging? DefaultBusinessTripLodging { get; set; }
    public virtual Guid? DefaultBusinessTripLodgingId { get; set; }
    public virtual Hotel? DefaultBusinessTripHotel { get; set; }
    public virtual Guid? DefaultBusinessTripHotelId { get; set; }
    public virtual Hospital? DefaultBusinessTripHospital { get; set; }
    public virtual Guid? DefaultBusinessTripHospitalId { get; set; }
    public virtual OtherSite? DefaultBusinessTripOtherSite { get; set; }
    public virtual Guid? DefaultBusinessTripOtherSiteId { get; set; }

    [MaxLength(255)]
    public virtual string? DefaultBusinessTripPrivateHouseAddress { get; set; }

    /// <summary>Legacy catalog default. Prefer Type + Lodging/Hotel/Hospital/OtherSite defaults.</summary>
    [Browsable(false)]
    [Obsolete("Use DefaultBusinessTripAddressType with site catalog defaults.")]
    public virtual BusinessTripAddress? DefaultBusinessTripAddress { get; set; }
    [Browsable(false)]
    [Obsolete("Use DefaultBusinessTripAddressType with site catalog defaults.")]
    public virtual Guid? DefaultBusinessTripAddressId { get; set; }

    public virtual bool RequirePurpose { get; set; }

    [MaxLength(700)]
    public virtual string? DefaultPurpose { get; set; }

    public virtual bool RequireProject { get; set; }
    public virtual ProjectContract? DefaultProjectContract { get; set; }
    public virtual Guid? DefaultProjectContractId { get; set; }

    /// <summary>
    /// Subcontract under Project. Shown on via-ministry instances that already show Project.
    /// Further narrows which profile templates are visible on a case.
    /// </summary>
    public virtual bool RequireDepartment { get; set; }
    public virtual Department? DefaultDepartment { get; set; }
    public virtual Guid? DefaultDepartmentId { get; set; }

    public virtual bool RequireUrgency { get; set; }
    public virtual Urgency? DefaultUrgency { get; set; }
    public virtual Guid? DefaultUrgencyId { get; set; }

    public virtual bool RequireWorkPermitLocation { get; set; }
    [MaxLength(500)]
    public virtual string? DefaultWorkPermitLocation { get; set; }

    /// <summary>
    /// Show Process number on the instance (Case summary / Progress). Forced on when the
    /// template may produce Visa, Work permit, or Invitation; other templates may opt in.
    /// </summary>
    [XafDisplayName("Process number")]
    public virtual bool RequireProcessNumber { get; set; }
    /// <summary>
    /// Preferred shared <see cref="ApprovalLegProfile"/> when creating instances from this via-ministry profile.
    /// Chains themselves are tenant-shared (Configuration); not copied onto the profile.
    /// </summary>
    [XafDisplayName("Default approval legs")]
    public virtual ApprovalLegProfile? DefaultApprovalLegProfile { get; set; }
    public virtual Guid? DefaultApprovalLegProfileId { get; set; }
    public virtual bool RequireEntryDate { get; set; }

    public virtual bool RequireEntryCheckPoint { get; set; }
    public virtual CheckPoint? DefaultEntryCheckPoint { get; set; }
    public virtual Guid? DefaultEntryCheckPointId { get; set; }

    /// <summary>
    /// Seretmezlik templates: Case summary requires a target Application Profile Instance
    /// (invitation / visa / work-permit case) whose roster people can be excluded.
    /// No profile-level default — officers pick the instance at create.
    /// </summary>
    [XafDisplayName("Target application profile instance")]
    public virtual bool RequireTargetApplicationProfileInstance { get; set; }

    /// <summary>
    /// Officer picks one ApprovingMinistry or MigrationService at create (not Approval legs).
    /// Progress ends at Submitted to {organization}. Reusable beyond Seretmezlik.
    /// </summary>
    [XafDisplayName("Submit to organization")]
    public virtual bool RequireSubmitToOrganization { get; set; }

    /// <summary>
    /// Seretmezlik Case summary requires a free-text Contractor Ministry.
    /// The saved list is tenant-wide and is not the ApprovingMinistry catalog.
    /// </summary>
    [XafDisplayName("Contractor Ministry")]
    public virtual bool RequireContractorMinistry { get; set; }

    // Unused leftover: tenant Default lives on catalog IsDefault, not on the profile.
    [VisibleInDetailView(false), VisibleInListView(false), VisibleInLookupListView(false)]
    public virtual AuthorizedSignatory? DefaultAuthorizedSignatory { get; set; }
    [VisibleInDetailView(false), VisibleInListView(false), VisibleInLookupListView(false)]
    public virtual Guid? DefaultAuthorizedSignatoryId { get; set; }

    [VisibleInDetailView(false), VisibleInListView(false), VisibleInLookupListView(false)]
    public virtual AuthorizedRepresentative? DefaultVisaRepresentative { get; set; }
    [VisibleInDetailView(false), VisibleInListView(false), VisibleInLookupListView(false)]
    public virtual Guid? DefaultVisaRepresentativeId { get; set; }

    // --- Process ---

    [XafDisplayName("Ministry SLA (days)")]
    public virtual int MinistrySlaDays { get; set; } = 14;

    [XafDisplayName("Migration SLA (days)")]
    public virtual int MigrationSlaDays { get; set; } = 14;

    /// <summary>
    /// Optional estimate used as the Şablonlar expected count.
    /// Empty keeps the profile prompt-slot count. The same number applies to every case of this profile.
    /// </summary>
    [XafDisplayName("Expected template count")]
    public virtual int? ExpectedTemplateCount { get; set; }

    [Aggregated]
    [InverseProperty(nameof(ApplicationProfileApprovalLegVersion.ApplicationProfile))]
    [XafDisplayName("Approval leg versions")]
    public virtual IList<ApplicationProfileApprovalLegVersion> ApprovalLegVersions { get; set; }

    [Aggregated]
    [InverseProperty(nameof(ApplicationProfileApprovalLeg.ApplicationProfile))]
    [XafDisplayName("Approval legs")]
    public virtual IList<ApplicationProfileApprovalLeg> ApprovalLegs { get; set; }

    // --- Person-config toggles (tab visibility / requirements) ---

    public virtual bool RequirePersonPassport { get; set; } = true;
    public virtual bool RequirePersonEducation { get; set; }
    public virtual bool RequirePersonPosition { get; set; } = true;

    /// <summary>
    /// Case summary / Linked Records Address 1 (required completeness when on).
    /// Replaces person-step <see cref="RequirePersonAddressOfResidence"/>.
    /// </summary>
    [XafDisplayName("Address 1")]
    public virtual bool RequireAddress1 { get; set; }

    /// <summary>
    /// Case summary / Linked Records Address 2 (optional completeness when on).
    /// </summary>
    [XafDisplayName("Address 2")]
    public virtual bool RequireAddress2 { get; set; }

    /// <summary>
    /// Reuse the person's saved details in Linked Records: Address 1 (<see cref="Person.Address1Text"/>),
    /// requested work permit location and requested border zone location (Person Intake "Saved data").
    /// The dialog autofills from them when the case has no value, and saving the dialog updates them.
    /// Address 1 also needs an Address 1 slot on this profile. Off by default; on for the visa extension profile codes and <c>cancel_visa</c>.
    /// </summary>
    [XafDisplayName("Reuse saved person details")]
    public virtual bool SyncPersonSavedDetails { get; set; }

    /// <summary>Obsolete person-step address toggle — use <see cref="RequireAddress1"/>.</summary>
    [Obsolete("Use RequireAddress1 (and RequireAddress2). Dual-read via ApplicationProfilePersonAddressMaxCount.")]
    [Browsable(false)]
    public virtual bool RequirePersonAddressOfResidence { get; set; } = true;
    public virtual bool RequirePersonVisa { get; set; }
    public virtual bool RequirePersonInvitationItem { get; set; }
    public virtual bool RequirePersonWorkPermitItem { get; set; }
    public virtual bool RequirePersonBorderZoneItem { get; set; }
    public virtual bool RequirePersonSalary { get; set; }
    public virtual bool RequirePersonMedical { get; set; }
    public virtual bool RequirePersonRejectionItem { get; set; }
    public virtual bool RequirePersonTravelHistory { get; set; }

    /// <summary>Latest passports to auto-link (1–3). Used only when <see cref="RequirePersonPassport"/> is on. Expiration is not checked.</summary>
    public virtual int PersonPassportLastCount { get; set; } = 1;

    /// <summary>Latest valid visas to auto-link (1–3). Used only when <see cref="RequirePersonVisa"/> is on.</summary>
    public virtual int PersonVisaLastCount { get; set; } = 1;

    /// <summary>Latest valid invitation items to auto-link (1–3). Used only when <see cref="RequirePersonInvitationItem"/> is on.</summary>
    public virtual int PersonInvitationItemLastCount { get; set; } = 1;

    /// <summary>Latest valid work-permit items to auto-link (1–3). Used only when <see cref="RequirePersonWorkPermitItem"/> is on.</summary>
    public virtual int PersonWorkPermitItemLastCount { get; set; } = 1;

    /// <summary>Latest valid border-zone items to auto-link (1–3). Used only when <see cref="RequirePersonBorderZoneItem"/> is on.</summary>
    public virtual int PersonBorderZoneItemLastCount { get; set; } = 1;

    /// <summary>
    /// Obsolete address slot max (1–2). Prefer <see cref="RequireAddress1"/> / <see cref="RequireAddress2"/>.
    /// </summary>
    [Obsolete("Use RequireAddress1 / RequireAddress2.")]
    [Browsable(false)]
    public virtual int PersonAddressOfResidenceMaxCount { get; set; } = 1;

    // --- Templates ---

    [Aggregated]
    [InverseProperty(nameof(ApplicationProfileTemplate.ApplicationProfile))]
    [XafDisplayName("Nested templates")]
    public virtual IList<ApplicationProfileTemplate> NestedTemplates { get; set; }

    [Aggregated]
    [InverseProperty(nameof(ApplicationProfileProgressStateSetting.ApplicationProfile))]
    [XafDisplayName("Progress state settings")]
    public virtual IList<ApplicationProfileProgressStateSetting> ProgressStateSettings { get; set; }

    /// <summary>
    /// JSON list of every progress step (<see cref="ApplicationProfileProgressStepVisibility.AllKeys"/>)
    /// and whether this profile shows it. Empty keeps today's route rules.
    /// </summary>
    [FieldSize(FieldSizeAttribute.Unlimited)]
    [Browsable(false)]
    public virtual string? ProgressStepVisibility { get; set; }

    /// <summary>Freeform XAF criteria filtering when this profile appears in pickers.</summary>
    [FieldSize(FieldSizeAttribute.Unlimited)]
    [XafDisplayName("Applicability criteria")]
    [ToolTip("Optional. When empty, profile is available subject to audience/route rules. Criteria target ApplicationProfileInstance context.")]
    public virtual string? ApplicabilityCriteria { get; set; }

    public virtual bool IsActive { get; set; } = true;

    /// <summary>
    /// Tenant-shared create-picker shelves (multi-membership). Empty = All / Recent only.
    /// Not configuration-locked.
    /// </summary>
    [XafDisplayName("Picker shelves")]
    public virtual IList<ApplicationProfilePickerShelf> PickerShelves { get; set; }

    [InverseProperty(nameof(ApplicationProfileInstance.ApplicationProfile))]
    [VisibleInDetailView(false)]
    public virtual IList<ApplicationProfileInstance> Instances { get; set; }

    [NotMapped]
    [VisibleInDetailView(false)]
    [VisibleInListView(true)]
    public string DisplayName =>
        string.IsNullOrWhiteSpace(SelectionCode)
            ? Name
            : $"{SelectionCode} · {Name}";

    /// <summary>
    /// True when any linked ApplicationProfileInstance has left office preparation / been submitted
    /// (lock state A). Used to make the profile wizard read-only.
    /// </summary>
    [NotMapped]
    [VisibleInListView(true)]
    [XafDisplayName("Config locked")]
    public bool IsConfigLocked =>
        ApplicationProfileLockHelper.IsProfileConfigLocked(this, ObjectSpaceHelper.Get(this));

    public override string ToString() => DisplayName;
}

/// <summary>Exclusive “ApplicationProfileInstance related to” family on <see cref="ApplicationProfile"/>.</summary>
public enum ApplicationProfileActionFamily
{
    Issuance = 0,
    Cancellation = 1,
    Registration = 2,
    BusinessTrip = 3,
    Change = 4
}

/// <summary>
/// Check in, check out, info change, or reg extension when <see cref="ApplicationProfileActionFamily.Registration"/>.
/// <see cref="None"/> for other families.
/// </summary>
public enum ApplicationProfileRegistrationKind
{
    None = 0,
    CheckIn = 1,
    CheckOut = 2,
    InfoChange = 3,
    Extension = 4
}

/// <summary>
/// Named copy of a ministry list on one <see cref="ApplicationProfile"/> (not shared across profiles).
/// Officers pick a version at instance create; the instance stores a ministry snapshot.
/// </summary>
[DefaultClassOptions]
[NavigationItem(false)]
[DefaultProperty(nameof(Name))]
public class ApplicationProfileApprovalLegVersion : BaseObject
{
    public ApplicationProfileApprovalLegVersion()
    {
        Legs = new ObservableCollection<ApplicationProfileApprovalLeg>();
    }

    [Browsable(false)]
    public virtual Guid ApplicationProfileId { get; set; }

    [RuleRequiredField]
    [ForeignKey(nameof(ApplicationProfileId))]
    public virtual ApplicationProfile ApplicationProfile { get; set; } = null!;

    [RuleRequiredField]
    [MaxLength(200)]
    [XafDisplayName("Version name")]
    public virtual string Name { get; set; } = "Version 1";

    [XafDisplayName("Default")]
    public virtual bool IsDefault { get; set; }

    [RuleRequiredField]
    public virtual int? Sequence { get; set; } = 1;

    [Aggregated]
    [InverseProperty(nameof(ApplicationProfileApprovalLeg.ApprovalLegVersion))]
    [XafDisplayName("Legs")]
    public virtual IList<ApplicationProfileApprovalLeg> Legs { get; set; }
}

/// <summary>Ordered ministry approval leg nested on a per-profile <see cref="ApplicationProfileApprovalLegVersion"/>.</summary>
[DefaultClassOptions]
[NavigationItem(false)]
[DefaultProperty(nameof(Sequence))]
public class ApplicationProfileApprovalLeg : BaseObject
{
    [Browsable(false)]
    public virtual Guid ApplicationProfileId { get; set; }

    [RuleRequiredField]
    [ForeignKey(nameof(ApplicationProfileId))]
    public virtual ApplicationProfile ApplicationProfile { get; set; } = null!;

    [Browsable(false)]
    public virtual Guid? ApprovalLegVersionId { get; set; }

    [ForeignKey(nameof(ApprovalLegVersionId))]
    public virtual ApplicationProfileApprovalLegVersion? ApprovalLegVersion { get; set; }

    [RuleRequiredField]
    public virtual int? Sequence { get; set; }

    [RuleRequiredField]
    public virtual ApprovingMinistry? ApprovingMinistry { get; set; }

    [Browsable(false)]
    public virtual Guid? ApprovingMinistryId { get; set; }
}

/// <summary>Word/Excel/PDF template file nested on <see cref="ApplicationProfile"/>.</summary>
[DefaultClassOptions]
[NavigationItem(false)]
[DefaultProperty(nameof(TemplateName))]
[FileAttachment(nameof(TemplateFile))]
public class ApplicationProfileTemplate : BaseObject
{
    [Browsable(false)]
    public virtual Guid ApplicationProfileId { get; set; }

    [RuleRequiredField]
    [ForeignKey(nameof(ApplicationProfileId))]
    public virtual ApplicationProfile ApplicationProfile { get; set; } = null!;

    [RuleRequiredField]
    [MaxLength(255)]
    public virtual string TemplateName { get; set; } = string.Empty;

    [XafDisplayName("Template type")]
    public virtual ApplicationProfileTemplateKind TemplateKind { get; set; }
        = ApplicationProfileTemplateKind.Word;

    /// <summary>Where this nested row came from in the configuration wizard (profile upload vs catalog include).</summary>
    [XafDisplayName("Catalog scope")]
    public virtual ApplicationProfileTemplateCatalogScope CatalogScope { get; set; }
        = ApplicationProfileTemplateCatalogScope.ProfileSpecific;

    /// <summary>Declared merge data family (header / people M2M / both). Extract still discovers tokens.</summary>
    [XafDisplayName("Data scope")]
    public virtual ApplicationProfileTemplateDataScope DataScope { get; set; }
        = ApplicationProfileTemplateDataScope.PeopleM2M;

    /// <summary>When <see cref="CatalogScope"/> is Category — chip key (Invitation, Visa, …).</summary>
    [MaxLength(64)]
    [XafDisplayName("Category key")]
    public virtual string? CategoryKey { get; set; }

    [Aggregated, ExpandObjectMembers(ExpandObjectMembers.Never)]
    [XafDisplayName("Template file")]
    public virtual FileData? TemplateFile { get; set; }

    /// <summary>
    /// Yellow-marked Word/Excel uploaded to Create from yellow marks. Review placeholders /
    /// Remap unmarked use this when present; Resminamalar Preview/ZIP always uses <see cref="TemplateFile"/>.
    /// </summary>
    [Aggregated, ExpandObjectMembers(ExpandObjectMembers.Never)]
    [Browsable(false)]
    [VisibleInDetailView(false), VisibleInListView(false), VisibleInLookupListView(false)]
    [XafDisplayName("Yellow source file")]
    public virtual FileData? SourceFile { get; set; }

    /// <summary>
    /// Approved Review field plan (tokens, locks, OpenXML regions). Review placeholders
    /// restores this instead of re-guessing. Remap unmarked is the only re-guess path.
    /// </summary>
    [Browsable(false)]
    [VisibleInDetailView(false), VisibleInListView(false), VisibleInLookupListView(false)]
    public virtual string? ReviewPlanJson { get; set; }

    public virtual int SortOrder { get; set; }

    /// <summary>
    /// Profile-specific only. When set, the template is visible on instances whose Project contract matches (Via ministry).
    /// Empty means every project. <see cref="ApplicableDepartment"/> narrows that match further.
    /// </summary>
    public virtual ProjectContract? ApplicableProjectContract { get; set; }
    public virtual Guid? ApplicableProjectContractId { get; set; }

    /// <summary>
    /// Profile-specific only, via ministry. Subcontract under <see cref="ApplicableProjectContract"/>.
    /// When set, the instance Department must match as well. Empty means every department of the matching project.
    /// </summary>
    public virtual Department? ApplicableDepartment { get; set; }
    public virtual Guid? ApplicableDepartmentId { get; set; }

    /// <summary>
    /// Profile-specific only. When set, the template is visible on instances whose Migration service matches (Direct migration).
    /// Empty means visible for every instance of this profile.
    /// </summary>
    public virtual MigrationService? ApplicableMigrationService { get; set; }
    public virtual Guid? ApplicableMigrationServiceId { get; set; }

    /// <summary>
    /// Seretmezlik profile-specific only. The target case application type this template is for.
    /// Empty on an older row keeps the template visible until it is saved again.
    /// </summary>
    public virtual ApplicationProfile? ApplicableTargetApplicationProfile { get; set; }
    public virtual Guid? ApplicableTargetApplicationProfileId { get; set; }

    /// <summary>
    /// Seretmezlik profile-specific only. When set, the case Gurama iber ministry must match.
    /// A new save requires this or <see cref="ApplicableSubmitToMigrationService"/>.
    /// Empty together with <see cref="ApplicableSubmitToMigrationService"/> on an older row means every organization.
    /// </summary>
    public virtual ApprovingMinistry? ApplicableSubmitToApprovingMinistry { get; set; }
    public virtual Guid? ApplicableSubmitToApprovingMinistryId { get; set; }

    /// <summary>
    /// Seretmezlik profile-specific only. When set, the case Gurama iber must be Migration service.
    /// A new save requires this or <see cref="ApplicableSubmitToApprovingMinistry"/>.
    /// Empty together with <see cref="ApplicableSubmitToApprovingMinistry"/> on an older row means every organization.
    /// </summary>
    public virtual MigrationService? ApplicableSubmitToMigrationService { get; set; }
    public virtual Guid? ApplicableSubmitToMigrationServiceId { get; set; }

    /// <summary>
    /// Seretmezlik profile-specific only. When set, the case Contractor Ministry text must match.
    /// Empty means every contractor ministry.
    /// </summary>
    [MaxLength(200)]
    public virtual string? ApplicableContractorMinistry { get; set; }

    /// <summary>
    /// When set, this nested template is in the Resminamalar Recycle Bin (hidden from the live catalog).
    /// Catalog Delete sets this; Recycle Bin Restore clears it; Recycle Bin Delete permanently removes the row.
    /// Not XAF deferred deletion (<c>GCRecord</c>).
    /// </summary>
    [Browsable(false)]
    public virtual DateTime? RecycledAtUtc { get; set; }

    [Browsable(false)]
    [MaxLength(255)]
    public virtual string? RecycledByUserName { get; set; }

    /// <summary>
    /// This-profile copy of a clonable template. Placeholder validation already ran when the
    /// source was added to Clonable, and is not run again on the copy.
    /// </summary>
    [Browsable(false)]
    public virtual bool ValidationInherited { get; set; }

    [Browsable(false)]
    public virtual DateTime? CreatedOnUtc { get; set; }

    [Browsable(false)]
    [MaxLength(255)]
    public virtual string? CreatedByUserName { get; set; }

    [Browsable(false)]
    public virtual DateTime? ModifiedOnUtc { get; set; }

    [Browsable(false)]
    [MaxLength(255)]
    public virtual string? ModifiedByUserName { get; set; }

    public override void OnSaving()
    {
        base.OnSaving();
        if (ObjectSpace is EFCoreObjectSpace { DbContext: { } dbContext })
        {
            var entry = dbContext.Entry(this);
            if (entry.State == EntityState.Modified)
            {
                var modified = entry.Properties
                    .Where(p => p.IsModified)
                    .Select(p => p.Metadata.Name);
                if (ApplicationProfileLockHelper.IsAllowedResminamalarRecycleBinMutation(
                        isDelete: false,
                        RecycledAtUtc,
                        modified))
                    return;
            }
        }

        TemplateCatalogAuditStamp.Touch(this, TemplateCatalogAuditStamp.TryCurrentUserName());
    }
}

public enum ApplicationProfileTemplateKind
{
    Word = 0,
    Excel = 1,
    PdfForm = 2
}

/// <summary>Wizard catalog bucket for a nested <see cref="ApplicationProfileTemplate"/>.</summary>
public enum ApplicationProfileTemplateCatalogScope
{
    ProfileSpecific = 0,
    Category = 1,
    Global = 2,

    /// <summary>
    /// Library for this application profile only. Every case of the profile can clone it.
    /// A clone is a new This profile row bound to that case.
    /// </summary>
    Clonable = 3
}

/// <summary>Declared merge data source for a nested template (intent for officers / Extract).</summary>
public enum ApplicationProfileTemplateDataScope
{
    ApplicationHeader = 0,
    PeopleM2M = 1,
    Both = 2
}

/// <summary>Ministry vs migration progress state track on <see cref="ApplicationProfile"/>.</summary>
public enum ApplicationProfileProgressStateTrack
{
    Ministry = 0,
    Migration = 1
}

/// <summary>
/// Per-profile inclusion and SLA tracking for a progress state (legacy wizard checklist).
/// Not used by instance progress. Timeline visibility is <see cref="ApplicationProfile.ProgressStepVisibility"/>.
/// SLA days live on <see cref="ApplicationProfile.MinistrySlaDays"/> / <see cref="ApplicationProfile.MigrationSlaDays"/>.
/// </summary>
[DefaultClassOptions]
[NavigationItem(false)]
public class ApplicationProfileProgressStateSetting : BaseObject
{
    [Browsable(false)]
    public virtual Guid ApplicationProfileId { get; set; }

    [RuleRequiredField]
    [ForeignKey(nameof(ApplicationProfileId))]
    public virtual ApplicationProfile ApplicationProfile { get; set; } = null!;

    [RuleRequiredField]
    public virtual ApplicationProfileProgressStateTrack? Track { get; set; }

    [RuleRequiredField]
    [MaxLength(64)]
    public virtual string StateCode { get; set; } = string.Empty;

    [XafDisplayName("Include")]
    public virtual bool IsIncluded { get; set; } = true;

    [XafDisplayName("SLA track")]
    public virtual bool IsSlaTracked { get; set; }
}

/// <summary>Progress lock state A helpers for <see cref="ApplicationProfile.IsConfigLocked"/>.</summary>
public static class ApplicationProfileLockHelper
{
    private static readonly AsyncLocal<int> UnlockBypassDepth = new();

    /// <summary>
    /// Session unlock on Configure: nestable; dispose to restore lock checks on this async flow.
    /// Catalog badges still use <see cref="IsProfileConfigLocked"/>.
    /// </summary>
    public static bool IsUnlockBypassed => UnlockBypassDepth.Value > 0;

    public static IDisposable SuppressLockForCurrentAsyncFlow()
    {
        UnlockBypassDepth.Value++;
        return new UnlockBypassScope();
    }

    public static bool IsConfigurationEditBlocked(ApplicationProfile? profile, IObjectSpace? objectSpace = null) =>
        !IsUnlockBypassed && IsProfileConfigLocked(profile, objectSpace);

    private static readonly string[] UnlockedPrimaryStateCodes =
    [
        "OFFICE_PREPARATION",
        "DRAFT",
        ApplicationProfileInstanceProgressStateCodes.IsBeingPrepared,
    ];

    public static bool IsPrimaryStateAtOrPastLockStateA(string? stateCode)
    {
        if (string.IsNullOrWhiteSpace(stateCode))
            return false;

        return !UnlockedPrimaryStateCodes.Contains(stateCode.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsApplicationAtOrPastLockStateA(ApplicationProfileInstance? application)
    {
        if (application == null)
            return false;

        var code = application.LatestPrimaryStateCode
            ?? application.LatestProgress?.State?.Code;

        return IsPrimaryStateAtOrPastLockStateA(code);
    }

    public static bool IsProfileConfigLocked(ApplicationProfile? profile, IObjectSpace? objectSpace = null)
    {
        if (profile == null)
            return false;

        if (objectSpace != null && !objectSpace.IsNewObject(profile))
        {
            var profileId = profile.ID;
            if (profileId != Guid.Empty)
            {
                // Client-evaluate state codes — IsPrimaryStateAtOrPastLockStateA is not EF-translatable.
                var stateCodes = objectSpace.GetObjectsQuery<ApplicationProfileInstance>()
                    .Where(a => a.ApplicationProfile != null && a.ApplicationProfile.ID == profileId)
                    .Select(a => a.LatestPrimaryStateCode)
                    .ToList();

                return stateCodes.Any(IsPrimaryStateAtOrPastLockStateA);
            }
        }

        return profile.Instances?.Any(IsApplicationAtOrPastLockStateA) == true;
    }

    public static void EnsureConfigurationEditable(ApplicationProfile profile, IObjectSpace objectSpace)
    {
        if (profile == null)
            throw new ArgumentNullException(nameof(profile));
        if (objectSpace == null)
            throw new ArgumentNullException(nameof(objectSpace));

        if (!IsConfigurationEditBlocked(profile, objectSpace))
            return;

        if (objectSpace.IsNewObject(profile))
            return;

        var original = objectSpace.GetObjectByKey<ApplicationProfile>(profile.ID);
        if (original == null || !HasConfigurationScalarsChanged(original, profile))
            return;

        throw new UserFriendlyException(VisaUiMessages.Get("ApplicationProfile.ConfigLockedCannotEdit"));
    }

    public static void EnsureNestedConfigurationEditable(
        ApplicationProfile? parentProfile,
        IObjectSpace objectSpace,
        object? nested = null)
    {
        if (parentProfile == null || objectSpace == null)
            return;

        if (!IsConfigurationEditBlocked(parentProfile, objectSpace))
            return;

        if (AllowsNestedEditWhenConfigLocked(nested, objectSpace))
            return;

        throw new UserFriendlyException(VisaUiMessages.Get("ApplicationProfile.ConfigLockedCannotEditNested"));
    }

    /// <summary>
    /// Shared approval-leg chains live on <see cref="ApprovalLegProfile"/> (Configuration).
    /// Per-profile <see cref="ApplicationProfile.DefaultApprovalLegProfile"/> is not a locked scalar
    /// (see <see cref="HasConfigurationScalarsChanged"/>). Legacy nested version rows may still
    /// change while locked because instances keep a snapshot. New nested templates may be added;
    /// Add existing template may place a row in This profile, Clonable, or Shared and restore it from the Recycle Bin;
    /// Resminamalar Recycle Bin (recycle / restore / purge) may change existing template rows;
    /// Resminamalar Shared-tab exclude may delete a live Category/Global include;
    /// Review placeholders / Create from yellow marks may replace the Word/Excel file and review snapshot;
    /// Resminamalar may rename an existing template;
    /// other existing template edits stay blocked (see <see cref="EnsureNestedConfigurationEditable"/>).
    /// </summary>
    public static bool AllowsNestedEditWhenConfigLocked(object? nested, IObjectSpace? objectSpace = null) =>
        nested switch
        {
            ApplicationProfileApprovalLegVersion or ApplicationProfileApprovalLeg => true,
            ApplicationProfileTemplate template
                when objectSpace != null && objectSpace.IsNewObject(template) => true,
            ApplicationProfileTemplate template
                when objectSpace != null && IsTemplateContentMutation(objectSpace, template) => true,
            ApplicationProfileTemplate template
                when objectSpace != null && IsTemplateRenameMutation(objectSpace, template) => true,
            ApplicationProfileTemplate template
                when objectSpace != null && IsResminamalarRecycleBinMutation(objectSpace, template) => true,
            ApplicationProfileTemplate template
                when objectSpace != null && IsResminamalarSharedIncludeMutation(objectSpace, template) => true,
            ApplicationProfileTemplate template
                when objectSpace != null && IsTemplateCatalogPlacementMutation(objectSpace, template) => true,
            _ => false,
        };

    /// <summary>
    /// Add existing template: place the row in the chosen catalog (This profile, Clonable, Shared)
    /// and bring it back from the Recycle Bin. Does not allow renaming.
    /// </summary>
    public static bool IsTemplateCatalogPlacementMutation(
        IObjectSpace objectSpace,
        ApplicationProfileTemplate template)
    {
        if (objectSpace == null || template == null)
            return false;

        if (objectSpace.IsNewObject(template) || objectSpace.IsObjectToDelete(template))
            return false;

        if (objectSpace is not EFCoreObjectSpace { DbContext: { } dbContext })
            return false;

        var entry = dbContext.Entry(template);
        if (entry.State != EntityState.Modified)
            return false;

        var modified = entry.Properties
            .Where(p => p.IsModified)
            .Select(p => p.Metadata.Name)
            .ToList();

        return IsAllowedTemplateCatalogPlacementMutation(modified);
    }

    internal static bool IsAllowedTemplateCatalogPlacementMutation(IEnumerable<string> modifiedMemberNames)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(ApplicationProfileTemplate.CatalogScope),
            nameof(ApplicationProfileTemplate.DataScope),
            nameof(ApplicationProfileTemplate.TemplateKind),
            nameof(ApplicationProfileTemplate.RecycledAtUtc),
            nameof(ApplicationProfileTemplate.RecycledByUserName),
            nameof(ApplicationProfileTemplate.ApplicableProjectContractId),
            nameof(ApplicationProfileTemplate.ApplicableDepartmentId),
            nameof(ApplicationProfileTemplate.ApplicableMigrationServiceId),
            nameof(ApplicationProfileTemplate.ApplicableTargetApplicationProfileId),
            nameof(ApplicationProfileTemplate.ApplicableSubmitToApprovingMinistryId),
            nameof(ApplicationProfileTemplate.ApplicableSubmitToMigrationServiceId),
            nameof(ApplicationProfileTemplate.ApplicableContractorMinistry),
            nameof(ApplicationProfileTemplate.TemplateFile),
            nameof(ApplicationProfileTemplate.SourceFile),
            nameof(ApplicationProfileTemplate.ReviewPlanJson),
            nameof(ApplicationProfileTemplate.ModifiedOnUtc),
            nameof(ApplicationProfileTemplate.ModifiedByUserName),
            nameof(ApplicationProfileTemplate.CreatedOnUtc),
            nameof(ApplicationProfileTemplate.CreatedByUserName),
            "TemplateFileID",
            "TemplateFileId",
            "SourceFileID",
            "SourceFileId",
            "ApplicableProjectContractID",
            "ApplicableDepartmentID",
            "ApplicableMigrationServiceID",
            "ApplicableTargetApplicationProfileID",
            "ApplicableSubmitToApprovingMinistryID",
            "ApplicableSubmitToMigrationServiceID",
            "OptimisticLockField",
            "GCRecord",
        };

        var modified = modifiedMemberNames
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();
        if (modified.Count == 0)
            return false;
        if (modified.Any(n => !allowed.Contains(n)))
            return false;

        return modified.Contains(nameof(ApplicationProfileTemplate.CatalogScope))
            || modified.Contains(nameof(ApplicationProfileTemplate.RecycledAtUtc));
    }

    /// <summary>
    /// Review placeholders / Create from yellow marks: replace the mapped file, yellow source,
    /// and review snapshot. Does not allow renaming or changing catalog scope / applicability.
    /// </summary>
    public static bool IsTemplateContentMutation(
        IObjectSpace objectSpace,
        ApplicationProfileTemplate template)
    {
        if (objectSpace == null || template == null)
            return false;

        if (objectSpace.IsNewObject(template) || objectSpace.IsObjectToDelete(template))
            return false;

        if (objectSpace is not EFCoreObjectSpace { DbContext: { } dbContext })
            return false;

        var entry = dbContext.Entry(template);
        if (entry.State != EntityState.Modified)
            return false;

        var modified = entry.Properties
            .Where(p => p.IsModified)
            .Select(p => p.Metadata.Name)
            .ToList();

        return IsAllowedTemplateContentMutation(modified);
    }

    internal static bool IsAllowedTemplateContentMutation(IEnumerable<string> modifiedMemberNames)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(ApplicationProfileTemplate.TemplateFile),
            nameof(ApplicationProfileTemplate.SourceFile),
            nameof(ApplicationProfileTemplate.ReviewPlanJson),
            nameof(ApplicationProfileTemplate.ModifiedOnUtc),
            nameof(ApplicationProfileTemplate.ModifiedByUserName),
            nameof(ApplicationProfileTemplate.CreatedOnUtc),
            nameof(ApplicationProfileTemplate.CreatedByUserName),
            "TemplateFileID",
            "TemplateFileId",
            "SourceFileID",
            "SourceFileId",
            "OptimisticLockField",
            "GCRecord",
        };

        var modified = modifiedMemberNames
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();
        if (modified.Count == 0)
            return false;
        if (modified.Any(n => !allowed.Contains(n)))
            return false;

        return modified.Any(n =>
            n.StartsWith("TemplateFile", StringComparison.Ordinal)
            || n.StartsWith("SourceFile", StringComparison.Ordinal)
            || string.Equals(n, nameof(ApplicationProfileTemplate.ReviewPlanJson), StringComparison.Ordinal));
    }

    /// <summary>
    /// Resminamalar rename: change <see cref="ApplicationProfileTemplate.TemplateName"/> only.
    /// </summary>
    public static bool IsTemplateRenameMutation(
        IObjectSpace objectSpace,
        ApplicationProfileTemplate template)
    {
        if (objectSpace == null || template == null)
            return false;

        if (objectSpace.IsNewObject(template) || objectSpace.IsObjectToDelete(template))
            return false;

        if (objectSpace is not EFCoreObjectSpace { DbContext: { } dbContext })
            return false;

        var entry = dbContext.Entry(template);
        if (entry.State != EntityState.Modified)
            return false;

        var modified = entry.Properties
            .Where(p => p.IsModified)
            .Select(p => p.Metadata.Name)
            .ToList();

        return IsAllowedTemplateRenameMutation(modified);
    }

    internal static bool IsAllowedTemplateRenameMutation(IEnumerable<string> modifiedMemberNames)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(ApplicationProfileTemplate.TemplateName),
            nameof(ApplicationProfileTemplate.ValidationInherited),
            nameof(ApplicationProfileTemplate.ModifiedOnUtc),
            nameof(ApplicationProfileTemplate.ModifiedByUserName),
            nameof(ApplicationProfileTemplate.CreatedOnUtc),
            nameof(ApplicationProfileTemplate.CreatedByUserName),
            "OptimisticLockField",
            "GCRecord",
        };

        var modified = modifiedMemberNames
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();
        if (modified.Count == 0)
            return false;
        if (modified.Any(n => !allowed.Contains(n)))
            return false;

        return modified.Contains(nameof(ApplicationProfileTemplate.TemplateName));
    }

    /// <summary>
    /// Recycle Bin only: set/clear <see cref="ApplicationProfileTemplate.RecycledAtUtc"/> or
    /// permanently delete a row that is already in the bin. Does not allow renaming or replacing files.
    /// </summary>
    public static bool IsResminamalarRecycleBinMutation(
        IObjectSpace objectSpace,
        ApplicationProfileTemplate template)
    {
        if (objectSpace == null || template == null)
            return false;

        if (objectSpace.IsObjectToDelete(template))
            return IsAllowedResminamalarRecycleBinMutation(
                isDelete: true,
                template.RecycledAtUtc,
                Array.Empty<string>());

        if (objectSpace is not EFCoreObjectSpace { DbContext: { } dbContext })
            return false;

        var entry = dbContext.Entry(template);
        if (entry.State != EntityState.Modified)
            return false;

        var modified = entry.Properties
            .Where(p => p.IsModified)
            .Select(p => p.Metadata.Name)
            .ToList();

        return IsAllowedResminamalarRecycleBinMutation(
            isDelete: false,
            template.RecycledAtUtc,
            modified);
    }

    internal static bool IsAllowedResminamalarRecycleBinMutation(
        bool isDelete,
        DateTime? recycledAtUtc,
        IEnumerable<string> modifiedMemberNames)
    {
        if (isDelete)
            return recycledAtUtc != null;

        var recycleMembers = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(ApplicationProfileTemplate.RecycledAtUtc),
            nameof(ApplicationProfileTemplate.RecycledByUserName),
            "OptimisticLockField",
            "GCRecord",
        };

        var modified = modifiedMemberNames
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();
        if (modified.Count == 0)
            return false;
        if (modified.Any(n => !recycleMembers.Contains(n)))
            return false;

        return modified.Contains(nameof(ApplicationProfileTemplate.RecycledAtUtc))
            || modified.Contains(nameof(ApplicationProfileTemplate.RecycledByUserName));
    }

    /// <summary>
    /// Shared-tab OFF: delete a live Category/Global include. Does not allow deleting
    /// this-profile files (those use Recycle Bin) or renaming/replacing files.
    /// </summary>
    public static bool IsResminamalarSharedIncludeMutation(
        IObjectSpace objectSpace,
        ApplicationProfileTemplate template)
    {
        if (objectSpace == null || template == null)
            return false;

        if (!objectSpace.IsObjectToDelete(template))
            return false;

        return IsAllowedResminamalarSharedIncludeMutation(template.CatalogScope);
    }

    internal static bool IsAllowedResminamalarSharedIncludeMutation(
        ApplicationProfileTemplateCatalogScope catalogScope) =>
        catalogScope != ApplicationProfileTemplateCatalogScope.ProfileSpecific;

    public static bool CanRemoveApprovalLegVersion(
        ApplicationProfile? profile,
        ApplicationProfileApprovalLegVersion? version)
    {
        if (profile == null || version == null)
            return false;

        return ApplicationProfileApprovalLegVersionHelper.GetOrderedVersions(profile)
            .Count(v => !ReferenceEquals(v, version)) >= 1;
    }

    public static void EnsureCanRemoveApprovalLegVersion(
        ApplicationProfile parentProfile,
        ApplicationProfileApprovalLegVersion version,
        IObjectSpace objectSpace)
    {
        if (parentProfile == null || version == null || objectSpace == null)
            return;

        if (!IsConfigurationEditBlocked(parentProfile, objectSpace))
            return;

        var remaining = ApplicationProfileApprovalLegVersionHelper.GetOrderedVersions(parentProfile)
            .Count(v => !objectSpace.IsObjectToDelete(v));
        if (remaining < 1)
        {
            throw new UserFriendlyException(
                VisaUiMessages.Get("ApplicationProfile.ConfigLockedCannotRemoveLastApprovalLegVersion"));
        }
    }

    public static ApplicationProfile? TryResolveOwningProfile(object? entity, IObjectSpace objectSpace)
    {
        switch (entity)
        {
            case ApplicationProfile profile:
                return profile;
            case ApplicationProfileApprovalLegVersion version:
                return version.ApplicationProfile
                    ?? (version.ApplicationProfileId != Guid.Empty
                        ? objectSpace.GetObjectByKey<ApplicationProfile>(version.ApplicationProfileId)
                        : null);
            case ApplicationProfileApprovalLeg leg:
                return leg.ApplicationProfile
                    ?? leg.ApprovalLegVersion?.ApplicationProfile
                    ?? (leg.ApplicationProfileId != Guid.Empty
                        ? objectSpace.GetObjectByKey<ApplicationProfile>(leg.ApplicationProfileId)
                        : null);
            case ApplicationProfileTemplate template:
                return template.ApplicationProfile
                    ?? (template.ApplicationProfileId != Guid.Empty
                        ? objectSpace.GetObjectByKey<ApplicationProfile>(template.ApplicationProfileId)
                        : null);
            case ApplicationProfileProgressStateSetting stateSetting:
                return stateSetting.ApplicationProfile
                    ?? (stateSetting.ApplicationProfileId != Guid.Empty
                        ? objectSpace.GetObjectByKey<ApplicationProfile>(stateSetting.ApplicationProfileId)
                        : null);
            default:
                return null;
        }
    }

    /// <summary>
    /// Locked-profile scalar compare. Intentionally omits
    /// <see cref="ApplicationProfile.DefaultApprovalLegProfileId"/> so officers can still set
    /// this template's Default while config-locked (shared chains live in Configuration).
    /// </summary>
    internal static bool HasConfigurationScalarsChanged(ApplicationProfile original, ApplicationProfile current) =>
        !string.Equals(original.Name, current.Name, StringComparison.Ordinal)
        || !string.Equals(original.Description, current.Description, StringComparison.Ordinal)
        || !string.Equals(original.Code, current.Code, StringComparison.Ordinal)
        || !string.Equals(original.SelectionCode, current.SelectionCode, StringComparison.Ordinal)
        || original.ProgressRoute != current.ProgressRoute
        || original.ForEmployee != current.ForEmployee
        || original.ForFamilyMember != current.ForFamilyMember
        || original.ForTemporaryVisitor != current.ForTemporaryVisitor
        || original.ActionFamily != current.ActionFamily
        || original.RegistrationKind != current.RegistrationKind
        || original.ProduceInvitation != current.ProduceInvitation
        || original.ProduceWorkPermit != current.ProduceWorkPermit
        || original.ProduceVisa != current.ProduceVisa
        || original.ProduceBorderZone != current.ProduceBorderZone
        || original.ProduceWorkLocation != current.ProduceWorkLocation
        || original.ProduceRejection != current.ProduceRejection
        || original.CancelInvitations != current.CancelInvitations
        || original.CancelWorkPermits != current.CancelWorkPermits
        || original.CancelVisas != current.CancelVisas
        || original.CancelBorderZonePermits != current.CancelBorderZonePermits
        || original.CancelApplicationProfileInstances != current.CancelApplicationProfileInstances
        || original.ChangeInvitations != current.ChangeInvitations
        || original.ChangeWorkPermits != current.ChangeWorkPermits
        || original.ChangeVisas != current.ChangeVisas
        || original.ChangeBorderZonePermits != current.ChangeBorderZonePermits
        || original.ChangeApplicationProfileInstances != current.ChangeApplicationProfileInstances
        || original.RequireVisaType != current.RequireVisaType
        || original.DefaultVisaTypeId != current.DefaultVisaTypeId
        || original.RequireVisaCategory != current.RequireVisaCategory
        || original.DefaultVisaCategoryId != current.DefaultVisaCategoryId
        || original.RequireVisaPeriod != current.RequireVisaPeriod
        || original.DefaultVisaPeriodId != current.DefaultVisaPeriodId
        || original.RequireBorderZone != current.RequireBorderZone
        || !string.Equals(original.DefaultBorderZoneLocation, current.DefaultBorderZoneLocation, StringComparison.Ordinal)
        || original.RequireMigrationService != current.RequireMigrationService
        || original.DefaultMigrationServiceId != current.DefaultMigrationServiceId
        || original.RequireStartDate != current.RequireStartDate
        || original.RequireEndDate != current.RequireEndDate
        || original.RequireFromRegion != current.RequireFromRegion
        || original.DefaultFromRegionId != current.DefaultFromRegionId
        || original.RequireFromCity != current.RequireFromCity
        || original.DefaultFromCityId != current.DefaultFromCityId
        || original.RequireToRegion != current.RequireToRegion
        || original.DefaultToRegionId != current.DefaultToRegionId
        || original.RequireToCity != current.RequireToCity
        || original.DefaultToCityId != current.DefaultToCityId
#pragma warning disable CS0618
        || original.RequireRegion != current.RequireRegion
        || original.DefaultRegionId != current.DefaultRegionId
        || original.RequireCity != current.RequireCity
        || original.DefaultCityId != current.DefaultCityId
        || original.RequireRegionCity != current.RequireRegionCity
#pragma warning restore CS0618
        || original.RequireBusinessTripAddress != current.RequireBusinessTripAddress
#pragma warning disable CS0618
        || original.RequireInvitationAddress != current.RequireInvitationAddress
        || original.RequireInvitationPlace != current.RequireInvitationPlace
#pragma warning restore CS0618
        || original.RequireAddress1 != current.RequireAddress1
        || original.RequireAddress2 != current.RequireAddress2
        || original.SyncPersonSavedDetails != current.SyncPersonSavedDetails
        || original.DefaultBusinessTripAddressType != current.DefaultBusinessTripAddressType
        || original.DefaultBusinessTripLodgingId != current.DefaultBusinessTripLodgingId
        || original.DefaultBusinessTripHotelId != current.DefaultBusinessTripHotelId
        || original.DefaultBusinessTripHospitalId != current.DefaultBusinessTripHospitalId
        || original.DefaultBusinessTripOtherSiteId != current.DefaultBusinessTripOtherSiteId
        || !string.Equals(original.DefaultBusinessTripPrivateHouseAddress, current.DefaultBusinessTripPrivateHouseAddress, StringComparison.Ordinal)
#pragma warning disable CS0618
        || original.DefaultBusinessTripAddressId != current.DefaultBusinessTripAddressId
#pragma warning restore CS0618
        || original.RequirePurpose != current.RequirePurpose
        || !string.Equals(original.DefaultPurpose, current.DefaultPurpose, StringComparison.Ordinal)
        || original.RequireProject != current.RequireProject
        || original.DefaultProjectContractId != current.DefaultProjectContractId
        || original.RequireDepartment != current.RequireDepartment
        || original.DefaultDepartmentId != current.DefaultDepartmentId
        || original.RequireUrgency != current.RequireUrgency
        || original.DefaultUrgencyId != current.DefaultUrgencyId
        || original.RequireWorkPermitLocation != current.RequireWorkPermitLocation
        || !string.Equals(original.DefaultWorkPermitLocation, current.DefaultWorkPermitLocation, StringComparison.Ordinal)
        || original.RequireProcessNumber != current.RequireProcessNumber
        || original.RequireEntryDate != current.RequireEntryDate
        || original.RequireEntryCheckPoint != current.RequireEntryCheckPoint
        || original.DefaultEntryCheckPointId != current.DefaultEntryCheckPointId
        || original.RequireTargetApplicationProfileInstance != current.RequireTargetApplicationProfileInstance
        || original.RequireSubmitToOrganization != current.RequireSubmitToOrganization
        || original.RequireContractorMinistry != current.RequireContractorMinistry
        || original.DefaultAuthorizedSignatoryId != current.DefaultAuthorizedSignatoryId
        || original.DefaultVisaRepresentativeId != current.DefaultVisaRepresentativeId
        || original.MinistrySlaDays != current.MinistrySlaDays
        || original.MigrationSlaDays != current.MigrationSlaDays
        || original.ExpectedTemplateCount != current.ExpectedTemplateCount
        || original.RequirePersonPassport != current.RequirePersonPassport
        || original.RequirePersonEducation != current.RequirePersonEducation
        || original.RequirePersonPosition != current.RequirePersonPosition
#pragma warning disable CS0618
        || original.RequirePersonAddressOfResidence != current.RequirePersonAddressOfResidence
#pragma warning restore CS0618
        || original.RequirePersonVisa != current.RequirePersonVisa
        || original.RequirePersonInvitationItem != current.RequirePersonInvitationItem
        || original.RequirePersonWorkPermitItem != current.RequirePersonWorkPermitItem
        || original.RequirePersonBorderZoneItem != current.RequirePersonBorderZoneItem
        || original.RequirePersonSalary != current.RequirePersonSalary
        || original.RequirePersonMedical != current.RequirePersonMedical
        || original.RequirePersonRejectionItem != current.RequirePersonRejectionItem
        || original.RequirePersonTravelHistory != current.RequirePersonTravelHistory
        || original.PersonPassportLastCount != current.PersonPassportLastCount
        || original.PersonVisaLastCount != current.PersonVisaLastCount
        || original.PersonInvitationItemLastCount != current.PersonInvitationItemLastCount
        || original.PersonWorkPermitItemLastCount != current.PersonWorkPermitItemLastCount
        || original.PersonBorderZoneItemLastCount != current.PersonBorderZoneItemLastCount
#pragma warning disable CS0618
        || original.PersonAddressOfResidenceMaxCount != current.PersonAddressOfResidenceMaxCount
#pragma warning restore CS0618
        || !string.Equals(original.ProgressStepVisibility, current.ProgressStepVisibility, StringComparison.Ordinal)
        || !string.Equals(original.ApplicabilityCriteria, current.ApplicabilityCriteria, StringComparison.Ordinal);

    private sealed class UnlockBypassScope : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            if (UnlockBypassDepth.Value > 0)
                UnlockBypassDepth.Value--;
        }
    }
}
