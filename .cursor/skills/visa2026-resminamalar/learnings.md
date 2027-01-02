## 2027-01-02 — Şablon Garaşylýan is one shared count next to Tertiple

- **Need**: The catalog had two **Garaşylýan** fields. The bottom-corner value stayed on one case. Officers want one field, stored once for instances that see the same templates.
- **Fix**: Only the top field next to Tertiple remains. Saving writes `ApplicationProfileVisibleTemplateExpectedCount` for that profile and visible-template set. Matching cases read that row. Old instance counts are promoted once when the group has no stored count.
- **Officer**: Restart after rebuild so the table exists, hard-refresh, open Şablon, and set **Garaşylýan** next to Tertiple. Clear it to use the profile count.
- **Prevent**: Do not restore the footer case override. Do not update every matching instance row.
- **Verify**: Isolated Blazor.Server build (session tmpl01), 0 errors. Module.Tests filter 30 passed. Browser click-through was not completed.

## 2027-01-02 — Şablonlar footer can override expected count for this case

- **Need**: One case can need a different expected template total from the profile default.
- **Fix**: The Şablonlar footer bottom corner shows **Expected** for this case. Saving writes `ApplicationProfileInstance.ExpectedTemplateCount`. Empty falls back to the profile count, then prompt slots. The top catalog Expected still sets the profile-wide count. The case field stays editable when the profile is locked.
- **Officer**: Restart, hard-refresh, open Şablonlar, and set Expected in the bottom corner. Clear it to use the profile count. Preview, download, and template create stay on the same pane.
- **Prevent**: Do not lock the case override with the profile config lock. Do not replace the top profile Expected field with the case override.
- **Verify**: Isolated Blazor.Server build (session tmpl01), 0 errors. Module.Tests filter ApplicationProfileInstanceTemplateCompletenessTests, ApplicationProfileLockHelperTests, and ApplicationProfileApprovalLegVersionSchemaSqlTests, 57 passed. Browser click-through was not completed.

## 2027-01-02 — Case Templates catalog can set the expected template count

- **Need**: Templates are created on the case. Officers need to set the profile estimate used by Şablonlar while they work in that catalog.
- **Fix**: The Templates catalog utilities show **Expected**. Saving writes `ApplicationProfile.ExpectedTemplateCount`. Empty keeps the prompt-slot denominator. A locked profile keeps the field read-only until Configure Unlock.
- **Officer**: Restart, hard-refresh, open Templates on a case, and set Expected. The Şablonlar pill uses that number after the list is refreshed.
- **Prevent**: Do not store a separate expected count on the case. Do not allow the catalog to change the count while the profile is locked.
- **Verify**: Isolated Blazor.Server build (session tmpl01), 0 errors. Module.Tests filter ApplicationProfileInstanceTemplateCompletenessTests, ApplicationProfileLockHelperTests, and ApplicationProfileApprovalLegVersionSchemaSqlTests, 53 passed. Browser click-through was not completed.

## 2027-01-02 — Profile-wide templates stay visible on every case

- **Need**: Some templates stay visible on every instance of the profile. Others depend on Case values saved with the template.
- **Fix**: An unscoped This-profile template counts on every case of that profile. A Case-scoped template counts only when the case matches. The readiness report fills a Case cell only when that field decides visibility for the row's profile.
- **Officer**: Restart, hard-refresh, open **Şablon taýýarlygy**. Compare the Case cells with the templates that case can use.
- **Prevent**: Do not drop an unscoped template from the created count because another case has a different Project or Migration service.
- **Verify**: Isolated Blazor.Server build (session tmpl01), 0 errors. Module.Tests filter ApplicationProfileInstanceTemplateCompletenessTests, 17 passed. Browser click-through was not completed.

## 2027-01-02 — Template readiness report shows visibility fields

- **Need**: Template readiness on a case depends on the visibility values saved when the This-profile template was added. The left-nav report showed the pill without those values.
- **Fix**: **Şablon taýýarlygy** keeps one row per instance. Created still counts only files visible for that case. The report columns now show the visibility fields for that route. Expected stays the profile prompt slots. Instance lists keep the Şablonlar pill only.
- **Officer**: Restart, hard-refresh, open **Şablon taýýarlygy**. Compare Gurama iber, Potratçy ministrligi, and target type on Seretmezlik rows with the templates that case can use.
- **Prevent**: Do not hide a row whose visibility fields are empty. Do not count a template saved for a different Gurama iber, ministry, project, or migration service.
- **Verify**: Isolated Blazor.Server build (session tmpl01), 0 errors. Module.Tests filter ApplicationProfileInstanceTemplateCompletenessTests, 15 passed. Browser click-through was not completed.

## 2027-01-02 — Empty template instruction is large, amber, and ends with !!!

- **Need**: The empty-template instruction appears often, so officers must notice it at once.
- **Fix**: The empty This-profile box uses a larger bold amber message, an amber dashed border, and a light amber fill. Dark theme uses gold text on a dark amber fill. The second sentence ends with !!!.
- **Officer**: Stop F5, rebuild, restart, hard-refresh. Open Templates on a case with no This-profile file. The instruction is amber and larger than the footer.
- **Prevent**: Do not return this empty box to the default gray text. The message stays on every case that has no visible This-profile template.
- **Verify**: Isolated Blazor.Server build (session tmpl01), 0 errors. Browser click-through was not completed.
## 2027-01-02 — Empty This-profile catalog tells the officer to send a sample

- **Need**: A case with no visible template only said no report applies. The officer needs to know a template was not created yet, and to send a sample Excel or Word file if they cannot create it.
- **Fix**: The empty **Şu ýüztutma degişli** pane says no template has been created yet, then asks the officer to send a manually prepared sample Excel or Word document to the person responsible for creating templates.
- **Officer**: Stop F5, rebuild, restart, hard-refresh. Open Templates on a case with no This-profile file. The dashed box shows the two sentences.
- **Prevent**: Do not restore the old “no applicable report” sentence on this empty pane. Shared and Clonable keep their own empty texts.
- **Verify**: Isolated Blazor.Server build (session tmpl01), 0 errors. Browser click-through was not completed.

## 2027-01-02 — Şablonlar completeness on instance lists and template readiness report

- **Need**: Stakeholders need to see how many Word and Excel templates a case has against the prompts that case is expected to have.
- **Fix**: `ApplicationProfileInstanceTemplateCompleteness` counts expected prompt slots and active visible files. Instance lists show **Şablonlar**. Left nav **Şablon taýýarlygy** stacks the staged, via-ministry, and direct readiness lists.
- **Officer**: Restart, hard-refresh. Check **Şablonlar** on via-ministry and direct lists, then open **Şablon taýýarlygy**.
- **Prevent**: Expected is prompt slots, not file kinds. Two Word lists count as two created files. Shared BORÇNAMA and ŞAHSY KAGYZ count only when the profile includes them.
- **Verify**: Same Module.Tests filter as the Application Profile entry, 12 passed. Isolated Blazor.Server build succeeded.

### 2026-12-31 — Seretmezlik Resminamalar templates also match Gurama iber

- **Need**: The case catalog must hide a This-profile template when Gurama iber differs, even if the application type and Contractor Ministry match.
- **Fix**: `IsVisibleForInstance` matches target type, optional Contractor Ministry, and Gurama iber. A new save requires Gurama iber. Empty Contractor Ministry still means every contractor ministry. An older empty Gurama iber still means every organization. Add existing locks Gurama iber from the open case.
- **Officer**: Restart, hard-refresh, open Templates on a Seretmezlik case. A template saved for Gurluşyk shows only when the case Gurama iber is Gurluşyk.
- **Prevent**: Do not filter Seretmezlik This-profile rows by Taslama. Do not drop Gurama iber from the visibility match.
- **Verify**: Same Module.Tests filter as the Application Profile entry, 70 passed.

### 2026-12-31 — Seretmezlik templates follow Contractor Ministry

- **Need**: Gurama iber is the letter destination. One contractor ministry can cover many Taslama, so the catalog must follow Contractor Ministry.
- **Fix**: `IsVisibleForInstance` matches target application type and optional `ApplicableContractorMinistry`. Empty means every contractor ministry. Add existing, Convert, and yellow marks ask for that free-text ministry. Review restore uses the saved text.
- **Officer**: Restart after the schema heal, hard-refresh. A This-profile template saved for Energetika stays hidden on a Seretmezlik case whose Potratçy ministrligi is Gurluşyk.
- **Prevent**: Do not filter Seretmezlik This-profile rows by Gurama iber or Taslama.
- **Verify**: Same Module.Tests filter as the Application Profile entry, 71 passed.

### 2026-12-31 — Seretmezlik Resminamalar templates follow target type and Gurama iber

- **Need**: A Seretmezlik case catalog used Migration service, which this profile does not have. Templates must appear by the target application type and optional Gurama iber.
- **Fix**: `IsVisibleForInstance` uses `ApplicationProfileSeretmezlikTemplateApplicability` for Seretmezlik. Required target type, optional Gurama iber. Empty Gurama matches every organization. Add existing template locks those values from the open case when the target is set.
- **Officer**: Restart after the schema heal, hard-refresh, open Templates on a Seretmezlik case. A This-profile template saved for Çakylyk and one ministry shows only on that combination.
- **Prevent**: Do not filter Seretmezlik This-profile rows by `MigrationService`.
- **Verify**: Same Module.Tests filter as the Application Profile entry, 35 passed.

### 2026-12-29 — Open in Word joins per-person files into one document

- **Need**: **Word-da aç** on a people Word template (Şahsy kagyz, Borçnama, other per-person forms) opened one Word file per selected person. Officers want one file, with each person on a new page.
- **Cause**: Generation still writes one `.docx` per person for Preview download and the ZIP. Open in Word wrote and started every one of those files.
- **Fix**: `ReportOfficePreviewBroker` joins those Word files with `WordPerPersonDocumentMerger` before Office opens. Each person starts on a new page. Photos stay with that person. Preview **Download Word/Excel** and the package ZIP still keep one file per person. Word lists and Excel stay one file.
- **Test**: `WordPerPersonDocumentMergerTests`. Isolated Blazor.Server build succeeded.
- **Officer**: Stop F5, rebuild, hard-refresh. Templates → **Word-da aç** on Şahsy kagyz with several people selected. Word opens one file; each person is on a new page. Preview download still saves a ZIP of one file per person.
- **Prevent**: Do not change Preview download or ZIP to the combined file unless officers ask. Keep the join on the Open in Word path only.
- **Cross-skill**: —

### 2026-12-29 — Clonable catalog rows hide placeholder validation

- **Need**: Klonlanýan row **1 AY ÝARLISA** showed **Barla** and a placeholder validation line. Officers asked to remove that validation warning from clonable template items.
- **Cause**: `BuildClonableEntries` used `EvaluateClonableReadiness`, which flagged missing or invalid placeholders and attached `WithInvalidPlaceholderHints`. Case rows already use `EvaluateCaseReadiness` and ignore placeholder problems.
- **Fix**: Clonable rows use `EvaluateCaseReadiness` and carry no placeholder hints. **Check** remains only when the file or the merge template is missing. `CloneOntoCase` no longer refuses a linked template because a placeholder failed validation.
- **Officer**: Restart, hard-refresh, open Templates → **Klonlanýan**. **1 AY ÝARLISA** shows **Taýýar** and no validation line. **Göçür** still copies the file onto the case.
- **Prevent**: Do not put placeholder validation back on the Clonable catalog. A missing file or an unlinked merge template is still flagged.

