# Report Dashboard (home)

> **Canonical** officer home page for visa-related business intelligence.  
> Supersedes the removed **State Dashboard** (`StateDashboardComponent` / state-tile UI).  
> Prototype: repo-root [`tab_controls.html`](../tab_controls.html).

## Purpose

After login, officers land on this dashboard to grasp process state (invitation, visa extension, work permit, registration, travel, border zone, passport), then act via:

- **Charts** (list / pie / bar) of status buckets
- **Open in Excel** — invitation tabs use a company workbook (`ReportDashboardExcelTemplate`); other categories use a mapped `UserReportTemplate` when one is configured

- **Open ListView** — filtered XAF ListView matching the current selection (and chart segment when clicked)

## Information architecture

| Layer | Values |
|-------|--------|
| Project filter | **Deprecated (hidden):** `All` + `ProjectContract` chips. Locked to `All` while `ReportDashboardCatalog.ShowProjectAndPersonTypeFilters` is `false`. |
| Person type | **Deprecated (hidden):** All / Employees / Family Members / Temporary Visitors. Locked to `All` while the same flag is `false`. For **Invitation**, **Work Permit**, **Registration**, and **Visa Extension**, `All` is treated as **Employees** only; Family / Temporary Visitor tabs suppress those categories’ sub-reports until dedicated reports exist. |
| Overview period pickers | **Removed** from Overview (Education / Passport / Position / Address / Medical · Last). Defaults remain for queries; per-category **Last** pickers on Education/Passport/etc. detail views are unchanged. |
| Refresh | Top-right **Refresh** on the dashboard card — always visible for **Overview and every category**; reloads snapshot / panels from the database. |
| Category | Application (via ministry) / Application (direct migration) / Visa / Invitation / Registration / WorkPermit / Travel / Address of Residence / BorderZone / Passport / Education / Position History / Subcontractor / Medical Records / Incomplete persons / Person search |

## Hosting

| Piece | Location |
|-------|----------|
| Host BO | `ReportDashboardHost` (non-persistent) |
| Blazor UI | `ReportDashboardComponent` + property editor |
| Navigation | Root **Report Dashboard** folder (startup item; not under Home). The folder opens Overview and lists each category. The in-page category column is removed. Sub-report tabs stay in the page. |
| Queries | `IReportDashboardQueryService` |


## Localization (Layer A)

Officer UI strings (chrome, category/sub-report/person-type/table headers, fixed validity/bucket labels, Report Dashboard nav) use **`VisaUiMessages`** via **`ReportDashboardLocalization`**.

| Source | Role |
|--------|------|
| `tools/GenerateModelLocalization/UiStrings.messages.json` (`ReportDashboard.*`) | Runtime message catalog |
| `Visa2026.Module/Localization/UiStrings.json` (`navigation.ReportDashboard`) | Model nav captions |
| `ReportDashboardLocalization.cs` | Resolve labels; `Status(english)` for display-only bucket text |

**Invariant:** SQL / loaders keep English status keys; Razor localizes at render so Open ListView criteria still match. Lookup/`NameTm` segments are not translated (Layer B).

`ReportDashboardLocalization.Status` localizes exact fixed labels and each recognized ` · ` segment (placeholders such as `(No period)` / `(No type)`). Incomplete missing-area CSV lists are localized the same way. Do **not** run `Status` on arbitrary Project/ColumnA cells outside Incomplete persons — English keys like `Education` can collide with project names.

Open ListView applies the localized catalog sub-report Label as the view caption and maps English column captions through `Header()`.

After editing message JSON, regenerate: `dotnet run --project tools/GenerateModelLocalization/GenerateModelLocalization.csproj`.

## Person search category

The only category that takes free text. It answers "find this person, then show me everything about them".

