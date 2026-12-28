# Edit template — learnings

Append-only. Newest first. Add a row only after a verified fix. Promote a repeated cause into [SKILL.md](./SKILL.md) **Scenarios**.

## Entries

### 2026-12-28 — Sync failed. Template not found.

- **Need**: On production `10.100.128.26`, Home **Sync** on `Turkmengaz_sanaw_template.xlsx` said **Sync failed. Template not found.**
- **Cause**: The sandbox already held a file with that name from `localhost:5001`. The opener kept the file and its `.meta.json`, and changed only `serverBase` and `ribbonToken`. Sync then posted the localhost `templateId` to production. The same happens when a template is deleted and added again under the same name.
- **Fix**: `Invoke-Visa2026TemplateEdit.ps1` compares the meta `templateId` with the template Edit was clicked on. When they differ, it moves the local file to `TemplateEdit\Previous\<yyyyMMdd-HHmmss> <name>` and downloads the server's file with a new meta. When the file is open in Office, it stops and asks to close it. Unsynced edits of the same template stay in place. Tested against a mock server (other template, same template, locked file, first open); not yet clicked through on production.
- **Officer**: After a release with this script, run **Install on this PC** again. Close Word and Excel, then click **Edit template**.
- **Prevent**: Never repair only the id in a reused meta. The file beside it belongs to the other template, and Sync would publish it over the right one. `TemplateEditDesktopBroker.StampRibbon` (localhost) still restamps the id and keeps the file.

### 2026-12-26 — Outdated opener reported as missing on Open in Word/Excel

- **Need**: On production `10.100.128.26`, **Open in Word/Excel** ran the progress line for about 40 seconds, then said to run the opener setup once, although it was already installed.
- **Cause**: A server deploy does not replace `%LOCALAPPDATA%\Visa2026\TemplateEditHost\Invoke-Visa2026TemplateEdit.ps1` on each PC. The old copy does not know `preview`, falls back to `open`, and gets 404 from `/api/user-report-templates/staging/desktop/{token}` (`edit-host.log`).
- **Fix**: That endpoint calls `ReportOfficePreviewBroker.TryMarkOpenerOutdated`. A preview token arriving there completes with `helperOutdated`, and the page shows `ApplicationReportPackage.OpenOffice.HelperOutdated`. Compiled only; not yet tried against an old opener.
- **Officer**: Run **Install on this PC** again on each PC.
- **Prevent**: When the opener script gains a mode, plan a reinstall on every officer PC.
- **Cross-skill**: visa2026-resminamalar
### 2026-12-26 — Opener preview mode for generated reports

- **Need**: Resminamalar **Open in Word/Excel** must open generated reports on a production officer PC.
- **Cause**: The installed opener only handled `visa2026edit:open` and `visa2026edit:sync`.
- **Fix**: `Invoke-Visa2026TemplateEdit.ps1` accepts `visa2026edit:preview`, polls `/api/word-report-packages/open-office/{token}`, writes `%LOCALAPPDATA%\Visa2026\ReportPreview`, and opens the files read-only. No `.meta.json`.
- **Officer**: Run **Install on this PC** again, then **Open in Word** or **Open in Excel**.
- **Prevent**: Keep preview files out of `TemplateEdit`. Reinstall the opener after this script change.
- **Cross-skill**: visa2026-resminamalar
### 2026-12-26 — Same-name Word and Excel templates opened the wrong format on Edit

- **Need**: Allow a Word template and an Excel template to share the exact same `TemplateName` (for example `Turkmengaz_sanaw_template`) and each open its own `.docx` / `.xlsx` in **Edit template** with its own status banner.
- **Cause**: `ApplicationProfileTemplateUserReportBridge.EnsureLinkedUserReportTemplate` called `TryResolveMergeTemplate` with `allowUnmatchedFallback: true`. Adding the second format (Word) matched the single existing Excel `UserReportTemplate` by name and overwrote its `TemplateOutputFormat` and `TemplateFile` to Word. `ApplicationWordReportPackageCatalog` then also fell back across formats, binding both cards to the same `UserReportTemplateId`.
- **Fix**: Pass `allowUnmatchedFallback: false` in `EnsureLinkedUserReportTemplate`, catalog building (`BuildProfileNestedEntries`, `BuildClonableEntries`, `BuildRecycleBinEntries`), recycle-bin purge, and rename; key save/shared/wizard/per-item lookups by `(TemplateName, TemplateKind)`; auto-repair existing broken rows from `ApplicationProfileTemplate.TemplateFile` in `ApplicationWordReportPackageCatalogService.TryRepairMissingFormatMatchedMaster`. Local sandbox (`{safeName}{extension}` + `.meta.json`) and `PublishProfileCopies` already separate `.docx` and `.xlsx`, so no add-in reinstall is needed.
- **Officer**: Restart Visa2026 and reopen **Şablonlar** — the missing Excel/Word `UserReportTemplate` row self-heals from the stored nested file, and **Edit** opens the matching `.xlsx` or `.docx`.
- **Prevent**: Never resolve a `UserReportTemplate` for a profile template by `TemplateName` alone without matching `TemplateKind` (`allowUnmatchedFallback: false`).
- **Cross-skill**: visa2026-resminamalar