### 2026-12-29 — Klonlanýan catalog rows preview

- **Need**: Templates on the Resminamalar **Klonlanýan** tab could be cloned, renamed, edited, and downloaded, but clicking the row did not open Preview. This profile and Shared rows did.
- **Cause**: RenderClonableCards drew a static identity block. This profile and Shared wrap the same block in TemplatePreviewTarget, which calls PreviewEntryAsync. Generation already accepts the clonable profile:{id} key.
- **Fix**: Clonable rows use TemplatePreviewTarget (data-scope summary kept), the Preview busy bar, and **Open in Word** / **Open in Excel**. FocusEntryKey also looks in ClonableEntries.
- **Officer**: Stop F5, rebuild, hard-refresh. Templates → **Klonlanýan** → click ISG_YUZTUTMA_YS. Preview opens for the case people. **Göçür** still clones the file onto the case.
- **Prevent**: A new Resminamalar catalog pane must use TemplatePreviewTarget for the row identity, or the row cannot preview.

### 2026-12-29 — Resminamalar clonable tab is Klonlanýan

- **Need**: The Turkmen catalog tab **Göçürilýän** should be **Klonlanýan**, the same word as the prompt tab.
- **Fix**: `ApplicationReportPackage.ClonableTab` and the empty text `ClonableEmpty` in `UiStrings.messages.json` and `VisaUiMessageCatalog.g.cs`. The Clone button stays **Göçür**.
- **Officer**: Stop F5, rebuild, hard-refresh. Templates → the middle tab reads **Klonlanýan**.

### 2026-12-28 — Table header printed on a page that holds only the signatory

- **Need**: Excel sanaw with every person on page 1. Page 2 showed the table header above the signatory, with no people under it.
- **Cause**: Excel print titles apply to every page of the sheet. They cannot be switched off for one page.
- **Fix**: `ExcelListLastPage.Apply`, called by `ExcelReportGenerator`. When the signatory does not fit under the table, a manual page break moves the last person to the signatory page, under the repeated header (also when every person fits on page 1). With one person nobody can move, so `ExcelPrintTitles.RemoveFromFirstSheet` removes the repeated rows. ClosedXML cannot clear saved print titles, so they are removed from `workbook.xml`.
- **Page height**: both programs print at a whole percent. LibreOffice 26.8: `floor(0.946 x page-width ratio)`, up to 2 percent smaller when that saves a page, and no page for the empty rows of a merged signatory. Excel: `floor(0.9296 x ratio)` for a Calibri 11 workbook (0.95 for Arial 10), rows print at 0.9682 of their height, and the empty rows do count. Measured on 13 production templates. An earlier range check (0.944 to 0.893) moved the last person although the signatory fitted. Compare each result with a render **without** the page break, or an unneeded move looks correct.
- **Officer**: After the release, Preview or download the list again. Templates do not need a re-upload.
- **Prevent**: Do not predict an Excel page end from column widths alone. ClosedXML widths leave out 0.71 of padding per column.
- **Cross-skill**: visa2026-user-report-templates
### 2026-12-28 — Excel list left a large blank strip at the bottom of each page

- **Need**: Production Preview of `Turkmengaz_sanaw_template` printed three people on page 1 and left the bottom of the page blank.
- **Cause**: The template has a 1 inch bottom margin. Generation and Preview kept it, so a row that would otherwise fit moved to the next page. Many saved Excel templates have the same margin.
- **Fix**: `ExcelListSheetFit.ApplyPrintFit` and `ExcelPreviewPageLayout.ApplyLibreOfficePrintLayout` set the top and bottom margins to 0.25 inch, same as the sides. The Excel list prompt in `TemplateAuthorPromptBuilder` asks for the same margins. Rendered the production template with sample rows: 3 pages became 2.
- **Officer**: After the release, Preview or download the list again. Templates do not need a re-upload.
- **Prevent**: Rows stay whole, so a page can still end with a gap shorter than the next row. Check the margin before treating that gap as a bug.
- **Cross-skill**: visa2026-user-report-templates
### 2026-12-28 — Excel Preview clipped the signatory line

- **Need**: Turkmengaz Excel sanaw shows the full signatory in desktop Excel. Preview hid the bottom of **başlygynyň orunbasary**.
- **Cause**: The title and name are merged across two rows (`B11:F12`, `K11:M12`). Print area was taken from `RangeUsed()`, which stops at the first row of the merge (`A1:O11`). Excel still draws the whole merge; PDF Preview prints only the print area, so the second line is cut off.
- **Fix**: `ExcelListSheetFit.UsedRangeIncludingMerges` expands the print area through the last row of those merges. Generation, LibreOffice Preview, and DevExpress Preview all use it.
- **Officer**: Restart Visa2026 and Preview the same Excel list. The full signatory title and name stay visible under the table.
- **Prevent**: Do not set a sanaw print area from `RangeUsed()` alone when a footer cell is merged onto the next row.
- **Cross-skill**: —

### 2026-12-28 — Later list pages repeated the letter heading

- **Need**: Word and Excel sanaw lists, every application type. Page 2 showed the addressee, the date, and **Daşary ýurt raýatlarynyň sanawy** above the table. Later pages should show only the table-header rows.
- **Cause**: Excel generation set print titles from row 1 through the last row above the data (`Sanaw!$1:$5` on Turkmengaz). Word list merge could also leave **Repeat Header Rows** on the person row after the prototype was cloned.
- **Fix**: `ExcelListSheetFit.RepeatHeaderRows` now repeats only the column-header row, plus a number row when the table has one. `WordListRepeatingHeader.Apply` marks those same table rows and clears Repeat Header Rows on person rows. Existing saved templates pick this up on Preview / ZIP; officers do not re-upload.
- **Officer**: Restart Visa2026 and Preview the list again. Page 1 still has the heading. Page 2 starts with the table headers.
- **Prevent**: Do not set Excel print titles from row 1 on a sanaw. Do not leave `tblHeader` on a data row.
- **Cross-skill**: visa2026-user-report-templates

### 2026-12-26 — Open in Word/Excel shows a linear progress line

- **Need**: After click, Open in Word / Open in Excel should show async loading only. The officer asked for a linear progress line, not a circular spinner and not the long opening text.
- **Cause**: The button replaced its label with a circular spinner. The catalog footer also showed the opening sentence.
- **Fix**: `OnOpenOfficeStarted` clears status text. The button keeps **Open in Word** / **Open in Excel**. The catalog card shows the Preview-style linear indeterminate bar (`.app-report-package__preview-progress-track`).
- **Officer**: Restart/rebuild, hard-refresh, click **Open in Excel**. The row shows a sliding linear bar until Excel opens.
- **Prevent**: Open in Office loading is the linear bar on the card. Do not put a spinner on the button or a long opening sentence under the catalog.
- **Cross-skill**: —
### 2026-12-26 — Open in Word/Excel uses the download file name

- **Need**: Open in Excel showed `Turkmenistan_sanaw_template`. Preview Download Word/Excel already adds the date and time.
- **Cause**: Open in Office wrote the generated report under the catalog output name only.
- **Fix**: `ReportOfficePreviewBroker.ToPreviewFile` names the file with `BuildTimestampedOfficeDownloadFileName`, same as Preview download: `{name}_{dd.MM.yyyy}_{HH-mm-ss}.xlsx`.
- **Officer**: Restart/rebuild, Open in Excel again. Title looks like `Turkmenistan_sanaw_template_26.12.2026_16-00-00`.
- **Prevent**: Keep Open in Office file names on the same helper as Preview Download Word/Excel.
- **Cross-skill**: —
### 2026-12-26 — Open in Word/Excel beside Preview

- **Need**: Officers wanted the generated report in desktop Word or Excel, because PDF Preview can differ from the downloaded file.
- **Cause**: Catalog Preview converts Office bytes to PDF. The ZIP / Download file never goes through that conversion.
- **Fix**: This profile and Shared catalog rows have **Open in Word** / **Open in Excel**. The click generates the same bytes as Preview (TryBuildPreviewBundleAsync), writes them to `%LOCALAPPDATA%\Visa2026\ReportPreview` with no `.meta.json`, and opens the files read-only. Same-PC F5 writes and starts Office on the host. Production uses `visa2026edit:preview`. Row click still runs PDF Preview.
- **Officer**: Restart/rebuild, hard-refresh, open Templates, click **Open in Word** or **Open in Excel**. Production PCs that already installed the opener must run **Install on this PC** again so the opener learns `preview`.
- **Prevent**: Do not write preview copies into `TemplateEdit` or stamp `.meta.json` on them. Keep Preview and Open in Office on the same generator as ZIP.
- **Cross-skill**: visa2026-template-edit
### 2026-12-15 — ZIP name option A (number + date in parentheses)

- **Need**: Distinguish application number from date; date as `dd.MM.yyyy` (officer chose format A).
- **Cause**: Prior name was `{number}_{yyyyMMdd}.zip` with no visual separation and ISO-style date.
- **Fix**: `BuildPackageZipFileName` → `{FullApplicationNumber} ({dd.MM.yyyy}).zip` e.g. `11_-008 (10.11.2023).zip`.
- **Officer**: Restart/rebuild, Download package. File name shows number then date in parentheses.
- **Prevent**: Do not collapse back to a single underscore + `yyyyMMdd` without officer agreement.
- **Cross-skill**: —
### 2026-12-15 — ZIP download named application number + date

- **Need**: Downloads used `Resminamalar_{number}_{today}.zip` (e.g. `Resminamalar_11_-008_20261215`). Officers want the package file named from the case, not the word Resminamalar.
- **Cause**: `WordReportBundleBuilder` hardcoded the `Resminamalar_` prefix and used `DateTime.Now`.
- **Fix**: Outer ZIP name is `{FullApplicationNumber}_{ApplicationDate:yyyyMMdd}.zip` via `BuildPackageZipFileName` (slash flattened; empty date falls back to today). Fallback download name when FileData has no name is `Reports.zip`.
- **Officer**: Restart/rebuild, Download package again. File should look like `11_-008_20231110.zip` for that case — no Resminamalar prefix.
- **Prevent**: Do not put a static `Resminamalar_` stem on the outer ZIP; keep number + application date only.
- **Cross-skill**: —

### 2026-12-10 — Excel Preview rows collapse on Linux after LibreOffice 26.8.3

