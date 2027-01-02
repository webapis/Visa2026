---
name: visa2026-resminamalar
description: >-
  Resminamalar report package dialog (Application + ApplicationItem): catalog, readiness chips,
  checkboxes, in-app PDF preview, ZIP batch enqueue, WordReportGenerationBatch worker, empty template
  list / UserReportTemplateSeedGate, permissions, gear toggle, gap confirm, UX improvements.
  User templates only (UserReportTemplate from Resources/Templates). Use for Resminamalar bugs,
  batch ZIP failures, preview errors, template missing from catalog, officer workflow UX.
  Edit template, the local sandbox, Word/Excel Sync, and Install on this PC are visa2026-template-edit.
  Not for authoring new .docx/.xlsx seeds (visa2026-user-report-templates).
  Always read learnings.md first; append after verified fixes; skill accumulates experience per MATURITY.md.
  User prompts: prompts.md.
disable-model-invocation: false
---

# Visa2026 — Resminamalar (application report package)

**User prompts:** copy-paste chat openers → [prompts.md](./prompts.md) (`@visa2026-resminamalar`).

## Agent workflow (every task — mandatory)

1. **Read** [learnings.md](./learnings.md) (**## Entries**, newest first) and **Scenarios** below.
2. **Classify** — dialog/catalog/batch/preview/seed/permissions (**this skill**) vs Edit template / Office Sync / PC installer (**[template-edit](../visa2026-template-edit/SKILL.md)**) vs DocxTemplater merge/token errors (**[user-report-templates](../visa2026-user-report-templates/SKILL.md)**).
3. **Fix** with minimal diff; **preview and ZIP must share** `ApplicationWordReportEntryGenerator`.
4. **Verify** — `dotnet build Visa2026.slnx -c Debug`; officer path (preview + subset ZIP) when UI/worker touched.
5. **Record** — append [learnings.md](./learnings.md) after **verified** fix ([MATURITY.md](./MATURITY.md)).
6. **Promote** — same root cause twice → add/update a **Scenarios** row; three times → tighten **Triage** or [reference.md](./reference.md).

## Canonical doc

**[`docs/APPLICATION_REPORT_PACKAGE.md`](../../../docs/APPLICATION_REPORT_PACKAGE.md)** — officer workflow, architecture, file map summary.

**Edit template / Office Sync:** [visa2026-template-edit](../visa2026-template-edit/SKILL.md) — sole skill. Canonical plan [`docs/TEMPLATE_STAGING_EDIT.md`](../../../docs/TEMPLATE_STAGING_EDIT.md).

**Related skills (do not duplicate):**

| Topic | Skill |
|-------|--------|
| Edit template, local sandbox, Word/Excel Sync, Install on this PC | [visa2026-template-edit](../visa2026-template-edit/SKILL.md) |
| Template seeds, maps, placeholders, merge (`RowNo`, Sanaw, Extract/Validate) | [`.cursor/skills/visa2026-user-report-templates/SKILL.md`](../visa2026-user-report-templates/SKILL.md) |
| Roles / navigation to User Report Template | [`.cursor/skills/visa2026-security-access/SKILL.md`](../visa2026-security-access/SKILL.md) |
| Docker / `FORCE_XAF_DB_UPDATE` / schema columns | [`.cursor/skills/visa2026-lifecycle-docker/SKILL.md`](../visa2026-lifecycle-docker/SKILL.md) |
| Document copies (PDF ZIP, scan preview) | [`.cursor/skills/visa2026-document-copies/SKILL.md`](../visa2026-document-copies/SKILL.md) |
| Person document copies (planned — master Person catalog) | [`.cursor/skills/visa2026-person-document-copies/SKILL.md`](../visa2026-person-document-copies/SKILL.md) · [`docs/PERSON_DOCUMENT_COPIES.md`](../../../docs/PERSON_DOCUMENT_COPIES.md) |
| Global preview slot shell (layout, occupants, catalog card CSS) | [`.cursor/skills/visa2026-preview-slot/SKILL.md`](../visa2026-preview-slot/SKILL.md) |
| Create from yellow marks (yellow-marked Word/Excel) | [`.cursor/skills/visa2026-template-scan/SKILL.md`](../visa2026-template-scan/SKILL.md) |
| XFA visa application form mapping | [`.cursor/skills/visa2026-pdf-form-mapping/SKILL.md`](../visa2026-pdf-form-mapping/SKILL.md) |
| Legacy code-backed Word / XtraReports (removed) | [`.cursor/skills/visa2026-word-reports/SKILL.md`](../visa2026-word-reports/SKILL.md) — **deprecated** |

**Long reference:** [reference.md](./reference.md). **Experience log:** append-only [learnings.md](./learnings.md). **Maturity:** [MATURITY.md](./MATURITY.md).

---

## Scenarios (promoted from learnings — check first)

| Symptom | First step | Likely owner |
|---------|------------|--------------|
| Case summary **Project** change does not swap Resminamalar contract templates | Restart, hard-refresh; cache is keyed by case + Project contract. Open Resminamalar after the save | **This skill** — learnings *stale Resminamalar catalog* |
| **User Report Template** list empty; Resminamalar shows no rows | Restart app; look for `User report template seed completed` in logs; [UserReportTemplateSeedGate](../../../Visa2026.Blazor.Server/Services/UserReportTemplateSeedGate.cs) | **This skill** — see learnings *Empty list* |
| Template exists in DB, missing from dialog | `IsActive`, applicable types/contracts, Application vs Item scope, `IUserReportVisibilityService` | **This skill** + template visibility (user-report-templates) |
| **Check** chip but ZIP “should work” | Gap confirm is optional; hard fail = worker log | **This skill** (UX) vs **user-report-templates** (merge) |
| `'{{…}}' could not be replaced` in batch | `UserReportGenerator` / row builders — not catalog | **user-report-templates** |
| Extract security error from Edit template | `UserReportPlaceholder` permissions, non-secured OS in controller | **This skill** / security-access |
| Preview OK, ZIP wrong or empty | Compare `SelectedReportKeysJson`, `SelectedApplicationItemIdsJson` | **This skill** |
| **Sanaw** preview fails; `RowNo` empty hint | `UsesSingleDocumentItemList` / `BuildSanawyStyleRows` — not labor-contract per-item path | **This skill** + user-report-templates |
| Sanaw Preview shows one row though several people are selected | Rebuild; keep all header chips selected. Invitation yellow-marks clone rows; seeded **SANAW_WIZANY_UZTURMEK** already has `{{#ds.rows}}` | **This skill** + template-scan |
| Invitation yellow-marks sanaw **Preview could not be generated**; direct-to-migration seeded sanaw is fine | Stop F5, rebuild. Preview This-profile Dasary Word/Excel — one row per person. No Re-Approve | **This skill** + template-scan |
| Sanaw Preview **№** column empty (people rows are filled) | Stop F5, rebuild. Preview — 1, 2, 3. No Re-Approve | **This skill** + template-scan |
| Add existing template dialog stays a white card on Fluent Dark | Hard-refresh. `.tac-modal` follows the dialog theme. The uploaded document page stays paper white | **This skill** |
| Add existing template shows **CHECK** (placeholders not extracted) | Stop F5, rebuild, Add existing again. Yellow-marks Approve already extracted. Re-add the file or Extract placeholders | **This skill** + template-scan |
| After **Approve — save to profile**, new template missing from ZIP checkboxes / Shared | **This profile only** is the **This profile** tab. Restart, rebuild; Approve then Close — row is checked. Shared is **Save to = Shared catalog** only | **template-scan** + this skill |
| Need to remap placeholders on a saved catalog template | Row **Review placeholders** (this-profile nested Word/Excel) — not desktop **Edit template** | **template-scan** + this skill |
| Cover letter Preview empty except signatory; file named for one person | Rebuild; Preview again. Header `{{ds.AFNUM}}` / `MSRV` / `TPCNT` now fill from the case. Re-Approve yellow-marks letters so they are Application header | **template-scan** + user-report-templates |
| Cancel-visa Ýüztutma CVCNT is 1 with two linked visas | People & links 2/2 but letter `1 (bir)`. Rebuild; Preview — `2 (iki)`. No Re-Approve | **user-report-templates** — `ApplicationProfileInstanceCancelCounts` |
| Cover letter Preview repeats the same page once per selected person | Header-only Word (`{{ds.*}}`) must be one file. Rebuild; Preview Yuztutma — **one page**. Şahsy / Forma 16 stay per person | **This skill** + template-scan |
| Excel catalog Preview is a **blank PDF**; Word Preview OK; title is `report_….docx` | Nested catalog keys are `profile:{id}` not `user:{id}` — `ResolveDownloadFileName` fell back to `.docx` so Word PDF ran on Excel bytes | **This skill** |
| Toast **ZIP göçür** flashes a blank window and closes | Toast ZIP must stay on the page (`ZipDownloadToastActions`). **Change folder** stores the officer folder | **This skill** |
| Excel **Download Word/Excel** saves `.docx` on Docker only; catalog has Word and Excel with the same name | Same display name; Postgres returned the Word template. LibreOffice trusts the extension | **This skill** — learnings *Excel preview download saved as .docx on Docker* |
| Excel Preview is **portrait** for a wide sanaw (Hasaba almak, squeezed columns) | Custom Office→PDF converter, **not** XAF / XtraReports. `ExcelPreviewPageLayout` + `ApplicationWordReportOfficePreviewPdfConverter` | **This skill** |
| Excel Preview on Docker does not match the same sanaw on local F5 | Excel PDF uses DevExpress (print area + fit-to-page), same as F5, when that PDF has no evaluation line. Redeploy the image | **This skill** |
| Excel Preview shows the red **For evaluation purposes only** line; the downloaded `.xlsx` does not | Office File API paints that line as vectors, so a text search misses it. Preview then uses LibreOffice on the prepared sheet and drops the injected **Evaluation Warning** sheet. Redeploy, hard-refresh | **This skill** |
| Excel Preview on Docker is a **tiny floating table**; Download Excel and Report Dashboard Preview look fine | LibreOffice fallback ignored DevExpress-only page setup. `PersistForLibreOffice` writes A4 + FitToPages(1,0) + print area like Dashboard. Redeploy | **This skill** |
| Excel Preview on Linux keeps the first data row and **overlaps the rows under it**; the downloaded `.xlsx` is fine | Linux DevExpress save pins automatic rows to height 15. `RestoreAutomaticRowHeights` clears that height before LibreOffice. The image must run LibreOffice 26.8.3, not jammy 7.3. Redeploy | **This skill** — learnings *Excel Preview rows collapse on Linux* |
| `Invalid column name` on batch table | `BatchWorkerSchemaGate`, updaters, `FORCE_XAF_DB_UPDATE` | **lifecycle-docker** |
| **Delete / Move to Recycle Bin** persists but the catalog card stays | Recycle Bin count vs Catalog row; restart then retry | **This skill** — learnings *catalog row stays* / *locked profile no-op* |
| Shared catalog row has no trash (this-profile does) | Gear (details) on; Shared Word/Excel uses the same Recycle Bin as this-profile. Restart, hard-refresh | **This skill** |
| **Edit template** does nothing / export failed | `TemplateEditStaging:Enabled`, HTTPS (prod), officer-PC opener (`visa2026edit`) | **This skill** — [`TEMPLATE_STAGING_EDIT.md`](../../../docs/TEMPLATE_STAGING_EDIT.md) |
| **Sync to database** — file locked / 0 imported | Close Word/Excel; hash unchanged skips import | **This skill** |
| Preview stale after sync | Run **Sync to database** (imports share); catalog reloads after import | **This skill** |
| Şahsy / per-person form Preview shows only one roster person | Case workspace header chips; Preview must pass `ApplicationItemIds`. Nested `SAHSY KAGYZ_*` names need `LooksLikeSahsyKagyzName` | **This skill** |
| **Open in Word** opens one Word window per person | Per-person Word files must be joined by `WordPerPersonDocumentMerger` before Office opens. Preview download and ZIP stay one file per person | **This skill** |
| Placeholder errors **after** sync import | `UserReportTemplateMaintenanceService` Extract/Validate | **user-report-templates** |
---

## Scope (this skill)

| In scope | Out of scope |
|----------|----------------|
| **Resminamalar** dialog UI (`ApplicationReportPackageComponent`) | Designing Word/Excel layout in `.docx`/`.xlsx` |
| **Desktop template staging** — export to UNC, **Sync to database**, `UserReportTemplateStagingService` | In-browser Rich Edit / Spreadsheet in catalog |
| Catalog + readiness + selection + preview + enqueue + Recycle Bin | New `*_map.md` / placeholder tokens |
| `UserReportTemplate` **visibility in catalog** (symptom: missing row) | Seed registration in `UserReportTemplateUpdater` (template skill) |
| `WordReportGenerationBatch` worker / toast / ZIP | [Document copies](../visa2026-document-copies/SKILL.md) / [PDF form mapping](../visa2026-pdf-form-mapping/SKILL.md) |
| `UserReportTemplateSeedGate` (empty list after deploy) | DevExpress XtraReports / `Reports/` (removed) |

**Reports source:** only **`UserReportTemplate`** rows seeded from **`Visa2026.Module/Resources/Templates/`** (+ DB edits). Catalog keys: **`user:{Guid}`** only.

---

## Entry points

| Where | Action | Scope |
|-------|--------|--------|
| **`Application`** DetailView | **Templates** (`GenerateWordReports`, ImageName `Templates`) | `WordReportPackageScope.Application` — templates with `RootBoType.Application` |
| **`ApplicationItem`** ListView (multi-select, same application) | **Templates** (`ViewApplicationItemWordReports`, ImageName `Templates`) | `WordReportPackageScope.ApplicationItem` — `RootBoType.ApplicationItem` or `Person` |

Controllers: `WordReportsController`, `ApplicationItemWordReportsController`.

---

## Officer workflow (v2)

1. Open dialog → see **user templates** (checkboxes, Ready / Check chips).
2. **Edit template** (when staging is enabled): write the file on the officer PC and open Word or Excel. Beside it: **Download Template** and **Upload template**. Footer: **Sync to database**. Optional **gear**: **Review placeholders**, Recycle, and readiness hint lines (hidden by default).
3. Case workspace: one flat catalog (no By person / By type switch). Header chips filter who is generated. Preview of Şahsy kagyz includes every selected person.
4. **Download Template** / **Upload template** (beside Edit when staging is on; Download stays on the gear when editing is off): browser download of the saved Word/Excel, then upload the edited file.
5. **Preview** → generate same bytes as ZIP → Office → PDF in popup. **Open in Word** / **Open in Excel** opens those same generated bytes in desktop Office (read-only, `%LOCALAPPDATA%\Visa2026\ReportPreview`). For a Word template that prints one document per person, **Open in Word** joins every selected person into one file, each person on a new page. Preview **Download Word/Excel** and the package ZIP still keep one file per person. While that file is generating, the catalog row shows a linear progress line.
6. **Download package** → gap confirm if checked rows have warnings → `WordReportGenerationBatch` → toast **Download ZIP**. **Change folder** on that toast stores later ZIP files in the folder the officer picks.

**Parity rule:** preview and ZIP must use **`ApplicationWordReportEntryGenerator`** only — no second merge path.

---

## Triage (symptom → first check)

| Symptom | First check |
|---------|-------------|
| **User Report Template** list empty / Resminamalar empty | [`UserReportTemplateSeedGate`](../../../Visa2026.Blazor.Server/Services/UserReportTemplateSeedGate.cs) ran? Console: `User report template seed completed`. DEBUG re-seeds every startup. |
| Template in DB but not in dialog | `IsActive`, applicable types/contracts, `IUserReportVisibilityService`, scope (Application vs Item). Template skill § visibility. |
| **Check** chip / gap confirm only | Advisory — does **not** block ZIP unless user cancels confirm. |
| ZIP fails hard (`could not be replaced`, DocxTemplater) | Usually **merge/data** → **user-report-templates** + `UserReportGenerator` / `EnsureSanawyRowsWhenNeeded`. |
| Extract/Validate security error | `UserReportPlaceholder` delete permission + non-secured OS in `UserReportTemplateController`. |
| Preview works, ZIP fails (or reverse) | Same generator — diff is selection keys / item filter JSON; check `SelectedReportKeysJson`, `SelectedApplicationItemIdsJson`. |
| Old batch includes wrong files | Legacy batches with null keys = all applicable; new batches store explicit `user:{id}` array. |
| `Invalid column name` on batch | `BatchWorkerSchemaGate`, `WordReportGenerationBatchSelected*Updater`, or `FORCE_XAF_DB_UPDATE`. |
| Staging export/import / Sync button | [`TEMPLATE_STAGING_EDIT.md`](../../../docs/TEMPLATE_STAGING_EDIT.md); `TemplateEditStaging` config; `UserReportTemplateStagingUiService` |
| Word/Excel won't open from Edit template | Run `Set-Visa2026TemplateEditOfficeTrust.ps1`; use **Copy path**; open from `%LOCALAPPDATA%\Visa2026\TemplateEdit` |
| Excel Preview blank; pane title `report_….docx` | Filename fallback used Word converter on `.xlsx` bytes — match catalog by `UserReportTemplateId`; ZIP sniff `xl/` vs `word/` |

*(Extend this table when a learnings entry is promoted — see [MATURITY.md](./MATURITY.md).)*

---

## UX / UI changes (checklist)

1. **Blazor:** `ApplicationReportPackageComponent.razor` (+ item property editor if shared).
2. **Localization:** `tools/GenerateModelLocalization/UiStrings.messages.json` → prefix `ApplicationReportPackage.*` (and `ApplicationItemReportPackage.*` if item-specific).
3. Regenerate: `dotnet run --project tools/GenerateModelLocalization/GenerateModelLocalization.csproj`
4. **Model:** `Model.DesignedDiffs.xafml` — action captions, detail view for hosts.
5. **Permissions:** `DatabaseUpdate/Updater.cs` — host BOs, `UserReportTemplate` officer block.
6. **Docs:** update [`docs/APPLICATION_REPORT_PACKAGE.md`](../../../docs/APPLICATION_REPORT_PACKAGE.md) if behaviour changes; staging-specific detail in [`docs/TEMPLATE_STAGING_EDIT.md`](../../../docs/TEMPLATE_STAGING_EDIT.md).
7. **Verify:** Application + ApplicationItem scopes; preview + ZIP for Word and Excel rows; staging: export → edit on share → **Sync to database** → preview reflects change.

---

## Build / verify

```powershell
dotnet build Visa2026.slnx -c Debug
```

Manual: open Application with known templates → Resminamalar → preview one row → download subset ZIP.

---

## Recording experience

| After verified fix | Action |
|--------------------|--------|
| Catalog, seed gate, dialog, preview, batch, permissions, UX | Append [learnings.md](./learnings.md) |
| Placeholder / merge / map / row builder | Append [user-report-templates/learnings.md](../visa2026-user-report-templates/learnings.md) + **Cross-skill** link |
| Same root cause **2+** times | Promote row to **Scenarios** (above) per [MATURITY.md](./MATURITY.md) |
| Officer-visible behaviour change | Update [docs/APPLICATION_REPORT_PACKAGE.md](../../../docs/APPLICATION_REPORT_PACKAGE.md) |

**Do not** append speculative fixes. **Do not** delete or rewrite old learnings entries.