| Aspect | Behaviour |
|--------|-----------|
| Chrome | Search box (`.rd-search-box`) rendered next to the filter chips when `ReportDashboardCatalog.SupportsPersonSearch(Category)`; clear `×` resets the term |
| Empty term | Lists **all** persons (person-type / project filters are currently locked to All while those chrome rows are deprecated/hidden) |
| Haystack | `SearchText` on the view — lowercased + **diacritic-folded** first/middle/last name + personal number + **every** passport number (`PersonSearchTextNormalizer` / SQL `translate`; typing `u` matches `ü`) |
| Chart buckets | Current visa status: `Valid` / `Expiring (<30 days)` / `Expired` / `No visa` (reuses the green-amber-red status CSS) |
| Row click | Opens the **person dossier** (`PersonDossierOpenHelper`), not the Person DetailView — see [`PERSON_DOSSIER.md`](PERSON_DOSSIER.md) |
| Source | `vw_rd_person_search` → `VwRdPersonSearch` → `VwRdPersonSearch_ListView` |

**Parity invariant:** the term is tokenized once by `ReportDashboardCatalog.PersonSearchTokens` (whitespace split after diacritic fold) and consumed by both the Preview loader (`LoadPersonSearch`) and the drill-down criteria (`BuildPersonSearchCriteria`), so Preview total always equals **Open ListView** total. Keep SQL `translate` maps in sync with `PersonSearchTextNormalizer.SqlFoldFrom` / `SqlFoldTo`.

## Relationship to other features