- **Symptom**: After the production image moved from LibreOffice 7.3.7.2 to 26.8.3.1, Dasary ýurt raýatlarynyň sanawy Preview on `10.100.128.26` still crushed the list. The first data row stayed readable and the rows under it overlapped. The downloaded `.xlsx` opened in Excel with the wrapped rows intact. Local F5 Preview of the same list stayed readable.
- **Root cause**: Ubuntu jammy `libreoffice-calc-nogui` is 7.3 and draws Excel rows differently from LibreOffice 26.8.3 on the local PC. Matching the version is not enough. Before `soffice`, Preview saves the sheet through DevExpress. On Linux that save writes height 15 onto rows that the generated workbook left automatic. LibreOffice then keeps that short height, so wrapped text overlaps. Windows DevExpress leaves those rows automatic, so local Preview can grow them.
- **Fix**: `docker/Dockerfile.runtime-base` installs Document Foundation LibreOffice 26.8.3 (`LibreOffice_26.8.3_Linux_x86-64_deb.tar.gz`, SHA-256 `e7cd3538e85818ff9dd9bb65386769fde927011242aace5a144989f4000dcabf`) under `/opt/libreoffice26.8`. The image also installs `libx11-xcb1`, `libxcb1`, `libxcb-shm0`, `libxcb-render0`, `libxt6`, `libcairo2`, and `libdbus-glib-1-2`. `visa2026-entrypoint.sh` puts `/opt/libreoffice26.8/program` on `LD_LIBRARY_PATH`. Excel Preview uses LibreOffice whenever `soffice` is installed, including local F5 (`ConvertExcelPreferringLibreOffice`). `ExcelPreviewPageLayout.RestoreAutomaticRowHeights` removes the stamped height from rows that had no stored height in the generated workbook, after the DevExpress save and before `PersistForLibreOffice`. Commit `aad471d5`.
- **Officer**: After the image with that commit is deployed, hard-refresh and open the same sanaw Preview. Each data row shows its wrapped lines, the table uses the page width, and the signatory stays below the table. Download Excel is unchanged.
- **Prevent**: Do not install Ubuntu's LibreOffice 7.3 for this preview. A runtime-base change rebuilds `webapia/visa2026-runtime-base:v1`; a normal app publish keeps the previous base. If `soffice --version` fails during the image build, read the missing-library line. The later Times New Roman check runs only because that start failed. Do not leave Linux DevExpress default row heights on rows the workbook left automatic.
- **Cross-skill**: setup-docker-engine

### 2026-12-10 — Excel Preview tiny table on Docker (LibreOffice print setup)

- **Symptom**: Resminamalar Excel Görmek on `.26` showed a small floating table with large white margins. The downloaded `.xlsx` looked correct in desktop Excel. Report Dashboard Excel Preview on the same host looked fine.
- **Root cause**: Docker Preview falls back to LibreOffice when Office File API would stamp evaluation. DevExpress `SavePreparedExcel` print options were not always what LibreOffice reads (`fitToPage` without explicit `FitToPages(1,0)`, Letter paper, centering). Dashboard workbooks already get ClosedXML `ReportDashboardExcelPrintLayout` before convert.
- **Fix**: `ExcelPreviewPageLayout.PersistForLibreOffice` — A4, landscape when wide, `FitToPages(1,0)`, used-range print area, narrow side margins, no center — applied in `TryLibreOfficePreparedExcel` before `soffice`.
- **Officer**: Redeploy Module/image to `.26`, hard-refresh, Preview the same catalog Excel again. Table should span page width like Dashboard. Download `.xlsx` unchanged. Compare the same template version (v1 vs v5 are different files).
- **Prevent**: Do not send LibreOffice a workbook that only has DevExpress in-memory print options. Keep column widths from the officer file.
- **Cross-skill**: —

### 2026-11-28 — Preview ignored bold saved by Sync

- **Need**: After Sync, Preview of yüztutma-energetika still showed the opening line in regular weight. The Word file had **Türkmenistanyň** bold.
- **Cause**: Sync wrote `UserReportTemplate` FileData. Preview and ZIP read the same-named `ApplicationProfileTemplate.TemplateFile`. That profile copy stayed on the older bytes.
- **Fix**: Sync also writes those bytes onto every same-name Word/Excel profile copy. The local profile row for yüztutma-energetika was updated to the synced file (21782 bytes).
- **Officer**: Click Preview again. **Türkmenistanyň** at the start of the body is bold. **Energetika** is regular in the saved Word file. To bold that word too, select it in Word, save, rebuild, then Sync.
- **Prevent**: Do not treat a matching master hash as “nothing to publish” while a profile copy still has different bytes.
- **Cross-skill**: —

### 2026-11-28 — Edit template writes to a local folder (Application)

- **Need**: Officers downloaded a template, edited it, then uploaded it. Edit should write the file on this PC and open Word or Excel from that folder.
- **Cause**: Catalog Edit had been removed. The remaining script saved into the browser Downloads folder and Sync asked the officer to pick the file.
- **Fix**: Edit template uses the browser folder grant (File System Access). The file is written under the chosen folder, Word or Excel is opened from that path when the host is this PC, and Sync to database reads the saved file back. Download Template stays behind the gear.
- **Officer**: Stop F5, rebuild, hard-refresh in Edge or Chrome. Templates → Edit template. In the folder picker paste `%LOCALAPPDATA%\Visa2026\TemplateEdit`, Select Folder. Save in Word, close it, then Sync to database. The row shows In folder.
- **Prevent**: Do not start the folder picker after a Blazor round-trip. The click handler in `template-staging-local.js` must call `showDirectoryPicker` while the browser still has the click.
- **Cross-skill**: —

### 2026-11-28 — Application form card on the Templates list

- **Need**: The filled visa application PDF was missing from the case Templates panel. That list showed only Word and Excel letters.
- **Cause**: Profile rows of kind PdfForm are excluded from the Resminamalar catalog. The filled form was only reachable from Review document copies.
- **Fix**: This profile leads with an Application form card. Preview opens the filled XFA in the preview slot for the header-selected people. The card is not a catalog row and is not part of Download package.
- **Officer**: Stop F5, rebuild, hard-refresh. People tab → check rows → **Preview Resminamalar**. Application form is the first item and opens the filled PDF. The same card is first on Templates → This profile.
- **Prevent**: Do not add the Application form card to ZIP selection or treat it as a Word/Excel template.
- **Cross-skill**: document-copies, pdf-form-mapping

### 2026-09-30 — Add existing template follows Fluent Dark

- **Need**: Resminamalar **Add existing template** was a white card (drop zone, name, Save to, Project contract, Data, Cancel) on the dark catalog.
- **Cause**: `.tac-modal` and its inputs used fixed `#fff` / `#f8fbff`.
- **Fix**: The dialog chrome uses `--tac-*` from the active theme. The uploaded document page stays paper white.
- **Officer**: Hard-refresh. Open Resminamalar → Add existing template. The form matches the catalog. Check light once.
- **Prevent**: Do not put `#fff` or `#f8fbff` back on `.tac-modal`, `.tac-drop`, or `.tac-input`.
- **Cross-skill**: —

### 2026-09-19 — Turkmen This profile tab is Şu Ýüztutma degişli

- **Need**: Resminamalar catalog tab **This profile** in Türkmençe must be **Şu Ýüztutma degişli**, not Bu profil.
- **Cause**: `ThisProfileTab` reused “Bu profil ({0})”.
- **Fix**: tk-TM → `Şu Ýüztutma degişli ({0})` (count kept).
- **Try**: Stop F5, rebuild, hard-refresh, Türkmençe. Left catalog tab reads Şu Ýüztutma degişli (N).
- **Prevent**: Do not use Bu profil for this instance catalog tab.
- **Cross-skill**: visa2026-application-profile

### 2026-09-19 — Turkmen Preview is Görmek

- **Need**: Resminamalar Preview button in Türkmençe must be **Görmek**.
- **Cause**: `ApplicationReportPackage.Preview` tk-TM was Öňünden görmek.
- **Fix**: That key (and Document copies Preview) → **Görmek**.
- **Try**: Stop F5, rebuild, hard-refresh, Türkmençe. Catalog Preview reads Görmek.
- **Prevent**: Do not use Öňünden görmek for Preview.
- **Cross-skill**: visa2026-application-profile

### 2026-09-18 — Catalog Sort + package-select mode (Application)

- **Symptom**: Officers confused ZIP checkboxes with Preview; wanted Sort by name/date.
- **Fix**: Browse mode hides checkboxes. **Download package** enters select-for-package (checkboxes + Select all / Clear / Cancel). **Sort** Newest/Oldest/Name A–Z/Z–A via `ApplicationReportPackageCatalogSortHelper`.
- **Try**: Stop F5, rebuild Blazor host, hard-refresh. Preview without checking. Download package → select → Download. Sort dropdown reorders This profile / Shared.
- **Prevent**: Do not show always-on ZIP checkboxes next to titles.
- **Cross-skill**: preview-slot

### 2026-09-18 — Additional WP location SANAW CHECK after Visa visible (Application)

- **Symptom**: 9/-007 Iş Rugsatnama goşmaça barjak ýeri. People & links Visa visible/linked; Resminamalar SANAW still CHECK with empty Visa_Number / Visa_StartDateText / Visa_ExpirationDateText.
- **Root cause**: Profile `RequirePersonVisa` controls UI tiles; dry-run reads merge-line `CurrentVisa`. `ApplicationType.ShowCurrentVisa` stayed false (catalog JSON updated, DB not yet synced). `ApplyVisibilityGatedReferenceFields` cleared CurrentVisa from Type.Show* even when profile requires Person Visa / Suppress hydrate.
- **Fix**: Gate clears via `ApplicationProfileConfigurationResolver.ShowCurrentVisa` / `ShowNextVisa`; skip clears when `SuppressPersonCurrentFieldSync`. Seed already has type `ShowCurrentVisa=true`; sync on restart. Add Visa_* keys to `BuildSanawyRowDictionary`.
- **Try**: Stop F5, rebuild Module, restart (type Show* overwrite). Re-open Resminamalar (reload catalog). SANAW should Ready when linked visa has number/dates.
- **Prevent**: Do not treat RequirePersonVisa UI toggle as Resminamalar Ready. Keep Type ShowCurrentVisa aligned with profile for dual-read.
- **Cross-skill**: application-profile | lookup-data
# Learnings (append-only): Resminamalar

Purpose: **catalog, seed gate, batch worker, preview, permissions, dialog UX** — not template token design.

**Read before every Resminamalar task:** skim **## Entries** (newest first).  
**Maturity loop & promotion rules:** [MATURITY.md](./MATURITY.md).

**Template merge / placeholders:** [visa2026-user-report-templates/learnings.md](../visa2026-user-report-templates/learnings.md).

**After a verified fix:** append one entry using the template below. **Do not** edit or delete prior entries.

```markdown
### YYYY-MM-DD — <short title> (<Application | ApplicationItem | seed | batch>)

- **Symptom**:
- **Try**:
- **Test**:
- **Root cause**:
- **Fix**:
- **Prevent**:
- **Cross-skill**: resminamalar | user-report-templates | security-access | lifecycle-docker | —
```

---

## Entries

### 2027-01-02 — ZIP göçür flashed a blank window; officer can keep a ZIP folder

- **Symptom**: On the Documents toast, **ZIP göçür** opened a white window that closed at once. Officers also wanted to choose where the ZIP is stored.
- **Cause**: The toast used `<a target="_blank">` to `/api/WordReportBatches/{id}/zip`. The attachment response opened a blank tab, started the download, and closed.
- **Fix**: `ZipDownloadToastActions` fetches the ZIP on the same page. **Change folder** stores a directory handle in IndexedDB (`visa2026-zip-download`). Later ZIP clicks write into that folder. With no folder, the browser download path is used. The same toast actions are on the PDF and person-export toasts.
- **Officer**: Stop F5, rebuild, hard-refresh. Finish a package, click **Change folder**, pick a folder, then **ZIP göçür**. The case page stays put and the ZIP lands in that folder.
- **Prevent**: Do not put `target="_blank"` back on toast ZIP links. Call `showDirectoryPicker` from the native click, not after a Blazor round-trip.
- **Verify**: Isolated Blazor.Server build (session zipfold), 0 errors. Browser click-through was not completed.
- **Cross-skill**: document-copies

