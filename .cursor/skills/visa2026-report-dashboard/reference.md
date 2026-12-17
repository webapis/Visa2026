# Report Dashboard — Reference

## Complete file map

### Visa2026.Module

| File | Role |
|------|------|
| `Services/ReportDashboard/ReportDashboardModels.cs` | All DTOs and enums: `ReportDashboardCategory`, `ReportDashboardPersonType`, `ReportDashboardPreviewRow`, `ReportDashboardPanelData`, `ReportDashboardSnapshot`, `ReportDashboardSubReport`, `ReportDashboardStatusBucket`, `ReportDashboardProjectChip` |
| `Services/ReportDashboard/ReportDashboardCatalog.cs` | Static catalog: `CategoryLabel`, `SubReports`, `DefaultSubReport`, `TableHeaders`, `ResolveListViewTarget` / `UsesVisaAppProgressListView` / `UsesVisaBoListView`, `ExcelTemplateNameHint(category, subReport)`, `BuildListCriteria(..., subReport)`, `ToPersonRole`, `Categories` list |
| `Services/ReportDashboard/IReportDashboardQueryService.cs` | Interface: `LoadSnapshot(objectSpace, months)` and `LoadPanel(objectSpace, personType, category, projectKey, months, subReport)` |
| `Services/ReportDashboard/ReportDashboardMockQueryService.cs` | Prototype implementation with hardcoded rows. Add new category/sub-report mock data here first. |
| `Services/ReportDashboard/ReportDashboardQueryService.cs` | Real EF implementation. One `Load[Category]()` private method per category. |
| `Services/ReportDashboard/ReportDashboardProfileInstanceQuery.cs` | Profile-first `IQueryable` filters (`ProgressRoute`, `ProduceInvitation`, Registration `ActionFamily`) with ApplicationType fallback |
| `Services/ReportDashboard/ReportDashboardRosterQueryHelper.cs` | M2M roster helpers for registration on-process, travel, passport/address counts. Registration on-process includes `People.ProjectContract` (shadow FK; `AsNoTracking` cannot lazy-load it). |
| `Services/ReportDashboard/ReportDashboardExcelTemplateService.cs` | Company invitation workbook: canonical key, load, export, admin-only save. Not `UserReportTemplate`. |
| `Services/ReportDashboard/ReportDashboardExcelTemplateWorkbook.cs` | Starter sheet, `DashboardHeader` / `DashboardSample` names, column-count check, fill by index |
| `Services/ReportDashboard/ReportDashboardInvitationTableExcel.cs` | Cell text for Active Invitation and Invitation Process exports |
| `BusinessObjects/ReportDashboardExcelTemplate.cs` | Persistent company template. `[NavigationItem(false)]`. No `[FileAttachment]`. |
| `DatabaseUpdate/ReportDashboardExcelTemplateSchemaSql.cs` | Startup `CREATE TABLE` when `ModuleInfo` skips schema |
| `BusinessObjects/ReportDashboard/ReportDashboardHost.cs` | Non-persistent XAF host object. No changes needed for new reports. |
| `Controllers/ReportDashboardNavigationController.cs` | Navigates to the Dashboard detail view on startup. |
| `DatabaseUpdate/ReportDashboardDetailViewUpdater.cs` | Hides the property label in the XAF DetailView. |
| `DatabaseUpdate/ReportDashboardModelUpdater.cs` | Registers the Dashboard DetailView in the XAF model. |
| `Editors/ReportDashboardEditorAliases.cs` | String constant `Dashboard` for the editor alias. |
| `SqlViews/` | One `.postgres.sql` **per subreport** (`vw_rd_{category}_{subreport}`); shared base/wrapper allowed for (P)/(V). PostgreSQL only — the SQL Server `.sql` twins and `SqlViewsUpdater` are removed. Roster-bodied views are placeholders redirected by `ReportDashboardSqlViewResource.Load` to `ReportDashboardPostgresRosterSql`. |

### Visa2026.Blazor.Server

