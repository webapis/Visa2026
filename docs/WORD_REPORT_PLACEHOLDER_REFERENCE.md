# Word / Excel Report Placeholder Reference

> **Source of truth:** [`Visa2026.Module/BusinessObjects/Application.cs`](../Visa2026.Module/BusinessObjects/Application.cs) and [`Visa2026.Module/BusinessObjects/ApplicationItem.cs`](../Visa2026.Module/BusinessObjects/ApplicationItem.cs).  
> Every property listed here exists on one of those types. Most are `[NotMapped]` flatteners hidden from the normal detail UI; some **ApplicationItem** report getters are ordinary computed properties (same merge/validation path).  
> Update this document when you add or rename report placeholders on those BOs.

**Not covered here:** keys built only inside code-backed [`IWordReportDefinition`](../Visa2026.Module/Services/WordReports/) merge dictionaries (for example split ministry address lines `ProjectContract_Ministry_RecipientBlock_Line1`). See [`docs/WORD_REPORT_GENERATION_IDEA.md`](WORD_REPORT_GENERATION_IDEA.md) and per-template `*_map.md` under `Visa2026.Module/Resources/FormTemplates/`.

**User-template limitations (today):** `ProjectContract_Description`, `ProjectContract_Ministry_RecipientBlock`, and `ProjectContract_Ministry_FormOfAddress` on **Application** validate in Extract/Validate but **merge empty** — BO getters are stubs (`string.Empty`). Ministry letter content for those keys comes from **code-backed** reports (`IWordReportDefinition`) or static text in user `.docx` until the BO getters are wired to `Application.ProjectContract`.

Excel user templates use the **same property names**; see [`docs/EXCEL_PLACEHOLDER_REFERENCE.md`](EXCEL_PLACEHOLDER_REFERENCE.md).

---

## Example output column

Each table includes **Example output** — what users typically see **after merge**, not the `{{…}}` token.

