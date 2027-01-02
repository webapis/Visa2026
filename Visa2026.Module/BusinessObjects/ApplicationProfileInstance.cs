using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using DevExpress.ExpressApp.ConditionalAppearance;
using DevExpress.Persistent.Base;
using System.Linq;
using Visa2026.Module.Editors;
using Visa2026.Module.Localization;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Services.ApplicationWorkspace;
using Visa2026.Module.Services.MigrationImport;
using Visa2026.Module.Services.WordReports;
using DevExpress.ExpressApp.DC;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.Validation;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp;
using Visa2026.Module.Documentation;

namespace Visa2026.Module.BusinessObjects
{
    [UserDocumentation("applications/overview", Category = "ApplicationProfileInstances")]
    [Table("ApplicationProfileInstances")]
    [DefaultClassOptions]
    [NavigationItem(false)]
    [XafDisplayName("Application Profile instance")]
    [DefaultProperty(nameof(DisplayCaption))]
    [RuleCriteria(
        "Application_ProfileOrTypeRequired",
        DefaultContexts.Save,
        "ApplicationProfile is not null Or ApplicationType is not null",
        CustomMessageTemplate = "Application Profile is required.")]
    [Appearance(
        "ApplicationReadOnlyAfterOfficePreparation",
        AppearanceItemType = "ViewItem",
        TargetItems = ApplicationProfileInstanceProgressProfileResolver.LockedApplicationHeaderTargetItems,
        Criteria = "IsLockedAfterOfficePreparation",
        Enabled = false,
        Context = "DetailView")]
    [Appearance(
        "ApplicationReadOnlyWhenWorkflowTerminal",
        AppearanceItemType = "ViewItem",
        TargetItems = ApplicationProfileInstanceProgressProfileResolver.TerminalLockedApplicationDetailTargetItems,
        Criteria = "IsWorkflowTerminal",
        Enabled = false,
        Context = "DetailView")]
//    [RuleUniqueValue("UniqueAppNumberPerPrefix", DefaultContexts.Save, "AppNumberPrefix;ApplicationNumber;Year", CustomMessageTemplate = "An application with this prefix, number, and year already exists.")]
    public partial class ApplicationProfileInstance : BaseObject, IBoListRowState
    {
        private const string DefaultBorderZoneLocationNameTm = "Ýok";

        private const string BorderZoneLocationVisibleCriteria = "!CfgShowBorderZoneLocation";

        private const string AppInvApplicationTypeName = "App_Inv";
        private const string AppInvAndWpApplicationTypeName = "App_Inv_And_WP";
        private const string AppInvAccordingToWpApplicationTypeName = "App_Inv_According_to_WP";
        private const string AppVisaAndWpExtApplicationTypeName = "App_Visa_and_WP_Ext";
        private const string AppVisaExtAccordingToWpApplicationTypeName = "App_Visa_Ext_According_to_WP";
        private const string AppInvFmApplicationTypeName = "App_Inv_FM";
        private const string AppVisaExtFmApplicationTypeName = "App_Visa_Ext_FM";
        private const string AppVisaForNewBornFmApplicationTypeName = "App_Visa_For_New_Born_FM";
        private const string AppVisaExtApplicationTypeName = "App_Visa_Ext";
        private const string AppExitVisaApplicationTypeName = "App_Exit_Visa";
        private const string AppServicePassportApplicationTypeName = "App_Sevice_Passport";
        /// <summary>Default visa period for <see cref="AppInvApplicationTypeName"/> (see visa-period.json <c>Month1</c>).</summary>
        private const string AppInvDefaultVisaPeriodLocalizationKey = "Month1";
        /// <summary>Default visa type for <see cref="AppInvApplicationTypeName"/> (see visa-type.json <c>BS1</c>).</summary>
        private const string AppInvDefaultVisaTypeLocalizationKey = "BS1";
        /// <summary>Default visa category for <see cref="AppInvApplicationTypeName"/> (see visa-category.json <c>Double</c> / Iki gezeklik).</summary>
        private const string AppInvDefaultVisaCategoryLocalizationKey = "Double";
        /// <summary>Default visa period for <see cref="AppInvAndWpApplicationTypeName"/> (see visa-period.json <c>Month6</c>).</summary>
        private const string AppInvAndWpDefaultVisaPeriodLocalizationKey = "Month6";
        /// <summary>Default visa category for <see cref="AppInvAndWpApplicationTypeName"/> (see visa-category.json <c>Multiple</c> / köp gezeklik).</summary>
        private const string AppInvAndWpDefaultVisaCategoryLocalizationKey = "Multiple";
        /// <summary>Default visa type for WP-linked application types (see visa-type.json <c>WP</c> / WP-Işçi Wiza).</summary>
        private const string WpDefaultVisaTypeLocalizationKey = "WP";
        /// <summary>Default visa type for family-member invitation / extension types (see visa-type.json <c>FM</c>).</summary>
        private const string FmDefaultVisaTypeLocalizationKey = "FM";
        /// <summary>Default visa type for exit visa (see visa-type.json <c>EX</c> / EX-Çykyş).</summary>
        private const string ExDefaultVisaTypeLocalizationKey = "EX";
        /// <summary>Default visa type for service-passport invitation (see visa-type.json <c>OF</c>).</summary>
        private const string OfDefaultVisaTypeLocalizationKey = "OF";

        /// <summary>Registration and business-trip application types target a migration-service office.</summary>
        private const string MigrationServiceVisibleCriteria = "!CfgShowMigrationService";

        public ApplicationProfileInstance()
        {
            People = new ObservableCollection<Person>();
            Passports = new ObservableCollection<Passport>();
            Visas = new ObservableCollection<Visa>();
            Educations = new ObservableCollection<Education>();
            AddressesOfResidence = new ObservableCollection<AddressOfResidence>();
            PositionHistories = new ObservableCollection<EmployeePositionHistory>();
            Salaries = new ObservableCollection<EmployeeSalary>();
            MedicalRecords = new ObservableCollection<MedicalRecord>();
            WorkDuties = new ObservableCollection<WorkDuty>();
            InvitationItems = new ObservableCollection<InvitationItem>();
            WorkPermitItems = new ObservableCollection<WorkPermitItem>();
            BorderZoneItems = new ObservableCollection<BorderZoneItem>();
            TravelHistories = new ObservableCollection<TravelHistory>();
            PersonResolvedLinks = new ObservableCollection<ApplicationProfileInstancePersonResolvedLink>();
            PersonRequestedLocations = new ObservableCollection<ApplicationProfileInstancePersonRequestedLocation>();
            PersonAddress2Notes = new ObservableCollection<ApplicationProfileInstancePersonAddress2Note>();
            Invitations = new ObservableCollection<Invitation>();
            Rejections = new ObservableCollection<Rejection>();
            IssuedVisas = new ObservableCollection<Visa>();
            WorkPermits = new ObservableCollection<WorkPermit>();
            BorderZones = new ObservableCollection<BorderZone>();
            WorkPermitLocationGrants = new ObservableCollection<WorkPermitLocationGrant>();
            ProgressHistory = new ObservableCollection<ApplicationProfileInstanceProgress>();
            ApprovalLegSnapshots = new ObservableCollection<ApplicationProfileInstanceApprovalLegSnapshot>();
            Exclusions = new ObservableCollection<ApplicationProfileInstanceExclusion>();
        }

        [XafDisplayName("Manual Entry")]
        [ToolTip("Enable to manually set the application number for historical records that existed before this system was deployed.")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        public virtual bool IsManualEntry { get; set; }

        /// <summary>
        /// Officer watch flag. The case-header switch turns it on or off at any progress step.
        /// The last instance-list tab lists these cases without filtering by progress color.
        /// </summary>
        [XafDisplayName("Special follow-up")]
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual bool IsSpecialFollowUp { get; set; }

        /// <summary>
        /// When true, <see cref="ApplicationProfileInstanceProgressInitializer"/> does not seed the first progress row.
        /// Used by VISA2014 OData import — synthetic <see cref="ApplicationProfileInstanceProgress"/> is imported separately.
        /// </summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual bool SuppressInitialProgress { get; set; }

        [MaxLength(50)]
        [VisibleInListView(false)]
        [Appearance("ApplicationNumberReadOnly", Context = "DetailView", Criteria = "!IsManualEntry", Enabled = false)]
        public virtual string ApplicationNumber { get; set; }

        [VisibleInListView(false)]
        [Appearance("AppNumberPrefixReadOnly", Context = "DetailView", Criteria = "!IsManualEntry", Enabled = false)]
        public virtual string AppNumberPrefix { get; set; }

        [MaxLength(100)]
        [Appearance("FullApplicationNumberReadOnly", Context = "DetailView", Criteria = "!IsManualEntry", Enabled = false)]
        public virtual string FullApplicationNumber { get; set; }

        /// <summary>
        /// Denormalized migration-service process number from <c>PROCESS_STARTED</c>
        /// (see <see cref="ApplicationProcessNumberHelper"/>). Editable after Submitted without revert.
        /// </summary>
        [XafDisplayName("Process number")]
        [MaxLength(100)]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        public virtual string? ProcessNumber { get; set; }

        /// <summary>
        /// Set by Start process (merge/ready). Distinguishes staged office prep from an in-process
        /// case that has not yet received a migration-service process number.
        /// </summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual bool HasLeftStagedQueue { get; set; }

        /// <summary>
        /// Lookup / object caption: application number, plus process number when present
        /// (e.g. <c>12/-7010 · AS538188</c>).
        /// </summary>
        [XafDisplayName("Application Profile instance")]
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public string DisplayCaption => ApplicationProcessNumberHelper.FormatDisplayCaption(this);

        [ModelDefault("AllowEdit", "False")]
        public virtual int Year { get; set; }

        /// <summary>Stored calendar month (1–12). Hidden on ListViews — officers see <see cref="MonthName"/>.</summary>
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual int Month { get; set; }

        /// <summary>Localized month label for ListViews (avoids confusion with <see cref="TotalPersonCount"/>).</summary>
        [XafDisplayName("Month")]
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [VisibleInLookupListView(false)]
        public string MonthName => FormatMonthName(Month);

        private DateTime applicationDate;
        [RuleRequiredField]
        [Appearance("ApplicationDateReadOnly", Context = "DetailView", Criteria = "!IsManualEntry", Enabled = false)]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("EditMask", "dd.MM.yyyy")]
        public virtual DateTime ApplicationDate
        {
            get => applicationDate;
            set
            {
                if (applicationDate != value)
                    applicationDate = value;
            }
        }