| File | Role |
|------|------|
| `Editors/ReportDashboardModel.cs` | `ComponentModelBase` subclass. Properties: `PersonType`, `Category`, `SubReport`, `ProjectKey`, `ChartView`, `DateRangeMonths`, `ShowAllView`, `Panel`, `AllPanels`, `Snapshot`, plus EventCallbacks for each. |
| `Editors/ReportDashboardPropertyEditor.cs` | `BlazorPropertyEditorBase` + `IComplexViewItem`. Creates the model, calls `Refresh()` on every user action. `Refresh()` loads `AllPanels` (overview) or single `Panel` (detail). |
| `Editors/ReportDashboardComponent.razor` | UI: overview grid, sub-report tabs, bar/pie/list chart, preview table, project chips, period picker. Category choice is the main left menu. |
| `wwwroot/css/report-dashboard.css` | All styles. Key sections: `.rd-overview-grid`, `.rd-overview-card`, `.rd-overview-mini-chart`, `.rd-bar-rows`, `.rd-pie-wrap`, `.rd-sub-tabs`. |
| `Startup.cs` | Service registration. Swap mock/real here. `ReportDashboardExcelTemplateSchemaSql.ApplyIfMissing` in both startup sites. |

---


---

## Preview ↔ SQL view ↔ XAF ListView contract (all categories)

Canonical short form: `SKILL.md` § Preview ↔ SQL view ↔ XAF ListView.

### Rules (verbatim intent)

- SQL view created for a subreport is the **source of truth** for that subreport’s XAF ListView.
- Each subreport has its **own** SQL view and **own** XAF ListView.
- ListView **columns** and **total returned items** must match that subreport’s Preview table (same filters).
- ListView **caption** = subreport Label.
- Open in Excel = **same population** as Preview / ListView.
- **Open selected in Excel** (next to Refresh) writes one workbook. The officer checks Invitation, Work Permit, and Visa reports. Each checked report is one sheet from that report’s own template. Person type and project apply. The table search box does not. A checked report with no rows still gets its header sheet. Sheet names are at most 31 characters, so `hazır kullanılabilecek davetiye` is shortened by one letter.

### Column contract

`ReportDashboardCatalog.TableHeaders(category, subReport)` defines the officer-facing column set.

- Preview table headers must match those labels (order matters for UX).
- XAF ListView layout columns must match the same set (hide raw GUIDs / helper fields used only for criteria or FKs).
- **DetailView links (native XAF):** Open ListView columns for domain objects must be **browsable navigations** (`Person`, `Passport`, `Visa`, `Application`, …), not scalar strings. XAF only renders clickable object links for reference properties.
  - Preview loaders keep reading scalars (`PersonName`, `PassportNumber`, `VisaNumber`, `ApplicationNumber`) — mark those `[Browsable(false)]` so they do not appear as ListView columns.
  - ListView `ColumnInfo` must point at the navigations (`Person` / `Passport` / `Visa` / `Application`), which **replace** the matching Preview text column (same meaning).
  - Never put `ColumnInfo` on a `[Browsable(false)]` member (`DxGridListEditor.AddColumnCore` NRE — no `ModelMember`).
  - When the view row key **is** the domain object (e.g. Active/Validity/Extension Required row `ID` = `Visa.ID`), expose `Visa` with FK = `ID` and wire EF `HasOne(...Visa).HasForeignKey(t => t.ID)`.
  - Do **not** invent custom hyperlink editors for this; use navigations.

### Population / Total parity

Same inputs must yield the same Total:

| Input | Must match |
|-------|------------|
| Person type tab | Yes |
| Project chip | Yes |
| Subreport key | Yes |
| One last valid visa/permit (when shown) | Yes |
| Include archived / process flags / valid-visa-only (when shown) | Yes |

Charts may regroup rows via `Status` / `StatusCssClass`; they must **not** change Total relative to Preview/ListView.

### (P)/(V) shared population

When two subreports differ only by chart axis (Status) but share the same people/rows:

1. Implement shared population once (base view or shared SQL fragment).
2. Still create **two public** views with key-aligned names (thin wrappers / different `StatusLabel` expression as needed).
3. Still create **two** ListViews (captions = each Label).

### Forbidden Open ListView targets

Do not use editable/domain ListViews as dashboard drill-down for a promoted subreport:

- `Visa_ListView`, `VisaExtensionStatus_ListView`, `ApplicationItem_ListView`, etc. — unless the category is still mock and explicitly temporary (`Travel` currently uses `Person_ListView`).

### Wiring

- `ResolveListViewTarget(category, subReport)` → dedicated `*_ListView` + BO type for that subreport.
- `BuildListCriteria(...)` must mirror the preview loader filters for that subreport (bake fixed population filters into the view when possible so ListView criteria cannot drift).
- Permissions: Users/officer roles need **Read** on each dashboard BO.

### Transitional debt

Shared Visa surfaces (`vw_rd_visa_by_period` for Active P+V, `vw_rd_visa_app_progress` for Extension + Result, etc.) are **legacy sharing**. New work and any rework of those tabs must split to one view + one ListView per subreport.