### 2026-10-10 — Excel Preview red evaluation line (Application)

- **Symptom**: Resminamalar Excel Preview showed the red "For evaluation purposes only" line. The same `.xlsx` opened in Excel did not.
- **Try**: Redeploy, hard-refresh. Preview that Excel card. The red line should be gone. Download Excel stays the same file.
- **Test**: `ApplicationWordReportOfficePreviewPdfConverterTests` — 7 passed, including removal of the injected Evaluation Warning sheet. Module build succeeded.
- **Root cause**: Office File API paints that line as vector art on the preview PDF when the process license does not cover Spreadsheet. A text search of the PDF misses it, so Preview kept the DevExpress PDF. The downloaded workbook never goes through that export.
- **Fix**: When that export would paint the line, Preview uses LibreOffice on the prepared sheet and drops the injected Evaluation Warning sheet.
- **Prevent**: Do not treat a DevExpress Excel PDF as clean only because the banner phrase is absent from the file bytes.
- **Cross-skill**: —

### 2026-10-07 — Docker Hub Excel Preview matches the downloaded sanaw (Application)

- **Symptom**: Same yellow-marks sanaw. Local F5 Preview was right. `10.100.128.26` Preview was not. Download Excel from that host already opened correctly in Excel.
- **Try**: Pull the Docker Hub image, hard-refresh, Preview the Excel card.
- **Test**: Officer confirmed the Hub image. Preview on `10.100.128.26` matches the sheet.
- **Root cause**: The container converted Excel to PDF with LibreOffice and skipped the print-area and fit-to-page steps. The downloaded `.xlsx` never used that step.
- **Fix**: Excel Preview uses DevExpress first, same as local F5. Shipped in the Docker Hub image.
- **Prevent**: Do not send Excel Preview through `soffice` while a clean DevExpress PDF is available.
- **Cross-skill**: template-scan | lifecycle-docker

### 2026-10-07 — Excel Preview on Docker does not match the downloaded sheet (Application)

- **Symptom**: Same yellow-marks sanaw. Local F5 Preview matches the sheet. On `10.100.128.26` Preview does not. Download Excel from Docker opens correctly in Excel (merged title, columns, both people, signatory).
- **Try**: Redeploy the image, hard-refresh. Preview that Excel card. It should match the downloaded `.xlsx`. Download Excel stays the same file.
- **Test**: `ExcelPreviewPageLayoutTests` and `ApplicationWordReportOfficePreviewPdfConverterTests` — 14 passed, including a wide sanaw whose print area was only `A1`.
- **Root cause**: Docker has LibreOffice, and Excel Preview used it first. That path skips clearing the print area and fit-to-page. Local F5 has no LibreOffice, so Preview uses DevExpress Spreadsheet. The downloaded workbook never goes through that PDF step.
- **Fix**: Excel Preview uses DevExpress first, same as F5. LibreOffice runs only when that PDF still has the evaluation stamp, and then on the prepared sheet.
- **Prevent**: Do not send Excel Preview through `soffice` while a clean DevExpress PDF is available. Word Preview can still prefer LibreOffice.
- **Cross-skill**: template-scan | lifecycle-docker

### 2026-10-05 — Excel preview fails only on prod when the Excel card stores a Word file (Application)

- **Symptom**: Case 10/-1904 on `10.100.128.26`. Excel row **Preview could not be generated**. Same row on local F5 previews the spreadsheet. Browser console 404s and Helvetica warnings are unrelated.
- **Try**: Redeploy, hard-refresh. Preview that Excel card — it opens as the Word file that is actually stored. A card whose file is `.xlsx` still previews as Excel.
- **Test**: `WithProfileFile_excel_kind_keeps_word_when_the_saved_file_is_a_word_package` added. Module compile was not run in this session.
- **Root cause**: Profile `25d917a7-c2f0-44a0-bae1-c1fb6a786a9e` Excel row is `word/` bytes named `.docx` (25,911 bytes). Kind forced Excel, the name became `.xlsx`, and ClosedXML rejected the Word package. Local has a real workbook.
- **Fix**: The saved package chooses Word vs Excel. Kind is used only when the zip is neither.
- **Prevent**: Do not rename a `word/` package to `.xlsx` because the catalog kind is Excel.
- **Cross-skill**: —

### 2026-10-05 — Excel-to-Word preview download cancelled (Application)

- **Symptom**: Exporting an Excel sanaw as Word still looked wrong. Officers asked to drop that export.
- **Try**: Redeploy, hard-refresh. Excel row preview has one **Download Excel** and saves `.xlsx`. Word row preview has one **Download Word** and saves `.docx`.
- **Test**: Exporter and its tests removed. Native type still covered by `ApplicationProfileNestedTemplateCatalogHelperTests` and `AlignDownloadFileName_*`.
- **Root cause**: A second download converted the spreadsheet into a Word table. That copy did not match the sheet officers expected.
- **Fix**: Preview downloads the generated file only. Excel stays Excel. Word stays Word. Same-name Word and Excel rows still resolve by kind and by the nested file.
- **Prevent**: Do not add an Excel-to-Word download on Resminamalar preview.
- **Cross-skill**: —

### 2026-10-05 — Excel downloaded as Word lost the sanaw layout (Application)

- **Symptom**: Download Word on an Excel sanaw opened as a squeezed portrait table (Compatibility Mode). Download Excel kept the wide sheet, merged title, and Times New Roman.
- **Try**: Redeploy, hard-refresh. Download Word again — landscape page, merged title, column widths, and the same fonts. Download Excel stays `.xlsx`.
- **Test**: `ExcelSpreadsheetWordExporterTests.TryConvert_keeps_merged_title_column_widths_font_and_landscape` (3 passed).
- **Root cause**: Docker LibreOffice converted `.xlsx` to `.docx` and dropped column widths and merges.
- **Fix**: Build the Word file from the sheet (fixed column widths, merged cells, fonts, landscape or a wider page). Do not send the spreadsheet through LibreOffice.
- **Prevent**: Do not use `soffice --convert-to docx` for Resminamalar Excel downloads.
- **Cross-skill**: —

### 2026-10-05 — Excel preview can download as Excel or Word (Application)

- **Symptom**: Officers wanted an Excel catalog row saved as `.xlsx` or as `.docx`, whichever they choose.
- **Try**: Redeploy, hard-refresh. Preview an Excel row — **Download Excel** and **Download Word**. Preview a Word row — **Download Word** only.
- **Test**: `ExcelSpreadsheetWordExporterTests.TryConvert_writes_sheet_cells_into_a_docx` (2 passed).
- **Root cause**: Preview had one **Download Word/Excel** action and always used the generated package’s own extension.
- **Fix**: Excel preview offers both buttons. Word download converts the sheet (LibreOffice on Docker, otherwise a Word table of the used range).
- **Prevent**: Do not label an Excel download as Word. Do not hide the `.xlsx` download when a Word copy is added.
- **Cross-skill**: —

### 2026-10-05 — Excel preview download saved as .docx on Docker (Application)

- **Symptom**: Case NT 10/-1904 on `10.100.128.26`. This profile has Word and Excel rows with the same name. Preview of the Excel row was titled `….docx`. Download Word/Excel saved a Word file. Local F5 did not show it.
- **Try**: Redeploy the image, hard-refresh. Preview the Excel row — header and download end in `.xlsx`. Preview the Word row — `.docx`.
- **Test**: `ApplicationProfileNestedTemplateCatalogHelperTests` (same-name pick + nested Excel bytes), `ApplicationWordReportOfficePreviewPdfConverterTests.AlignDownloadFileName_renames_docx_label_when_bytes_are_xlsx`. 26 passed.
- **Root cause**: Merge looked up `UserReportTemplate` by name only. PostgreSQL `FirstOrDefault` returned the Word row. Docker LibreOffice converts by extension, so a `.docx` name on that file downloaded as Word. A workstation without LibreOffice sniffs the zip and hid the bad name.
- **Fix**: Pick the user template by Word vs Excel. Preview/ZIP use the nested row’s own file. Rename the download from the package (`xl/` → `.xlsx`, `word/` → `.docx`) before LibreOffice.
- **Prevent**: Do not resolve a shared display name with unordered `FirstOrDefault`. Do not let LibreOffice see a `.docx` path for spreadsheet bytes.
- **Cross-skill**: —

### 2026-09-17 — Add existing template shows CHECK (Application)

- **Symptom**: Case 6/-1024. This-profile GT-15 letter added via **Add existing template** showed **CHECK** and “placeholders were not extracted or validated.” Yellow-marks Approve on the same catalog is **Ready**.
- **Try**: Stop F5, rebuild. Add existing again — **Ready** when tokens validate. Re-add already-saved CHECK rows.
- **Test**: Blazor Convert save now calls `ExtractAndValidatePlaceholdersAsync` (same as Scan Approve).
- **Root cause**: Convert save linked a `UserReportTemplate` with file bytes and empty `Placeholders`.
- **Fix**: Extract + validate after Add existing / Convert save.
- **Prevent**: Do not treat an unextracted Add-existing file as Ready; do not skip Extract/Validate on Convert save.
- **Cross-skill**: template-scan

### 2026-09-17 — Sanaw Preview № / record number blank (Application)

- **Symptom**: Case 5/-789. This-profile Dasary Word Preview listed three people; **№** column empty. Review **RNUM** mapped.
- **Try**: Stop F5, rebuild. Preview again — 1, 2, 3. No Re-Approve.
- **Test**: `WordScanTableRowExpanderTests.Expand_fills_RNUM_from_RowNo`, `Enrich_copies_RowNo_to_RNUM`.
- **Root cause**: Merge stored `RowNo`; yellow-marks token is `{{.RNUM}}` (`RowNumber`).
- **Fix**: Alias `RowNo` / `RowNumber` / `RNUM`; expander fills from any of them.
- **Prevent**: Do not leave RNUM empty when RowNo is set.
- **Cross-skill**: template-scan

### 2026-09-17 — Invitation yellow-marks sanaw Preview fails; seeded direct-to-migration lists all people (Application)

- **Symptom**: Case 5/-789 Çakylyk Almak. This-profile Dasary sanaw Word/Excel Preview: **Preview could not be generated.** Case 8/-1307 Wizany uzaltmak **SANAW_WIZANY_UZTURMEK** Excel Preview showed 3 data rows.
- **Try**: Stop F5, rebuild. Preview invitation This-profile Word and Excel sanaw with all chips selected — one row per person, same as the seeded visa-extension sanaw. No Re-Approve.
- **Test**: `WordScanTableRowExpanderTests`, `ExcelReportMergedPrototypeRowTests`.
- **Root cause**: Seeded direct-to-migration files already contain a valid `{{#ds.rows}}`. Yellow-marks invitation copies do not (or the scan wrap / Excel vertical merge threw during expand).
- **Fix**: Word clone prototype row (strip same-row scan loop). Excel inject onto merge master; unmerge then `InsertRowsBelow`.
- **Prevent**: Do not treat invitation yellow-marks sanaws as broken DataScope; do not wrap Word loops at merge; do not insert Excel rows through a vertical merge.
- **Cross-skill**: template-scan

