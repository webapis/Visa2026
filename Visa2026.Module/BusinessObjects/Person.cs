using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.Validation;
using DevExpress.ExpressApp.ConditionalAppearance;
using DevExpress.ExpressApp.DC;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using Visa2026.Module.Services;
using Visa2026.Module.Services.ApplicationPersonRoster;
using Visa2026.Module.Localization;
using Visa2026.Module.Documentation;

namespace Visa2026.Module.BusinessObjects
{
    [UserDocumentation("person/overview", Category = "Person management")]
    [DefaultClassOptions]
    [NavigationItem(false)]
    [DefaultProperty(nameof(FullName))]
    [Appearance("EmployeeOnly", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "Email;HireDate;PreviousWorkplacesInTurkmenistan;MaritalStatus;WorkPermitItems;FamilyMembers;PositionHistory;Salaries;WorkDuties")]
    [Appearance("EmployeeOnly_Layout", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "MaritalStatus")]
    [Appearance("EmployeeOnly_PersonRecordTabsLayout", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "PositionHistory;Salaries;WorkDuties")]
    [Appearance("EmployeeOnly_IssuedFamilyMembersLayout", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "FamilyMembers")]
    [Appearance("FamilyFieldsOnly", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "PersonRole != ##Enum#Visa2026.Module.BusinessObjects.PersonRecordRole,FamilyMember#", Context = "DetailView", TargetItems = "SponsoringEmployee;Relationship")]
    [Appearance("PersonDocumentsEmployeeOnly", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "Documents")]
    [Appearance("PersonDocumentsEmployeeOnly_Layout", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "Documents")]
    [Appearance("FamilyRelationDocumentsFamilyMemberOnly", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "PersonRole != ##Enum#Visa2026.Module.BusinessObjects.PersonRecordRole,FamilyMember#", Context = "DetailView", TargetItems = "FamilyRelationDocuments")]
    [Appearance("FamilyRelationDocumentsFamilyMemberOnly_Layout", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "PersonRole != ##Enum#Visa2026.Module.BusinessObjects.PersonRecordRole,FamilyMember#", Context = "DetailView", TargetItems = "FamilyRelationDocuments")]
    [Appearance("VisaFamilyManualTextEmployeeOnly", AppearanceItemType = "ViewItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "VisaApplicationFamilyMembersText")]
    [Appearance("PreviousSurnameWomanMarriedOrDivorced", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "ShowPreviousSurname = False", Context = "DetailView", TargetItems = "PreviousSurname")]
    [Appearance("PreviousSurnameWomanMarriedOrDivorced_Layout", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "ShowPreviousSurname = False", Context = "DetailView", TargetItems = "PreviousSurname")]
    [Appearance("UnderageParentFields", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "ShowUnderageParentFields = False", Context = "DetailView", TargetItems = "UnderageParentInformation")]
    [Appearance("UnderageParentFields_Layout", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "ShowUnderageParentFields = False", Context = "DetailView", TargetItems = "UnderageParentInformation")]
    [Appearance("VisaFamilyManualTextEmployeeOnly_Layout", AppearanceItemType = "LayoutItem", TargetItems = "VisaApplicationFamilyMembersText", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView")]
    [Appearance("EmploymentCertificateEmployeeOnly", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = PersonRoleHelper.NotEmployeeCriteria, Context = "DetailView", TargetItems = "EmploymentCertificate")]
    [Appearance("PersonIncompleteTab_HideWhenComplete", AppearanceItemType = "LayoutItem", Visibility = DevExpress.ExpressApp.Editors.ViewItemVisibility.Hide, Criteria = "IsDataIncomplete = False", Context = "DetailView", TargetItems = "IncompleteData")]
    [SupportsOptionalDetailFields]
    public class Person : BaseObject, IOptionalDetailFields
    {
        private const string RequiredWhenActiveCriteria = "";
        private const string EmployeeRequiredWhenActiveCriteria = PersonRoleHelper.EmployeeCriteria;
        private const string ForeignAddressRequiredCriteria = EmployeeRequiredWhenActiveCriteria;
        private const string RelationshipRequiredCriteria = PersonPendingTargets.UnlessPendingRelationship;
        private const string VisaFamilyManualTextRequiredCriteria = PersonPendingTargets.EmployeeUnlessPendingVisaFamilyMembersText;

        public Person()
        {
            Educations = new ObservableCollection<Education>();
            Passports = new ObservableCollection<Passport>();
            MedicalRecords = new ObservableCollection<MedicalRecord>();
            AddressesOfResidence = new ObservableCollection<AddressOfResidence>();
            Documents = new ObservableCollection<PersonDocument>();
            FamilyRelationDocuments = new ObservableCollection<PersonFamilyRelationDocument>();
            Images = new ObservableCollection<FamilyMemberImage>();
            WorkPermitItems = new ObservableCollection<WorkPermitItem>();
            FamilyMembers = new ObservableCollection<Person>();
            PositionHistory = new ObservableCollection<EmployeePositionHistory>();
            Salaries = new ObservableCollection<EmployeeSalary>();
            InvitationItems = new ObservableCollection<InvitationItem>();
            RejectionItems = new ObservableCollection<RejectionItem>();
            EmailedDocuments = new ObservableCollection<Visa2026.Module.BusinessObjects.Email.SentEmailPerson>();
            TravelHistories = new ObservableCollection<TravelHistory>();
            ApplicationProfileInstances = new ObservableCollection<ApplicationProfileInstance>();
            WorkDuties = new ObservableCollection<WorkDuty>();
            PendingItems = new ObservableCollection<PersonPendingItem>();
        }

        [MaxLength(100)]
        [RuleRequiredField(TargetCriteria = RequiredWhenActiveCriteria)]
        [ModelDefault("CustomCSSClassName", "e2e-person-first-name")]
        public virtual string FirstName { get; set; }

        [MaxLength(100)]
        [RuleRequiredField(TargetCriteria = RequiredWhenActiveCriteria)]
        [ModelDefault("CustomCSSClassName", "e2e-person-last-name")]
        public virtual string LastName { get; set; }

        [MaxLength(100)]
        [XafDisplayName("Surname at birth")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("CustomCSSClassName", "e2e-person-previous-surname")]
        public virtual string PreviousSurname { get; set; }

        /// <summary>Surname at birth is shown for a woman who is married or divorced.</summary>
        [NotMapped]
        [Browsable(false)]
        public bool ShowPreviousSurname => PersonPreviousSurname.IsShown(this);

        /// <summary>Parent details are shown for a family member under 18.</summary>
        [NotMapped]
        [Browsable(false)]
        public bool ShowUnderageParentFields => PersonUnderageParents.IsShown(this);

        [MaxLength(500)]
        [XafDisplayName("Father and mother")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual string UnderageParentInformation { get; set; }

        [MaxLength(100)]
        public virtual string MiddleName { get; set; }

        /// <summary>
        /// National / civil personal identifier — stable for this person across all passports (canonical source vs legacy per-passport copy).
        /// </summary>
        [MaxLength(50)]
        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingPersonalNumber)]
        [ToolTip("National or civil ID number; unique per active person except 0 (use when the passport has no personal number). Same value applies to every passport for this person.")]
        [ModelDefault("CustomCSSClassName", "e2e-person-personal-number")]
        public virtual string PersonalNumber { get; set; }

        /// <summary>
        /// Enforces uniqueness of <see cref="PersonalNumber"/> among non-deleted persons (trimmed, case-insensitive).
        /// The sentinel value <c>0</c> is exempt so multiple foreign employees without an ID on the passport can share it.
        /// </summary>
        [RuleFromBoolProperty("Person_PersonalNumberUniqueAmongActive", DefaultContexts.Save, "Another active person already uses this personal number.")]
        [Browsable(false)]
        public bool IsPersonalNumberUniqueAmongActive
        {
            get
            {
                if (string.IsNullOrWhiteSpace(PersonalNumber))
                {
                    return true;
                }

                var objectSpace = ObjectSpaceHelper.Get(this);
                if (objectSpace == null)
                {
                    return true;
                }

                var normalized = PersonalNumber.Trim().ToUpperInvariant();
                if (normalized == "0")
                {
                    return true;
                }

                var currentId = ID;

                return !objectSpace.GetObjectsQuery<Person>()
                    .Where(p => p.ID != currentId && p.PersonalNumber != null)
                    .Any(p => p.PersonalNumber.Trim().ToUpper() == normalized);
            }
        }

        /// <summary>
        /// When <see cref="PersonalNumber"/> is the sentinel <c>0</c>, identity is FirstName + LastName + DateOfBirth.
        /// </summary>
        [RuleFromBoolProperty(
            "Person_IdentityUniqueWhenPersonalNumberIsSentinel",
            DefaultContexts.Save,
            "Another active person with personal number 0 already has this first name, last name, and date of birth.")]
        [Browsable(false)]
        public bool IsIdentityUniqueWhenPersonalNumberIsSentinel
        {
            get
            {
                if (string.IsNullOrWhiteSpace(PersonalNumber) ||
                    PersonalNumber.Trim().ToUpperInvariant() != "0" ||
                    string.IsNullOrWhiteSpace(FirstName) ||
                    string.IsNullOrWhiteSpace(LastName))
                {
                    return true;
                }

                var objectSpace = ObjectSpaceHelper.Get(this);
                if (objectSpace == null)
                {
                    return true;
                }

                var firstName = FirstName.Trim().ToUpperInvariant();
                var lastName = LastName.Trim().ToUpperInvariant();
                var birthDate = DateOfBirth.Date;
                var currentId = ID;

                return !objectSpace.GetObjectsQuery<Person>()
                    .Where(p => p.ID != currentId &&
                                p.PersonalNumber != null &&
                                p.FirstName != null &&
                                p.LastName != null &&
                                p.PersonalNumber.Trim().ToUpper() == "0")
                    .Any(p => p.FirstName.Trim().ToUpper() == firstName &&
                              p.LastName.Trim().ToUpper() == lastName &&
                              p.DateOfBirth.Date == birthDate);
            }
        }

        public string FullName => string.Join(" ", new[] { FirstName, MiddleName, LastName }.Where(s => !string.IsNullOrEmpty(s)));

        private DateTime dateOfBirth;
        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingDateOfBirth)]
        [ImmediatePostData]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("EditMask", "dd.MM.yyyy")]
        [ModelDefault("CustomCSSClassName", "e2e-person-date-of-birth")]
        public virtual DateTime DateOfBirth
        {
            get => dateOfBirth;
            set
            {
                if (dateOfBirth != value)
                {
                    dateOfBirth = value;
                    var objectSpace = ObjectSpaceHelper.Get(this);
                    if (objectSpace != null)
                    {
                        if (Age < 18)
                        {
                            MaritalStatus = objectSpace.FirstOrDefault<MaritalStatus>(m => m.Name == "Çaga");
                        }
                        else if (MaritalStatus?.Name == "Çaga")
                        {
                            MaritalStatus = null;
                        }

                        FamilyMemberDefaultEducation.Ensure(objectSpace, this);
                    }
                }
            }
        }

        [NotMapped]
        [ModelDefault("AllowEdit", "False")]
        public int Age
        {
            get
            {
                return CalculateAge(DateOfBirth);
            }
        }

        /// <summary>Employees list: visa-report title of the current position-history row.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Position (visa reports)")]
        public string EmployeeListPositionName =>
            PersonCurrentItems.FormatEmployeeListPositionName(this);

        /// <summary>Employees list: company title of the current position-history row.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Position (actual / company)")]
        public string EmployeeListActualPositionName =>
            PersonCurrentItems.FormatEmployeeListActualPositionName(this);

        /// <summary>Employees list: department of the current position-history row.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Department")]
        public string EmployeeListDepartmentName =>
            PersonCurrentItems.FormatEmployeeListDepartmentName(this);

        /// <summary>Employees list: visa numbers in force today, comma-separated.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Active visas")]
        public string EmployeeListActiveVisaNumbers =>
            PersonCurrentItems.FormatActiveVisaNumbers(this);

        /// <summary>Employees list: work-permit numbers in force today, comma-separated.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Active work permits")]
        public string EmployeeListActiveWorkPermitNumbers =>
            PersonCurrentItems.FormatActiveWorkPermitNumbers(this);

        /// <summary>Person lists: invitation numbers in force today, comma-separated.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Active invitations")]
        public string EmployeeListActiveInvitationNumbers =>
            PersonCurrentItems.FormatActiveInvitationNumbers(this);

        /// <summary>Employees list: current residence as region, city, and street.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Address of residence")]
        public string EmployeeListResidenceAddress =>
            PersonCurrentItems.FormatEmployeeListResidenceAddress(this);

        /// <summary>Employees list: CV and other person files. Each name opens that file.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("CV")]
        public string EmployeeListCvCopies =>
            PersonCurrentItems.FormatCvCopies(this);

        /// <summary>Family members list: family-relation proof files. Each name opens that file.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Family proof")]
        public string EmployeeListFamilyProofCopies =>
            PersonCurrentItems.FormatFamilyProofCopies(this);

        /// <summary>Person lists: education level, school, and country, stacked per record.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Education and place of study")]
        public string EmployeeListEducationPlace =>
            PersonCurrentItems.FormatEmployeeListEducationPlace(this);

        /// <summary>Person lists: specialty for each education record.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Profession by education")]
        public string EmployeeListEducationProfession =>
            PersonCurrentItems.FormatEmployeeListEducationProfession(this);

        /// <summary>Employees list: number and expiration of the last passport still in force.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Passport")]
        public string EmployeeListActivePassport =>
            PersonCurrentItems.FormatEmployeeListActivePassport(this);

        /// <summary>ListView link column that opens the person dossier DetailView.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        public string DossierListLink => string.Empty;

        /// <summary>ListView link column that opens person document copies in the preview slot.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        public string DocumentCopiesListLink => string.Empty;

        /// <summary>Latest rejection line for this person (replaces removed <c>CurrentRejectionItemID</c> FK).</summary>
        [NotMapped]
        [VisibleInListView(false)]
        [ModelDefault("AllowEdit", "False")]
        public RejectionItem CurrentRejectionItem => PersonCurrentItems.GetCurrentRejectionItem(this);

        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingBirthPlace)]
        [ModelDefault("CustomCSSClassName", "e2e-person-birth-place")]
        public virtual string BirthPlace { get; set; }

        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingCountryOfBirth)]
        [ModelDefault("CustomCSSClassName", "e2e-person-country-of-birth")]
        public virtual Country CountryOfBirth { get; set; }

        [ImmediatePostData]
        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingGender)]
        [ModelDefault("CustomCSSClassName", "e2e-person-gender")]
        public virtual Gender Gender { get; set; }

        [ImmediatePostData]
        [RuleRequiredField(TargetCriteria = PersonPendingTargets.EmployeeUnlessPendingMaritalStatus)]
        [ModelDefault("CustomCSSClassName", "e2e-person-marital-status")]
        public virtual MaritalStatus MaritalStatus { get; set; }

        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingNationality)]
        [ModelDefault("CustomCSSClassName", "e2e-person-nationality")]
        public virtual Country Nationality { get; set; }

        [MaxLength(255)]
        [RuleRequiredField(TargetCriteria = PersonPendingTargets.EmployeeUnlessPendingForeignAddress)]
        [ModelDefault("CustomCSSClassName", "e2e-person-foreign-address")]
        public virtual string ForeignAddress { get; set; }

        [RuleRequiredField(TargetCriteria = PersonPendingTargets.EmployeeUnlessPendingForeignAddressCountry)]
        [ModelDefault("CustomCSSClassName", "e2e-person-foreign-address-country")]
        public virtual Country ForeignAddressCountry { get; set; }

        /// <summary>
        /// Last saved Linked Records Address 1 for this person (one-to-one plain text).
        /// Autofills Address 1 in the Linked Records dialog and is refreshed when the officer saves it there,
        /// only for profiles with <see cref="ApplicationProfile.SyncPersonSavedDetails"/>.
        /// Read-only cache on Person Intake. Officers set it on Employee addresses / Family member addresses,
        /// or in the Linked Records dialog.
        /// Not part of the legacy <see cref="AddressesOfResidence"/> list.
        /// </summary>
        [MaxLength(500)]
        [XafDisplayName("Address 1")]
        [ToolTip("Saved Address 1. Set it on Employee addresses or Family member addresses, or in Linked Records. Autofills the Linked Records dialog on profiles that use it. Read-only on Person Intake.")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ModelDefault("CustomCSSClassName", "e2e-person-address1-text")]
        public virtual string Address1Text { get; set; }

        /// <summary>
        /// Last country leave or arrival date, copied from the latest External travel history.
        /// Read-only on Person Intake Saved data. Officers record travel on Employee travel / Family member travel.
        /// </summary>
        [XafDisplayName("Last travel date")]
        [ToolTip("Last country leave or arrival. Recorded on Employee travel or Family member travel. Read-only on Person Intake.")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("AllowEdit", "False")]
        public virtual DateTime? LastTravelDate { get; set; }

        /// <summary>Last country movement: Entry or Exit. See <see cref="LastTravelDate"/>.</summary>
        [XafDisplayName("Entry or leave")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ModelDefault("AllowEdit", "False")]
        public virtual MovementType? LastTravelMovement { get; set; }

        /// <summary>Customs post of the last country leave or arrival.</summary>
        [MaxLength(200)]
        [XafDisplayName("Customs")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ModelDefault("AllowEdit", "False")]
        public virtual string LastTravelCustomsText { get; set; }

        /// <summary>Reason of the last country leave or arrival (Travel Notes).</summary>
        [MaxLength(500)]
        [XafDisplayName("Reason")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ModelDefault("AllowEdit", "False")]
        public virtual string LastTravelReason { get; set; }

        /// <summary>Employee / Family member travel: localized Entry or Leave for the last country movement.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Entry or leave")]
        public string TravelListMovement => PersonTravelListColumns.Movement(this);

        /// <summary>Employee / Family member travel: last column that opens Record travel.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Record travel")]
        public string TravelListRecord => string.Empty;

        /// <summary>
        /// Employee / Family member addresses and travel lists: last country travel as one value
        /// (date, entry or leave, customs, reason), separated by commas.
        /// </summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Last travel")]
        public string AddressListLastTravel => PersonTravelListColumns.Summary(this);

        /// <summary>Employee / Family member addresses: Department. Family uses the sponsor.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Department")]
        public string AddressListProject => PersonAddressListColumns.Project(this);

        /// <summary>Employee / Family member addresses: Company (subcontractor).</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Company")]
        public string AddressListFirmasi => PersonAddressListColumns.Firmasi(this);

        /// <summary>Employee / Family member addresses: current passport number (aktiv personeller).</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Current passport no")]
        public string AddressListPassportNumber => PersonAddressListColumns.PassportNumber(this);

        /// <summary>Employee / Family member addresses: current passport end date.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Passport end date")]
        public string AddressListPassportEnd => PersonAddressListColumns.PassportEnd(this);

        /// <summary>Employee / Family member addresses and travel: passport number, then end date on the next line.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Passport")]
        public string AddressListPassport => PersonAddressListColumns.PassportSummary(this);

        /// <summary>Employee / Family member addresses: visa-report position. Family adds sponsor and relationship.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Position")]
        public string AddressListPosition => PersonAddressListColumns.Position(this);

        /// <summary>Employee / Family member addresses: requested visa period. Hidden on the address lists.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Requested visa period")]
        public string AddressListVisaDuration => PersonAddressListColumns.VisaDuration(this);

        /// <summary>Employee addresses: current work-permit end. Hidden on family member addresses.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Work permit end date")]
        public string AddressListWorkPermitEnd => PersonAddressListColumns.WorkPermitEnd(this);

        /// <summary>Employee addresses and travel: work-permit number, then end date on the next line.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Work permit")]
        public string AddressListWorkPermit => PersonAddressListColumns.WorkPermitSummary(this);

        /// <summary>Employee / Family member addresses: current visa number.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Visa number")]
        public string AddressListVisaNumber => PersonAddressListColumns.VisaNumber(this);

        /// <summary>Employee / Family member addresses: current visa expiration date.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Visa expiration date")]
        public string AddressListVisaEnd => PersonAddressListColumns.VisaEnd(this);

        /// <summary>Employee / Family member addresses and travel: visa number, then expiration date on the next line.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Visa")]
        public string AddressListVisa => PersonAddressListColumns.VisaSummary(this);

        /// <summary>Employee / Family member addresses: days until the current visa ends. Hidden on the address lists.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Visa days remaining")]
        public string AddressListVisaDaysRemaining => PersonAddressListColumns.VisaDaysRemaining(this);

        /// <summary>Employee / Family member addresses: notes. Hidden on the address lists.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Notes")]
        public string AddressListNotes => string.Empty;

        /// <summary>Employee / Family member addresses: current residence city and street.</summary>
        [NotMapped]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "False")]
        [XafDisplayName("Current address")]
        public string AddressListResidence => PersonAddressListColumns.Residence(this);

        /// <summary>
        /// Last saved Linked Records requested work permit location (comma-separated chips).
        /// Autofills the dialog when the case has none; refreshed when the dialog is saved.
        /// Read-only cache on Person Intake. See <see cref="Address1Text"/>.
        /// </summary>
        [MaxLength(500)]
        [XafDisplayName("Requested work permit location")]
        [ToolTip("Saved requested work permit location from Linked Records. Read-only here.")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ModelDefault("CustomCSSClassName", "e2e-person-work-permit-location-text")]
        public virtual string WorkPermitLocationText { get; set; }

        /// <summary>
        /// Last saved Linked Records requested border zone location (comma-separated chips).
        /// Shared by the Visa and BorderZoneItem rows. Read-only cache on Person Intake.
        /// </summary>
        [MaxLength(500)]
        [XafDisplayName("Requested border zone location")]
        [ToolTip("Saved requested border zone location from Linked Records. Read-only here.")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ModelDefault("CustomCSSClassName", "e2e-person-border-zone-location-text")]
        public virtual string BorderZoneLocationText { get; set; }

        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingProjectContract)]
        [ModelDefault("CustomCSSClassName", "e2e-person-project-contract")]
        public virtual ProjectContract ProjectContract { get; set; }

        /// <summary>Optional; hidden behind detail-view gear when empty.</summary>
        public virtual bool IsArchived { get; set; }

        /// <summary>
        /// Officer soft flag: person master data is incomplete for migration work.
        /// Does not block applications; set/cleared only via Mark incomplete / Mark complete.
        /// Not shown on ListView; DetailView Incomplete data tab when flagged.
        /// </summary>
        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Incomplete")]
        public virtual bool IsDataIncomplete { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Personal data")]
        public virtual bool IncompleteMissingPersonalData { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Passport")]
        public virtual bool IncompleteMissingPassport { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: CV")]
        public virtual bool IncompleteMissingCv { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Photo")]
        public virtual bool IncompleteMissingPhoto { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Education")]
        public virtual bool IncompleteMissingEducation { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Medical")]
        public virtual bool IncompleteMissingMedical { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Address")]
        public virtual bool IncompleteMissingAddress { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Family docs")]
        public virtual bool IncompleteMissingFamilyDocs { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing: Other")]
        public virtual bool IncompleteMissingOther { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Incomplete notes")]
        [FieldSize(FieldSizeAttribute.Unlimited)]
        public virtual string IncompleteNotes { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy HH:mm}")]
        [XafDisplayName("Incomplete marked on")]
        public virtual DateTime? IncompleteMarkedOn { get; set; }

        [ExcludeFromOptionalDetailFields]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [MaxLength(255)]
        [XafDisplayName("Incomplete marked by")]
        public virtual string IncompleteMarkedBy { get; set; }

        /// <summary>Read-only summary of checked missing areas (Incomplete data tab).</summary>
        [ExcludeFromOptionalDetailFields]
        [NotMapped]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [XafDisplayName("Missing areas")]
        public string IncompleteMissingAreasDisplay =>
            PersonIncompleteDataLabels.FormatMissingAreas(
                IncompleteMissingPersonalData,
                IncompleteMissingPassport,
                IncompleteMissingCv,
                IncompleteMissingPhoto,
                IncompleteMissingEducation,
                IncompleteMissingMedical,
                IncompleteMissingAddress,
                IncompleteMissingFamilyDocs,
                IncompleteMissingOther);

		[ImageEditor(ListViewImageEditorCustomHeight = 75, DetailViewImageEditorFixedHeight = 150)]
		public virtual byte[] Photo { get; set; }

        /// <summary>
        /// Current workplace employment certificate (Iş ýerinden kepilnama / Çalışma belgesi).
        /// Employees only. Optional. Uploaded from person intake.
        /// </summary>
        [XafDisplayName("Employment certificate")]
        [Aggregated, ExpandObjectMembers(ExpandObjectMembers.Never)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [VisibleInDetailView(false)]
        [ExcludeFromOptionalDetailFields]
        public virtual FileData EmploymentCertificate { get; set; }

        [Browsable(false)]
        [RuleFromBoolProperty(
            "Person_EmploymentCertificateFileValid",
            DefaultContexts.Save,
            "The employment certificate must use an allowed type (PDF, PNG, JPEG, TIFF, GIF, or BMP), match the file content, and stay within the maximum document size.")]
        public bool IsEmploymentCertificateFileValid
        {
            get
            {
                if (EmploymentCertificate == null)
                    return true;
                return Visa2026.Module.Services.PersonIntake.PersonEmploymentCertificate.TryValidate(
                    ObjectSpaceHelper.Get(this),
                    EmploymentCertificate,
                    out _);
            }
        }

        /// <summary>
        /// Print-quality 3 cm × 4 cm crop (300 DPI) for the Document copies photo sheet.
        /// <see cref="Photo"/> stays the small mail-merge image.
        /// </summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual byte[] PhotoPrint { get; set; }

        [ImmediatePostData]
        [Description("Employee, family member, or temporary visitor (short-stay invitation).")]
        [ModelDefault("AllowEdit", "False")]
        [Browsable(false)]
        public virtual PersonRecordRole PersonRole { get; set; } = PersonRecordRole.FamilyMember;

        [ImmediatePostData]
        [Description("Legacy flag; kept in sync with PersonRole = Employee.")]
        [ModelDefault("AllowEdit", "False")]
        [Browsable(false)]
        public virtual bool IsEmployee { get; set; }

        [Browsable(false)]
        [RuleFromBoolProperty(
            "Person_TemporaryVisitorNotFamilyLinked",
            DefaultContexts.Save,
            "Temporary visitors cannot have a family relationship or sponsoring employee.")]
        public bool IsTemporaryVisitorFamilyLinkValid =>
            PersonRole != PersonRecordRole.TemporaryVisitor
            || (SponsoringEmployee == null && Relationship == null);

        [XafDisplayName("Company (Subcontractor)")]
        [RuleRequiredField(TargetCriteria = PersonPendingTargets.UnlessPendingSubcontractor)]
        [ModelDefault("CustomCSSClassName", "e2e-person-subcontractor")]
        public virtual Subcontractor Subcontractor { get; set; }

        [MaxLength(255)]
        [RuleRegularExpression("EmployeeEmailFormat", DefaultContexts.Save, @"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$", CustomMessageTemplate = "Invalid email format.")]
        public virtual string Email { get; set; }

        [ModelDefault("DisplayFormat", "{0:dd.MM.yyyy}")]
        [ModelDefault("EditMask", "dd.MM.yyyy")]
        public virtual DateTime HireDate { get; set; }

        /// <summary>
        /// Prior employers or sites in Turkmenistan (Şahsy kagyz
        /// <c>Türkmenistanda öňki işlän ýerleri</c>). Employees only. Optional.
        /// </summary>
        [MaxLength(500)]
        [XafDisplayName("Previous workplaces in Turkmenistan")]
        [ToolTip("Prior employers or sites in Turkmenistan for Şahsy kagyz. Use Ýok when none.")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("CustomCSSClassName", "e2e-person-previous-workplaces-in-turkmenistan")]
        public virtual string PreviousWorkplacesInTurkmenistan { get; set; }

        /// <summary>
        /// Manual lines for visa outputs (PDF, Şahsy kagyz, Word). Authoritative source — linked
        /// <see cref="FamilyMembers"/> do not override this field.
        /// Format (one person per line): Full name; dd.MM.yyyy; Relation (e.g. NameTm); Country code (e.g. TUR).
        /// Employees only (<see cref="IsEmployee"/>).
        /// </summary>
        [XafDisplayName("Family members for visa (manual)")]
        [ToolTip("One line per close family member for visa outputs (PDF, Şahsy kagyz, Word). Format: Full name; dd.MM.yyyy; relationship; country code. Linked Family members records do not override this field — maintain lines here for all outputs. Single employees: Ýok.")]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [RuleRequiredField(TargetCriteria = VisaFamilyManualTextRequiredCriteria)]
        [FieldSize(FieldSizeAttribute.Unlimited)]
        [EditorAlias(Editors.VisaFamilyMembersTextEditorAliases.Default)]
        [Editors.VisaFamilyMembersTextEditor]
        [ModelDefault("CustomCSSClassName", "e2e-person-visa-application-family-members-text")]
        public virtual string VisaApplicationFamilyMembersText { get; set; }

        // --- Properties from FamilyMember ---
        [DataSourceCriteria(PersonRoleHelper.EmployeeCriteria)]
        [InverseProperty(nameof(FamilyMembers))]
        [ExcludeFromOptionalDetailFields]
        [ImmediatePostData]
        [RuleRequiredField("Person_SponsoringEmployee_RequiredForFamilyMember", DefaultContexts.Save, TargetCriteria = PersonPendingTargets.FamilyUnlessPendingSponsoringEmployee)]
        [ModelDefault("CustomCSSClassName", "e2e-person-sponsoring-employee")]
        public virtual Person SponsoringEmployee { get; set; }

        [RuleRequiredField("Person_Relationship_RequiredForFamilyMember", DefaultContexts.Save, TargetCriteria = RelationshipRequiredCriteria)]
        [ModelDefault("CustomCSSClassName", "e2e-person-relationship")]
        public virtual Relationship Relationship { get; set; }

        /// <summary>When true, <see cref="Relationship"/> is required on save (family members only).</summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public bool RequiresRelationshipOnSave =>
            PersonRole == PersonRecordRole.FamilyMember && !IsExemptFromRelationshipWhenManualVisaFamily;

        /// <summary>
        /// Manual <see cref="VisaApplicationFamilyMembersText"/> on the sponsoring employee replaces stub
        /// <see cref="FamilyMembers"/> rows that have no <see cref="Relationship"/>.
        /// </summary>
        [Browsable(false)]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public bool IsExemptFromRelationshipWhenManualVisaFamily
        {
            get
            {
                if (PersonRole != PersonRecordRole.FamilyMember || SponsoringEmployee == null)
                {
                    return false;
                }

                var sponsor = SponsoringEmployee;
                if (string.IsNullOrWhiteSpace(sponsor.VisaApplicationFamilyMembersText)
                    || VisaFamilyMemberLinesHelper.IsNoneValue(sponsor.VisaApplicationFamilyMembersText))
                {
                    return false;
                }

                return !HasSiblingFamilyMemberWithRelationship(sponsor);
            }
        }

        [NotMapped]
        [ImmediatePostData]
        [Index(-1000)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [EditorAlias(Editors.OptionalDetailFieldsEditorAliases.Toggle)]
        [ModelDefault("CustomCSSClassName", "xaf-optional-fields-toggle")]
        [XafDisplayName(" ")]
        public bool ShowOptionalFields { get; set; }

        [NotMapped]
        [Index(-2000)]
        [Browsable(true)]
        [VisibleInDetailView(true)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [ModelDefault("AllowEdit", "True")]
        [ModelDefault("ShowCaption", "False")]
        [EditorAlias(Editors.PersonIntakeWizardEditorAliases.Wizard)]
        [XafDisplayName(" ")]
        public string PersonIntakeWizardUi { get; set; }

        [InverseProperty(nameof(Education.Person))]
        [Aggregated]
        public virtual IList<Education> Educations { get; set; }

        [InverseProperty(nameof(Passport.Person))]
        [Aggregated]
        public virtual IList<Passport> Passports { get; set; }

        [InverseProperty(nameof(MedicalRecord.Person))]
        [Aggregated]
        public virtual IList<MedicalRecord> MedicalRecords { get; set; }

        /// <summary>
        /// Legacy Person inventory of addresses. Officer UI removed — addresses are case-owned
        /// (<see cref="AddressOfResidence.OwningApplicationProfileInstance"/>).
        /// </summary>
        [InverseProperty(nameof(AddressOfResidence.Person))]
        [Aggregated]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        [Browsable(false)]
        public virtual IList<AddressOfResidence> AddressesOfResidence { get; set; }

        /// <summary>Employee person file copies (e.g. CV); hidden for family members. May be empty.</summary>
        [ModelDefault("IsRequired", "False")]
        [InverseProperty(nameof(PersonDocument.Person))]
        [Aggregated]
        public virtual IList<PersonDocument> Documents { get; set; }

        /// <summary>Family relation proof copies; family members only (<see cref="IsEmployee"/> false). May be empty.</summary>
        [ModelDefault("IsRequired", "False")]
        [InverseProperty(nameof(PersonFamilyRelationDocument.Person))]
        [Aggregated]
        public virtual IList<PersonFamilyRelationDocument> FamilyRelationDocuments { get; set; }

        [InverseProperty(nameof(FamilyMemberImage.Person))]
        [Aggregated]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        public virtual IList<FamilyMemberImage> Images { get; set; }

        [InverseProperty(nameof(WorkPermitItem.Person))]
        [Aggregated]
        [ModelDefault("AllowEdit", "False")]
        public virtual IList<WorkPermitItem> WorkPermitItems { get; set; }

        [InverseProperty(nameof(SponsoringEmployee))]
        [Aggregated]
        public virtual IList<Person> FamilyMembers { get; set; }

        [InverseProperty(nameof(EmployeePositionHistory.Person))]
        [Aggregated]
        public virtual IList<EmployeePositionHistory> PositionHistory { get; set; }

        [InverseProperty(nameof(EmployeeSalary.Person))]
        [Aggregated]
        public virtual IList<EmployeeSalary> Salaries { get; set; }

        [InverseProperty(nameof(WorkDuty.Person))]
        [Aggregated]
        public virtual IList<WorkDuty> WorkDuties { get; set; }

        [InverseProperty(nameof(PersonPendingItem.Person))]
        [Aggregated]
        [VisibleInDetailView(false)]
        [VisibleInListView(false)]
        [VisibleInLookupListView(false)]
        public virtual IList<PersonPendingItem> PendingItems { get; set; }

        [InverseProperty(nameof(InvitationItem.Person))]
        [Aggregated]
         [ModelDefault("AllowEdit", "False")]
        public virtual IList<InvitationItem> InvitationItems { get; set; }

        [InverseProperty(nameof(RejectionItem.Person))]
        [Aggregated]
         [ModelDefault("AllowEdit", "False")]
        public virtual IList<RejectionItem> RejectionItems { get; set; }

        [InverseProperty(nameof(TravelHistory.Person))]
        [Aggregated]
        public virtual IList<TravelHistory> TravelHistories { get; set; }

        /// <summary>Emails that carried this person's document copies (read-only log).</summary>
        [InverseProperty(nameof(Visa2026.Module.BusinessObjects.Email.SentEmailPerson.Person))]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        public virtual IList<Visa2026.Module.BusinessObjects.Email.SentEmailPerson> EmailedDocuments { get; set; }

        [InverseProperty(nameof(ApplicationProfileInstance.People))]
        [ModelDefault("AllowEdit", "False")]
        [VisibleInListView(false)]
        public virtual IList<ApplicationProfileInstance> ApplicationProfileInstances { get; set; }

        public override void OnCreated()
        {
            base.OnCreated();
            var objectSpace = ObjectSpaceHelper.Get(this);
            if (objectSpace != null)
            {
                Nationality = objectSpace.GetObjectsQuery<Country>().FirstOrDefault(c => c.IsDefault);
                CountryOfBirth = objectSpace.GetObjectsQuery<Country>().FirstOrDefault(c => c.IsDefault);
                ForeignAddressCountry = objectSpace.GetObjectsQuery<Country>().FirstOrDefault(c => c.IsDefault);
                Gender = objectSpace.GetObjectsQuery<Gender>().FirstOrDefault(g => g.IsDefault);
                MaritalStatus = objectSpace.GetObjectsQuery<MaritalStatus>().FirstOrDefault(m => m.IsDefault);
            }
        }

        #region Helper Methods

        private bool HasSiblingFamilyMemberWithRelationship(Person sponsor)
        {
            if (sponsor.FamilyMembers == null)
            {
                return false;
            }

            foreach (var familyMember in sponsor.FamilyMembers)
            {
                if (familyMember == null  || ReferenceEquals(familyMember, this))
                {
                    continue;
                }

                if (ObjectSpaceHelper.Get(this)?.IsObjectToDelete(familyMember) == true)
                {
                    continue;
                }

                if (familyMember.Relationship != null)
                {
                    return true;
                }
            }

            return false;
        }

        private int CalculateAge(DateTime birthDate)
        {
            if (birthDate == default)
                return 0;

            var today = DateTime.Today;
            var age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age))
                age--;
            return age < 0 ? 0 : age;
        }

        /// <summary>Family members inherit project contract from the sponsoring employee (legacy + UI).</summary>
        public void SyncProjectContractFromSponsoringEmployee()
        {
            if (PersonRole != PersonRecordRole.FamilyMember)
                return;

            var sponsorContract = SponsoringEmployee?.ProjectContract;
            if (sponsorContract != null)
                ProjectContract = sponsorContract;
        }

        public override void OnSaving()
        {
            base.OnSaving();
            if (PersonalNumber != null)
            {
                PersonalNumber = PersonalNumber.Trim();
            }

            PersonRoleHelper.SyncIsEmployee(this);
            if (PersonRole == PersonRecordRole.TemporaryVisitor)
                PersonRoleHelper.ClearFamilyMemberLinks(this);

            SyncProjectContractFromSponsoringEmployee();

            if (PersonRole == PersonRecordRole.Employee)
                VisaFamilyMemberLinesHelper.ApplyEmployeeDefaultIfEmpty(this);

            FamilyMemberDefaultEducation.Ensure(ObjectSpaceHelper.Get(this), this);

            SyncPassportPhotos();
        }

        private void SyncPassportPhotos()
        {
            if (Photo == null || Photo.Length == 0)
            {
                PhotoPrint = null;
                return;
            }

            // A new upload is any image that is not already the 113×151 mail-merge crop.
            // Keep PhotoPrint when the officer saves the person again without replacing the photo.
            if (!IsMailMergePhoto(Photo))
            {
                // 3 cm × 4 cm at 300 DPI.
                PhotoPrint = ProcessPassportPhoto(Photo, 354, 472, 300f);
            }

            // Crop to 3:4 passport ratio and resize to match the mail merge template frame.
            // Target: 3 cm × 4 cm at 96 DPI = 113 × 151 px.
            // DevExpress mail merge renders images at their actual pixel size,
            // so these dimensions must match the <<Photo>> frame in the template.
            Photo = ProcessPassportPhoto(Photo, 113, 151, 96f);
        }

        private static bool IsMailMergePhoto(byte[] imageBytes)
        {
            try
            {
                using var ms = new MemoryStream(imageBytes);
                using var img = Image.FromStream(ms);
                return img.Width == 113 && img.Height == 151;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Same 113×151 mail-merge crop that <see cref="OnSaving"/> stores on <see cref="Photo"/>.</summary>
        internal static byte[] CreateMailMergePhoto(byte[] imageBytes) =>
            ProcessPassportPhoto(imageBytes, 113, 151, 96f);

        /// <summary>
        /// True when two stored photos decode to the same crop, allowing tiny GDI recrop noise.
        /// PNG encoder bytes can differ across hosts even when the crop is unchanged.
        /// </summary>
        internal static bool MailMergePhotosMatch(byte[]? stored, byte[]? croppedLegacy)
        {
            if (stored == null || stored.Length == 0 || croppedLegacy == null || croppedLegacy.Length == 0)
                return false;
            if (stored.AsSpan().SequenceEqual(croppedLegacy))
                return true;

            try
            {
                using var storedMs = new MemoryStream(stored);
                using var cropMs = new MemoryStream(croppedLegacy);
                using var storedImg = new Bitmap(storedMs);
                using var cropImg = new Bitmap(cropMs);
                if (storedImg.Width != cropImg.Width || storedImg.Height != cropImg.Height)
                    return false;

                // Re-cropping the same source can move a few pixels by 1-3 due to GDI resampling.
                // A replaced photo differs across the frame, with a much larger channel delta.
                int diff = 0;
                int maxDelta = 0;
                long sumDelta = 0;
                for (int y = 0; y < storedImg.Height; y++)
                {
                    for (int x = 0; x < storedImg.Width; x++)
                    {
                        var a = storedImg.GetPixel(x, y);
                        var b = cropImg.GetPixel(x, y);
                        int delta = Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
                        if (delta == 0)
                            continue;
                        diff++;
                        sumDelta += delta;
                        if (delta > maxDelta)
                            maxDelta = delta;
                    }
                }

                if (diff == 0)
                    return true;

                double avgDelta = sumDelta / (double)diff;
                return maxDelta <= 12 && avgDelta <= 5;
            }
            catch
            {
                return false;
            }
        }

        private static byte[] ProcessPassportPhoto(byte[] imageBytes, int targetWidth, int targetHeight, float dpi = 96f)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(imageBytes))
                {
                    using (Image img = Image.FromStream(ms))
                    {
                        float targetRatio = (float)targetWidth / targetHeight;
                        int sourceWidth = img.Width;
                        int sourceHeight = img.Height;
                        float sourceRatio = (float)sourceWidth / sourceHeight;

                        int cropWidth = sourceWidth;
                        int cropHeight = sourceHeight;
                        int cropX = 0;
                        int cropY = 0;

                        if (sourceRatio > targetRatio) // Too wide: crop sides
                        {
                            cropWidth = (int)(sourceHeight * targetRatio);
                            cropX = (sourceWidth - cropWidth) / 2;
                        }
                        else if (sourceRatio < targetRatio) // Too tall: crop top/bottom
                        {
                            cropHeight = (int)(sourceWidth / targetRatio);
                            cropY = (sourceHeight - cropHeight) / 2;
                        }

                        using (Bitmap newImg = new Bitmap(targetWidth, targetHeight))
                        {
                            // Set explicit DPI so the document renders at exactly the right physical size.
                            newImg.SetResolution(dpi, dpi);

                            using (Graphics g = Graphics.FromImage(newImg))
                            {
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.SmoothingMode = SmoothingMode.HighQuality;
                                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                g.DrawImage(img, new Rectangle(0, 0, targetWidth, targetHeight),
                                    new Rectangle(cropX, cropY, cropWidth, cropHeight), GraphicsUnit.Pixel);
                            }
                            using (MemoryStream outMs = new MemoryStream())
                            {
                                newImg.Save(outMs, ImageFormat.Png);
                                return outMs.ToArray();
                            }
                        }
                    }
                }
            }
            catch { return imageBytes; } // Fallback to original if processing fails
        }


        #endregion
    }
}