## ReportDashboardPreviewRow fields

```csharp
public Guid?   RecordId       // person or document Oid
public string  Name           // person full name
public string  Project        // project contract name
public string  ColumnA        // category-specific (e.g. visa number, invitation number)
public string  ColumnB        // category-specific (e.g. expiry date)
public string  Status         // chart grouping label (e.g. "Expiring (<30 days)")
public string  StatusCssClass // st-approved | st-pending | st-expiring | st-cat-1..5
```

The `Status` field is what drives chart buckets. The Razor component groups rows by `Status` to build bar/pie/list chart data. Make sure mock and real data set `Status` to the **display label**, not a code.

---

## Mock service pattern

```csharp
// In LoadPanel switch:
(ReportDashboardCategory.MyCategory, "my-sub") => Build(personType, category, subReport, MySubRows(), projectKey),
(ReportDashboardCategory.MyCategory, _)        => Build(personType, category, subReport, MyDefaultRows(), projectKey),

// Row helper shorthand (R is defined in the mock service):
private static List<ReportDashboardPreviewRow> MyDefaultRows() =>
[
    R("Full Name", "Project Name", "ColA value", "ColB value", "Status Label", "st-approved"),
    R("Full Name", "Project Name", "ColA value", "ColB value", "Status Label", "st-pending"),
];
```

Status label must exactly match what you want shown in the chart. Group similar statuses under the same label string.

---

## Real query service pattern

```csharp
private static ReportDashboardPanelData LoadMyCategory(
    IObjectSpace objectSpace, PersonRecordRole role, string projectKey,
    ReportDashboardPersonType personType, string subReport,
    string? excelHint, bool excelConfigured, DateTime cutoff)
{
    // Query the EF keyless view entity:
    var dbContext = ((EFCoreObjectSpace)objectSpace).DbContext as Visa2026DbContext
        ?? throw new InvalidOperationException("DbContext unavailable");

    var query = dbContext.VwRdMyCategory
        .Where(r => r.RecordDate >= cutoff);

    if (!string.IsNullOrWhiteSpace(projectKey) && projectKey != "All")
        query = query.Where(r => r.ProjectName == projectKey);

    // Filter by sub-report:
    if (subReport != "default")
        query = query.Where(r => r.SubReportKey == subReport);

    var rows = query
        .Take(PreviewLimit)
        .AsEnumerable()
        .Select(r => new ReportDashboardPreviewRow
        {
            Name           = r.PersonName ?? string.Empty,
            Project        = r.ProjectName ?? string.Empty,
            ColumnA        = r.ColumnA ?? string.Empty,
            ColumnB        = r.ColumnB ?? string.Empty,
            Status         = r.StatusLabel ?? string.Empty,
            StatusCssClass = r.StatusCssClass ?? string.Empty
        })
        .ToList();

    return BuildPanel(personType, ReportDashboardCategory.MyCategory, subReport,
        rows, excelHint, excelConfigured);
}
```

---

## SQL view template

```sql
-- Visa2026.Module/SqlViews/vw_rd_my_category.sql
CREATE OR ALTER VIEW vw_rd_my_category AS
SELECT
    p.Oid                               AS PersonOid,
    p.FullName                          AS PersonName,
    COALESCE(pc.Name, pc.NameTm, '')    AS ProjectName,

    -- ColumnA: document identifier
    doc.DocumentNumber                  AS ColumnA,

    -- ColumnB: key date formatted
    FORMAT(doc.ExpirationDate, 'MMM dd, yyyy') AS ColumnB,

    -- SubReportKey: which sub-report this row belongs to
    CASE
        WHEN doc.SomeFlag = 1 THEN 'sub-a'
        ELSE 'sub-b'
    END                                 AS SubReportKey,

    -- StatusLabel: human-readable bucket for chart grouping
    CASE
        WHEN doc.ExpirationDate IS NULL                          THEN 'Pending'
        WHEN doc.ExpirationDate  < GETDATE()                    THEN 'Expired'
        WHEN doc.ExpirationDate <= DATEADD(day,  30, GETDATE()) THEN 'Expiring (<30 days)'
        WHEN doc.ExpirationDate <= DATEADD(day,  60, GETDATE()) THEN 'Expiring (<60 days)'
        WHEN doc.ExpirationDate <= DATEADD(day,  90, GETDATE()) THEN 'Expiring (<90 days)'
        ELSE 'Valid'
    END                                 AS StatusLabel,

    -- StatusCssClass: colour token
    CASE
        WHEN doc.ExpirationDate IS NULL                          THEN 'st-pending'
        WHEN doc.ExpirationDate  < GETDATE()                    THEN 'st-expiring'
        WHEN doc.ExpirationDate <= DATEADD(day,  30, GETDATE()) THEN 'st-expiring'
        WHEN doc.ExpirationDate <= DATEADD(day,  90, GETDATE()) THEN 'st-pending'
        ELSE 'st-approved'
    END                                 AS StatusCssClass,

    -- RecordDate: used for date-range cutoff filter
    COALESCE(doc.ExpirationDate, doc.CreatedOn) AS RecordDate

FROM PersonRecord pr
JOIN Person p ON p.Oid = pr.PersonOid
LEFT JOIN ProjectContract pc ON pc.Oid = pr.ProjectContractOid
JOIN SomeDocument doc ON doc.PersonRecordOid = pr.Oid
WHERE pr.GCRecord IS NULL
  AND doc.GCRecord IS NULL;
```