### 2026-09-17 — Sanaw Preview lists only one of five selected people (Application)

- **Symptom**: Case 8/-1048, five people selected. Catalog Preview of the yellow-marks Word (and Excel) *Daşary ýurt raýatlarynyň sanawy* showed one table row.
- **Try**: Stop F5, rebuild. Keep all five header chips selected. Preview the This-profile sanaw — five rows. Header letters stay one page.
- **Test**: `TemplateRosterLoopPlannerTests`, `ApplicationWordReportEntryGeneratorTests`, `TemplateScanOrchestratorTests.GenerateAsync_word_sanaw_table_writes_rows_loop`.
- **Root cause**: Scan Word had no `{{#ds.rows}}` around the prototype table row, so merge filled the first person only. Names containing *sanaw* were not treated as a single list document.
- **Fix**: Word Generate + merge wrap the table row with `#ds.rows`. Excel injects a loop when missing. *sanaw* in the template name is a list, not per-person Word.
- **Prevent**: Do not Preview a roster table as one page per person; do not omit `#ds.rows` on yellow-marks sanaws.
- **Cross-skill**: template-scan

### 2026-09-17 — Approve yellow-marks template missing from ZIP selection (Application)

- **Symptom**: After **Approve — save to profile** (This profile only), the new sanaw was not in the Resminamalar ZIP checkboxes. Shared tab still listed the seeded SANAW rows only.
- **Try**: Upload This profile only → Approve → Close. Open **This profile**. Shared stays empty for that name.
- **Test**: `ApplicationReportPackageSelectionHelperTests`.
- **Root cause**: Catalog reload unmounted the case Resminamalar host; ZIP selection did not add the new `profile:` key. This-profile-only backing names are hidden from Shared by design.
- **Fix**: Keep the catalog mounted, switch to This profile, select and highlight the saved name.
- **Prevent**: Do not treat Shared On/Off as the ZIP selection for This profile only.
- **Cross-skill**: template-scan

### 2026-09-12 — Cancel-visa Ýüztutma Preview 1 (bir) with two linked visas (Application)

- **Symptom**: 9/-001 Serdar. People & links Visa 2/2. Ýüztutma Preview and Review 6/7 still `1 (bir)`.
- **Try**: Preview Ýüztutma after Last-N visas are linked.
- **Test**: `ApplicationProfileInstanceCancelCountsTests`.
- **Root cause**: CVCNT used CurrentVisa + NextVisa (future start). Both visas already started.
- **Fix**: Count distinct Visa resolved links. Hydrator also sets NextVisa from the second pin.
- **Prevent**: Do not reuse NextVisa as the cancel-visa count after Last-N.
- **Cross-skill**: user-report-templates

### 2026-09-11 — Shared templates Recycle Bin like this-profile (Application)

- **Symptom**: Case 1/-59 Hasaba alysy uzaltmak. This profile showed SANAW / FORMA 16 / YUZTUTMA as SHARED with no trash; only the extra this-profile YUZTUTMA had Move to Recycle Bin.
- **Try**: Resminamalar gear on; trash on SHARED This-profile rows and Shared-tab ON rows.
- **Test**: `ApplicationProfileTemplateRecycleBinTests` (Category/Global can recycle; unique Shared purge may drop the linked user template).
- **Root cause**: `CanMoveToRecycleBin` allowed only `ProfileSpecific`. Shared nested includes could only be toggled OFF (hard delete). Shared tab had no recycle button.
- **Fix**: Recycle Bin accepts any live Word/Excel nested row. Shared tab shows the same trash when details are on. Recycled names leave Shared until Restore (Include restores the recycled row). Purge deletes the linked `UserReportTemplate` when the name is unused.
- **Prevent**: Do not treat Shared includes as undeletable seeds. Toggle OFF remains exclude; trash is Recycle Bin.
- **Cross-skill**: application-profile

### 2026-09-10 — Cover letter Preview one page per person (Application)

- **Symptom**: Yuztutma Hasapdan Çykarmak catalog Preview on case 9/-1444 was three identical letter pages (roster of three). One template should be one letter.
- **Try**: Resminamalar **This profile** → Preview **YUZTUTMA-HASAPDAN ÇYKARMAK** with all three people selected.
- **Test**: `UserReportMergeHeaderFallbackTests.Yuztutma_ds_tokens_are_application_header_only`, `ApplicationWordReportEntryGeneratorTests.UsesPerItemWordOutput_false_for_header_only_yuztutma_even_when_item_root`.
- **Root cause**: Preview scope is roster people. Header-only Word still counted as per-item because RootBo stayed ApplicationItem.
- **Fix**: `IsApplicationHeaderOnlyWordTemplate` + catalog `ApplicationHeader` skip per-person Word. `EnsureLinkedUserReportTemplate` syncs `RootBoType` on save. ZIP uses the same generator.
- **Prevent**: Do not PDF-merge one cover letter per selected person. Keep Şahsy / Forma 16 per person.
- **Cross-skill**: visa2026-template-scan | visa2026-user-report-templates

### 2026-09-10 — Word cover letter Preview empty AFNUM/MSRV/TPCNT (Application)

- **Symptom**: Nested Yuztutma letter catalog Preview filled ACPOS/CHFN only. Application number, date, addressee, and person count were blank. Output file was named for one roster person.
- **Try**: Case 10/-12521 Hasaba Almak; Preview `_Yuztutma-Hasaba Almak …_03`. Wizard Generate had the `{{ds.*}}` tokens.
- **Test**: `UserReportMergeHeaderFallbackTests`, `ScanTemplateDataScopeTests`, `ExcelReportSignatoryFooterTests.HeaderDictionary_includes_signatory_short_codes`.
- **Root cause**: Scan saved Both → ApplicationItem Word → per-person generate. Header short codes are not properties on `ApplicationRosterMergeLine`.
- **Fix**: Seed item-root Word merge from `BuildApplicationHeaderDictionary` (now includes MSRV/TPCNT/TPCTX/CHFN) and resolve missing keys on the instance. New header-only scans Approve as ApplicationHeader.
- **Prevent**: Do not treat a case cover letter as Şahsy/F16 per-person output. `{{ds.AFNUM}}` is an application scalar.
- **Cross-skill**: visa2026-template-scan | visa2026-user-report-templates

### 2026-09-09 — Excel Preview omitted ACPOS/ACFNM footer (Application)

- **Symptom**: Yellow-marks Review showed 13 mapped; 12 ACPOS and 13 ACFNM sat below the 11-column table. Resminamalar Preview of sanaw-hasaba almak.xlsx was landscape page 1 of 1 with blank space under the table — no signatory.
- **Try**: Case 2/-311 Hasaba Almak; Preview SANAW-HASABA ALMAK. Review placeholders vs catalog Preview. Not XtraReports.
- **Test**: `ExcelReportSignatoryFooterTests` (2 passed). Officer: stop F5, rebuild, Ctrl+F5, Preview the same Excel row. Footer should show Configuration Authorized Signatory position + full name.
- **Root cause**: Excel `BuildHeaderData` started from a thin `BuildApplicationHeaderDictionary` (number/date/company only). Footer cells merge with `item: null`, so they only fill from that dictionary. Scan footer tokens (`{{ds.ACPOS}}` / `{{.ACFNM}}`) were empty unless Extract had persisted non-row placeholders. Empty cells then dropped out of the PDF used range.
- **Fix**: Always put `Application_CompanyHead_PositionTm` / `FullName` on the header dictionary (Enrich adds ACPOS/ACFNM). Excel `.` tokens fall back to header when they are not on the loop row. Word merge starts from the same header dictionary.
- **Prevent**: Do not treat 12/13 as extra table columns. Signatory is the footer below the grid (seed map B6/I6). Do not rely on Placeholders Extract for those header scalars.
- **Cross-skill**: visa2026-user-report-templates | visa2026-template-scan

### 2026-09-09 — Excel Preview used portrait on wide sanaw (Application)

- **Symptom**: Hasaba almak sanawy (Excel) Preview was A4 portrait: columns squeezed, empty space at the bottom. Officers expected landscape from the 11-column sheet.
- **Try**: Case Resminamalar Preview on Hasaba almak sanawy. Do not open XAF XtraReports — Preview is `ApplicationWordReportOfficePreviewPdfConverter` (custom Office File API → PDF in the preview slot).
- **Test**: `ExcelPreviewPageLayoutTests` (9 with existing converter tests). Wide 11-column xlsx PDF first page Width > Height. Officer: stop F5, rebuild, Ctrl+F5, Preview the same row.
- **Root cause**: `ConvertExcelToPdf` set FitToWidth but left worksheet orientation at the workbook default (portrait). Existing templates often have no Landscape PageSetup.
- **Fix**: `ExcelPreviewPageLayout` — landscape when PageSetup is landscape or used width is wider than A4 portrait (~80 character units / 8+ columns). Applied on every Excel Preview. Upload/save/staging stamps Landscape + A4 into the stored xlsx when content is wide (print metadata only).
- **Prevent**: Do not add a portrait/landscape officer control. Do not "fix" `RegistrationListReport` for this Preview. Word Preview already follows `sectPr`.
- **Cross-skill**: visa2026-preview-slot | visa2026-user-report-templates

### 2026-09-03 — New profile showed flat library instead of This profile (0) (Application)

- **Symptom**: First case on a new Application Profile listed ~12 seeded Word/Excel rows with no This profile / Shared tabs. Officers expected This profile (0) and Shared (N).
- **Try**: Create a profile with no nested templates; open a case → Resminamalar.
- **Test**: `UsesProfileNestedCatalog_TrueWhenProfileHasNoNestedTemplates`. Officer: stop F5, rebuild, Ctrl+F5. New profile case shows This profile (0) empty dashed box and Shared with ON/OFF.
- **Root cause**: `UsesProfileNestedCatalog` was true only after at least one nested Word/Excel row existed. Empty profiles fell back to the visibility-filtered user-template list.
- **Fix**: Nested catalog (tabs + Shared library) whenever the instance has an Application Profile. Seeded flat list remains only for Type-only dual-read cases.
- **Prevent**: Do not treat “no nested rows yet” as “use the old Catalog list”.
- **Cross-skill**: visa2026-application-profile | visa2026-preview-slot

### 2026-09-03 — Shared include lives only on case (Application)

- **Symptom**: Configure profile still listed this-profile files and Shared Include/Exclude after case Resminamalar already owned authoring and ON/OFF.
- **Try**: Configure profile step vs case Resminamalar This profile / Shared.
- **Test**: Officer: stop F5, rebuild, Ctrl+F5. Wizard **Person data** is checkboxes only. Case Shared ON/OFF still persists as nested include.
- **Root cause**: Wizard kept a second catalog after case tabs shipped.
- **Fix**: Removed wizard template lists. Shared include stays `ApplicationProfileSharedTemplateIncludeHelper` on the case. Seeded nested rows still appear on This profile until an officer turns them OFF.
- **Prevent**: Do not add wizard Include/Exclude back. Do not auto-include the full Shared library on new profiles.
- **Cross-skill**: visa2026-application-profile

### 2026-09-02 — This profile / Shared tab bar vs utility links (Application)