### 2026-12-14 — Preview lagged Word after Sync (Save As copy)

- **Need**: Case header letter — Word showed yellow edits; catalog Preview did not match. Officer believed Sync wrote the DB but Preview was stale.
- **Cause**: Word had `Downloads\Cakylyk Almak case header (2).docx` open (Save As, **no** sibling `.meta.json`). TemplateEdit + DB still held the earlier sandbox file. Sync/meta bind the sandbox name; Preview merges that catalog copy, not the Downloads `(2)` buffer.
- **Fix**: Office Sync `TryResolveMetaPath` also maps `Name (N).ext` to `%LOCALAPPDATA%\Visa2026\TemplateEdit\Name.ext.meta.json`, then uploads the **active** file bytes. Recompiled/installed `Visa2026.OfficeSync.dll`.
- **Officer**: Close Word and Excel so the new add-in loads. Open the `(2)` file (or prefer **Edit template** sandbox), Home **Sync**, then Preview again.
- **Prevent**: Do not treat Preview drift as a publish-cache bug until the open Word path and TemplateEdit meta are the same template file.
- **Cross-skill**: visa2026-resminamalar

### 2026-11-28 — Install on this PC crashed in SecuritySystem

- **Need**: **Install on this PC** should download the setup zip.
- **Cause**: The GET called `UserReportTemplateEditAccess.CanEditTemplates()` → `SecuritySystem.IsGranted`. A plain HTTP request has no XAF `ValueManagerContext` (`Storage is null`).
- **Fix**: The action only checks that staging is enabled. The controller is `[Authorize]`. The button is still shown from the Blazor circuit, where the permission check works.
- **Officer**: Restart Visa2026 and click **Install on this PC** again.
- **Prevent**: Do not call `SecuritySystem.IsGranted` from staging HTTP actions. The upload path already skips it for the same reason.

### 2026-11-28 — Home Sync is one add-in, not a control in each file

- **Need**: Sync next to Save, for templates already on the PC and templates added later.
- **Cause**: Office will not put a third-party button on the built-in Save control. A `customUI` part inside each `.docx` would miss existing and future files.
- **Fix**: COM add-in `Visa2026.OfficeSync.Connect`, first group on the Home tab, Word and Excel. `GetCustomUI` always returns the Sync button. `ribbon-host.json` (written on Edit template) authorizes every template in the folder. The shipped DLL embeds `IDTExtensibility2` (`csc /link`). A hand-rolled interface left `Connect=false` (`Specified OLE variant is invalid`). ProgId `CLSID` must be a subkey.
- **Officer**: Close Word and Excel, run **Install.cmd** once, click **Edit template** once, then **Home → Sync**.
- **Prevent**: Do not compile the add-in on officer PCs. Copy `office-sync\Visa2026.OfficeSync.dll`.

### 2026-11-28 — Preview ignored bold saved by Sync

- **Need**: After Sync, Preview of yüztutma-energetika still showed the opening line in regular weight. The Word file had **Türkmenistanyň** bold.
- **Cause**: Sync wrote `UserReportTemplate` FileData. Preview and ZIP read the same-named `ApplicationProfileTemplate.TemplateFile`.
- **Fix**: Sync also writes those bytes onto every same-name Word/Excel profile copy.
- **Officer**: Click Preview again after Sync.
- **Prevent**: Do not treat a matching master hash as “nothing to publish” while a profile copy still differs.

### 2026-11-28 — Sync SQL used SQL Server brackets on PostgreSQL

- **Need**: Catalog Sync should save the edited file.
- **Cause**: The FileData update used `[FileData]` / `[Content]`. Npgsql rejected that.
- **Fix**: Quote identifiers: `"FileData"`, `"Content"`, `"Size"`, `"FileName"`, `"ID"`.
- **Prevent**: New staging SQL is PostgreSQL only.