---

## EF keyless entity template

```csharp
// In Visa2026.Module/BusinessObjects/ (or a new SqlViews/ folder)
public class VwRdMyCategory
{
    public Guid?   PersonOid       { get; set; }
    public string? PersonName      { get; set; }
    public string? ProjectName     { get; set; }
    public string? ColumnA         { get; set; }
    public string? ColumnB         { get; set; }
    public string? SubReportKey    { get; set; }
    public string? StatusLabel     { get; set; }
    public string? StatusCssClass  { get; set; }
    public DateTime? RecordDate    { get; set; }
}

// In Visa2026DbContext.OnModelCreating:
modelBuilder.Entity<VwRdMyCategory>().HasNoKey().ToView("vw_rd_my_category");

// In Visa2026DbContext:
public DbSet<VwRdMyCategory> VwRdMyCategory => Set<VwRdMyCategory>();
```

---

## Current category / sub-report registry

| Category | Sub-report keys | Status |
|----------|----------------|--------|
| `ApplicationViaMinistry` | Officer tabs omit (V): `invitation-on-process`, `visa-extension-on-process`, `other-on-process`, `invitation-completed`, `visa-extension-completed`, `other-completed` | **Real:** `vw_rd_application_via_ministry_*` + dedicated ListViews; Status=`Project · StatusListLabel`. |
| `ApplicationDirectMigration` | `on-process-a` (On Process (A)), `process-complete` (Process Complete); legacy `app-status` → On Process (A) | **Real:** `vw_rd_application_direct_migration_*` + dedicated ListViews; item grain; Status = Application Type · StatusListLabel; Completed = terminal |
| `VisaExtension` (displayed as "Visa") | Officer tabs: `uzatilanlar` (uzatımlar), `aktiv-personeller`. Hidden, still loadable by key: `active-by-project`, `extension-required`, `on-extension`, `by-days-remaining`, `extension-result`, and their (V) twins. Employees only (All → Employees; Family / Temporary suppress). | Real: uzatımlar (`vw_rd_visa_uzatilanlar`, last three approval decisions; person drops when a result WP exists on the case or Seretmezlik excludes them); aktiv personeller (`vw_rd_visa_aktiv_personeller`). Hidden keys still read `vw_rd_visa_by_*`, Extension Required, and `vw_rd_visa_app_progress`. Legacy `visa-state` → active-by-project. Invitation / Work Permit / Visa company Excel sheets center every cell. |
| `Invitation` | Employees only (All → Employees; Family / Temporary suppress). Officer tabs: `ready-by-project` (hazır kullanılabilecek davetiye), `expired-invitation` (Expired Invitation: same columns as Active Invitation; expired before a visa was issued), `cancelled-invitation` (Cancelled Invitation: Full name, Project, Invitation #, Issued date, Valid Until, Visa Period, then cancellation App #, Date, Migration), `in-process` (işlemde olanlar kısa dönem: 1–30 days or one month), `in-process-long` (işlemde olanlar uzun dönem: last three approval decisions under İnşaat/İlgili Turkish headers; every other visa period), `used` (Used Invitations keeps the previous columns: Full name, Project, Position, Firm, App #, Approval 1–3, Migration, Invitation #, Valid Until, Visa Period, then Visa #, Issued date, Place, Start date, End date). Process Result and Invitation Validity are not shown. Loaders for `ready-by-period-category`, `in-process-by-period-category-type`, `process-result-by-period-category-type`, `used-by-period-category-type` remain. | Real: all invitation tabs. Active Invitation = issued, unused, not expired; one row per person. Preview columns on Active Invitation and Expired Invitation: Record number (screen order), Full name, Position (visa reports), Project (department), Firm, Application number, Application date, Visa Period, Ministry approval (last leg that has a date or a number; date and letter number only), Migration (date and AS number), Invitation validity (date and remaining-time pill). The validity-extended note is not shown. Invitation Process and Used Invitations keep Approval 1, Approval 2, and Approval 3 (date · letter number, ministry name on the next line; blank when that invitation has no such step). The letter number is Result Number, or the text after the colon in the step note when that field is empty and the note contains a digit (`MinisteriesDocumentNumber`, `DocNumberForwardedToMinConstruction`). Used Invitations and Invitation Process still show every approval leg and Migration. (V) adds Period · Category · Type at the end. (P) does not repeat the contract project. The invitation-number cell on Used Invitations and Cancelled Invitation opens that invitation's scanned copies in the right preview slot (one file opens directly; several open the copy list). The chart band starts collapsed on Active Invitation and Invitation Process; the Chart button shows it again. Active Invitation and Invitation Process previews have a table search, no pager, and a taller scrolling body. Open in Excel uses the company template (`ReportDashboardExcelTemplates`): the rows left by the search box (empty search is the loaded preview). See `docs/REPORT_DASHBOARD.md` § Excel templates. Open ListView = `VwRdInvitationReady_ListView` / `VwRdInvitationReadyByPeriodCategory_ListView`. Invitation Process is one row per roster person on an application that does not have an invitation yet. Its columns match Active Invitation through Approval 3, then Migration and Process state. Open ListView = `VwRdInvitationInProcess_ListView`. Process Result = CanIssueInvitation apps with terminal progress (Issued/Cancelled/Rejected + 1st/2nd Review Rejected); Status like Extension Result |
| `Registration` | Officer tabs omit (V): `check-in-by-city` (Active Registered (C)), `check-in-by-project` (Active Registered (P)), `expiring-state`, `to-be-checked-in` / `to-be-checked-out`, `on-process` (On process), `oturum-sayisi` (Oturum sayısı). Employees only (All → Employees; Family / Temporary suppress). | Real: `vw_rd_registration` + `VwRdRegistration_ListView`; to-be-checked views + dedicated ListViews; Oturum sayısı (`vw_rd_registration_oturum_sayisi`). On process = Registration-family `ApplicationProfileInstance` (not terminal), Open ListView = `ApplicationProfileInstance_ListView`, Status = profile Name · ProcessState. Cancel/expiry ignored until Check-Out for check-in population. |
| `WorkPermit` | `active-by-project` (A. Maglumat), `a-maglumat-2` (A. Maglumat 2), `a-maglumat-3` (Goşmaça barjak ýerleri), `sanaw` (Sanaw), `calisma-izni-listesi` (çalışma izni listesi), `kota-oranimiz` (kota oranımız), `personel-sayi` (Personel sayi). Extension, Extension Result, Validity, and By Status are not shown. Employees only (All → Employees; Family / Temporary suppress). | Real: A. Maglumat (`vw_rd_work_permit_active`); A. Maglumat 2 (`vw_rd_work_permit_active_locations`); Goşmaça barjak ýerleri (`vw_rd_work_permit_a_maglumat_3`); Sanaw (`vw_rd_work_permit_sanaw`); çalışma izni listesi (`vw_rd_work_permit_calisma_izni_listesi`); kota oranımız (`vw_rd_work_permit_kota_oranimiz` + `WorkPermitQuotaSettings`; İŞLEMDE = Employees on `vw_rd_invitation_in_process` uzun dönem); Personel sayi (`vw_rd_work_permit_personel_sayi`). |
| `Travel` | `default` | Mock only. Open ListView is `Person_ListView` (temporary; do not use `ApplicationItem_ListView`). |
| `BorderZone` | `default` | Mock only |
| `Passport` | `by-type`, `by-citizenship`, `by-validity` | Real (`vw_rd_passport`). Roster-linked passports, not ApplicationItem. |

Update this table in `learnings.md` as categories are promoted. Target: one `vw_rd_*` + ListView per subreport (see Preview `↔` ListView contract). Shared Visa views are transitional debt.
## Localization

- Helper: `Visa2026.Module/Localization/ReportDashboardLocalization.cs`
- Messages: `ReportDashboard.*` in `tools/GenerateModelLocalization/UiStrings.messages.json`
- Nav: `navigation.ReportDashboard` in `Visa2026.Module/Localization/UiStrings.json` (top-level; not under Home)
- Display-only status map: keep English keys for ListView; see `docs/REPORT_DASHBOARD.md` § Localization