- **Symptom**: This profile / Shared looked like the same blue links as Recycle Bin and Select all, all in one row with no teal tab bar.
- **Try**: Case Resminamalar vs `docs/prototypes/resminamalar-this-profile-tab-prototype.png`.
- **Test**: Ctrl+F5. Tabs left with thick teal underline; Recycle Bin and other actions on the right as smaller links.
- **Root cause**: Tabs used `DxButton` Link + `app-item-doc-copies__action-btn`; Recycle Bin used pane-tab CSS; utilities only `margin-left: auto` on Shared.
- **Fix**: Native tab buttons; `::after` 3px `#0f766e` on the catalog rule; Recycle Bin is a utility link; utilities always pushed right.
- **Prevent**: Do not put action-btn classes on This profile / Shared. Do not put Recycle Bin in the tablist.
- **Cross-skill**: visa2026-preview-slot

### 2026-09-02 — Shared OFF blocked on locked profile (Application)

- **Symptom**: Shared tab ON worked; OFF showed "Nested templates cannot be changed while this profile is locked" (case 8/-015 already in progress).
- **Try**: Nested-catalog case past office preparation; Shared tab; toggle a green ON row to OFF.
- **Test**: `IsAllowedResminamalarSharedIncludeMutation_AllowsSharedScopesOnly`. Blazor Debug build. Restart, hard-refresh: Shared OFF on a locked profile removes the include and the This profile SHARED row.
- **Root cause**: Config lock allows new nested templates (ON) and Recycle Bin field updates, but deleting a live include is an existing-row delete, so `EnsureNestedConfigurationEditable` threw.
- **Fix**: Carve-out for deleting Category/Global includes (`IsResminamalarSharedIncludeMutation`). Exclude marks the row deleted before the lock check. This-profile files still use Recycle Bin.
- **Prevent**: Do not allow delete of ProfileSpecific rows via Shared OFF. Do not open rename/file replace on locked profiles.
- **Cross-skill**: visa2026-application-profile | visa2026-resminamalar

### 2026-09-02 — This profile / Shared tabs with include toggle (Application)

- **Symptom**: Officers wanted This profile vs Shared on case Resminamalar, with a toggle so ON shared files appear on This profile marked SHARED.
- **Try**: Nested-catalog case workspace Resminamalar (not the seeded fallback list).
- **Test**: `ApplicationProfileSharedTemplateIncludeHelperTests`. Blazor Debug build. Restart, hard-refresh: This profile / Shared tabs; Recycle Bin stays a utility; Shared ON/OFF persists as nested include (same as wizard Include); This profile shows SHARED chip on ON rows; Download package stays on This profile.
- **Root cause**: Catalog listed only included nested rows; shared include/exclude lived only on the Application Profile wizard.
- **Fix**: `SharedEntries` on the catalog; `ApplicationProfileSharedTemplateIncludeHelper` CommitChanges include/exclude; tabs + pill toggle + SHARED chip CSS.
- **Prevent**: Do not put ZIP checkboxes or Download package on Shared. Do not make Recycle Bin a third content tab. Profiles without nested templates keep the old Catalog list.
- **Cross-skill**: visa2026-preview-slot | visa2026-application-profile

### 2026-09-02 — Quiet created/updated stamp on catalog cards (Application)

- **Symptom**: Officers wanted to see when a Resminamalar template was created or last changed, and by whom, without making the catalog louder.
- **Try**: Case workspace Resminamalar list (Word/Excel rows).
- **Test**: `TemplateCatalogAuditStampTests`. Blazor Debug build. Restart, hard-refresh: new/updated nested templates show a muted date · user line under Word/Excel. Hover for created vs updated. Recycle Bin still uses its own Removed line.
- **Root cause**: Catalog cards only showed format; `ApplicationProfileTemplate` / `UserReportTemplate` had no created/modified fields.
- **Fix**: Stamp `CreatedOnUtc` / `ModifiedOnUtc` + user name on save (skip Recycle Bin-only mutations). Schema heal. Catalog maps the fields; CSS `.resminamalar-catalog__meta` is 11px muted.
- **Prevent**: Do not put this on READY/CHECK chips. Recycle mutations must not rewrite created/updated.
- **Cross-skill**: visa2026-preview-slot

### 2026-09-02 — Case summary Project change left stale Resminamalar catalog (Application)

- **Symptom**: Changing **Project** on Case summary (e.g. 9/-003) did not swap contract-scoped nested templates on the Resminamalar tab.
- **Try**: Via-ministry case; this-profile template bound to one Project contract; Edit Case summary Project to another contract; open Resminamalar.
- **Test**: `ResminamalarCaseCatalogCacheTests` (3). Blazor Debug build. Officer: restart, hard-refresh, change Project, open Resminamalar — catalog should match the new contract (and hide the previous one).
- **Root cause**: Per-circuit `ResminamalarCaseCatalogCache` keyed only on ApplicationProfileInstance id, so leaving Overview and returning reused the old filtered list.
- **Fix**: Cache key includes Project contract and Migration service ids from Case summary header fields. Tab rebuilds when those lookups change. Catalog load Includes `ProjectContract` / `MigrationService`.
- **Prevent**: Do not cache the nested catalog by case id alone when visibility depends on Case summary lookups.
- **Cross-skill**: visa2026-template-scan | visa2026-preview-slot

### 2026-09-02 — Faster case Preview and Resminamalar tab switch (Application)

- **Symptom**: Preview of `SAHSY KAGYZ_117` took ~5s; Close was sticky; switching to Resminamalar showed Opening Resminamalar… while the catalog rebuilt.
- **Try**: Case 8/-015 with two people; Preview/Close then Overview → Resminamalar.
- **Test**: Officer confirmed after restart/hard-refresh. Converter/entry-generator tests earlier this session. Build skipped at commit request.
- **Root cause**: Tab switch and Preview both ran `CatalogService.Build` on the Blazor circuit. Nested catalog resolved each row with `AsEnumerable()` of every user template plus `TemplateFile` bytes. Şahsy Preview then generated and converted two Word files sequentially.
- **Fix**: Query merge templates by name without file blobs; cache case catalog; load catalog after first paint. Single-key Preview skips catalog Build; person merges and PDF convert run in parallel off the UI thread; Close hides the slot first.
- **Prevent**: Do not `AsEnumerable()` all `UserReportTemplate` rows with `TemplateFile` to match one name. Do not rebuild the 17-row catalog on Preview open/close or every tab remount.
- **Cross-skill**: visa2026-preview-slot

### 2026-09-02 — Case workspace chips, no By person / By type (Application)

- **Symptom**: Case Resminamalar Preview of `SAHSY KAGYZ_117` filled one person; officers did not want a By person / By type switch.
- **Try**: ApplicationProfileInstance 8/-015 with two people; Resminamalar Preview after header chips.
- **Test**: Officer confirmed after restart/hard-refresh. `UserReportSahsyKagyzNameTests` (8). Build skipped at commit request.
- **Root cause**: Empty `ApplicationItemIds` used application-scope generate (first row only). Nested Şahsy names were not treated as per-person Word output. The Document copies layout switch was extra chrome.
- **Fix**: Pass chip-selected `Person.ID`s into Preview/ZIP. `LooksLikeSahsyKagyzName` matches `SAHSY KAGYZ_*`. Flat catalog only; chips still filter people.
- **Prevent**: Do not add By person / By type on Resminamalar. Case Preview must pass `ApplicationItemIds`. Do not require exact `Sahsy kagyz` for per-person merge.
- **Cross-skill**: user-report-templates | visa2026-preview-slot

### 2026-09-01 — Gear-only Download Template / Review / Recycle (Application)

- **Symptom**: Catalog rows always showed Edit template, Download, Review placeholders, and Recycle; Download was labeled only Download.
- **Try**: Resminamalar catalog on ApplicationProfileInstance 8/-015.
- **Test**: Blazor Debug build. Officer: hard-refresh — default rows show Check + Preview; footer gear reveals Download Template, Review placeholders, Recycle. No Edit template.
- **Root cause**: Download and Review/Recycle were always visible; Edit template duplicated Download for getting the file.
- **Fix**: Removed catalog **Edit template**. Renamed Download → **Download Template**. Gated Download Template, Review placeholders, and Recycle behind `ShowDetails` (footer gear). Preview stays always on.
- **Prevent**: Do not put template-file / remap / recycle actions on the default catalog row. Keep Recycle Bin tab Restore / Delete permanently always visible on that pane.
- **Cross-skill**: visa2026-preview-slot

### 2026-09-01 — Hide Sync footer; recycle-bin icon on catalog rows (Application)

- **Symptom**: Footer **Sync to database** crowded Download package / Refresh. Row **Delete** text wrapped onto a second line.
- **Try**: Resminamalar catalog on ApplicationProfileInstance 8/-015.
- **Test**: Blazor Debug build. Officer: hard-refresh — footer is Download package + Refresh + gear; nested rows show a recycle-bin icon (tooltip still Move to Recycle Bin).
- **Root cause**: Staging sync sat on the always-visible footer; Move to Recycle Bin used the localized **Delete** label.
- **Fix**: Removed the catalog footer Sync button. Row action is an icon button (`.resminamalar-catalog__recycle-btn`); confirm bar still says Move to Recycle Bin.
- **Prevent**: Do not put desktop staging Sync next to ZIP download. Keep Recycle Bin tab **Delete permanently** as text (that is a different action).
- **Cross-skill**: visa2026-preview-slot

### 2026-09-01 — Review placeholders from catalog row (Application)

- **Symptom**: Officers could Preview a filled merge from Resminamalar but could not reopen Create-from-yellow Review to remap placeholders on that nested template.
- **Try**: Catalog Preview of Gaybo-BORÇNAMA_115, then need Review of the saved template (tokens, no yellow).
- **Test**: `ScanOfficeLibraryTokenExtractorTests`; `ScanYellowHighlightGateTests.Apply_ExistingTokens_NoYellow_Passes`; Blazor Debug build.
- **Root cause**: Scan wizard started at Upload only; Analyze required yellow highlights. Saved templates have `{{…}}` after Approve strips yellow.
- **Fix**: Catalog **Review placeholders** loads nested `ApplicationProfileTemplate` bytes into `OpenForExistingTemplateAsync`. Token clusters drive the field plan when yellow is absent.
- **Prevent**: Do not send officers to desktop Edit template for placeholder remap. Seeded user-only rows (no nested profile id) stay without this button.
- **Cross-skill**: visa2026-template-scan

### 2026-09-01 — Scan Word letter Preview empty (`{{.PFN}}` no loop) (Application)

- **Symptom**: `6aylık-BORÇNAMA_02` READY after Create from yellow marks; catalog Preview **Preview could not be generated**.
- **Try**: Approve yellow-mark Word letter with `{{.PFN}}` / `{{.ASPN}}` and no `{{#ds.rows}}`.
- **Test**: `UserReportLooseRowTokenPromoterTests`; officer re-Approve then Preview.
- **Root cause**: DocxTemplater binds `{{.X}}` on `ds` when there is no rows loop; those keys were never copied onto the root model, so generate returned no file.
- **Fix**: `PromoteLooseRowTokensOntoRoot` copies first-roster values onto `ds` when extracted tokens include `{{.X}}` and no `#ds.rows` / `#ds.ApplicationItems`.
- **Prevent**: Word letters from scan may emit row tokens; merge must flatten first person onto `ds` or the letter must use a loop.
- **Cross-skill**: visa2026-template-scan | user-report-templates