| Feature | Relationship |
|---------|----------------|
| **Bo State Notifications** (header bell) | Separate; kept |
| **Person incomplete data** | Manual officer flag; category **Incomplete persons** — see [`PERSON_INCOMPLETE_DATA.md`](PERSON_INCOMPLETE_DATA.md) |
| **Person dossier** | Category **Person search** is the dashboard entry point; rows open the read-only dossier — see [`PERSON_DOSSIER.md`](PERSON_DOSSIER.md) |
| **State specifications / evaluators** | Still define BO state criteria for colors and notifications; **not** the home UI |
| **Resminamalar / Document copies** | Separate. Their Word/Excel files stay on `UserReportTemplate`. Dashboard invitation export does not read that table. |
| **Invitation Excel template** | Company formatting workbook for the five invitation tabs — see [Excel templates](#excel-templates-invitation) below |

## Excel templates (invitation)

Invitation **Open in Excel** fills a company workbook. An administrator downloads that workbook, changes its look, and uploads it. Every officer then exports into that file. This store is only for the Report Dashboard. It is not `UserReportTemplate` and it is not the Application Profile Resminamalar package.


### Who may change it

| Action | Who |
|--------|-----|
| **Open in Excel** | Any officer who can open the tab. The button is disabled when the loaded preview has no rows. |

| **Download template** / **Upload template** | An administrator only (`ApplicationRuntimeLogAdminHelper.IsCurrentUserAdministrator`). The buttons are hidden for other users. |

There is one stored file per tab. It is not per officer.

### Tabs that use it

`ReportDashboardExcelTemplateService.CanonicalKey` maps the visible tab and its hidden period/category twin onto one key:

| Stored key | Also accepts |
|------------|----------------|
| `ready-by-project` | `ready-by-period-category` |
| `expired-invitation` | — |
| `cancelled-invitation` | — |
| `in-process` | `in-process-by-period-category-type`, `in-process-long` |
| `used` | `used-by-period-category-type` |

The officer tab for `cancelled-invitation` is **Cancelled Invitation**. Columns are the invitation (Full name, Project, Invitation #, Issued date, Valid Until, Visa Period) and the cancellation application (App #, Date, Migration). There are no approval columns. A row is one invitation line cancelled by a completed cancellation application. The nine-month dashboard window does not apply.

The officer tab for `expired-invitation` is **Expired Invitation**. Its columns match Active Invitation. The row is an issued invitation that expired before a visa was issued. A visa cancelled later stays on Used Invitations. The nine-month dashboard window does not apply.

Active Invitation and Expired Invitation columns, in order: Record number (the row number on screen), Full name, Position, Project, Firm, Application number, Application date, Visa Period, Ministry approval, Migration, Invitation validity. Ministry approval is the last leg that has a date or a number: the date, then the letter number. The ministry name is not shown, and earlier legs are not columns. Migration is the date and the AS number. The validity-extended note is not a column. Invitation validity is the expiration date and the remaining-time pill. Invitation # is not a column. Open ListView omits Record number, because a stored row number would not follow the search box.

The officer tab for `used` is **Used Invitations**. It keeps the previous columns: Full name, Project, Position, Firm, App #, Approval 1, Approval 2, Approval 3, Migration, Invitation #, Valid Until, Visa Period, then Visa #, Issued date, Place, Start date, and End date. One invitation line has one visa. A visa cancelled later stays on the report. Cancelled Invitation keeps its previous columns.

The officer tabs are **işlemde olanlar kısa dönem** (`in-process`) and **işlemde olanlar uzun dönem** (`in-process-long`). Kısa keeps one ministry-decision column. Uzun shows the last three approval decisions (third-from-end, second-from-end, last) under the company Turkish headers İnşaat Bakanlığına / İnşaat Bakanlığından çıkış / İlgili Bakanlıktan çıkış — Preview, ListView, and Excel. Kısa lists visa periods of 1–30 days and exactly one month. Uzun lists every other in-process row, including more than one month, one year, a period with no length, and a blank visa period. Preview and Excel sort by Yabancı Şubeye veriliş tarihi (`MigrationSubmittedDate`: earliest first, blanks last), then Davetiye için yazı No (`ApplicationNumber`), then name A→Z (Emp and FM). The hidden (V) key stays the full in-process list.

Invitation Process uses the Active Invitation columns, then two of its own. **Submitted to migration** is the date the file was handed to the migration service (`SUBMITTED_MIGRATION`, or the first `PROCESS_STARTED` when that handover step was not recorded). The cell stays empty until then. **Process state** is where the file is held: the office, the ministry of a review that has started, or the migration service. It is the location name, not the process step. Invitation validity stays in the column list and is empty because no invitation is issued yet. Open ListView omits Record number.

The **Project** column on these five Invitation tabs is Person Intake **Taslama Belgisi** (`ProjectContract.NameTm`). Blank Taslama Belgisi leaves the cell empty. The chart still groups by the contract project. **Position** is Position (visa reports), `NameTm` or `Name`, from that same history row. **Firm** is the subcontractor. An uploaded workbook with the previous column count is not used until it matches.

Application (via ministry) and Application (direct migration) **Project** is the roster person's Person Intake Taslama Belgisi. Blank Taslama Belgisi leaves the cell empty.

`issued-inv` is not mapped. Other Report Dashboard categories still use `UserReportTemplate` when `ExcelConfigured` is true. Add a future tab by extending `CanonicalKey` and the cell writer. The table already stores any `Category` + `SubReportKey`. The Blazor buttons stay on Invitation until that gate is widened (`IsInvitationTemplateReport`).

### What the administrator may change

Formatting only: column widths, fonts, colors, header labels, and a title block above the header.

The export does not let the file hide, reorder, or add columns. Values are written by column index in `TableHeaders` order. Header text already in the file is left as the administrator wrote it.

### Workbook contract

Defined names (workbook scope), written by `ReportDashboardExcelTemplateWorkbook`:

| Name | Meaning |
|------|---------|
| `DashboardHeader` | The header row. Column count must equal the current `TableHeaders` count. |
| `DashboardSample` | The empty row directly under the header. Its style is copied onto every data row. |

The starter sheet is named `Report`. Row 1 is a merged title (localized tab label, bold 16pt). Row 2 is the localized headers. Row 3 is the blank sample row. Freeze is on row 2. Upload accepts another sheet name.

Upload is rejected when the file is not `.xlsx`, is empty, is over 8 MB, is missing either defined name, or the two ranges do not have the same column count as the current headers. A hidden `(V)` twin that has one extra chart column will not match the `(P)` file; export then builds a fresh starter for that download and does not overwrite the stored file.

On export, rows below the sample are deleted, the sample row is copied for each data row, and cells are filled by index. The title and header labels are not rewritten.

### Which rows are exported

**Open selected in Excel (Employees)** and **Open selected in Excel (Family Members)**, next to Refresh, each build one workbook. Employees includes Invitation, Work Permit, Registration Oturum, and Visa sheets. Family Members includes the nine FM tabs only (Invitation ×6, Oturum sayısı (FM), uzatımlar (FM), aktiv aile üyeleri) — no Work Permit. Each checked report is its own sheet, filled from that report’s template (FM reuses the employee template except aktiv aile, which has its own 14-column layout). The dialog audience (Employees vs Family Members) applies to every sheet. The table search box does not. A checked report with no rows still gets its header. The tab’s own **Open in Excel** button is unchanged.

The **Reports in this file** dialog is a flat list. Officers drag rows to set workbook sheet order. Employees and Family Members keep separate shared orders (`OrderJson` / `FamilyOrderJson` on `ReportDashboardExcelBundleSettings`). Unchecked reports stay in the saved order but are skipped when creating the file. New catalog reports append at the end.

**Employees / Family Members** parent tabs sit above the sub-report chips on every category. Opening a category always lands on **Employees** (Family is not remembered). **Work Permit** shows Employees only (no Family parent). Invitation / Registration / Visa Extension keep dedicated FM chips under Family Members (labels drop the trailing ` (FM)` there); other categories reuse the same chips and filter by person role. Population for FM Invitation / Visa / Oturum matches the employee report with `PersonRole = FamilyMember`. Görevi / Mesleki Görevleri / Position becomes `Sponsor full name · Sponsor position · Relationship`. **aktiv aile üyeleri** drops Çalışma İzni bitiş tarihi. **Oturum sayısı (FM)** counts family members with an active valid visa (no work-permit join); **Projeler** is the family member's Person Intake Taslama Belgisi.


**Roster change log:** for all **person-row** sheets in the Employees and Family Members Excel bundles (Invitation lists, Maglumat / Sanaw / çalışma izni listesi, uzatımlar, aktiv personeller / aktiv aile üyeleri — not aggregates **kota oranımız**, **Personel sayi**, or **Oturum sayısı**), each **Open in Excel** / **Create file** stores a PersonId membership snapshot with an **ExportId** and download **FileName** (short 8-hex suffix on the `.xlsx` name). The panel always shows **Changes since last Excel** after a baseline exists — including **0 added / 0 removed** when membership is unchanged (dialog auto-opens only when someone moved). Each roster Excel sheet stores an **AsOfDate** and classifies membership moves into **Data changes** vs **Date / filter changes** (visa window vs report date). Dialog and Excel preamble show both buckets plus “roster as of previous date → as of today”. When a later Excel has no membership moves, the UI keeps the **last change** (`LastChangeJson` carried forward); Excel preamble stays current-export only (no history). Names stay green (added) / red (removed). Membership only — not cell-level field diffs. Filter fingerprint includes project, audience, Exclude 0 days remaining, and one-last-visa. **Exclude Excel summary** (on **Reports in this file**, per Create file only; and beside single-sheet **Open in Excel**) skips the Excel preamble only — snapshots and the dashboard change-log banner stay on.

**Exclude 0 days remaining** (default checked) hides blank / 0 / negative days-remaining rows on aktiv personeller / aktiv aile üyeleri, çalışma izni listesi, Registration Expiring State / To Be Checked Out, and loadable Visa/Work Permit days-remaining subreports. On **çalışma izni listesi** the value is **work-permit** days remaining (permit end − today), not visa days — the sheet keeps people with a current permit even when they have no valid visa. Elsewhere it follows that report's days-remaining column (visa for aktiv personeller). Invitation ready/expired are not filtered. Open selected in Excel uses the same `LoadPanel` flag.

**Open in Excel** writes the rows the table is showing. Invitation and Work Permit workbooks use Times New Roman. The header row is gray and every table cell has a thin black border. Each title, header, and data row grows to fit the wrapped text. On Active Invitation, Expired Invitation, Cancelled Invitation, Invitation Process, and Used Invitations that is the search-box result: an empty box exports the loaded preview, and a typed search exports only the matching rows (the same `n / total` count on screen). The list is still capped by `PreviewLimit` (10_000). **Download template** stays the blank format file. A chart click does not filter this download.


Cell text:

- Active Invitation and Expired Invitation use `ReportDashboardInvitationTableExcel.ActiveCells`. The starter sheet matches the company workbook: headers S.No, Adı Soyadı, Görevi, Projesi, Firması, Davetiye için yazı No, İlgili Bakanlığın Başvuru tarihi, Başvurulan vize süresi, İlgili Bakanlıktan çıkan tarih ve numarası, Yabancı Şube CO verilen Tarihi ve No, Davetiyenin son geçerlilik tarihi. **hazır kullanılabilecek davetiye** (and FM) Preview/Excel sort by Davetiyenin son geçerlilik tarihi (earliest first, blanks first), then Davetiye için yazı No (ApplicationNumber), then name A→Z. Preview and Excel dates use officer `dd.MM.yyyy` (same as çalışma izni listesi), including ministry/migration composite cells. Excel stores real dates shown as `dd.MM.yyyy`. Ministry approval is the date and the letter number. Migration is the date and the CO number. Invitation validity is the date only. The last Excel column is NOT: `geçerli gün sayı : 30`, counting from today (a past date is negative). Fewer days use a stronger background, from pale yellow to red. That column is not on the on-screen table. Text columns wrap inside the column width, and the header row has a filter. The on-screen table keeps its own captions. Invitation Process uses `ProcessCells`: the company headers are S.No, Adı Soyadı, Görevi, Projesi, Firması, Davetiye için yazı No, İlgili Bakanlığın Başvuru tarihi, Başvurulan vize süresi, İlgili Bakanlıktan çıkan tarih ve numarası, Yabancı Şubeye veriliş tarihi, Yabancı Şube CO No ve tarihi, Şu anki Durumu, and a blank Açıklama. Şu anki Durumu writes the migration service as Yabancıların şubesinde. That sheet has no invitation-validity column and no NOT column. Cancelled Invitation uses `CancelledCells`: invitation columns, then the cancellation application's App #, Date, and Migration.
- Used Invitations uses `UsedCells`: the previous Active Invitation cells, then Visa #, Issued date, Place, Start date, and End date.

### A. Maglumat

The Work Permit tab `active-by-project` is **A. Maglumat**. It uses the same company workbook as the Invitation tabs (`ReportDashboardExcelTemplate`, key `active-by-project` on category Work Permit). An administrator downloads the starter, changes formatting, and uploads it. Officers only export. **Open in Excel** keeps that formatting and writes `ReportDashboardWorkPermitMaglumatExcel.Cells` by column index. The first `dd.MM.yyyy` in the title row above the header becomes the day the file is created. The search box limits this file the same way it limits the table. Until an 11-column workbook is uploaded, export builds the starter.


One row is one person. Every valid work permit stays in the work-permit cell: not cancelled, and the expiration date is today or later. Newest start date is first. Each number opens that permit's scanned copies. The chart is by project and starts collapsed. Project is not a table column.

Columns: № (screen order of the rows on display), F.A.A, birth date and citizenship code, passport number and expiry (text), education level and institution, specialty (**Bilimine görä hünäri**, `NameTm` or `Name`, from that same latest education), **Wezipesi** (Position (visa reports), `NameTm` or `Name`, from the latest position history), current Turkmenistan address, work-permit number with start and end (the number opens that permit's scanned copies), current valid visa number with start and end (the number opens visa copies; a visa that has not started yet still counts when its end date is today or later), Bellik (empty). Passport text does not open copies. Open in Excel and Download template set the company column widths (№ 15.7, F.A.A 29.1, birth 16.1, passport 15.7, education 15.7, specialty 10.3, position 10.8, address 15.6, permit 15.7, visa 15.7, Bellik 15.7). A saved workbook does not keep a different width. A. Maglumat 2 and Goşmaça barjak ýerleri keep those widths and use 15.6 for each location column.


**A. Maglumat 2** (`a-maglumat-2`) is the same report. It adds **Rugsat berlen ýerler** immediately after the work-permit dates. A person with several valid permits gets one location block per permit, in that same order, with a blank line between blocks. The text is `WorkPermitItem.WorkPermittedLocations`. Its list is `VwRdWorkPermitActiveLocations_ListView` on `vw_rd_work_permit_active_locations`. Its company workbook is separate (`a-maglumat-2`, 12 columns, sheet `A.Maglumat 2`) and uses the same title, with the first `dd.MM.yyyy` replaced by the export day.

**Goşmaça barjak ýerleri** (`a-maglumat-3`) is the same report plus **Goşmaça barjak ýerleri** after **Rugsat berlen ýerler**. Each **WorkPermitLocationGrant** for that permit item is its own block (grant number, issued date, `GrantedLocations`); legacy fallback remains issued `change_workpermit` applications with `MovementPermitLocation`. Newest application is first. A permit with none keeps an empty block so the column stays lined up with the permits. Its list is `VwRdWorkPermitMaglumat3_ListView` on `vw_rd_work_permit_a_maglumat_3`. Its workbook is 13 columns, sheet `Goşmaça barjak ýerleri`, and uses the same title.

**Sanaw** (`sanaw`) uses the same people. Columns are №, Familiýasy, Ady, Doglan senesi we ýeri, Jynsy, Raýatlygy, Pasport belgesi we möhleti, Bilimi we okan ýeri, Bilimine görä hünäri, Wezipesi, Möhleti we gezekligi (the current visa: start date, end date, then the number and entry type; a not-yet-started visa still counts), Türkmenistandaky salgysy, Daşary ýurtdaky salgysy, Taslamasy, Maşgala agzalary (one line per linked family member: `1 aýaly-Nina Sola`), and Adam sany (linked family members only, blank when there are none). The workbook adds the family-member total under Adam sany. The list is `VwRdWorkPermitSanaw_ListView`. The workbook title is `Daşary ýurt raýatlarynyň sanawy`.

**çalışma izni listesi** (`calisma-izni-listesi`) uses the same people. A person with a current work permit stays on these lists when they have no visa. Work Permit does not show the one-last-permit, valid-visa, or include-archived checkboxes. The list stays one current permit per person, and archived people stay off it. The on-screen table and the workbook use the Turkish headers: S.No, PROJECT, Firması, Adı Soyadı, Doğum Tarihi, Mevcut Pasaport No, Pasaport döneminin bitiş tarihi, Mesleki Görevleri, Çalışma İzni bittiği tarih, Vize Numarası, Vizenin bitiş tarihi, Vize bitmesine kalan süre, Mevcut Adresi, NOT. PROJECT is Person Intake Taslama Belgisi (`ProjectContract.NameTm`); blank Taslama Belgisi leaves the cell empty. Firması is the subcontractor. Mesleki Görevleri is the visa-report position. The permit column is the end date of the current permit. The visa columns are the newest not-cancelled visa whose end date is today or later, including a visa that has not started yet. **Mevcut Adresi** is Person intake Address 1 (`Address1Text`); blank Address 1 leaves the cell empty. Vize bitmesine kalan süre is the visa end date minus today, a plain number, negative after expiry, with no color (display only). Preview and Excel sort by **Vizenin bitiş tarihi** (earliest end date first, blank ends at the bottom, name A→Z). **Exclude 0 days remaining** still uses Çalışma İzni bittiği tarih, not the visa column. NOT stays empty. Dates are Excel dates `dd.MM.yyyy`. The header is row 1. The chart stays collapsed and still groups by the contract project. The list is `VwRdWorkPermitCalismaIzniListesi_ListView` on `vw_rd_work_permit_calisma_izni_listesi`. Work Permit shows A. Maglumat, A. Maglumat 2, Goşmaça barjak ýerleri, Sanaw, and çalışma izni listesi.

Work Permit **Personel sayi** (`personel-sayi`) is one row per Person Intake Taslama Belgisi. Blank Taslama Belgisi stays on a blank **Projeler** row. **Aktiv Personel sayi** is Employees with an active work permit and an active valid visa. **Aktiv olmayan personel sayi** is Employees with an active work permit and no active valid visa. **Toplam sayı** is an Excel formula. The grand total is a SUM. Inactive zero stays blank on Excel.

Registration **Oturum sayısı** (`oturum-sayisi`) is one row per Person Intake Taslama Belgisi for Employees who have both an active work permit and an active valid visa. Columns split Person intake Address 1 by region (Mary / Balkan / Ahal / Lebap / Aşgabat in the text) and kamp vs adres (kamp when the text contains `UÝJ` or `UYJ`). Blank Address 1 is not counted. **Toplam** and the grand total are Excel formulas. Zero cells stay blank. **NOT** is Region-AddressType-count text (for example `kamp-175, adres-21`).

Registration **Oturum sayısı (FM)** (`oturum-sayisi-fm`) uses the same Address 1 region / kamp grid for Family Members who have an active valid visa (no work-permit requirement). Department follows the sponsoring employee. ListView `VwRdRegistrationOturumSayisiFm_ListView` on `vw_rd_registration_oturum_sayisi_fm`.

Work Permit **kota oranımız** (`kota-oranimiz`) is one summary sheet matched to the company workbook layout. **LOKAL PERSONEL SAYISI** and **ORAN YABANCI / YEREL** are edited under Configuration → Work permit quota and written into Excel (black cells are display-only). **YABANCI PERSONEL SAYISI** is distinct Employees with a current valid work permit. **İŞLEMDE OLANLAR** is the distinct Employee count from Invitation **işlemde olanlar uzun dönem** (`vw_rd_invitation_in_process` where `IsShortVisaPeriod` is false; not FM). Percentages, Toplam, Mevcut…, and **Vize Başvurusu Hakkı** stay Excel formulas; percentage cells use `ROUND(...,2)` and display two decimals (e.g. 8.68 / 91.32); visa-right count cells stay whole numbers (`ROUND(...,0)`). The old “Siyah renkli…” note is not written. Person-type and project chips do not change this report.

The Visa report shows **uzatımlar** and **aktiv personeller**. Active Visa, Extension Required, Visa On Extension, Visa Validity, and Extension Result are not on the tab list.

**uzatımlar** is a Visa tab (`uzatilanlar`). It lists the same people as Visa On Extension: unfinished extension cases, except a person drops off as soon as they have a **result work permit** on that case (even when the case is still `PROCESS_STARTED`), or when they are **Seretmezlik-excluded** on that case (same rule as Result / WP+visa chips: reverse-linked Seretmezlik roster + legacy exclusion letters). The columns match Invitation Process uzun dönem (last three approval decisions), with **Mevcut Vize bitiş tarihi** after Firması. That date is the visa on the extension, and it stays blank when there is no visa. Projesi is Person Intake Taslama Belgisi; blank Taslama Belgisi leaves the cell empty. Firması is the subcontractor. Görevi is the visa-report position. Şu anki Durumu names the ministry when the file is there (Enerji Bakanlığında), writes Yabancıların şubesinde at the migration service, and OFISDE at the office. Açıklama stays empty. Dates are Excel dates `dd.MM.yyyy`. Preview and Excel sort by Yabancı Şubeye veriliş tarihi (`MigrationSubmittedDate`: earliest first, blanks last), then Davetiye için yazı No (`ApplicationNumber`), then name A→Z (Emp and FM). The header is row 1. The chart stays collapsed and groups by the contract project. The list is `VwRdVisaUzatilanlar_ListView` on `vw_rd_visa_uzatilanlar`. Invitation, Work Permit, and Visa company Excel sheets center every header and data cell.

**aktiv personeller** is a Visa tab (`aktiv-personeller`). One row per person on Active Visa, using that person's latest current visa. Columns match çalışma izni listesi plus **Başvurulan vize süresi** after Mesleki Görevleri (VisaPeriod from the visa’s issuing Application Profile Instance, compacted to `N-ay`: `6 (alty) aý` → `6-ay`, `30 (otuz) gün` → `1-ay`, `1 (bir) ýyl` → `12-ay`; when that instance or period is missing, `N-ay` from visa start→end as before). PROJECT is Person Intake Taslama Belgisi (`ProjectContract.NameTm`); blank Taslama Belgisi leaves the cell empty. Firması is the subcontractor. Mesleki Görevleri is the visa-report position. **Mevcut Adresi** is Person intake Address 1 (`Address1Text`); blank Address 1 leaves the cell empty. Çalışma İzni bittiği tarih stays blank when the person has no current work permit. Dates are Excel dates `dd.MM.yyyy`. Vize bitmesine kalan süre is a plain day count. Preview and Excel sort by **Vizenin bitiş tarihi** (blank ends first, then earliest end date, name A→Z). NOT stays empty. The chart stays collapsed and groups by the contract project. The list is `VwRdVisaAktivPersoneller_ListView` on `vw_rd_visa_aktiv_personeller`.

### Where it is stored

`ReportDashboardExcelTemplate` (`ReportDashboardExcelTemplates`):

| Column | Role |
|--------|------|
| `Category` | `ReportDashboardCategory` |
| `SubReportKey` | Canonical key, max 80 characters |
| `TemplateFile` | Aggregated `FileData` (file name, bytes, size) |

Do not add `[FileAttachment]`. That attribute sends `FileData.Content` through Blazor browser storage and the server save does not keep the workbook. Do not add `[DomainComponent]`. `[NavigationItem(false)]` keeps it out of the officer menu.

The unique index is `(Category, SubReportKey)`. The screen saves through `INonSecuredObjectSpaceFactory.CreateNonSecuredObjectSpace<ReportDashboardExcelTemplate>()`. The administrator check stays in `ReportDashboardExcelTemplateService.Save`, because that object space does not apply security.

### Creating the table on an existing database

XAF skips schema creation when `ModuleInfo` is already current, so adding the entity does not create the table. `ReportDashboardExcelTemplateSchemaSql.ApplyIfMissing` runs from `Startup.cs` in both the compatibility callback and `Configure`, and only after `People` exists. A missing table (`42P01`) makes **Download template** return the starter workbook and makes upload report that the file was not stored. Restart the site after this code is deployed so the startup script creates `ReportDashboardExcelTemplates`.

`GCRecord` and `OptimisticLockField` are `integer NOT NULL DEFAULT 0`. The startup unique index has no `GCRecord IS NULL` filter. The EF index filter `[GCRecord] IS NULL` does not match these rows.

## Application Profile join model

Report Dashboard SQL does **not** read the removed `Applications` / `ApplicationItems` tables or `ApplicationTypes` for new logic.

| Concept | Join |
|---------|------|
| Case | `"ApplicationProfileInstances"` |
| Type / config | `"ApplicationProfiles"` (`ProgressRoute`, `Produce*`, `ActionFamily`, `Name`/`Code`) |
| Roster | `"ApplicationProfileInstancePeople"` + `"ApplicationProfileInstancePersonResolvedLinks"` |
| Progress | `"ApplicationProfileInstanceProgresses"` |

C# loaders that still query `ApplicationProfileInstance` use **profile-first** filters (`ReportDashboardProfileInstanceQuery`), with deprecated `ApplicationType` only when the profile FK is null (dual-read). Column aliases `ApplicationTypeLabel` / `ApplicationItemOid` on some `VwRd*` BOs are **profile name** / synthetic roster line id — not the old tables.

Person/document categories (visa validity, work permit items, education, position, incomplete persons, person search) are independent of ApplicationItem.

See [`.cursor/skills/visa2026-report-dashboard/IMPLEMENTATION_PLAN.md`](../.cursor/skills/visa2026-report-dashboard/IMPLEMENTATION_PLAN.md) § Application Profile residual sync.

## Removed

The old State Dashboard UI (tiles per state code 뿯↽ filtered list) is **removed** and must not be reintroduced. See superseded notes in `STATE_SPECIFICATIONS.md` and related docs.