        /// <summary>Flattened for Word / user-report placeholders (see docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md).</summary>
        [XafDisplayName("ApplicationProfileInstance Date (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string ApplicationDateText => ApplicationDate.ToString("dd.MM.yyyy");

        [XafDisplayName("Person count")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [NotMapped]
        public int TotalPersonCount => listViewTotalPersonCount ?? ApplicationRosterHelper.GetRosterPersonCountInMemory(this);

        private string applicationTypeQuickCode;

        [XafDisplayName("ApplicationProfileInstance Type Code")]
        [ToolTip("Enter a 3-digit ministry code (e.g. 101 invitation, 104 change invitation, 401 work permit extension). Use … beside this field for the full list.")]
        [EditorAlias(Editors.ApplicationTypeQuickCodeEditorAliases.QuickCode)]
        [NotMapped]
        [ImmediatePostData]
        [VisibleInListView(false)]
        [MaxLength(3)]
        public virtual string ApplicationTypeQuickCode
        {
            get => applicationTypeQuickCode;
            set
            {
                if (string.Equals(applicationTypeQuickCode, value, StringComparison.Ordinal))
                    return;

                applicationTypeQuickCode = value;
                ApplicationTypeQuickCodeChanged?.Invoke(value);
            }
        }

        /// <summary>Wired by <c>ApplicationTypeSelectionController</c> on Blazor postback for <see cref="ApplicationTypeQuickCode"/>.</summary>
        [Browsable(false)]
        [NotMapped]
        public Action<string?>? ApplicationTypeQuickCodeChanged { get; set; }

        /// <summary>
        /// Progress route from the create list (Via vs Direct). Persisted so dual-list profiles
        /// (Seretmezlik) keep ministry vs migration timelines and ListView filters after reload.
        /// </summary>
        [Browsable(false)]
        public virtual ApplicationProfileInstanceProgressRouteKind? CreationProgressRoute { get; set; }

        /// <summary>Filtered by <see cref="ApplicationProfileInstanceProgressRouteHelper"/> for nested <see cref="ApplicationProfileInstanceProgress"/> entry.</summary>
        [Browsable(false)]
        [NotMapped]
        public IList<ApplicationState> AvailableProgressStates => LoadAvailableProgressStates();

        /// <summary>Filtered by <see cref="ApplicationProfileInstanceProgressRouteHelper"/> for nested <see cref="ApplicationProfileInstanceProgress"/> entry.</summary>
        [Browsable(false)]
        [NotMapped]
        public IList<ApplicationLocation> AvailableProgressLocations => LoadAvailableProgressLocations();

        private ApplicationListViewDisplayState? listViewDisplayState;
        private string? listRowCssClass;
        private int? listViewTotalPersonCount;
        private IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip>? listViewResultCoverageChips;
        private VisaIssueWindowCalculator.Badge? listViewVisaIssueWindow;
        private IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step>? listViewProgressSteps;
        private IReadOnlyList<ApplicationListLinkedPeople.Row>? listViewLinkedPeople;
        private int? listViewCompletionPercentage;
        private bool? listViewHasApplicationResultRejection;
        private ApplicationProfileInstanceTemplateCompleteness.Result? listViewTemplateCompleteness;

        /// <summary>Clears cached ListView computed fields (progress display, SLA, row color).</summary>
        public void InvalidateListViewDisplayCache()
        {
            listViewDisplayState = null;
            listRowCssClass = null;
            listViewCompletionPercentage = null;
        }

        public void SetListViewTotalPersonCount(int count) => listViewTotalPersonCount = count;

        public void SetListViewResultCoverage(
            IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip> chips) =>
            listViewResultCoverageChips = chips;

        public void SetListViewVisaIssueWindow(VisaIssueWindowCalculator.Badge? badge) =>
            listViewVisaIssueWindow = badge;

        public void SetListViewProgressSteps(
            IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step> steps) =>
            listViewProgressSteps = steps;

        public void SetListViewLinkedPeople(IReadOnlyList<ApplicationListLinkedPeople.Row> people) =>
            listViewLinkedPeople = people;

        public void SetListViewCompletionPercentage(int percent) =>
            listViewCompletionPercentage = Math.Clamp(percent, 0, 100);

        /// <summary>
        /// ListView stamp: Application Result has ≥1 <see cref="Rejection"/> header
        /// (Garşylyk berildi color tab). Null until stamped by preload / color-tab cache.
        /// </summary>
        public void SetListViewHasApplicationResultRejection(bool value) =>
            listViewHasApplicationResultRejection = value;

        public void SetListViewTemplateCompleteness(
            ApplicationProfileInstanceTemplateCompleteness.Result result) =>
            listViewTemplateCompleteness = result;

        /// <summary>Preloaded Result-tab people coverage for ListView chips. Empty until preload.</summary>
        [Browsable(false)]
        [NotMapped]
        public IReadOnlyList<ApplicationWorkspaceIssuedResultListCoverage.Chip> ListViewResultCoverageChips =>
            listViewResultCoverageChips ?? Array.Empty<ApplicationWorkspaceIssuedResultListCoverage.Chip>();

        /// <summary>Null until ListView stamps whether Application Result has a Rejection.</summary>
        [Browsable(false)]
        [NotMapped]
        public bool? ListViewHasApplicationResultRejection => listViewHasApplicationResultRejection;

        /// <summary>Visa-issue day counter for the list. Null until preload, or when this profile has no window.</summary>
        [Browsable(false)]
        [NotMapped]
        public VisaIssueWindowCalculator.Badge? ListViewVisaIssueWindow => listViewVisaIssueWindow;

        /// <summary>Same people coverage as Ýüztutmanyň netijesi (Netije syny). Display-only.</summary>
        [XafDisplayName("Application result")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string ResultCoverageDisplay =>
            ApplicationWorkspaceIssuedResultListCoverage.FormatDisplay(listViewResultCoverageChips);

        /// <summary>Preloaded workspace stepper for ListView. Empty until preload.</summary>
        [Browsable(false)]
        [NotMapped]
        public IReadOnlyList<ApplicationWorkspaceListProgressSteps.Step> ListViewProgressSteps =>
            listViewProgressSteps ?? Array.Empty<ApplicationWorkspaceListProgressSteps.Step>();

        /// <summary>Preloaded people and per-person result marks for the list column.</summary>
        [Browsable(false)]
        [NotMapped]
        public IReadOnlyList<ApplicationListLinkedPeople.Row> ListViewLinkedPeople =>
            listViewLinkedPeople ?? Array.Empty<ApplicationListLinkedPeople.Row>();

        /// <summary>Compact workspace progress path. Display-only.</summary>
        [XafDisplayName("Application progress")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string ProgressStepsDisplay =>
            ApplicationWorkspaceListProgressSteps.FormatDisplay(listViewProgressSteps);

        /// <summary>Created / expected templates for this case. Display-only.</summary>
        [XafDisplayName("Templates")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string TemplateCompletenessDisplay =>
            ListViewTemplateCompleteness.Display;

        /// <summary>Seretmezlik target case application type. Template visibility uses this type.</summary>
        [XafDisplayName("Target application type")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string TargetApplicationTypeDisplay =>
            ApplicationProfileInstanceTemplateVisibilityDisplay.TargetApplicationType(this);

        /// <summary>Gurama iber destination used when a Seretmezlik template was saved.</summary>
        [XafDisplayName("Gurama iber")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string TemplateVisibilityGuramaDisplay =>
            ApplicationProfileInstanceTemplateVisibilityDisplay.Gurama(this);

        /// <summary>Seretmezlik contractor ministry, shown only when that value decides template visibility.</summary>
        [XafDisplayName("Contractor Ministry")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string TemplateVisibilityContractorMinistryDisplay =>
            ApplicationProfileInstanceTemplateVisibilityDisplay.ContractorMinistry(this);

        /// <summary>Via-ministry project, shown only when that value decides template visibility.</summary>
        [XafDisplayName("Project contract")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string TemplateVisibilityProjectDisplay =>
            ApplicationProfileInstanceTemplateVisibilityDisplay.ProjectContract(this);

        /// <summary>Via-ministry department, shown only when that value decides template visibility.</summary>
        [XafDisplayName("Department")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string TemplateVisibilityDepartmentDisplay =>
            ApplicationProfileInstanceTemplateVisibilityDisplay.Department(this);

        /// <summary>Direct-migration service, shown only when that value decides template visibility.</summary>
        [XafDisplayName("Migration service")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string TemplateVisibilityMigrationServiceDisplay =>
            ApplicationProfileInstanceTemplateVisibilityDisplay.MigrationService(this);

        /// <summary>Preloaded template completeness for the list pill. Null until preload.</summary>
        [Browsable(false)]
        [NotMapped]
        public ApplicationProfileInstanceTemplateCompleteness.Result ListViewTemplateCompleteness =>
            listViewTemplateCompleteness
            ?? ApplicationProfileInstanceTemplateCompleteness.Evaluate(
                this,
                ApplicationProfile?.NestedTemplates?.ToList());

        /// <summary>
        /// People on this application, stacked in the list. Each person's result
        /// marks are drawn by the list cell; this text is the fallback and the
        /// value shown in exports.
        /// </summary>
        [XafDisplayName("People")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public string LinkedPeopleDisplay =>
            listViewLinkedPeople is { Count: > 0 }
                ? string.Join(", ", listViewLinkedPeople.Select(row => row.Name))
                : string.Empty;

        /// <summary>
        /// Process completion 0-100. A direct hand-in with no issued result is the whole score.
        /// Other routes use the real steps (max 40), counting the migration step once the
        /// CO / AS number is received, then issued-document coverage up to 60.
        /// Display-only; filled by preload.
        /// </summary>
        [XafDisplayName("Completion percentage")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [VisibleInLookupListView(false)]
        [NotMapped]
        public int CompletionPercentage =>
            listViewCompletionPercentage
            ?? ApplicationProfileInstanceCompletionPercentage.Calculate(this);

        /// <summary>Precomputes ListView display fields after related collections are preloaded.</summary>
        public void WarmListViewDisplayCache()
        {
            // Always recompute: the grid may have evaluated NotMapped SLA fields before
            // ApplicationListViewPreloadController included ApplicationProfile / LatestProgress.
            var state = ApplicationListViewDisplayState.Resolve(this);
            listViewDisplayState = state;
            listRowCssClass = state.ListRowCssClass;
            ApplicationProfileInstanceCompletionPercentage.ApplyTo(this);
        }

        private ApplicationListViewDisplayState ListViewDisplay =>
            listViewDisplayState ??= ApplicationListViewDisplayState.Resolve(this);

        /// <summary>
        /// Row background key for ApplicationProfileInstance ListViews (SLA warning/overdue overrides primary progress state).
        /// </summary>
        [Browsable(false)]
        [NotMapped]
        public string ListRowAppearanceStateCode => ListViewDisplay.ListRowAppearanceStateCode;

        /// <summary>Precomputed row CSS classes for ApplicationProfileInstance ListView virtual scroll (see <see cref="ApplicationProfileInstanceProgressRowAppearanceController"/>).</summary>
        [Browsable(false)]
        [NotMapped]
        public string ListRowCssClass => listRowCssClass ?? ListViewDisplay.ListRowCssClass;
        /// <summary>
        /// Painted progress color-tab key for ListView filtering
        /// (<see cref="ApplicationProfileInstanceProgressColorTab"/>).
        /// </summary>
        [Browsable(false)]
        [NotMapped]
        public string ProgressColorTabKey =>
            ApplicationProfileInstanceProgressColorTab.ResolveBucketKey(this);

        /// <summary>
        /// Localized progress color-tab label (Ofisde, Resmileşdirildi, …) for Ähli ListView sort.
        /// Visibility is toggled on the progress color-tab strip — only when Ähli is selected.
        /// </summary>
        [XafDisplayName("State")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [Browsable(false)]
        [NotMapped]
        public string ProgressColorTabDisplay =>
            ApplicationProfileInstanceProgressColorTab.GetLabel(ProgressColorTabKey);
        /// <summary>
        /// ListView sort key for State — color-tab strip order (not label alphabet).
        /// Bound as the State column FieldName; cell template shows <see cref="ProgressColorTabDisplay"/>.
        /// </summary>
        [XafDisplayName("State")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInListView(true)]
        [NotMapped]
        public int ProgressColorTabSortOrder =>
            ApplicationProfileInstanceProgressColorTab.GetSortOrder(ProgressColorTabKey);


        /// <summary>
        /// ListView sort key for the Application progress column — same 0-100 scale as CompletionPercentage.
        /// Bound by the progress stepper column (display stays the stepper template).
        /// </summary>
        [Browsable(false)]
        [NotMapped]
        public int ProgressListSortKey => CompletionPercentage;

        /// <summary>
        /// Latest <see cref="ApplicationProfileInstanceProgress"/> state/location code for ListView row color (<see cref="IBoListRowState"/>).
        /// </summary>
        [Browsable(false)]
        [NotMapped]
        public string PrimaryStateCode =>
            !string.IsNullOrEmpty(LatestPrimaryStateCode)
                ? LatestPrimaryStateCode
                : ListViewDisplay.PrimaryStateCode;

        /// <summary>
        /// Latest progress state and location (localized) for ListView — <see cref="ApplicationProfileInstanceProgressPrimaryStateCodeResolver.ResolveDisplayName"/>.
        /// </summary>
        [XafDisplayName("Current status")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public string CurrentState =>
            ApplicationProfileLocalization.ProgressStepLabel(ListViewDisplay.CurrentState);

        /// <summary>Localized state from the latest <see cref="ApplicationProfileInstanceProgress"/> row.</summary>
        [XafDisplayName("Latest progress state")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [NotMapped]
        public string LatestProgressState =>
            ApplicationProfileLocalization.ProgressStepLabel(
                !string.IsNullOrWhiteSpace(LatestProgressDisplay)
                    ? LatestProgressDisplay!
                    : ListViewDisplay.CurrentState);

        /// <summary>Date from the latest <see cref="ApplicationProfileInstanceProgress"/> row.</summary>
        [XafDisplayName("Latest progress date")]
        [ModelDefault("AllowEdit", "False")]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [VisibleInDetailView(false)]
        [VisibleInListView(true)]
        [NotMapped]
        public DateTime? LatestProgressDate => ListViewDisplay.LatestProgressDate;

        /// <summary>Latest progress is <c>PROCESS_ISSUED</c>.</summary>
        [Browsable(false)]
        [NotMapped]
        public bool IsIssued =>
            string.Equals(ListViewDisplay.PrimaryStateCode, ApplicationProfileInstanceProgressStateCodes.ProcessIssued, StringComparison.OrdinalIgnoreCase);

        /// <summary>Closed workflow: issued, rejected, or cancelled at migration service.</summary>
        [Browsable(false)]
        [NotMapped]
        public bool IsWorkflowTerminal => ApplicationProfileInstanceProgressProfileResolver.IsWorkflowTerminal(this);

        [XafDisplayName("Working days")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public int? WorkingDaysInCurrentStep => ListViewDisplay.WorkingDaysInCurrentStep;

        [XafDisplayName("Approval deadline")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public string ProgressSlaStatement => ListViewDisplay.ProgressSlaStatement;

        [Browsable(false)]
        [NotMapped]
        public string ProgressSlaAppearanceCode => ListViewDisplay.ProgressSlaAppearanceCode;

        [XafDisplayName("Migration working days")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public int? WorkingDaysInMigrationStep => ListViewDisplay.WorkingDaysInMigrationStep;

        [Appearance("ApprovalLegProfileVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowApprovalLegProfile", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [DataSourceProperty(nameof(AvailableApprovalLegProfiles))]
        public virtual ApprovalLegProfile ApprovalLegProfile { get; set; }

        [Browsable(false)]
        [NotMapped]
        public IList<ApprovalLegProfile> AvailableApprovalLegProfiles => LoadAvailableApprovalLegProfiles();

        [XafDisplayName("Migration deadline")]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public string MigrationSlaStatement => ListViewDisplay.MigrationSlaStatement;

        private ApplicationType applicationType;
        /// <summary>
        /// DEPRECATED — use <see cref="ApplicationProfile"/>. Retained for dual-read / import
        /// (see docs/DEPRECATED.md, docs/APPLICATION_PROFILE_PLAN.md).
        /// </summary>
        [ImmediatePostData]
        [DataSourceCriteria("!IsNullOrEmpty(SelectionCode)")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [Appearance("ApplicationTypeReadOnlyOnDetail", Enabled = false, Context = "DetailView")]
        [Appearance(
            "HideApplicationTypeWhenProfileSet",
            Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = "ApplicationProfile is not null",
            Context = "DetailView")]
        [XafDisplayName("ApplicationProfileInstance Type (Deprecated)")]
        [ToolTip("Deprecated. Prefer Application Profile. Retained for legacy rows and import until cutover.")]
        public virtual ApplicationType ApplicationType
        {
            get => applicationType;
            set
            {
                if (applicationType != value)
                {
                    applicationType = value;
                    ApplyDefaultsForApplicationType();
                }
            }
        }

        private ApplicationProfile? applicationProfile;
        /// <summary>
        /// Live Application Profile (configuration). Set only at ApplicationProfileInstance create; not switched later.
        /// Replaces deprecated <see cref="ApplicationType"/> after cutover.
        /// </summary>
        [ImmediatePostData]
        [DataSourceCriteria("IsActive")]
        [Appearance("ApplicationProfileReadOnlyOnDetail", Enabled = false, Context = "DetailView")]
        [ToolTip("Live configuration for this Application. Chosen at create (or Person/Dossier start); not switched later. Profile config applies live until lock state A.")]
        [XafDisplayName("Application Profile")]
        public virtual ApplicationProfile? ApplicationProfile
        {
            get => applicationProfile;
            set
            {
                if (applicationProfile != value)
                {
                    applicationProfile = value;
                    ApplyDefaultsForApplicationProfile();
                }
            }
        }

        private void ApplyDefaultsForApplicationProfile()
        {
            var os = ObjectSpaceHelper.Get(this);
            if (os == null || applicationProfile == null)
                return;

            if (applicationProfile.DefaultVisaType != null)
                VisaType = applicationProfile.DefaultVisaType;
            if (applicationProfile.DefaultVisaCategory != null)
                VisaCategory = applicationProfile.DefaultVisaCategory;
            if (applicationProfile.DefaultVisaPeriod != null)
                VisaPeriod = applicationProfile.DefaultVisaPeriod;
            if (applicationProfile.DefaultUrgency != null)
                Urgency = applicationProfile.DefaultUrgency;
            if (applicationProfile.DefaultProjectContract != null)
                ProjectContract = applicationProfile.DefaultProjectContract;
            if (applicationProfile.DefaultDepartment != null)
                Department = applicationProfile.DefaultDepartment;
            if (applicationProfile.DefaultMigrationService != null)
                MigrationService = applicationProfile.DefaultMigrationService;
            if (applicationProfile.DefaultEntryCheckPoint != null)
                EntryCheckPoint = applicationProfile.DefaultEntryCheckPoint;
#pragma warning disable CS0618
            if (applicationProfile.DefaultFromRegion != null)
                FromRegion = applicationProfile.DefaultFromRegion;
            if (applicationProfile.DefaultFromCity != null)
                FromCity = applicationProfile.DefaultFromCity;
            if (applicationProfile.DefaultToRegion != null)
                ToRegion = applicationProfile.DefaultToRegion;
            else if (applicationProfile.DefaultRegion != null)
                ToRegion = applicationProfile.DefaultRegion;
            if (applicationProfile.DefaultToCity != null)
                ToCity = applicationProfile.DefaultToCity;
            else if (applicationProfile.DefaultCity != null)
                ToCity = applicationProfile.DefaultCity;
            if (applicationProfile.DefaultRegion != null)
                Region = applicationProfile.DefaultRegion;
            if (applicationProfile.DefaultCity != null)
                City = applicationProfile.DefaultCity;
#pragma warning restore CS0618
            BusinessTripDestinationHelper.ApplyDefaultsFromProfile(this, applicationProfile);
            if (!string.IsNullOrWhiteSpace(applicationProfile.DefaultPurpose))
                Purpose = applicationProfile.DefaultPurpose.Trim();
            // Extension of visa and work permit fills border zone on the linked person, not the case.
            if (!ApplicationProfileConfigurationResolver.PersonFillsAddressAndRequestedLocations(applicationProfile)
                && (string.IsNullOrWhiteSpace(BorderZoneLocation)
                    || BorderZoneSelectionHelper.IsNoneValue(BorderZoneLocation)))
            {
                if (ApplicationProfileConfigurationResolver.EffectiveRequireBorderZone(applicationProfile))
                {
                    BorderZoneLocation = string.IsNullOrWhiteSpace(applicationProfile.DefaultBorderZoneLocation)
                        ? BorderZoneSelectionHelper.NoneValue
                        : applicationProfile.DefaultBorderZoneLocation;
                }
                else if (!string.IsNullOrWhiteSpace(applicationProfile.DefaultBorderZoneLocation))
                {
                    BorderZoneLocation = applicationProfile.DefaultBorderZoneLocation;
                }
            }
            // Do not clobber officer multi-select when profile defaults re-apply (e.g. draft rebuild).
            // Extension of visa and work permit fills this on the linked person, not the case.
            if (!ApplicationProfileConfigurationResolver.PersonFillsAddressAndRequestedLocations(applicationProfile)
                && string.IsNullOrWhiteSpace(MovementPermitLocation)
                && !string.IsNullOrWhiteSpace(applicationProfile.DefaultWorkPermitLocation))
                MovementPermitLocation = applicationProfile.DefaultWorkPermitLocation;

            OrganizationCatalogHelper.AssignDefaultsIfEmpty(this, os);
        }

        private void ApplyDefaultsForApplicationType()
        {
            if (ObjectSpaceHelper.Get(this) == null || applicationType == null)
                return;

            if (!TryGetDefaultVisaLookupKeys(
                    applicationType.Name,
                    out var visaPeriodKey,
                    out var visaCategoryKey,
                    out var visaTypeKey))
                return;

            if (applicationType.ShowVisaPeriod && visaPeriodKey != null)
            {
                var period = ObjectSpaceHelper.Get(this).GetObjectsQuery<VisaPeriod>()
                    .FirstOrDefault(vp => vp.LocalizationKey == visaPeriodKey);
                if (period != null)
                    VisaPeriod = period;
            }

            if (applicationType.ShowVisaType && visaTypeKey != null)
            {
                var visaType = ObjectSpaceHelper.Get(this).GetObjectsQuery<VisaType>()
                    .FirstOrDefault(vt => vt.LocalizationKey == visaTypeKey);
                if (visaType != null)
                    VisaType = visaType;
            }

            if (applicationType.ShowVisaCategory && visaCategoryKey != null)
            {
                var category = ObjectSpaceHelper.Get(this).GetObjectsQuery<VisaCategory>()
                    .FirstOrDefault(vc => vc.LocalizationKey == visaCategoryKey);
                if (category != null)
                    VisaCategory = category;
            }
        }

        private static bool TryGetDefaultVisaLookupKeys(
            string? applicationTypeName,
            out string? visaPeriodLocalizationKey,
            out string? visaCategoryLocalizationKey,
            out string? visaTypeLocalizationKey)
        {
            visaPeriodLocalizationKey = null;
            visaCategoryLocalizationKey = null;
            visaTypeLocalizationKey = null;

            if (string.Equals(applicationTypeName, AppInvApplicationTypeName, StringComparison.Ordinal))
            {
                visaPeriodLocalizationKey = AppInvDefaultVisaPeriodLocalizationKey;
                visaCategoryLocalizationKey = AppInvDefaultVisaCategoryLocalizationKey;
                visaTypeLocalizationKey = AppInvDefaultVisaTypeLocalizationKey;
                return true;
            }

            if (string.Equals(applicationTypeName, AppInvAndWpApplicationTypeName, StringComparison.Ordinal)
                || string.Equals(applicationTypeName, AppInvAccordingToWpApplicationTypeName, StringComparison.Ordinal)
                || string.Equals(applicationTypeName, AppVisaAndWpExtApplicationTypeName, StringComparison.Ordinal)
                || string.Equals(applicationTypeName, AppVisaExtAccordingToWpApplicationTypeName, StringComparison.Ordinal))
            {
                visaPeriodLocalizationKey = AppInvAndWpDefaultVisaPeriodLocalizationKey;
                visaCategoryLocalizationKey = AppInvAndWpDefaultVisaCategoryLocalizationKey;
                visaTypeLocalizationKey = WpDefaultVisaTypeLocalizationKey;
                return true;
            }

            if (string.Equals(applicationTypeName, AppInvFmApplicationTypeName, StringComparison.Ordinal)
                || string.Equals(applicationTypeName, AppVisaExtFmApplicationTypeName, StringComparison.Ordinal)
                || string.Equals(applicationTypeName, AppVisaForNewBornFmApplicationTypeName, StringComparison.Ordinal))
            {
                visaTypeLocalizationKey = FmDefaultVisaTypeLocalizationKey;
                return true;
            }

            if (string.Equals(applicationTypeName, AppVisaExtApplicationTypeName, StringComparison.Ordinal))
            {
                visaTypeLocalizationKey = WpDefaultVisaTypeLocalizationKey;
                return true;
            }

            if (string.Equals(applicationTypeName, AppExitVisaApplicationTypeName, StringComparison.Ordinal))
            {
                visaTypeLocalizationKey = ExDefaultVisaTypeLocalizationKey;
                return true;
            }

            if (string.Equals(applicationTypeName, AppServicePassportApplicationTypeName, StringComparison.Ordinal))
            {
                visaTypeLocalizationKey = OfDefaultVisaTypeLocalizationKey;
                return true;
            }

            return false;
        }

        [Appearance("VisaPeriodVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowVisaPeriod", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual VisaPeriod VisaPeriod { get; set; }

        [Appearance("VisaCategoryVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowVisaCategory", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual VisaCategory VisaCategory { get; set; }

        [Appearance("VisaTypeVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowVisaType", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual VisaType VisaType { get; set; }

        [Appearance("EntryCheckPointVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowEntryCheckPoint", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual CheckPoint? EntryCheckPoint { get; set; }

        /// <summary>
        /// Seretmezlik: issuance case whose roster people are stopped from further processing
        /// when linked on this instance. Immutable after any people are saved on this roster.
        /// </summary>
        [Appearance("TargetApplicationProfileInstanceVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowTargetApplicationProfileInstance", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Target application")]
        public virtual ApplicationProfileInstance? TargetApplicationProfileInstance { get; set; }

        [Browsable(false)]
        public virtual Guid? TargetApplicationProfileInstanceId { get; set; }

        /// <summary>
        /// Seretmezlik: ministry decision step on the source case whose result number
        /// and date the letter prints.
        /// </summary>
        [Appearance("TargetApplicationProfileInstanceProgressVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowTargetApplicationProfileInstance", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Application process")]
        public virtual ApplicationProfileInstanceProgress? TargetApplicationProfileInstanceProgress { get; set; }

        [Browsable(false)]
        public virtual Guid? TargetApplicationProfileInstanceProgressId { get; set; }

        /// <summary>Source ministry result number for a Seretmezlik letter. Short code <c>SRNUM</c>.</summary>
        [XafDisplayName("Source process number (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string TargetApplicationNumber =>
            ApplicationProfileInstanceSeretmezlikSourceProgress.ResultNumberText(
                ApplicationProfileInstanceSeretmezlikSourceProgress.Resolve(this, ObjectSpaceHelper.Get(this)));

        /// <summary>Source ministry result date for a Seretmezlik letter. Short code <c>SRDAT</c>.</summary>
        [XafDisplayName("Source process date (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string TargetApplicationDateText =>
            ApplicationProfileInstanceSeretmezlikSourceProgress.ResultDateText(
                ApplicationProfileInstanceSeretmezlikSourceProgress.Resolve(this, ObjectSpaceHelper.Get(this)));

        /// <summary>Source case visa period for a Seretmezlik letter. Short code <c>SRVPR</c>.</summary>
        [XafDisplayName("Source visa period (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string TargetVisaPeriod_NameTm => ResolveTargetApplication()?.VisaPeriod_NameTm ?? string.Empty;

        /// <summary>People on the source case, not the Seretmezlik roster. Short code <c>SRCNT</c>.</summary>
        [XafDisplayName("Source person count (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public int TargetPersonCount
        {
            get
            {
                var target = ResolveTargetApplication();
                if (target == null)
                    return 0;

                var inMemory = target.TotalPersonCount;
                if (inMemory > 0)
                    return inMemory;

                var objectSpace = ObjectSpaceHelper.Get(this) ?? ObjectSpaceHelper.Get(target);
                if (objectSpace != null && target.ID != Guid.Empty)
                    return ApplicationRosterHelper.GetRosterPersonCount(objectSpace, target.ID);

                return inMemory;
            }
        }

        private ApplicationProfileInstance? ResolveTargetApplication()
        {
            if (TargetApplicationProfileInstance != null)
                return TargetApplicationProfileInstance;

            if (TargetApplicationProfileInstanceId is not Guid id || id == Guid.Empty)
                return null;

            return ObjectSpaceHelper.Get(this)?.GetObjectByKey<ApplicationProfileInstance>(id);
        }

        /// <summary>
        /// Submit-to-organization destination (ministry). Mutually exclusive with
        /// <see cref="SubmitToMigrationService"/>.
        /// </summary>
        [Appearance("SubmitToApprovingMinistryVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowSubmitToOrganization", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Submit to ministry")]
        public virtual ApprovingMinistry? SubmitToApprovingMinistry { get; set; }

        [Browsable(false)]
        public virtual Guid? SubmitToApprovingMinistryId { get; set; }

        /// <summary>
        /// Submit-to-organization destination (migration service). Mutually exclusive with
        /// <see cref="SubmitToApprovingMinistry"/>.
        /// </summary>
        [Appearance("SubmitToMigrationServiceVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowSubmitToOrganization", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Submit to migration service")]
        public virtual MigrationService? SubmitToMigrationService { get; set; }

        [Browsable(false)]
        public virtual Guid? SubmitToMigrationServiceId { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public bool IsLockedAfterOfficePreparation =>
            ApplicationProfileInstanceProgressProfileResolver.IsApplicationLockedAfterOfficePreparation(
                this, ObjectSpaceHelper.Get(this));

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public bool IsProjectContractLocked =>
            ApplicationProfileConfigurationResolver.ShowProjectContract(this) && IsLockedAfterOfficePreparation;

        [Appearance("ProjectContractVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowProjectContract", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [DataSourceProperty(nameof(AvailableProjectContracts))]
        public virtual ProjectContract ProjectContract { get; set; }

        [Browsable(false)]
        [NotMapped]
        public IList<ProjectContract> AvailableProjectContracts => LoadAvailableProjectContracts();

        /// <summary>
        /// Department, Address 1, and Address 2 became required after existing cases were saved.
        /// Those rows stay false (column default) so an empty value does not block the case.
        /// Officer create sets true. Import leaves false.
        /// </summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual bool RequireLaterSummaryFields { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [NotMapped]
        public bool IsDepartmentLocked =>
            ApplicationProfileConfigurationResolver.ShowDepartment(this) && IsLockedAfterOfficePreparation;

        [Appearance("DepartmentVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowDepartment", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [DataSourceProperty(nameof(AvailableDepartments))]
        [XafDisplayName("Department")]
        public virtual Department? Department { get; set; }

        [Browsable(false)]
        [NotMapped]
        public IList<Department> AvailableDepartments => LoadAvailableDepartments();

        [Browsable(false)]
        [Aggregated]
        [InverseProperty(nameof(ApplicationProfileInstanceApprovalLegSnapshot.ApplicationProfileInstance))]
        public virtual IList<ApplicationProfileInstanceApprovalLegSnapshot> ApprovalLegSnapshots { get; set; }

        /// <summary>Seretmezlik letters (roster exclusions after submission); edited in the officer-shell tab.</summary>
        [Browsable(false)]
        [Aggregated]
        [InverseProperty(nameof(ApplicationProfileInstanceExclusion.ApplicationProfileInstance))]
        public virtual IList<ApplicationProfileInstanceExclusion> Exclusions { get; set; }

        /// <summary>Name of the profile approval-leg version copied at create (snapshot; not live).</summary>
        [MaxLength(200)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual string? ApprovalLegVersionName { get; set; }

        /// <summary>Id of the profile version chosen at create (audit only; timeline reads snapshots).</summary>
        [Browsable(false)]
        public virtual Guid? ApprovalLegVersionId { get; set; }

        [Appearance("UrgencyVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowUrgency", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual Urgency Urgency { get; set; }

        [Appearance("MigrationServiceVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = MigrationServiceVisibleCriteria, Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual MigrationService MigrationService { get; set; }

        [XafDisplayName("Migration Service Name (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string MigrationService_NameTm => MigrationService?.NameTm;

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual Guid? OrganizationCompanyId { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual CompanyProfile? OrganizationCompany { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual Guid? OrganizationSignatoryId { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual AuthorizedSignatory? OrganizationSignatory { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual Guid? OrganizationRepresentativeId { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual AuthorizedRepresentative? OrganizationRepresentative { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual bool LetterheadCopied { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadCompanyName { get; set; }

        [MaxLength(10)]
        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadCompanyCode { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadCompanyPhone { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadCompanyAddress { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadCompanyEmail { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadCompanyTaxInformation { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual DateTime? LetterheadCompanyRegistrationDate { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadSignatoryFullName { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadSignatoryPositionTitleTm { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadSignatoryPassportNumber { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadSignatoryPassportAuthority { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual DateTime? LetterheadSignatoryPassportIssueDate { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual DateTime? LetterheadSignatoryPassportExpirationDate { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadRepresentativeFullName { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadRepresentativePositionTitleTm { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadRepresentativePhone { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadRepresentativePassportNumber { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual string? LetterheadRepresentativePassportAuthority { get; set; }

        [Browsable(false), VisibleInDetailView(false), VisibleInListView(false)]
        public virtual DateTime? LetterheadRepresentativePassportIssueDate { get; set; }

        private ApplicationProfileInstanceOrganizationLetterhead Letterhead =>
            ApplicationProfileInstanceOrganizationLetterheadHelper.Resolve(this);

        [XafDisplayName("Company Code"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Company_Code => Letterhead.CompanyCode ?? string.Empty;

        [XafDisplayName("Company Name (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_Company_Name => Letterhead.CompanyName ?? string.Empty;

        [XafDisplayName("Company Address (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_Company_Address => Letterhead.CompanyAddress ?? string.Empty;

        [XafDisplayName("Company Phone (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_Company_PhoneNumber => Letterhead.CompanyPhone ?? string.Empty;

        [XafDisplayName("Company Email (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_Company_Email => Letterhead.CompanyEmail ?? string.Empty;

        /// <summary>Flattened for Word / user-report placeholders (see <c>docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md</c>).</summary>
        [XafDisplayName("Company Head Full Name (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_CompanyHead_FullName => Letterhead.SignatoryFullName ?? string.Empty;

        /// <summary>Flattened for Word / user-report placeholders.</summary>
        [XafDisplayName("Company Head Position (Tm, Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_CompanyHead_PositionTm => Letterhead.SignatoryPositionTitleTm ?? string.Empty;

        [XafDisplayName("Company Tax Information (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_Company_TaxInformation => Letterhead.CompanyTaxInformation ?? string.Empty;

        [XafDisplayName("Company Registration Date (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_Company_RegistrationDateText => Letterhead.CompanyRegistrationDateText;

        [XafDisplayName("Company registry, address and phone (one line)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Application_CompanyRegistryAddressLine => Letterhead.CompanyRegistryAddressLine;

        [XafDisplayName("Signatory Passport Number"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CompanyHead_PassportNumber => Letterhead.SignatoryPassportNumber ?? string.Empty;

        [XafDisplayName("Signatory Passport Authority"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CompanyHead_PassportAuthority => Letterhead.SignatoryPassportAuthority ?? string.Empty;

        [XafDisplayName("Signatory Passport Issue Date (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CompanyHead_PassportIssueDateText => Letterhead.SignatoryPassportIssueDateText;

        [XafDisplayName("Signatory Passport Expiration Date (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CompanyHead_PassportExpirationDateText => Letterhead.SignatoryPassportExpirationDateText;

        [XafDisplayName("Signatory Passport (one line)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CompanyHead_PassportLine => Letterhead.SignatoryPassportLine;

        [NotMapped, VisibleInDetailView(false), VisibleInListView(false)]
        public string CompanyHead_FullName => Application_CompanyHead_FullName;

        [NotMapped, VisibleInDetailView(false), VisibleInListView(false)]
        public string CompanyHead_PositionTm => Application_CompanyHead_PositionTm;

        [XafDisplayName("Representative Full Name"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_FullName => Letterhead.RepresentativeFullName ?? string.Empty;

        [XafDisplayName("Representative Position (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_PositionTm => Letterhead.RepresentativePositionTitleTm ?? string.Empty;

        [XafDisplayName("Representative Phone"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_Phone => Letterhead.RepresentativePhone ?? string.Empty;

        [XafDisplayName("Representative Passport Number"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_PassportNumber => Letterhead.RepresentativePassportNumber ?? string.Empty;

        [XafDisplayName("Representative Passport Authority"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_PassportAuthority => Letterhead.RepresentativePassportAuthority ?? string.Empty;

        [XafDisplayName("Representative Passport Issue Date (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_PassportIssueDateText => Letterhead.RepresentativePassportIssueDateText;

        [XafDisplayName("Representative Passport (one line)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_PassportLine => Letterhead.RepresentativePassportLine;

        [XafDisplayName("Representative passport, authority and phone (one line)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Representative_PassportPhoneLine => Letterhead.RepresentativePassportPhoneLine;

        [XafDisplayName("ApplicationProfileInstance Type Name (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string ApplicationType_Name => ApplicationType?.Name ?? string.Empty;

        [XafDisplayName("Urgency (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Urgency_NameTm => Urgency?.NameTm;

        [XafDisplayName("Visa Period (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string VisaPeriod_NameTm => VisaPeriod?.NameTm;

        [XafDisplayName("Visa Category (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string VisaCategory_NameTm => VisaCategory?.NameTm;

        [XafDisplayName("Project Contract Description"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string ProjectContract_Description => string.Empty;

        [XafDisplayName("Ministry Recipient Block"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string ProjectContract_Ministry_RecipientBlock => string.Empty;

        [XafDisplayName("Ministry Form of Address"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string ProjectContract_Ministry_FormOfAddress => string.Empty;

        [XafDisplayName("FM Relationship (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string FamilyMember_Relationship_NameTm =>
            JoinTurkmenList(
                ApplicationRosterHelper.GetRosterPeople(this)
                    .Select(p => p.Relationship)
                    .Where(r => r != null)
                    .Select(r => string.IsNullOrEmpty(r!.ReverseNameTm) ? r.NameTm : r.ReverseNameTm)
                    .Where(r => !string.IsNullOrEmpty(r))
                    .Distinct()
                    .Select(AddTurkmenGenitive)
                    .ToList());

        [XafDisplayName("Sponsoring Employee Full Name"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string SponsoringEmployee_FullName =>
            FirstSponsoringEmployee()?.FullName;

        [XafDisplayName("Sponsoring Employee Position (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string SponsoringEmployee_PositionTm =>
            PersonCurrentItems.GetCurrentPositionHistory(FirstSponsoringEmployee())?.Position?.NameTm;

        /// <summary>
        /// FM letter block: joined roster relationships (genitive) + one sponsor name-position.
        /// Example: <c>aýalynyň we çagasynyň (İzzet Taşdelen-İşe goýberiş…)</c>. Short code <c>FMSPH</c>.
        /// </summary>
        [XafDisplayName("FM Sponsor Phrase (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string FamilyMember_SponsorPhraseTm =>
            Services.UserReports.FamilyMemberSponsorPhrase.Format(
                FamilyMember_Relationship_NameTm,
                SponsoringEmployee_FullName,
                SponsoringEmployee_PositionTm);

        private Person? FirstSponsoringEmployee() =>
            ApplicationRosterHelper.GetRosterPeople(this)
                .Select(p => p.SponsoringEmployee)
                .FirstOrDefault(s => s != null);

        [Appearance("BusinessTripStartDateVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowBusinessTrips", Context = "DetailView")]
        [VisibleInListView(false)]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("EditMask", "dd.MM.yyyy")]
        public virtual DateTime? BusinessTripStartDate { get; set; }

        [Appearance("BusinessTripEndDateVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowBusinessTrips", Context = "DetailView")]
        [VisibleInListView(false)]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("EditMask", "dd.MM.yyyy")]
        public virtual DateTime? BusinessTripEndDate { get; set; }

        [Appearance("BusinessTripPurposeVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowBusinessTrips", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual BusinessTripPurpose BusinessTripPurpose { get; set; }

        [Appearance("MovementPermitLocationVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowMovementPermitLocation", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Requested work permit location")]
        [MaxLength(500)]
        [EditorAlias(CommaSeparatedMultiSelectEditorAliases.WorkPermittedLocation)]
        [CommaSeparatedMultiSelect(
            CatalogEntityType = typeof(WorkPermittedLocationName),
            NoneValue = "")]
        public virtual string MovementPermitLocation { get; set; }

        [Browsable(false)]
        [XafDisplayName("Work permit location (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        public string MovementPermitLocation_NameTm => MovementPermitLocation?.Trim() ?? string.Empty;

        [Appearance("BorderZoneLocationVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = "ApplicationType is null or !ApplicationType.ShowBorderZoneLocation", Context = "DetailView,ListView")]
        [VisibleInListView(false)]
        [MaxLength(500)]
        [RuleRequiredField(TargetCriteria = BorderZoneLocationVisibleCriteria)]
        [EditorAlias(CommaSeparatedMultiSelectEditorAliases.BorderZone)]
        [CommaSeparatedMultiSelect(
            CatalogEntityType = typeof(BorderZoneName),
            NoneValue = CommaSeparatedSelectionHelper.NoneValue)]
        public virtual string BorderZoneLocation { get; set; }

        [Browsable(false)]
        [XafDisplayName("Border Zone Location (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        public string BorderZoneLocation_NameTm =>
            BorderZoneSelectionHelper.IsNoneValue(BorderZoneLocation)
                ? DefaultBorderZoneLocationNameTm
                : BorderZoneLocation?.Trim() ?? DefaultBorderZoneLocationNameTm;

        [Appearance("FromRegionVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowFromRegion", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("From region")]
        public virtual Region? FromRegion { get; set; }

        [Appearance("FromCityVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowFromCity", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("From city")]
        public virtual City? FromCity { get; set; }

        [Appearance("ToRegionVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowToRegion", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("To region")]
        public virtual Region? ToRegion { get; set; }

        [Appearance("ToCityVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowToCity", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("To city")]
        public virtual City? ToCity { get; set; }

        /// <summary>Legacy destination region. Prefer <see cref="ToRegion"/>.</summary>
        [Browsable(false)]
        [Obsolete("Use ToRegion. Retained for dual-read of imported RegionId.")]
        [Appearance("RegionVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowRegion", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual Region? Region { get; set; }

        /// <summary>Legacy destination city. Prefer <see cref="ToCity"/>.</summary>
        [Browsable(false)]
        [Obsolete("Use ToCity. Retained for dual-read of imported CityId.")]
        [Appearance("CityVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowCity", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual City? City { get; set; }

        private const string BusinessTripLookupTypeCriteria =
            "BusinessTripAddressType = 'Lodging' Or BusinessTripAddressType = 'Hotel' Or BusinessTripAddressType = 'Hospital' Or BusinessTripAddressType = 'Other'";

        [Appearance("BusinessTripAddressTypeVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowBusinessTripAddress", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [XafDisplayName("Business trip address type")]
        public virtual ResidenceType? BusinessTripAddressType
        {
            get => businessTripAddressType;
            set
            {
                if (businessTripAddressType == value)
                    return;
                businessTripAddressType = value;
                BusinessTripDestinationHelper.ClearSitesExcept(this, value);
#pragma warning disable CS0618
                BusinessTripAddress = null;
#pragma warning restore CS0618
            }
        }
        private ResidenceType? businessTripAddressType;

        [Appearance("BusinessTripLodgingVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = "!CfgShowBusinessTripAddress Or BusinessTripAddressType != 'Lodging'", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [DataSourceCriteria("City = '@This.ToCity'")]
        [XafDisplayName("Business trip lodging")]
        public virtual Lodging? BusinessTripLodging { get; set; }

        [Appearance("BusinessTripHotelVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = "!CfgShowBusinessTripAddress Or BusinessTripAddressType != 'Hotel'", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [DataSourceCriteria("City = '@This.ToCity'")]
        [XafDisplayName("Business trip hotel")]
        public virtual Hotel? BusinessTripHotel { get; set; }

        [Appearance("BusinessTripHospitalVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = "!CfgShowBusinessTripAddress Or BusinessTripAddressType != 'Hospital'", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [DataSourceCriteria("City = '@This.ToCity'")]
        [XafDisplayName("Business trip hospital")]
        public virtual Hospital? BusinessTripHospital { get; set; }

        [Appearance("BusinessTripOtherSiteVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = "!CfgShowBusinessTripAddress Or BusinessTripAddressType != 'Other'", Context = "DetailView")]
        [VisibleInListView(false)]
        [ImmediatePostData]
        [DataSourceCriteria("City = '@This.ToCity'")]
        [XafDisplayName("Business trip other site")]
        public virtual OtherSite? BusinessTripOtherSite { get; set; }

        [Appearance("BusinessTripPrivateHouseAddressVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = "!CfgShowBusinessTripAddress Or BusinessTripAddressType != 'PrivateHouse'", Context = "DetailView")]
        [Appearance("BusinessTripPrivateHouseAddressHiddenWhenLookupType", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide,
            Criteria = BusinessTripLookupTypeCriteria, Context = "DetailView")]
        [VisibleInListView(false)]
        [MaxLength(255)]
        [XafDisplayName("Business trip address (private house)")]
        public virtual string? BusinessTripPrivateHouseAddress { get; set; }

        /// <summary>
        /// Legacy catalog FK. Prefer <see cref="BusinessTripAddressType"/> + Lodging/Hotel/Hospital/OtherSite.
        /// </summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [Obsolete("Use BusinessTripAddressType with Lodging/Hotel/Hospital/OtherSite (or private-house text).")]
        public virtual BusinessTripAddress? BusinessTripAddress { get; set; }

        [NotMapped]
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [XafDisplayName("Business trip address")]
        public string? BusinessTripAddressDisplay => BusinessTripDestinationHelper.FormatFullAddress(this);

        [Appearance("PurposeVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowPurpose", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Purpose")]
        [MaxLength(700)]
        public virtual string? Purpose { get; set; }

        /// <summary>Seretmezlik contractor ministry. Free text from the tenant saved list.</summary>
        [VisibleInListView(false)]
        [XafDisplayName("Contractor Ministry")]
        [MaxLength(200)]
        public virtual string? ContractorMinistry { get; set; }

        /// <summary>
        /// Optional override of the Şablonlar expected count for this case.
        /// Empty uses the profile Expected template count, then prompt slots.
        /// </summary>
        [VisibleInListView(false)]
        [XafDisplayName("Expected template count")]
        public virtual int? ExpectedTemplateCount { get; set; }

        #region Person Count

        private IEnumerable<ApplicationRosterMergeLine> RosterLinesForReports() =>
            ApplicationRosterHelper.GetMergeLineItems(this);

        [XafDisplayName("Total Person Count (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string TotalPersonCountText => NumberToTurkmenWords(TotalPersonCount);

        // Used by App_Cancel_Visa_and_WP and App_Cancel_Inv_WP reports
        [XafDisplayName("Cancel Person Count"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public int CancelPersonCount => RosterLinesForReports().Count();

        [XafDisplayName("Cancel Person Count (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CancelPersonCountText => NumberToTurkmenWords(CancelPersonCount);

        /// <summary>
        /// Visas requested for cancellation (CVCNT): distinct People &amp; links Visa pins.
        /// Falls back to CurrentVisa + NextVisa per merge line when links are not loaded.
        /// </summary>
        [XafDisplayName("Cancel Visa Count"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public int CancelVisaCount => ApplicationProfileInstanceCancelCounts.Visas(this);

        [XafDisplayName("Cancel Visa Count (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CancelVisaCountText => NumberToTurkmenWords(CancelVisaCount);

        /// <summary>
        /// Work permits requested for cancellation (CWCNT): distinct People &amp; links WP pins.
        /// Falls back to CurrentWorkPermitItem + PreviousWorkPermitItem per merge line.
        /// </summary>
        [XafDisplayName("Cancel WP Count"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public int CancelWPCount => ApplicationProfileInstanceCancelCounts.WorkPermits(this);

        [XafDisplayName("Cancel WP Count (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CancelWPCountText => NumberToTurkmenWords(CancelWPCount);

        /// <summary>
        /// Invitations requested for cancellation (CICNT): linked InvitationItem pins.
        /// Two people on one invitation header count as two when each has a linked item.
        /// </summary>
        [XafDisplayName("Cancel Inv Count"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public int CancelInvCount => ApplicationProfileInstanceCancelCounts.Invitations(this);

        [XafDisplayName("Cancel Inv Count (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string CancelInvCountText => NumberToTurkmenWords(CancelInvCount);

        /// <summary>
        /// The one invitation on a change-invitation case (Çakylygy üýtgetmek Ýüztutma).
        /// Several <see cref="InvitationItems"/> may be linked (people), but they share this header.
        /// Multiple distinct invitations per application are out of scope for now.
        /// </summary>
        private Invitation? ResolveLetterInvitation()
        {
            if (InvitationItems != null)
            {
                foreach (var item in InvitationItems)
                {
                    var invitation = item?.Invitation;
                    if (invitation != null && !string.IsNullOrWhiteSpace(invitation.InvitationNumber))
                        return invitation;
                }
            }

            foreach (var line in RosterLinesForReports())
            {
                var invitation = line.CurrentInvitationItem?.Invitation;
                if (invitation != null && !string.IsNullOrWhiteSpace(invitation.InvitationNumber))
                    return invitation;
            }

            if (Invitations == null)
                return null;

            foreach (var invitation in Invitations)
            {
                if (invitation != null && !string.IsNullOrWhiteSpace(invitation.InvitationNumber))
                    return invitation;
            }

            return null;
        }

        [XafDisplayName("Invitation Number (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Invitation_Number => ResolveLetterInvitation()?.InvitationNumber ?? string.Empty;

        [XafDisplayName("Invitation Issued Date (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Invitation_StartDateText
        {
            get
            {
                var invitation = ResolveLetterInvitation();
                return invitation == null ? string.Empty : $"{invitation.IssuedDate:dd.MM.yyyy}";
            }
        }

        [XafDisplayName("Invitation Expiration Date (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string Invitation_ExpirationDateText
        {
            get
            {
                var invitation = ResolveLetterInvitation();
                return invitation?.ExpirationDate == null
                    ? string.Empty
                    : $"{invitation.ExpirationDate:dd.MM.yyyy}";
            }
        }

        #endregion

        private static string FormatMonthName(int month)
        {
            if (month < 1 || month > 12)
                return string.Empty;

            var cultureName = VisaUiMessages.NormalizeCultureName(CultureInfo.CurrentUICulture.Name);
            try
            {
                var culture = CultureInfo.GetCultureInfo(cultureName);
                var name = culture.DateTimeFormat.GetMonthName(month);
                if (!string.IsNullOrWhiteSpace(name))
                    return name;
            }
            catch (CultureNotFoundException)
            {
                // fall through
            }

            return CultureInfo.GetCultureInfo(VisaUiMessages.DefaultCultureName).DateTimeFormat.GetMonthName(month);
        }

        internal static string NumberToTurkmenWords(int number)
        {
            string[] ones = { "", "bir", "iki", "üç", "dört", "bäş", "alty", "ýedi", "sekiz", "dokuz",
                               "on", "on bir", "on iki", "on üç", "on dört", "on bäş", "on alty", "on ýedi", "on sekiz", "on dokuz" };
            string[] tens = { "", "", "ýigrimi", "otuz", "kyrk", "elli", "altmyş", "ýetmiş", "segsen", "togsan" };

            if (number == 0) return "nol";
            if (number < 20) return ones[number];
            if (number < 100) return tens[number / 10] + (number % 10 != 0 ? " " + ones[number % 10] : "");
            if (number < 1000) return ones[number / 100] + " ýüz" + (number % 100 != 0 ? " " + NumberToTurkmenWords(number % 100) : "");
            return number.ToString();
        }

        /// <summary>
        /// Joins a list of items with commas and "we" for the last pair.
        /// 1 item  → "aýalynyň"
        /// 2 items → "aýalynyň we çagasynyň"
        /// 3 items → "aýalynyň, çagasynyň we oglunyň"
        /// </summary>
        private static string JoinTurkmenList(IList<string> items)
        {
            if (items == null || items.Count == 0) return string.Empty;
            if (items.Count == 1) return items[0];
            return string.Join(", ", items.Take(items.Count - 1)) + " we " + items[items.Count - 1];
        }

        /// <summary>
        /// Appends a Turkmen case suffix with vowel harmony.
        /// Scans from the end of the word to find the last vowel, then picks back or front suffix.
        /// Back vowels: a, o, u, y  |  Front vowels: e, ä, ö, ü, i
        /// Examples:
        ///   Genitive  ("nyň"/"niň")  : "aýaly"          → "aýalynyň"
        ///   Ablative  ("ndan"/"nden"): "Aşgabat şäheri" → "Aşgabat şäherinden"
        ///   Dative    ("na"/"ne")    : "Akbugdaý etraby"→ "Akbugdaý etrabyna"
        /// </summary>
        internal static string AddTurkmenCase(string word, string backSuffix, string frontSuffix)
        {
            if (string.IsNullOrEmpty(word)) return word;
            const string backVowels  = "aouяAOUYyаоуя";
            const string frontVowels = "eäöüiEÄÖÜİI";
            for (int i = word.Length - 1; i >= 0; i--)
            {
                if (backVowels.IndexOf(word[i]) >= 0)  return word + backSuffix;
                if (frontVowels.IndexOf(word[i]) >= 0) return word + frontSuffix;
            }
            return word + backSuffix; // fallback
        }

        private static string AddTurkmenGenitive(string word) =>
            AddTurkmenCase(word, "nyň", "niň");

        [XafDisplayName("From City Name"), VisibleInDetailView(false), VisibleInListView(false)]
        public string FromCityName => FromCity?.NameTm;

        [XafDisplayName("From Region Name"), VisibleInDetailView(false), VisibleInListView(false)]
        public string FromRegionName => FromRegion?.NameTm ?? FromCity?.Region?.NameTm;

        [XafDisplayName("To City Name"), VisibleInDetailView(false), VisibleInListView(false)]
#pragma warning disable CS0618
        public string ToCityName => ToCity?.NameTm ?? City?.NameTm;
#pragma warning restore CS0618

        [XafDisplayName("To Region Name"), VisibleInDetailView(false), VisibleInListView(false)]
#pragma warning disable CS0618
        public string ToRegionName => ToRegion?.NameTm ?? Region?.NameTm ?? ToCity?.Region?.NameTm;
#pragma warning restore CS0618

        /// <summary>Genitive of origin region — e.g. "Mary welaýaty" → "Mary welaýatynyň"</summary>
        [XafDisplayName("From Region (Genitive)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string FromRegionName_Genitive =>
            AddTurkmenCase(ResolveFromRegionNameTm(), "nyň", "niň");

        private string? ResolveFromRegionNameTm()
        {
            if (!string.IsNullOrWhiteSpace(FromRegion?.NameTm))
                return FromRegion.NameTm;
            if (!string.IsNullOrWhiteSpace(FromCity?.Region?.NameTm))
                return FromCity.Region.NameTm;
            if (!string.IsNullOrWhiteSpace(FromCity?.RegionName))
                return FromCity.RegionName;

            var objectSpace = ObjectSpaceHelper.Get(this) ?? ObjectSpaceHelper.Get(FromCity);
            if (objectSpace == null || FromCity == null)
                return null;

            try
            {
                var city = objectSpace.GetObjectByKey<City>(FromCity.ID) ?? FromCity;
                return city.Region?.NameTm ?? NullIfEmpty(city.RegionName);
            }
            catch (Exception)
            {
                return NullIfEmpty(FromCity.RegionName);
            }
        }

        private static string? NullIfEmpty(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value;

        /// <summary>Ablative of origin city (FromCity) — e.g. "Mary etraby" → "Mary etrabyndan"</summary>
        [XafDisplayName("From City (Ablative)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string FromCityName_Ablative => AddTurkmenCase(FromCity?.NameTm, "ndan", "nden");

        /// <summary>Genitive of destination region — e.g. "Ahal welaýaty" → "Ahal welaýatynyň"</summary>
        [XafDisplayName("To Region (Genitive)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
#pragma warning disable CS0618
        public string ToRegionName_Genitive =>
            AddTurkmenCase(ToRegion?.NameTm ?? Region?.NameTm ?? ToCity?.Region?.NameTm, "nyň", "niň");
#pragma warning restore CS0618

        /// <summary>Dative of destination city — e.g. "Akbugdaý etraby" → "Akbugdaý etrabyna"</summary>
        [XafDisplayName("To City (Dative)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
#pragma warning disable CS0618
        public string ToCityName_Dative =>
            AddTurkmenCase(ToCity?.NameTm ?? City?.NameTm, "na", "ne");
#pragma warning restore CS0618

        [XafDisplayName("Business Trip Start Date (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string BusinessTripStartDateText => $"{BusinessTripStartDate:dd.MM.yyyy}";

        /// <summary>Header placeholder <c>INAD</c>. Same text on every person of this case.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [XafDisplayName("Invitation address")]
        public string InvitationAddress_FullAddress => InvitationAddressText.Format(InvitationAddress);

        [XafDisplayName("Business Trip End Date (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string BusinessTripEndDateText => $"{BusinessTripEndDate:dd.MM.yyyy}";

        [XafDisplayName("Business Trip Duration (Days)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public int? BusinessTripDurationDays =>
            BusinessTripStartDate.HasValue && BusinessTripEndDate.HasValue
                ? (int?)((BusinessTripEndDate.Value - BusinessTripStartDate.Value).TotalDays + 1)
                : null;

        [XafDisplayName("Business Trip Duration (Text)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string BusinessTripDurationDaysText =>
            BusinessTripDurationDays is int days ? NumberToTurkmenWords(days) : string.Empty;

        [XafDisplayName("Business Trip Purpose (Tm)"), VisibleInDetailView(false), VisibleInListView(false)]
        [NotMapped]
        public string BusinessTripPurpose_NameTm => BusinessTripPurpose?.Name;

        [XafDisplayName("People")]
        [InverseProperty(nameof(Person.ApplicationProfileInstances))]
        [VisibleInListView(false)]
        public virtual IList<Person> People { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<Passport> Passports { get; set; }

        /// <summary>Input linked visas (skip-nav M2M). Issued visas use <see cref="IssuedVisas"/> / <see cref="Visa.IssuingApplicationProfileInstance"/>.</summary>
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<Visa> Visas { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<Education> Educations { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<AddressOfResidence> AddressesOfResidence { get; set; }

        /// <summary>Obsolete catalog Address 1 FK. Prefer <see cref="Address1DefaultText"/>.</summary>
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [Obsolete("Use Address1DefaultText (case free text). AddressOfResidence is not used on Application Profile instances.")]
        [XafDisplayName("Address 1 (catalog)")]
        public virtual AddressOfResidence? Address1 { get; set; }

        /// <summary>Obsolete catalog Address 2 FK. Prefer <see cref="Address2DefaultText"/> + person notes.</summary>
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [Obsolete("Use Address2DefaultText (case) and ApplicationProfileInstancePersonAddress2Note (people).")]
        [XafDisplayName("Address 2 (catalog)")]
        public virtual AddressOfResidence? Address2 { get; set; }

        /// <summary>
        /// Case-level Address 1 (free text). Suggested via <see cref="ApplicationProfileSavedAddress"/>.
        /// </summary>
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [XafDisplayName("Address 1")]
        public virtual string? Address1DefaultText { get; set; }

        /// <summary>
        /// Case-level Address 2 default (free text). Copied into a person note on Join when that person has no note yet.
        /// </summary>
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [XafDisplayName("Address 2")]
        public virtual string? Address2DefaultText { get; set; }

        /// <summary>First stay plus optional alternative-address text. One row per case.</summary>
        [Aggregated]
        [InverseProperty(nameof(InvitationAddress.ApplicationProfileInstance))]
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Invitation address")]
        public virtual InvitationAddress InvitationAddress { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<EmployeePositionHistory> PositionHistories { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<EmployeeSalary> Salaries { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<MedicalRecord> MedicalRecords { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<WorkDuty> WorkDuties { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<InvitationItem> InvitationItems { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<WorkPermitItem> WorkPermitItems { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<BorderZoneItem> BorderZoneItems { get; set; }

        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<TravelHistory> TravelHistories { get; set; }

        /// <summary>Sticky ResolvedLinks for roster people (cascade with the instance; not aggregated onto Person).</summary>
        [Browsable(false)]
        [Aggregated]
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        public virtual IList<ApplicationProfileInstancePersonResolvedLink> PersonResolvedLinks { get; set; }

        /// <summary>Case↔person requested WP/BZ locations (Join upsert; not Visa/WP/BZ item fields).</summary>
        [Browsable(false)]
        [Aggregated]
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        public virtual IList<ApplicationProfileInstancePersonRequestedLocation> PersonRequestedLocations { get; set; }

        /// <summary>Case↔person Address 2 free-text notes (People &amp; links; not case-summary catalog).</summary>
        [Browsable(false)]
        [Aggregated]
        [VisibleInListView(false)]
        [VisibleInDetailView(false)]
        public virtual IList<ApplicationProfileInstancePersonAddress2Note> PersonAddress2Notes { get; set; }

        /// <summary>Invitations this case may produce (1:N via <see cref="Invitation.ApplicationProfileInstance"/>). Visible when the profile <c>May produce invitation</c> is on.</summary>
        [Aggregated]
        [InverseProperty(nameof(Invitation.ApplicationProfileInstance))]
        [Appearance("InvitationsVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowInvitations", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual IList<Invitation> Invitations { get; set; }

        /// <summary>Visas this case issued (new visa or visa extension) via <see cref="Visa.IssuingApplicationProfileInstance"/>. Visible when May produce visa (or invitation, which may later issue a visa).</summary>
        [Aggregated]
        [InverseProperty(nameof(Visa.IssuingApplicationProfileInstance))]
        [Appearance("IssuedVisasVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowIssuedVisas", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Issued visas")]
        public virtual IList<Visa> IssuedVisas { get; set; }

        /// <summary>Rejections this case may produce (1:N via <see cref="Rejection.ApplicationProfileInstance"/>). Visible when the profile <c>May produce rejection</c> is on.</summary>
        [Aggregated]
        [InverseProperty(nameof(Rejection.ApplicationProfileInstance))]
        [Appearance("RejectionsVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowRejections", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual IList<Rejection> Rejections { get; set; }

        /// <summary>Work permits this case may produce (1:N via <see cref="WorkPermit.ApplicationProfileInstance"/>). Visible when the profile <c>May produce work permit</c> is on.</summary>
        [Aggregated]
        [InverseProperty(nameof(WorkPermit.ApplicationProfileInstance))]
        [Appearance("WorkPermitsVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowWorkPermits", Context = "DetailView")]
        [VisibleInListView(false)]
        public virtual IList<WorkPermit> WorkPermits { get; set; }

        /// <summary>Border-zone permits this case may produce (1:N via <see cref="BorderZone.ApplicationProfileInstance"/>). Visible when the profile <c>May produce border zone</c> is on.</summary>
        [Aggregated]
        [InverseProperty(nameof(BorderZone.ApplicationProfileInstance))]
        [Appearance("BorderZonesVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowBorderZones", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Border zone permits")]
        public virtual IList<BorderZone> BorderZones { get; set; }

        /// <summary>Additional work-permit location grants (1:N). Visible when the profile <c>May produce work location</c> is on.</summary>
        [Aggregated]
        [InverseProperty(nameof(WorkPermitLocationGrant.ApplicationProfileInstance))]
        [Appearance("WorkPermitLocationGrantsVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "!CfgShowWorkPermitLocationGrants", Context = "DetailView")]
        [VisibleInListView(false)]
        [XafDisplayName("Work permit location grants")]
        public virtual IList<WorkPermitLocationGrant> WorkPermitLocationGrants { get; set; }

        // [RuleRequiredField]
        // [DataSourceCriteria("ApplicationType.ID = '@This.ApplicationType.ID'")]
        // [Appearance("ApplicationReasonVisible", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "ApplicationType is null or !ApplicationType.ShowApplicationReason", Context = "DetailView")]
        // public virtual ApplicationReason ApplicationReason { get; set; }

        [Aggregated]
        [InverseProperty(nameof(ApplicationProfileInstanceProgress.ApplicationProfileInstance))]
        [VisibleInListView(false)]
        public virtual IList<ApplicationProfileInstanceProgress> ProgressHistory { get; set; }

        /// <summary>Denormalized pointer to the latest <see cref="ApplicationProfileInstanceProgress"/> row (list/query performance).</summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual Guid? LatestProgressId { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual ApplicationProfileInstanceProgress? LatestProgress { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [MaxLength(64)]
        public virtual string? LatestPrimaryStateCode { get; set; }

        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [MaxLength(255)]
        public virtual string? LatestProgressDisplay { get; set; }

        /// <summary>
        /// Officer notes while history is empty (implied office). Copied onto the first
        /// real progress row on advance, then cleared. Not shown on native DetailView.
        /// </summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string? OfficePreparationNotes { get; set; }

        /// <summary>When this case was sent to the recycle bin. Empty while the case is on a list.</summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual DateTime? RecycleBinDeletedOnUtc { get; set; }

        public override void OnCreated()
        {
            base.OnCreated();
            if (!MigrationImportContext.IsDataImport)
                RequireLaterSummaryFields = true;

            if (ObjectSpaceHelper.Get(this) != null
                && string.IsNullOrWhiteSpace(BorderZoneLocation))
            {
                BorderZoneLocation = DefaultBorderZoneLocationNameTm;
            }

            var objectSpace = ObjectSpaceHelper.Get(this);
            if (objectSpace != null)
            {
                ApplicationDate = DateTime.Now;
                Urgency = objectSpace.GetObjectsQuery<Urgency>().FirstOrDefault(u => u.IsDefault);
                // VISA2014 import applies VisaType/Period/Category/ProjectContract from the
                // transform (including explicit null). Officer create still uses catalog IsDefault.
                if (!MigrationImportContext.IsDataImport)
                {
                    VisaType = objectSpace.GetObjectsQuery<VisaType>().FirstOrDefault(v => v.IsDefault);
                    VisaCategory = objectSpace.GetObjectsQuery<VisaCategory>().FirstOrDefault(vc => vc.IsDefault);
                    VisaPeriod = objectSpace.GetObjectsQuery<VisaPeriod>().FirstOrDefault(vp => vp.IsDefault);
                    ProjectContract = objectSpace.GetObjectsQuery<ProjectContract>().FirstOrDefault(pc => pc.IsDefault);
                }
                if (!SuppressInitialProgress && !MigrationImportContext.IsDataImport)
                    ApplicationProfileInstanceProgressInitializer.EnsureInitialProgress(this, objectSpace);
            }
        }

        public override void OnSaving()
        {
            base.OnSaving();
            if (GCRecord != 0)
                return;

            if (ApplicationProfileConfigurationResolver.ShowBorderZoneLocation(this))
                BorderZoneSelectionHelper.ApplyDefaultIfEmpty(this);

            if (ObjectSpaceHelper.Get(this) != null && ObjectSpaceHelper.Get(this).IsNewObject(this))
            {
                Year = ApplicationDate.Year;
                Month = ApplicationDate.Month;

                var numbering = GetNumberingConfiguration();
                if (string.IsNullOrEmpty(AppNumberPrefix))
                    AppNumberPrefix = numbering.Prefix;

                if (IsManualEntry)
                {
                    ApplyManualEntryNumbering(numbering);
                    return;
                }

                if (string.IsNullOrEmpty(ApplicationNumber))
                {
                    string fmt = numbering.Format;
                    bool scopeByYear  = string.IsNullOrEmpty(fmt) || fmt.Contains("{YEAR}")  || fmt.Contains("{YEAR2}");
                    bool scopeByMonth = !string.IsNullOrEmpty(fmt) && (fmt.Contains("{MONTH}") || fmt.Contains("{MONTH2}"));

                    var dbQuery = ObjectSpaceHelper.Get(this).GetObjectsQuery<ApplicationProfileInstance>()
                        .Where(a => a.AppNumberPrefix == this.AppNumberPrefix);
                    if (scopeByYear || scopeByMonth) dbQuery = dbQuery.Where(a => a.Year  == this.Year);
                    if (scopeByMonth)                dbQuery = dbQuery.Where(a => a.Month == this.Month);

                    var maxDb = dbQuery
                        .Select(a => a.ApplicationNumber)
                        .ToList()
                        .Select(n => int.TryParse(n, out int num) ? num : 0)
                        .DefaultIfEmpty(0)
                        .Max();

                    var maxLocal = 0;
                    if (ObjectSpaceHelper.Get(this) is BaseObjectSpace baseObjectSpace)
                    {
                        var localApps = baseObjectSpace.ModifiedObjects.OfType<ApplicationProfileInstance>()
                            .Where(a => !baseObjectSpace.IsObjectToDelete(a) && a != this &&
                                        a.AppNumberPrefix == this.AppNumberPrefix &&
                                        (!(scopeByYear || scopeByMonth) || a.Year  == this.Year) &&
                                        (!scopeByMonth                  || a.Month == this.Month) &&
                                        !string.IsNullOrEmpty(a.ApplicationNumber));
                        if (localApps.Any())
                            maxLocal = localApps.Select(a => int.TryParse(a.ApplicationNumber, out int n) ? n : 0).Max();
                    }

                    var maxExclusion = ApplicationProfileInstanceExclusionNumbering.MaxExclusionSequence(
                        ObjectSpaceHelper.Get(this), AppNumberPrefix, Year, Month, scopeByYear, scopeByMonth);

                    ApplicationNumber = (Math.Max(Math.Max(Math.Max(maxDb, maxLocal), maxExclusion), numbering.Seed) + 1).ToString($"D{numbering.Padding}");
                }

                FullApplicationNumber = BuildFullNumber(
                    numbering.Format,
                    AppNumberPrefix,
                    Year, Month,
                    ApplicationNumber);
            }
            else if (IsManualEntry)
            {
                ApplyManualEntryNumbering(GetNumberingConfiguration());
            }

            ApprovalLegProfileMinistryHelper.EnsureSnapshots(ObjectSpaceHelper.Get(this), this);
        }

        /// <summary>
        /// Manual entry / VISA2014 import: preserve <see cref="FullApplicationNumber"/> when already set;
        /// parse sequence into <see cref="ApplicationNumber"/> instead of re-applying <c>AppNumberFormat</c>.
        /// </summary>
        private void ApplyManualEntryNumbering((string Prefix, string Format, int Seed, int Padding) numbering)
        {
            Year = ApplicationDate.Year;
            Month = ApplicationDate.Month;

            if (MigrationImportContext.IsDataImport)
            {
                ApplyImportedManualNumbering();
                return;
            }

            if (string.IsNullOrEmpty(AppNumberPrefix))
                AppNumberPrefix = numbering.Prefix;

            if (!string.IsNullOrWhiteSpace(FullApplicationNumber))
            {
                ApplicationManualNumberParser.Parse(
                    FullApplicationNumber,
                    out var parsedFull,
                    out var parsedPrefix,
                    out var parsedNumber);
                FullApplicationNumber = parsedFull;
                if (!string.IsNullOrEmpty(parsedPrefix))
                    AppNumberPrefix = parsedPrefix;
                if (!string.IsNullOrEmpty(parsedNumber))
                    ApplicationNumber = parsedNumber;
                else if (string.IsNullOrEmpty(ApplicationNumber))
                    ApplicationNumber = FullApplicationNumber;
                return;
            }

            if (!string.IsNullOrEmpty(ApplicationNumber))
            {
                FullApplicationNumber = BuildFullNumber(
                    numbering.Format,
                    AppNumberPrefix,
                    Year, Month,
                    ApplicationNumber);
            }
        }

        /// <summary>
        /// VISA2014 import: keep legacy <see cref="FullApplicationNumber"/> verbatim; never apply <c>AppNumberFormat</c>.
        /// </summary>
        private void ApplyImportedManualNumbering()
        {
            if (!string.IsNullOrWhiteSpace(FullApplicationNumber))
            {
                ApplicationManualNumberParser.Parse(
                    FullApplicationNumber,
                    out var parsedFull,
                    out var parsedPrefix,
                    out var parsedNumber);
                FullApplicationNumber = parsedFull;
                if (!string.IsNullOrEmpty(parsedPrefix))
                    AppNumberPrefix = parsedPrefix;
                if (!string.IsNullOrEmpty(parsedNumber))
                    ApplicationNumber = parsedNumber;
                return;
            }

            if (!string.IsNullOrEmpty(ApplicationNumber))
                FullApplicationNumber = ApplicationNumber;
        }

        private (string Prefix, string Format, int Seed, int Padding) GetNumberingConfiguration() =>
            GetNumberingConfiguration(ObjectSpaceHelper.Get(this));

        internal static (string Prefix, string Format, int Seed, int Padding) GetNumberingConfiguration(IObjectSpace objectSpace)
        {
            var profile = OrganizationReportHelper.GetApplicationNumbering(objectSpace);
            if (profile != null)
            {
                return (
                    profile.AppNumberPrefix ?? string.Empty,
                    profile.AppNumberFormat,
                    profile.ApplicationNumberSeed,
                    profile.ApplicationNumberPadding > 0
                        ? profile.ApplicationNumberPadding
                        : ApplicationNumberingProfile.DefaultApplicationNumberPadding);
            }

            return (
                string.Empty,
                "{PREFIX}{YEAR}-{NUMBER}",
                ApplicationNumberingProfile.DefaultApplicationNumberSeed,
                ApplicationNumberingProfile.DefaultApplicationNumberPadding);
        }

        internal static string BuildFullNumber(string format, string prefix, int year, int month, string number)
        {
            if (string.IsNullOrEmpty(format))
                return $"{prefix}{number}";

            return format
                .Replace("{PREFIX}",  prefix ?? "")
                .Replace("{YEAR}",    year.ToString())
                .Replace("{YEAR2}",   (year % 100).ToString("D2"))
                .Replace("{MONTH2}",  month.ToString("D2"))
                .Replace("{MONTH}",   month.ToString())
                .Replace("{NUMBER}",  number ?? "");
        }

        private IList<ApplicationState> LoadAvailableProgressStates()
        {
            var objectSpace = ObjectSpaceHelper.Get(this);
            if (objectSpace == null)
                return Array.Empty<ApplicationState>();

            var allowedCodes = ApplicationProfileInstanceProgressRouteHelper.GetAllowedStateCodes(this)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return objectSpace.GetObjectsQuery<ApplicationState>()
                .Where(s => s.Code != null && allowedCodes.Contains(s.Code))
                .OrderBy(s => s.Code)
                .ToList();
        }

        private IList<ApplicationLocation> LoadAvailableProgressLocations() =>
            Array.Empty<ApplicationLocation>();

        private IList<ApprovalLegProfile> LoadAvailableApprovalLegProfiles()
        {
            var objectSpace = ObjectSpaceHelper.Get(this);
            if (objectSpace == null)
                return Array.Empty<ApprovalLegProfile>();

            return objectSpace.GetObjectsQuery<ApprovalLegProfile>()
                .Where(profile => profile.IsActive)
                .OrderBy(profile => profile.Code)
                .ToList();
        }

        private IList<ProjectContract> LoadAvailableProjectContracts()
        {
            var objectSpace = ObjectSpaceHelper.Get(this);
            if (objectSpace == null)
                return Array.Empty<ProjectContract>();

            return objectSpace.GetObjectsQuery<ProjectContract>()
                .Where(contract => contract.IsActive)
                .OrderBy(contract => contract.NameTm)
                .ToList();
        }

        private IList<Department> LoadAvailableDepartments()
        {
            var objectSpace = ObjectSpaceHelper.Get(this);
            if (objectSpace == null)
                return Array.Empty<Department>();

            return objectSpace.GetObjectsQuery<Department>()
                .OrderBy(department => department.NameTm)
                .ToList();
        }

        public override void OnLoaded()
        {
            base.OnLoaded();
            applicationTypeQuickCode = applicationType?.SelectionCode;
        }

    }
}