### 2026-08-31 — Recycle Bin Move progress while waiting (Application)

- **Symptom**: After **Move to Recycle Bin**, the confirm bar sat still with no progress while the save/reload ran, so it looked like nothing happened.
- **Try**: Catalog Delete → confirm **Move to Recycle Bin** on `SANAW_CLK_07`.
- **Test**: Blazor Debug build. Officer: confirm Move — footer/card show indeterminate progress and “Moving …”; then the row leaves Catalog.
- **Root cause**: `_recycleBusy` only disabled buttons. `StateHasChanged` did not yield, so the circuit started the ObjectSpace commit before a progress paint.
- **Fix**: Keep the confirm. Show Preview-style progress on the card and footer; `Task.Yield` after busy paint; Restore/Purge use the same indicator.
- **Prevent**: Recycle mutations that touch ObjectSpace must yield after setting busy so the indicator can render.
- **Cross-skill**: —

### 2026-08-31 — Recycle Bin Delete persists but catalog row stays (Application)

- **Symptom**: Catalog **Move to Recycle Bin** writes `RecycledAtUtc` (Recycle Bin count can already be > 0) but the same card stays in Catalog.
- **Try**: Confirm Delete on `SCREENSHOT 2024-08-28 11:53:28` while Recycle Bin already had 4 items.
- **Test**: Nested catalog helper + Recycle Bin tests; Blazor Debug build. Officer: restart, Move to Recycle Bin — row leaves Catalog immediately, Recycle Bin count increments.
- **Root cause**: Catalog reload used tracked `ApplicationProfileTemplate` instances. EF kept `RecycledAtUtc == null` after another ObjectSpace committed. Overlay then dropped as soon as the bin list looked updated, which put the stale catalog row back on screen.
- **Fix**: Recycle vs live lists keyed from an `AsNoTracking` id query; reload tracked rows from the store; keep the catalog overlay until the parent catalog list no longer contains the row **and** the bin list contains it.
- **Prevent**: Do not classify Recycle Bin from identity-map `RecycledAtUtc` after a different ObjectSpace saved. Do not drop a pending overlay on `inBin` alone.
- **Cross-skill**: application-profile

### 2026-08-31 — Recycle Bin Delete no-op on locked profile (Application)

- **Symptom**: Catalog Delete shows confirm; **Move to Recycle Bin** does not move the row (case already In progress). Recycle Bin count unchanged.
- **Try**: Confirm on `SCREENSHOT 2024-08-28 115127` / SANAW_CLK_* while profile is config-locked.
- **Test**: `IsAllowedResminamalarRecycleBinMutation` (recycle fields yes; TemplateName no; purge only when already recycled); lock helper + Recycle Bin tests; Blazor Debug build.
- **Root cause**: `EnsureNestedConfigurationEditable` blocks saving existing `ApplicationProfileTemplate` after lock state A. Recycle is an update of `RecycledAtUtc`, not a new row. Confirm UI also hid the lock exception.
- **Fix**: Allow Recycle Bin-only mutations (recycle/restore fields or purge of an already-recycled row) while locked; show the exception and clear confirm on failure.
- **Prevent**: Do not treat Recycle Bin as a configuration-template edit; still block rename/file replace on locked profiles.
- **Cross-skill**: application-profile

### 2026-08-31 — Resminamalar Recycle Bin for officer templates (Application)

- **Symptom**: Officers needed to remove extra scan/convert templates (SANAW_CLK_*) without destroying them; Recycle Bin did not exist.
- **Try**: Catalog **Delete** on this-profile nested rows; Recycle Bin **Restore** / **Delete permanently**.
- **Test**: `ApplicationProfileTemplateRecycleBinTests`; nested catalog hides recycled and stays on nested mode when only recycled remain; schema SQL includes `RecycledAtUtc`; Blazor Server Debug build.
- **Root cause**: Nested `ApplicationProfileTemplate` had no recycle fields; catalog listed every Word/Excel row; empty catalog hid the component.
- **Fix**: `RecycledAtUtc` / `RecycledByUserName`; catalog Delete moves ProfileSpecific rows; Recycle Bin tab Restore/Purge; seeded Category/Global have no Delete; re-Approve same name clears recycle.
- **Prevent**: Do not use XAF `GCRecord` / generic `IsDeleted` for this; do not fall back to seeded user catalog when only recycled nested rows remain.
- **Cross-skill**: application-profile | template-scan

### 2026-08-31 — Excel catalog Preview ran Word PDF (`report_….docx`) (Application)

- **Symptom**: Scan-saved Excel READY with people; catalog Preview is a white PDF titled `report_20230321.docx`; same-case Word Preview fills.
- **Try**: Extra col A / print-area PDF tweaks; officer screenshots of wizard + catalog.
- **Test**: `ApplicationWordReportEntryGeneratorTests` (nested `profile:` catalog → `.xlsx`); `ApplicationWordReportOfficePreviewPdfConverterTests` (xlsx bytes named `.docx` still Spreadsheet PDF).
- **Root cause**: `ResolveDownloadFileName` matched only `user:{id}`. Profile-nested catalog keys are `profile:{id}`, so lookup missed and fell back to `report_yyyyMMdd.docx`. Converter chose Word from the extension.
- **Fix**: Match catalog by `UserReportTemplateId` (and keep `user:` key); always use `GetEffectiveOutputFormat()` for `.xlsx`/`.docx`. Converter sniffs ZIP `xl/` vs `word/` before the filename.
- **Prevent**: Never infer Office PDF path from filename alone; never require `user:` keys on nested profile catalogs.
- **Cross-skill**: template-scan

### 2026-08-31 — Excel Preview PDF blank while Word Preview fills (Application)

- **Symptom**: Scan-saved Excel READY; catalog Preview is a white page; same case Word sanaw Preview shows people.
- **Try**: Extra empty column A so `{{#ds.rows}}` validates; Download Excel vs Preview PDF.
- **Test**: Diff gate prepend test; Module compile with `ExportToPdf(stream, PdfExportOptions, sheetName)`.
- **Root cause**: Stale worksheet print area (empty col A) exported as first PDF page; Word uses RichEdit so it is unaffected.
- **Fix**: `ClearPrintRange` + used-range print + fit-to-width + export named first sheet only.
- **Prevent**: Do not `ExportToPdf(stream)` on a workbook that still has Print_Area from the officer sample.
- **Cross-skill**: template-scan

### 2026-08-31 — Catalog Download template + Excel ds.rows vs merged cells (Application)

- **Symptom**: Yellow-mark Excel `Sanaw_clk_05` saved READY; Generate warned `Skipped ds.rows` on merged `J5:K5`; catalog Preview failed; officers asked to download saved templates from Resminamalar.
- **Try**: Align loop with `Sanaw_ckl_map.md` (col A); add per-row Download.
- **Test**: `TemplateRosterLoopPlannerTests` merge skip → C5; Module/Blazor build; officer: Download gets `.xlsx`; re-Approve after rebuild → Preview with `#ds.rows` in A (or next unmerged free col).
- **Root cause**: Loop write landed on/near merge `J5:K5` (non-anchor skip); no catalog action for raw template file (only Edit under gear + filled ZIP).
- **Fix**: Planner skips merged/formula cells when workbook bytes passed; catalog **Download** via `TryReadTemplateFileAsync` + `IFileDownloader` (always visible, not gear).
- **Prevent**: Always pass scan source workbook into `PlanExcelLoopsFromSubstitutions`; never place `{{#ds.rows}}` inside merges.
- **Cross-skill**: resminamalar | template-scan | user-report-templates

### 2026-07-31 — Officer caption Templates + dedicated brand mark

- **Ask**: Dedicated brand like Document Copies; rename Resminamalar to Templates (catalog shows template previews).
- **Fix**: `Templates` ImageName + `TemplatesBrandMark` / `templates-brand.css`; slot title brand; `ApplicationReportPackage.Title` + action/view captions → Templates / Şablonlar / Шаблоны.
- **Prevent**: Do not use `BO_FileAttachment` or DocumentCopies paperclip for this occupant; keep internal code names (`ResminamalarSlot*`) unless a full rename is requested.
- **Cross-skill**: preview-slot

### 2026-07-31 — Catalog card chrome aligned with Document Copies (Application | ApplicationItem)

- **Ask**: Match Resminamalar preview-slot catalog look to Person Document Copies Prototype A cards.
- **Fix**: Flat selectable cards via `.resminamalar-catalog` + `ResminamalarCatalogFormatIcons` (Word/Excel circles); keep checkbox + READY/CHECK + Preview + Download package (no Open/expand sections).
- **Prevent**: Do not reuse `.doc-copies-catalog` exclusive expand for Resminamalar — templates are ZIP leaf rows; share visual tokens only.
- **Cross-skill**: preview-slot | person-document-copies

### 2026-06-06 — Application Resminamalar not replaced by ApplicationItem Resminamalar

- **Symptom**: Application DetailView Resminamalar open (catalog or PDF); nested ApplicationItem ListView Resminamalar left previous preview visible.
- **Try**: Open app-scope slot, select item row, click Resminamalar on ListView.
- **Test**: Slot shows item-scoped catalog; any open PDF closes; Application DetailView can stay active without closing slot until its owning view deactivates.
- **Root cause**: `OpenResminamalarAsync` updated service state but Blazor reused `ResminamalarSlotPanel` (`_previewActive` stuck true); close controller closed on any view deactivate.
- **Fix**: `OccupantKey` + `OwnerViewId` on state; `@key="_state.Version"` on panel; occupant change resets preview in panel; controllers pass `View.Id`; owner-aware `VisaPreviewSlotCloseController`.
- **Prevent**: Any new slot occupant must bump `Version` and use distinct `OccupantKey`; never rely on parameter set alone when local UI state exists.
- **Cross-skill**: —

### 2026-06-06 — Resizable preview slot splitter (drag + session persist)

- **Symptom**: Fixed ~40vw slot width; officers could not widen/narrow for long template names or PDF reading.
- **Try**: Drag left edge of `#visa-preview-slot` while Resminamalar or file preview open.
- **Test**: Width clamps 320–720px (max 75% shell); persists in `sessionStorage` key `visa.previewSlot.widthPx`; double-click handle resets to CSS default 40vw; `syncInlinePreviewHeight()` runs after resize.
- **Root cause**: Phase 1 slot used static `flex: 0 0 40vw` only.
- **Fix**: `.visa-preview-slot__resize-handle` + `visaPreviewDrawer.initSlotResize()` / `applySlotWidth` / `restoreSlotWidth` in `_Host.cshtml`; `--resizing` disables transition during drag.
- **Prevent**: Any inline PDF viewer in the slot should call `syncInlinePreviewHeight` after layout width changes.
- **Follow-up**: Handle visible but not draggable — slot child (`ResminamalarSlotPanel`) painted above handle; `overflow:hidden` clipped hit area. Raised handle `z-index:200`, `pointer-events:auto`, content `z-index:1`; open slot `overflow:visible`; `pointerdown` + `setPointerCapture` on handle.
- **Follow-up**: Increase (drag left) still stuck — `lostpointercapture` ended drag over main app; flex `flex-basis` on slot could not take space from `<app>`. Switched open layout to **CSS grid** on `#visa-app-shell` (`1fr` + `--visa-preview-slot-width`); resize sets shell CSS var; removed pointer capture / `lostpointercapture` stop.
- **Cross-skill**: —