| Convention | Meaning |
|------------|---------|
| Illustrative samples | Taken from ministry scans / `*_map.md` §12 golden values where available (e.g. Forma 16, şahsy kagyz, Çalık letters). |
| `(from …)` | Passthrough from master data on **Person**, **Passport**, **Visa**, lookups, etc. — your document shows whatever is stored. |
| *(empty)* | No source data → blank cell/paragraph. |
| Multiline | Line breaks in Excel/Word; see [Composite / multiline outputs](#composite--multiline-outputs) below. |

Template-specific golden QA values: **`Visa2026.Module/Resources/Templates/*_map.md`** §12. Preview without the app: `tools/PreviewWordReports`, `tools/ExcelTemplateSpike`.

---

## How to Use This Reference

### Template root

| Root business object | `{{ds.*}}` binds to | Row loop collection | `{{.*}}` binds to |
|----------------------|---------------------|---------------------|-------------------|
| **Application** | `Application` | `ApplicationItems` (often exposed as `rows` in merge data) | each **ApplicationItem** |
| **ApplicationItem** | that **ApplicationItem** | nested lists if the report defines them | same item | |

On **ApplicationItem-root** templates, header aliases `VisaPeriod_NameTm` and `VisaCategory_NameTm` mirror `Application_VisaPeriod_NameTm` / `Application_VisaCategory_NameTm`.

### Placeholder syntax

| Data | Syntax | Example token |
|------|--------|----------------|
| Header / scalar | `{{ds.PropertyName}}` | `{{ds.ApplicationDateText}}` |
| Row (inside loop) | `{{.PropertyName}}` | `{{.Person_FullName}}` |
| Conditional | `{?{ds.Property}}…{{/}}` | `{?{ds.Urgency_NameTm}}…{{/}}` |
| Photo (Word only) | `{{IMAGE:Person_Photo}}` | Inline photo in cell |

### Table loop pattern

```
{{#ds.rows}}
{{.RowNumber}}. {{.Person_LastName}} {{.Person_FirstName}} — {{.Passport_Number}}
{{/ds.rows}}
```

`{{#ds.rows}}` and `{{/ds.rows}}` must each be in **their own paragraph**. Some templates use `{{#ds.ApplicationItems}}` instead — the collection name comes from the report definition / user template seed, not from the BO.

### Photos

`Person_Photo` is `byte[]` on **ApplicationItem**. Use **`{{IMAGE:Person_Photo}}`** inside the item loop. Do not use plain `{{.Person_Photo}}` (prints `System.Byte[]`). See [`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`](USER_TEMPLATE_AUTHOR_GUIDE.md).

---

## Application — placeholders (`{{ds.*}}`)

Use when the template **root** is **Application**.

### Identity and date

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `ApplicationNumber` | `string` | `120` | Number only |
| `AppNumberPrefix` | `string` | `TRM` | Prefix from numbering profile |
| `FullApplicationNumber` | `string` | `TRM-2026-120` or `1/-120` | Depends on `ApplicationNumberingProfile` |
| `Year` | `int` | `2026` | |
| `Month` | `int` | `1` | |
| `ApplicationDate` | `DateTime` | `20.01.2026 00:00:00` | Prefer text in Word |
| `ApplicationDateText` | `string` | `20.01.2026` | **dd.MM.yyyy** |

### Company and signatory (application level)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Company_Code` | `string` | `CLK` | From company profile |
| `Application_Company_Name` | `string` | `Çalık Enerji Sanayi ve Ticaret A.Ş. Türk kärhanasynyň Türkmenistandaky şahamçasy` | |
| `Application_Company_Address` | `string` | `Aşgabat ş., Bitarap Türkmenistan şaýoly 538` | |
| `Application_Company_PhoneNumber` | `string` | `+993 12 …` | *(from profile)* |
| `Application_Company_Email` | `string` | `info@…` | *(from profile)* |
| `Application_Company_TaxInformation` | `string` | `TAX100000` | From company profile |
| `Application_Company_RegistrationDateText` | `string` | `02.02.2009` | Company **hasaba alyş** date (**dd.MM.yyyy**). Token `{{ds.ACRDT}}`. Not application date (`ApplicationDateText` / `ADAT`) |
| `Application_CompanyHead_FullName` | `string` | `Mehmet ÇIRAK` | Signatory |
| `Application_CompanyHead_PositionTm` | `string` | `Türkmenistandaky Şahamçasynyň müdiri` | |

Passport lines for the signatory are on **ApplicationItem** (`CompanyHead_Passport*`), not on **Application**.

### Application type, urgency, visa (header)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `ApplicationType_Name` | `string` | `App_Inv_And_WP` | Internal type name |
| `Urgency_NameTm` | `string` | `Gyssagly` or *(empty)* | When urgency not set |
| `VisaPeriod_NameTm` | `string` | `6 aý` | Turkmen period label |
| `VisaCategory_NameTm` | `string` | `köp gezeklik` | |

No `VisaType_NameTm` on **Application** — use item `Visa_TypeTm` in row loops.

### Project and ministry

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `ProjectContract_Description` | `string` | *(empty)* in user templates | **Stub** on `Application` today — code-backed letters use `ProjectContract.Description` via `IWordReportDefinition`; user `.docx` gets blank until BO is wired |
| `ProjectContract_Ministry_RecipientBlock` | `string` | *(empty)* in user templates | **Stub** — ministry block from `ProjectContract` in code-backed reports only |
| `ProjectContract_Ministry_FormOfAddress` | `string` | *(empty)* in user templates | **Stub** — salutation from contract ministry leg in code-backed reports only |

### Migration service

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `MigrationService_NameTm` | `string` | `Döwlet migrasiýa gullugy` | |

Migration **code** on items: `Application_MigrationServiceCode` → e.g. `TDMGAS`.

### Family / sponsor (application level)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `FamilyMember_Relationship_NameTm` | `string` | `adamsynyň` / `aýalynyň we çagasynyň` | Genitive list. Short **FMRLH** (relationship only) or **FMREL** (joined). 1 FM → `aýalynyň`; 3 → `aýalynyň, çagasynyň we oglunyň` |
| `SponsoringEmployee_FullName` | `string` | `Ali Enes Yetkin` | Short **SPFNM**. First roster person with a sponsor (one sponsor per letter) |
| `SponsoringEmployee_PositionTm` | `string` | `Türkmenistandaky şahamça müdiriniň orunbasary` | Short **SPPOS** (header). Row sponsor position remains **PSEP** |
| `FamilyMember_SponsorPhraseTm` | `string` | `aýalynyň we çagasynyň (Ali Enes Yetkin-… wezipesi)` | Short **FMSPH**. `{FMREL} ({SPFNM}-{SPPOS})`; no spaces around `-` |

### Business trip (application header)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `BusinessTripStartDate` | `DateTime?` | `01.03.2026` | Raw |
| `BusinessTripEndDate` | `DateTime?` | `15.03.2026` | Raw |
| `BusinessTripStartDateText` | `string` | `01.03.2026` | Short code **BTSD**. **dd.MM.yyyy**. Keep `-den` in the Word |
| `BusinessTripEndDateText` | `string` | `15.03.2026` | Short code **BTED**. Keep `-ne` in the Word |
| `BusinessTripDurationDays` | `int?` | `15` | Short code **BTDCNT**. Inclusive |
| `BusinessTripDurationDaysText` | `string` | `iki` | Short code **BTDCTX**. Turkmen words |
| `Purpose` | `string` | *(free text)* | Short code **BTPRP**. Case summary Purpose, not the lookup |
| `BusinessTripPurpose_NameTm` | `string` | *(lookup NameTm)* | Do not use for the Maksady paragraph |
| `FromCityName` | `string` | `Aşgabat şäheri` | Origin city `NameTm` (`FromCity`) |
| `FromRegionName` | `string` | `Mary welaýaty` | `FromRegion.NameTm`, else `FromCity.Region` |
| `FromRegionName_Genitive` | `string` | `Mary welaýatynyň` | Add-list **From Region**. Short code **BTFRG** |
| `FromCityName_Ablative` | `string` | `Mary etrabyndan` | Add-list **From City**. Short code **BTFCT** |
| `ToCityName` | `string` | `Akbugdaý etraby` | `ToCity.NameTm`, else obsolete `City` |
| `ToRegionName` | `string` | `Ahal welaýaty` | `ToRegion.NameTm`, else obsolete `Region` |
| `ToRegionName_Genitive` | `string` | `Ahal welaýatynyň` | Add-list **To Region**. Short code **BTTRG** |
| `ToCityName_Dative` | `string` | `Akbugdaý etrabyna` | Add-list **To City**. Short code **BTTCT** |
| `MovementPermitLocation_NameTm` | `string` | *(lookup)* | |
| `BorderZoneLocation_NameTm` | `string` | `Daşoguz welaýaty` | App-level catalog text |

### Person counts (Turkmen words)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `TotalPersonCount` | `int` | `3` | Short code **TPCNT**. `ApplicationItems` collection count (no soft-delete filter on getter) |
| `TotalPersonCountText` | `string` | `üç` | Short code **TPCTX**. Turkmen words (`bir`, `iki`, …) |
| `CancelPersonCount` | `int` | `2` | Same item set as `TotalPersonCount` |
| `CancelPersonCountText` | `string` | `iki` | |
| `CancelVisaCount` | `int` | `3` | Short code **CVCNT**. Distinct People & links Visa pins; else CurrentVisa + NextVisa per line |
| `CancelVisaCountText` | `string` | `üç` | Short code **CVCTX** |
| `CancelWPCount` | `int` | `4` | |
| `CancelWPCountText` | `string` | `dört` | |
| `CancelInvCount` | `int` | `2` | Short code **CICNT**. Linked InvitationItem pins; two people on one invitation header count as two |
| `CancelInvCountText` | `string` | `iki` | Short code **CICTX** |
| `TargetApplicationNumber` | `string` | `7/3722` | Short code **SRNUM**. Seretmezlik only: result number of the chosen ministry process on the source case |
| `TargetApplicationDateText` | `string` | `22.09.2026` | Short code **SRDAT**. Seretmezlik only: date of that chosen ministry process |
| `TargetVisaPeriod_NameTm` | `string` | `6 (alty) aý` | Short code **SRVPR**. Seretmezlik only: visa period of the source case |
| `TargetPersonCount` | `int` | `16` | Short code **SRCNT**. Seretmezlik only: people on the source case, not the Seretmezlik roster |

---

## ApplicationItem — placeholders (`{{.*}}` or `{{ds.*}}` on item-root)

Use **`{{.Property}}`** inside `{{#ds.rows}}` when the root is **Application**.  
Use **`{{ds.Property}}`** when the root is **ApplicationItem**.

`RowNumber` is set at merge time (1, 2, 3, …).

### Person

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `RowNumber` | `int` | `1` | Merge index |
| `Person_FullName` | `string` | `Yetkin Didem` | |
| `Person_LastName` | `string` | `Yetkin` | |
| `Person_FirstName` | `string` | `Didem` | |
| `Person_MiddleName` | `string` | *(optional)* | Short **PMNM** |
| `Person_GenderTm` | `string` | `Aýal` | Short **PGND** |
| `Person_GenderInitialTm` | `string` | `E` | Short **PGNI** (first letter only: `E` Erkek, `A` Aýal) |
| `Person_MaritalStatusTm` | `string` | `Nikaly` | Short **PMST** |
| `Person_BirthPlace` | `string` | `Türkiye/Gaziantep` | Short **PBPL** |
| `Person_DateOfBirth` | `DateTime?` | `18.01.1977` | |
| `Person_DateOfBirthText` | `string` | `18.01.1977` | Short **PDBT** |
| `Person_NationalityCode` | `string` | `TUR` | Short **PNAT** |
| `Person_NationalityTm` | `string` | `Türkiýe` | Short **PNTM** (name; Sanaw **Raýatlygy** column is **PNAT** code) |
| `Person_CountryOfBirthCode` | `string` | `TUR` | Short **PCBC** |
| `Person_CountryOfBirthTm` | `string` | `Türkiýe` | Short **PCBT** — Sanaw birth-country name |
| `Person_ForeignAddress` | `string` | `Emek mahallesi … gaziantep` | |
| `Person_ForeignAddressCountryCode` | `string` | `TUR` | |
| `Person_ForeignAddressWithCountry` | `string` | `TUR, Emek mahallesi …` | |
| `Person_PreviousWorkplacesInTurkmenistan` | `string` | `Ýok` | Şahsy kagyz **Türkmenistanda öňki işlän ýerleri**; empty when unset |
| `Person_VisaApplicationFamilyMembersText` | `string` | `Name; 23.05.1985; ayaly; TUR` | Short **PVFM** — raw employee manual family block; family-member rows use the sponsor. Not **SKFM** |
| `Person_Photo` | `byte[]` | *(image)* | `{{IMAGE:Person_Photo}}` |
| `Person_IsEmployee` | `bool` | `false` | FM line |
| `Person_RelationshipTm` | `string` | `ayaly` | To sponsor; short **PREL** |
| `Person_SponsoringEmployeeFullName` | `string` | `Ali Enes Yetkin` | Roster row; short **PSEF** (not header **SPFNM**) |
| `Person_SponsoringEmployeePositionTm` | `string` | `… müdiriniň orunbasary` | Short **PSEP** |

### Position

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Position_PositionTm` | `string` | `Taslamanyň dolandyryş müdiri` | |
| `Position_DepartmentTm` | `string` | *(department NameTm)* | |
| `Position_NameTm` | `string` | Same as `Position_PositionTm` | Business-trip alias |

### Passport (current)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Passport_Number` | `string` | `U36556957` | Short `{{.PPN}}` |
| `Passport_TypeTm` | `string` | `P - MILLI PASPORT` | `PassportType.NameTm`. Short `{{.PPTP}}` |
| `Passport_PersonalNumber` | `string` | `11402573788` | |
| `Passport_Authority` | `string` | `Ankara` | Short `{{.PPAT}}` |
| `Passport_IssueDate` | `DateTime?` | `20.05.2024` | |
| `Passport_IssueDateText` | `string` | `20.05.2024` | |
| `Passport_ExpirationDate` | `DateTime?` | `20.05.2034` | |
| `Passport_ExpirationDateText` | `string` | `20.05.2034` | |
| `Passport_CountryCode` | `string` | `TUR` | `IssuedCountry.Code`. Short `{{.PPCC}}` |
| `Passport_CountryTm` | `string` | `Türkiýe` | `IssuedCountry.NameTm`. Short `{{.PPCT}}` |

### Passport (previous)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `PreviousPassport_Number` | `string` | `…` | *(if set)* |
| `PreviousPassport_PersonalNumber` | `string` | `…` | |
| `PreviousPassport_Authority` | `string` | `…` | |
| `PreviousPassport_IssueDate` | `DateTime?` | `01.01.2020` | |
| `PreviousPassport_IssueDateText` | `string` | `01.01.2020` | |
| `PreviousPassport_ExpirationDate` | `DateTime?` | `01.01.2030` | |
| `PreviousPassport_ExpirationDateText` | `string` | `01.01.2030` | |
| `PreviousPassport_CountryCode` | `string` | `TUR` | |
| `PreviousPassport_CountryTm` | `string` | `Türkiýe` | |

### Visa (current / cancel stacks)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Visa_Number` | `string` | `A1688318` | |
| `Visa_ProcessNumber` | `string` | `CO0200117` | Short **VCON**. CO number of the case that issued the visa; falls back to the copy on the visa |
| `Visa_IssueDate` | `DateTime?` | `20.01.2026` | |
| `Visa_IssueDateText` | `string` | `20.01.2026` | |
| `Visa_StartDate` | `DateTime?` | `20.01.2026` | |
| `Visa_StartDateText` | `string` | `20.01.2026` | |
| `Visa_ExpirationDate` | `DateTime?` | `06.07.2026` | |
| `Visa_ExpirationDateText` | `string` | `06.07.2026` | |
| `Visa_IssuedPlaceTm` | `string` | `Aşgabat şäher howa menzilindäki MGP` | |
| `Visa_CategoryTm` | `string` | `köp gezeklik` | |
| `Visa_TypeTm` | `string` | `FM` | |
| `Visa_NumberAndType` | `string` | `A1688318 köp gezeklik` | Space-separated |
| `Visa_DurationFrequencyBlock` | `string` | See [multiline](#composite--multiline-outputs) | Excel: enable wrap |
| `CancelVisa_NumberBlock` | `string` | See [multiline](#composite--multiline-outputs) | Current then next visa |
| `CancelVisa_StartDateBlock` | `string` | See [multiline](#composite--multiline-outputs) | |
| `CancelVisa_ExpirationDateBlock` | `string` | See [multiline](#composite--multiline-outputs) | |

### Address of residence

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Address_FullAddress` | `string` | `Aşgabat şäheriniň 1958-nji (Andalyp) köçesi jaý-86, öý-114` | |
| `Address_Type` | `string` | `Permanent` | Enum name |
| `Address_ExpirationDate` | `DateTime?` | *(optional)* | |
| `Address_ExpirationDateText` | `string` | `31.12.2026` | |
| `Address_RegionTm` | `string` | `Aşgabat` | `CurrentAddressOfResidence.Region.NameTm` when set |
| `Address_CityTm` | `string` | `Aşgabat şäheri` | `CurrentAddressOfResidence.City.NameTm` when set |

### Travel / check-in movement (item)

Registration line fields on the roster (`TravelDate`, `CheckPoint`). Distinct from linked **Travel history**.

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Travel_Date` | `DateTime?` | `20.01.2026` | |
| `Travel_DateText` | `string` | `20.01.2026` | Short **TRDT** |
| `Travel_PurposeOfTravelTm` | `string` | `Position_PositionTm` (alias; not a purpose lookup) | Not Forma 16 §8 |
| `Travel_CheckPointTm` | `string` | `Aşgabat … MGP` | Short **TRCK** |

### Travel history (People & links)

Case-linked `TravelHistory` (latest linked row). Short codes in the **Travel history** group. Pack `PersonTravelHistory` (profile **Travel history** toggle).

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `TravelHistory_Kind` | `string` | `Entry` | MovementType, else TravelType. Short **THKD**. People & links Kind |
| `TravelHistory_DateText` | `string` | `20.07.2026` | Short **THDT**. People & links Date |
| `TravelHistory_CheckPointTm` | `string` | `Aşgabat şäher howa menzilindäki MGP` | Short **THCP** |
| `TravelHistory_PlaceTm` | `string` | `Aşgabat şäher howa menzilindäki MGP` | Checkpoint, else city. Short **THPL**. People & links Check point |
| `TravelHistory_TravelType` | `string` | `External` | Internal / External. Short **THTP** |
| `TravelHistory_CountryTm` | `string` | `Türkiýe` | External. Short **THCN** |
| `TravelHistory_RegionTm` | `string` | `Ahal welaýaty` | Internal. Short **THRG** |
| `TravelHistory_CityTm` | `string` | `Aşgabat şäheri` | Internal. Short **THCT** |
| `TravelHistory_Notes` | `string` | | Short **THNT** |

### Registration / Forma 16 (item)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Registration_GelmeginMaksadyTm` | `string` | **Employee:** `Türkmenistandaky şahamça müdiriniň orunbasary` · **FM:** `Türkmenistandaky şahamça müdiriniň orunbasary-Ali Enes Yetkin-ayaly` | §8; dash-separated FM line |

### Contract and company (item)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Contract_Salary` | `string` | `5000` | Amount text from salary |
| `Contract_SalaryText` | `string` | `5000` | Same as `Contract_Salary`. Short **CSAL** |
| `Contract_StartDateText` | `string` | `06.07.2026` | From current visa expiry. Short **CSDT** |
| `Contract_ExpirationDateText` | `string` | `06.01.2027` | + visa period months. Short **CEDT** |
| `Contract_PeriodFallbackText` | `string` | `Rugsatnamanyň başlaýan gününden 6 aý möhleti bilen güýje girer.` | When no current visa |
| `Salary_CurrencyCode` | `string` | `USD` | Short **CCUR**. Same yellow as **CSAL** on `1.667.00 USD` |
| `Application_CompanyAddress` | `string` | `Aşgabat ş., Bitarap Türkmenistan şaýoly 538` | Item-level; no underscore |

### Work duty

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `WorkDuty_Description` | `string` | *(duty text)* | Short **WDUT**. Person's current `WorkDuty.Description`; empty when the profile disables the Position pack |

### Education

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Education_GraduationYear` | `string` | `2002` | Short **EGYR** |
| `Education_LevelTm` | `string` | `Ýokary` | Short **EGLV** |
| `Education_InstitutionName` | `string` | `Gündogar mediterian uniwersiteti` | NameTm-first; short **EGIN** |
| `Education_SpecialtyTm` | `string` | `elektrik-elektronika inženerçiligi` | Short **EGSP** |
| `Education_CountryCode` | `string` | `TUR` | Short **EGCC** |
| `Education_LevelAndInstitutionTm` | `string` | `Ýokary, Gündogar mediterian uniwersiteti` | Comma if both set; short **EGIY** |

### Work permit

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `WorkPermit_Number` | `string` | `1430/7` | Short **WPNM**. Linked WorkPermitItem number |
| `WorkPermit_ASNumber` | `string` | `COO01884433` | Short **WPAS**. Linked item AS-№ (not cancel **CWAB**) |
| `WorkPermit_StartDateText` | `string` | `01.01.2026` | Short **WPST** |
| `WorkPermit_ExpirationDate` | `DateTime?` | `31.12.2026` | |
| `WorkPermit_ExpirationDateText` | `string` | `01.01.2027` | Short **WPED**. People & links Valid to / *Rugsat edilen möhleti* |
| `WorkPermit_WorkPermittedLocations` | `string` | `Aşgabat şäheri` | Short **WPLC**. Linked item locations, not case **AWPLC** |
| `PreviousWorkPermit_Number` | `string` | `…` | |
| `PreviousWorkPermit_ExpirationDateText` | `string` | `31.12.2025` | |

### Invitation

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Invitation_Number` | `string` | `COO02058777` | Short **INVN**. Change-invitation Ýüztutma: one invitation per case — `{{ds.INVN}}` in the paragraph. Row `{{.INVN}}` on sanaw. |
| `Invitation_StartDateText` | `string` | `02.03.2026` | Issued / resmileşdirilen (`Invitation.IssuedDate`). Short **INVS** — `{{ds.INVS}}` |
| `Invitation_ExpirationDateText` | `string` | `30.06.2026` | Short **INVE** — `{{ds.INVE}}` |
| `PreviousInvitation_Number` | `string` | `…` | |
| `PreviousInvitation_StartDateText` | `string` | `…` | |
| `PreviousInvitation_ExpirationDateText` | `string` | `…` | |

### Medical record

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `MedicalRecord_Number` | `string` | `…` | |
| `MedicalRecord_IssueDate` | `DateTime?` | `01.01.2026` | |
| `MedicalRecord_ExpirationDate` | `DateTime?` | `01.01.2027` | |
| `MedicalRecord_ExpirationDateText` | `string` | `01.01.2027` | |

### Application reference (from parent application)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Application_FullNumber` | `string` | `1/-120` | |
| `Application_VisaPeriod_NameTm` | `string` | `6 aý` | |
| `VisaPeriod_NameTm` | `string` | `6 aý` | Item-root alias |
| `Application_VisaCategory_NameTm` | `string` | `köp gezeklik` | |
| `VisaCategory_NameTm` | `string` | `köp gezeklik` | Item-root alias |
| `BorderZoneLocation_NameTm` | `string` | `Daşoguz welaýaty` | Per-line |
| `Application_BorderZoneLocation_NameTm` | `string` | Same as above | |
| `Application_WorkPermitLocation_NameTm` | `string` | `Aşgabat şäheri, Mary welaýaty` | Short **AWPLC**. Case summary Work permit location, same value on every roster row. Not WPLC / CWLB. Row `{{.AWPLC}}` only |
| `RequestedWorkPermitLocation` | `string` | `Akbugdaý etraby, Mary etraby` | Short **PWPLC**. Linked Records **Soralýan iş rugsady ýeri** for that person on this case. Not AWPLC / WPLC. Row `{{.PWPLC}}` only |
| `Application_DateText` | `string` | `20.01.2026` | |
| `Application_MigrationServiceCode` | `string` | `TDMGAS` | |
| `Application_RegistrationDateText` | `string` | `20.01.2026` | Item registration date |
| `Application_SponsorName` | `string` | `Çalık Enerji … şahamçasy` | Company |
| `Application_SponsorSignatory` | `string` | `Mehmet ÇIRAK` | |

### Signatory, representative, registry (item)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `CompanyHead_FullName` | `string` | `Mehmet ÇIRAK` | |
| `CompanyHead_PositionTm` | `string` | `Türkmenistandaky Şahamçasynyň müdiri` | |
| `Application_CompanyHead_FullName` | `string` | `Mehmet ÇIRAK` | Alias |
| `Application_CompanyHead_PositionTm` | `string` | `… müdiri` | Alias |
| `CompanyHead_PassportNumber` | `string` | `…` | If signatory is expat |
| `CompanyHead_PassportAuthority` | `string` | `…` | |
| `CompanyHead_PassportIssueDateText` | `string` | `15.03.2020` | |
| `CompanyHead_PassportExpirationDateText` | `string` | `19.02.2034` | Signatory passport expiration (`CHPE`) |
| `CompanyHead_PassportLine` | `string` | `U1234567, …, 15.03.2020ý.` | One line |
| `Representative_FullName` | `string` | `…` | |
| `Representative_PassportLine` | `string` | `…` | |
| `Representative_Phone` | `string` | `+993 …` | |
| `Application_CompanyRegistryAddressLine` | `string` | `№123 … 01.01.2020 Aşgabat ş. … +993 …` | Tax + address + phone |

### Business trip address (item)

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `BusinessTripAddress_FullAddress` | `string` | `Mary welaýaty, …` | Short code **BTAD**. Sanaw *Iş saparynda boljak salgysy* |

### PDF visa application (XFA) — item

Also valid in **Word/Excel user templates** (same getters as XFA PDF fill). PDF field detail: `Visa2026.Module/Resources/Pdf field reference .md`.

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `Pdf_EducationPlaceOfStudy` | `string` | `TUR, Gündogar mediterian uniwersiteti` | Item 21 — `{Education_CountryCode}, {Education_InstitutionName}`; either part may be omitted |
| `Pdf_FamilyMembersAggregateText` | `string` | See [multiline](#composite--multiline-outputs) | Employee household (one block) |
| `Pdf_FamilyMembersMaritalLine1` | `string` | See [below](#pdf-family-members-marital-lines) | Maşgala ýagdaýy line 1 (split across three PDF lines) |
| `Pdf_FamilyMembersMaritalLine2` | `string` | See [below](#pdf-family-members-marital-lines) | Line 2 |
| `Pdf_FamilyMembersMaritalLine3` | `string` | See [below](#pdf-family-members-marital-lines) | Line 3; country code on last segment |
| `Pdf_SpouseLastName` | `string` | `Erol` | |
| `Pdf_SpouseFirstName` | `string` | `Firuza` | |
| `Pdf_SpouseAdditional` | `string` | `Mine, 23.05.1985` | Middle + DOB |
| `Pdf_AccompanyingFullName` | `string` | `Nil Erol` | |
| `Pdf_AccompanyingNationalityCode` | `string` | `TUR` | |
| `Pdf_AccompanyingDetail1` | `string` | `gyzy` | Relationship |
| `Pdf_AccompanyingDetail2` | `string` | `03.07.2014` | DOB |
| `Pdf_AccompanyingDetail3` | `string` | `U…` | Passport no. |
| `Pdf_AccompanyingDetail4` | `string` | `…` | Personal no. |

### Şahsy kagyz / FM sanawy — item

| Property | Type | Example output | Notes |
|----------|------|----------------|--------|
| `SahsyKagyz_FamilyStatusText` | `string` | `ayaly-Firuza Mine Erol 23.05.1985ý. TUR., gyzy-Nil Erol 03.07.2014ý. TUR.` | Maşgala ýagdaýy (**SKFM**). Source is **PVFM** / `VisaApplicationFamilyMembersText` |
| `Person_PreviousWorkplacesInTurkmenistan` | `string` | `Ýok` | Türkmenistanda öňki işlän ýerleri (`PWTM`) |
| `FM_EducationLevelAndInstitutionTm` | `string` | `Orta, Orta mekdep` / `Çaga` | Short **FMEIY**. Child (age < 18 or MaritalStatus Çaga) → `Çaga`; adult FM → Education BO when set, else `Orta, Orta mekdep`; employee → real education |
| `FM_EducationLevelTm` | `string` | `Çaga` / `Orta` | Level-only helper; prefer **FMEIY** for sanaw Bilimi column |
| `FM_SpecialtyTm` | `string` | `Orta bilim` / `Çaga` | Short **FMESP**. Same child rule; adult FM → specialty when set, else `Orta bilim`; employee → real specialty |
| `FM_WezipesiTm` | `string` | `Zähmeti goramak we tehniki howpsuzlyk boýunça başlyk Bóra Yolcu-ň gyzy` | Short **FMWZP**. FM: sponsor position + name-ň relationship; employee: position only |

---

## Composite / multiline outputs

These properties embed **line breaks** (`Environment.NewLine`). In Excel, enable **wrap text** on the column.

### `Visa_DurationFrequencyBlock` (Gurlusyk / ministry Excel)

Merged cell shows **four lines** (blank lines omitted):

```
20.01.2026
06.07.2026
(A1688318)
köp gezeklik
```

### `CancelVisa_NumberBlock` / `StartDateBlock` / `ExpirationDateBlock`

When **CurrentVisa** and **NextVisa** are both set, **same row**, stacked:

```
A1688318
B2200001
```

(Same pattern for start/end date blocks with `dd.MM.yyyy` per line.)

### `Pdf_FamilyMembersAggregateText`

Comma-separated Maşgala ýagdaýy block (item 18 area), one segment per family member:

```
AYALY ESRA AKSOY 12.10.1989, OGLY YUSUF METE AKSOY 06.12.2012, GYZY ASYA AKSOY 26.03.2016 TUR.
```

(Manual `VisaApplicationFamilyMembersText` or master `FamilyMembers` when master list is non-empty.)

### Pdf family members marital lines

Same household data as `Pdf_FamilyMembersAggregateText`, split for the three XFA item-18 lines (`_181`–`_183`). Each line is `REL NAME DATE` segments (country code on the last segment of line 3), e.g.:

```
AYALY ESRA AKSOY 12.10.1989
OGLY YUSUF METE AKSOY 06.12.2012
GYZY ASYA AKSOY 26.03.2016 TUR.
```

(Source: employee `FamilyMembers` or `VisaApplicationFamilyMembersText` via `VisaFamilyMemberLinesHelper`.)

### Letter body with counts (application header)

Template static text + placeholders, e.g. cancel-visa letter:

```
… 1 (bir) sany daşary ýurt raýatynyň 1 (bir) sany wizasyny ýatyrmagyňyzy …
```

Person count next to *daşary ýurt raýaty* uses `{{ds.TPCNT}}` / `{{ds.TPCTX}}` (`TotalPersonCount`). Visa-cancel count next to *wizasy ýatyrmak* uses `{{ds.CVCNT}}` / `{{ds.CVCTX}}` (`CancelVisaCount`). Long names `CancelPersonCount` / `CancelVisaCount` still merge if typed.

---

## Common patterns

### Letter header (merged output)

**User templates** — use static ministry addressee text until BO getters are wired; `ProjectContract_*` placeholders merge blank today (see **User-template limitations** in the header).

**Code-backed ministry letters** — example merged output:

```
TRM-2026-042
20.01.2026
Türkmenenergo
…

Hormatly Durdu Baýjanowiç!
```

Tokens (code-backed / future wired BO):

```
{{ds.FullApplicationNumber}}
{{ds.ApplicationDateText}}
{{ds.ProjectContract_Ministry_RecipientBlock}}

Hormatly {{ds.ProjectContract_Ministry_FormOfAddress}}!
```

### Signatory block

```
Türkmenistandaky Şahamçasynyň müdiri              Mehmet ÇIRAK
```

### Table row (merged)

```
1. Yetkin D. U36556957
```

### Conditional urgency

When `Urgency_NameTm` is set:

```
Artykmaç çalt okatmak üçin — Gyssagly
```

---

## Source files

| Business object | File |
|-----------------|------|
| `Application` | `Visa2026.Module/BusinessObjects/Application.cs` |
| `ApplicationItem` | `Visa2026.Module/BusinessObjects/ApplicationItem.cs` |

## Related documentation

- [`docs/WORD_REPORT_GENERATION_IDEA.md`](WORD_REPORT_GENERATION_IDEA.md) — architecture and code-backed reports
- [`docs/EXCEL_PLACEHOLDER_REFERENCE.md`](EXCEL_PLACEHOLDER_REFERENCE.md) — Excel list templates
- [`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`](USER_TEMPLATE_AUTHOR_GUIDE.md) — authoring workflow, Extract/Validate
- [`docs/USER_REPORT_MAP_STANDARD.md`](USER_REPORT_MAP_STANDARD.md) — per-template §12 golden values
- [`.cursor/skills/visa2026-word-reports/SKILL.md`](../.cursor/skills/visa2026-word-reports/SKILL.md) — code-backed Word reports skill