### 2026-06-06 — Inline slot: template names and Preview invisible (dark theme)

- **Symptom**: Resminamalar slot showed checkboxes + green **Ready** only; template titles and **Preview** link buttons missing.
- **Try**: Open slot from ApplicationItem ListView / Application detail in dark theme.
- **Test**: After fix — names, Preview, Select all, Download package visible; theme matches main app.
- **Root cause**: `#visa-preview-slot` renders outside `<app>`; `background` fell back to light `--bs-body-bg` while `color: inherit` kept dark-theme light text; only `.app-report-package__readiness--ready` had explicit color.
- **Fix**: `visaPreviewDrawer.syncSlotTheme()` copies `--dxbl-*` / `--bs-*` vars from app root; slot CSS uses inherited colors; inline-slot layout stacks row actions vertically.
- **Follow-up**: Template titles still crushed — modal `group-head` 2-col grid + `min-width:0` flex shrink in narrow slot; added `app-report-package__slot-entry` stacked markup for `UseInlinePreview`.
- **Follow-up**: Theme switch while slot open left stale dark inline vars — `ensureThemeWatcher()` + clear/copy on `class`/`data-bs-theme`/stylesheet changes; apply `dxbl-application` + theme classes on `#visa-preview-slot`.
- **Prevent**: Any global UI outside `<app>` must sync theme on open, not rely on `color: inherit` alone.
- **Cross-skill**: —

### 2026-06-06 — Resminamalar moved from modal to global inline preview slot (phase 1)

- **Symptom**: Resminamalar opened a modal DetailView; ministry letters already used `#visa-preview-slot` split pane.
- **Try**: Click **Resminamalar** on Application detail / ApplicationItem ListView; preview PDF; ministry letter click regression.
- **Test**: `dotnet build` Module + Blazor (full slnx may fail if app running locks DLLs).
- **Root cause**: Controllers opened `ApplicationReportPackageListHost` modal; preview used `ApplicationReportPackagePreviewDialog` popup.
- **Fix**: `IVisaPreviewSlotService` + `VisaPreviewSlotHost` / `ResminamalarSlotPanel` / `ReportPackageInlinePreview`; controllers call `OpenResminamalarAsync`; empty catalog shows message in slot.
- **Prevent**: Reuse slot orchestrator for future document-copies / FileData preview (phase 2); do not duplicate generation path.
- **Cross-skill**: —

### 2026-06-06 — Application Resminamalar disabled with no feedback (empty Application scope)

- **Symptom**: **Resminamalar** on **Application** detail looked dead for types like **App_Inv_And_WP** (no Application-root templates); no message.
- **Try**: Open **Çakylyk we Iş Rugsatnamasyny Almak** vs **Wiza we Iş Rugsatnamasyny Uzaltmak** on Application detail.
- **Test**: Saved application with zero Application-scope catalog → button clickable → warning names application type; dialog still does not open.
- **Root cause**: `Enabled["NoApplicableReports"]` blocked click before `Execute`; warning in `Execute` was unreachable.
- **Fix**: Enable for persisted applications only; `WordReports.NoApplicationScopeTemplates` warning on click when Application-scope catalog empty.
- **Prevent**: Distinguish **disabled** (unsaved / no record) vs **empty catalog** (click → explain type + scope); item-scope templates stay on Application items ListView.
- **Cross-skill**: —

### 2026-06-06 — Sanaw preview failed from ApplicationItem Resminamalar (ItemRows)

- **Symptom**: **Sanaw** / **Sanaw_uzt.docx** — Extract + Validate OK; Resminamalar **Preview** shows “Preview could not be generated”; dry-run falsely warns `RowNo` empty.
- **Try**: Reproduce from **ApplicationItem** ListView → **Resminamalar** → Preview **Sanaw** (ApplicationItem root, `{{#ds.rows}}`).
- **Test**: Preview PDF opens; ZIP contains one **Sanaw** docx with all selected lines; no `RowNo` readiness hint.
- **Root cause**: `UsesPerItemWordOutput` treated every ApplicationItem Word template as one file per person. Sanaw merge then used labor-contract row keys instead of `BuildSanawyRowDictionary`. Dry-run read `RowNo` off `ApplicationItem` (synthetic merge key, not a BO property).
- **Fix**: `UserReportMergeDataHelper.UsesSingleDocumentItemList` → Sanawy lists generate once via `Application` + selected items; `BuildSingleItemRowsForTemplate` for true per-item templates (Contract, Forma 16); dry-run skips `RowNo`/`RowNumber`.
- **Prevent**: ItemRows **list** templates (Sanaw, Sanaw_ckl) vs **per-person** templates (Contract) — preview and ZIP must share `ApplicationWordReportEntryGenerator` only; see user-report-templates for row builders.
- **Cross-skill**: user-report-templates

### 2026-06-06 — Empty User Report Template list after deploy (seed)

- **Symptom**: **Reports → User Report Template** shows “No data”; Resminamalar dialog empty.
- **Try**: Confirm `UserReportTemplate` row count in DB; restart app; check console for seed log.
- **Test**: After fix, console shows `User report template seed completed (N template(s)…)`; ListView populated.
- **Root cause**: `UserReportTemplateUpdater` runs during XAF `CheckCompatibility()` in `Startup.AddBuildStep` **before** `XafApplication.ServiceProvider` exists → seed skipped; DB version still advanced → updater not re-run on next launch.
- **Fix**: `UserReportTemplateSeedGate.EnsureSeeded` in `Startup.Configure` after DI is built; shared `EnsureLinkIndexesAndSeedTemplates` on updater.
- **Prevent**: Any seed logic needing scoped services must run from gate or when `ServiceProvider` is confirmed non-null; log to console on defer/skip.
- **Cross-skill**: —

### 2026-06-06 — Code-backed system reports removed (catalog)

- **Symptom**: N/A (intentional removal).
- **Try**: —
- **Test**: Catalog keys are only `user:{Guid}`; no System/Custom section headers.
- **Root cause**: Ministry outputs moved to **`Resources/Templates/`** user seeds; `IWordReportDefinition` removed.
- **Fix**: Catalog and generator only emit **`user:{Guid}`** keys.
- **Prevent**: Use **`visa2026-resminamalar`** + **`visa2026-user-report-templates`**, not **`visa2026-word-reports`**.
- **Cross-skill**: —

### 2026-06-06 — Extract placeholders security error (Edit template)

- **Symptom**: “Saving UserReportPlaceholder is prohibited by security rules” on Extract.
- **Try**: Reproduce from **User Report Template** detail with Users role.
- **Test**: Extract completes; placeholder grid repopulates.
- **Root cause**: Users role lacked delete on child placeholders; Extract replaces rows.
- **Fix**: Full CRUD on `UserReportPlaceholder` in `Updater.cs`; `UserReportTemplateController` uses non-secured object space after edit check.
- **Prevent**: Maintenance actions that delete/recreate child rows need matching permissions or non-secured OS pattern.
- **Cross-skill**: security-access

### 2026-06-25 — "Sync to database" fails with XAF context errors (local sandbox staging)

- **Symptom**: Sync → "1 failed"; errors progress through: `Value(ImageContentStorage) is null` → `valueManager.browserStorage is null` → `ValueManagerContext.Storage is null` (400 BadRequest).
- **Root cause (layered)**:
  1. `FileData.Content = bytes` and `FileData.LoadFromStream()` both route through DevExpress's Blazor browser-file-storage pipeline (`[FileAttachment]`). That pipeline requires a live Blazor circuit; an HTTP API call has none → crash.
  2. After switching to raw SQL (`efObjectSpace.DbContext.Database.ExecuteSqlRaw`), `EnsureEditAccess()` → `SecuritySystem.IsGranted()` triggered `ValueManagerContext.Storage is null`. `ValueManagerContext` is also circuit-scoped — absent in HTTP API context.
- **Fix**:
  - Write template file content via `ExecuteSqlRaw("UPDATE [FileData] SET [Content]=... WHERE [ID]=...")` — bypasses all XAF file-storage hooks entirely.
  - Remove `EnsureEditAccess()` from the HTTP upload path; `[Authorize]` on the controller handles authentication.
  - Wrap the entire `ImportUploadedContentAsync` body in a top-level try-catch → always returns `200 {status:"Failed", errorMessage}` rather than a 400.
  - Wrap `ExtractAndValidatePlaceholdersAsync` separately — if it fails (same context issue), the import still reports `Imported`.
- **Pattern**: Any XAF service called from a plain HTTP API controller must avoid: `FileData.Content =`, `FileData.LoadFromStream()`, `SecuritySystem.IsGranted()`, and any method that accesses `ValueManagerContext`. Use raw SQL or EF Core `DbContext` directly for file writes; use `[Authorize]` for auth.
- **Prevent**: Keep a single "load template + write file" helper that accepts `EFCoreObjectSpace` and does only SQL; do not go through `IObjectSpace` property setters for `[FileAttachment]` properties from API controllers.
- **Cross-skill**: user-report-templates (FileData pattern), security-access (SecuritySystem scope)

### 2026-06-06 — Readiness warnings vs ZIP failure (UX)

- **Symptom**: Officers thought **Check** chip blocked export.
- **Try**: Download package with only Warning rows checked — confirm gap dialog vs worker error.
- **Test**: ZIP succeeds after confirm; hard failure only in batch worker log (DocxTemplater).
- **Root cause**: Dry-run hints are advisory; gap confirm is optional cancel only.
- **Fix**: Document in APPLICATION_REPORT_PACKAGE; triage table in resminamalar skill.
- **Prevent**: Distinguish catalog warnings from worker error logs when triaging.
- **Cross-skill**: user-report-templates (when log shows token replace error)

### 2026-09-23 — Office File API evaluation banner on Preview (.26 Docker)

- **Symptom**: Resminamalar Görmek PDF showed red "For evaluation purposes only" / DevExpress Office File API (v23.2) banner. Not XAF dx-license DOM.
- **Try**: Install DevExpress_License.txt under `/home/app/.config/DevExpress` and restart — banner remained (runtime license still trial for Office File API on this image).
- **Root cause**: Preview uses `RichEditDocumentServer`/`Workbook` ExportToPdf; evaluation text is baked into PDF when Universal/Office File API is not licensed for the process.
- **Fix**: Prefer **LibreOffice** headless (`soffice --convert-to pdf`) in `ApplicationWordReportOfficePreviewPdfConverter` when available; detect stamp via `OfficePreviewEvaluationStamp`; Dockerfile installs `libreoffice-writer-nogui`/`calc-nogui`; entrypoint sets `LD_LIBRARY_PATH` for `/usr/lib/libreoffice/program`. Hot-patched Module DLL + apt LibreOffice on running `.26` container pending Hub republish.
- **Prevent**: Next Hub image must include LibreOffice packages (Dockerfile) so recreate does not drop soffice. Do not confuse with XAF `_Host.cshtml` watermark suppression.
- **Cross-skill**: preview-slot | lifecycle-docker
