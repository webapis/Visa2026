---
name: visa2026-user-report-templates
description: >-
  Officer Template prompts (Excel list, Word list, case header) and user report template seeds. Use when creating or
  changing any Excel or Word user prompt: the shared page and format rules apply to every application type
  (TemplateAuthorPromptBuilder). Also Word (.docx) and Excel (.xlsx) seeds under Visa2026.Module/Resources/Templates/ —
  embed, EnsureTemplateExists / EnsureExcelTemplateExists, placeholder lookup and mapping, ExcelMergeMode, Word template
  families (AppScalar / ItemRows / ItemRoster / ItemScalar), mandatory basename_map.md + scan before template work,
  [NotMapped] BO properties, Word photos ({{IMAGE:…}}), Resminamalar visibility, and the Extract/Validate checklist.
  Never edits Word/Excel layout in repo. Read and append learnings.md.
disable-model-invocation: false
---

# Visa2026 — User Report Templates (embed + register seeds)

## Resminamalar UI / batch / empty catalog

For the **report package dialog** (preview, ZIP, readiness chips, gear toggle, Application vs ApplicationItem scope, **`UserReportTemplateSeedGate`**, batch worker errors that are **not** placeholder merge): use **[`.cursor/skills/visa2026-resminamalar/SKILL.md`](../visa2026-resminamalar/SKILL.md)** — read **`learnings.md`** before debugging; append after verified fixes ([**MATURITY.md**](../visa2026-resminamalar/MATURITY.md)).

This skill covers **template files**, **maps**, **Extract/Validate**, **merge row builders**, and **visibility rules** on the template record.

## Officer Template prompts (Excel list, Word list): same rules for every application type

Use this section whenever the user asks to create, change, or review an Excel or Word **user prompt**. A request about one application type still gets every rule below. Do not wait for a separate request.

| What | Where |
|------|-------|
| Shared prompt text for all types | `TemplateAuthorPromptBuilder` (`AppendYellowRules` for Excel, `AppendWordListRules` for the Word list) |
| Which prompts a type offers | `TemplateAuthorPromptCatalog.ForProfile` is the **Şu ýüz tutma görkezmeleri** tab. Most types offer the Word list and the Excel list there. The case header is offered only where a letter prompt was written, including the passport-change letter on `pasport_change`, the cancellation letter on `cancel_visa_wp`, the invitation and work-permit cancellation letter on `cancel_invitation_wp`, the invitation cancellation letter on `cancel_invitation`, and the change-invitation letter on `change_invitation`. Shared prompts live in `TemplateAuthorPromptCatalog.Shared` (**BORÇNAMA** and **ŞAHSY KAGYZ**). Clonable prompts live in `TemplateAuthorPromptCatalog.ClonableForProfile`: **Excel list Gurlusyk** and **variant 2 (Elektron)** on `extend_visa_wp` and `get_invitation_wp`; the **visa and work permit extension letter**, **Word list**, **Excel list**, and the two Gurluşyk lists on `extend_visa_wp`; the **employee invitation letter**, **Word list**, and **Excel list** on `get_invitation`; the **Seretmezlik Case and people letter** on `seretmezlik`. The case **Şablon görkezmeleri** tab shows one of those three lists at a time, in this order: **Klonlanýan görkezmeler**, **Umumy görkezmeler**, then **Şu ýüz tutma görkezmeleri**. Hide **Şu ýüz tutma görkezmeleri** when that case has no prompts there |
| Text for one type only | `EmployeeInvitationLetterPrompt`, `VisaWorkPermitExtensionLetterPrompt`, `PassportChangeLetterPrompt`, `ChangeInvitationLetterPrompt`, `ChangeInvitationListPrompt`, `GurlusykListPrompt`, `PassportChangeListPrompt`, `CancelVisaWorkPermitListPrompt`, `CancelVisaWorkPermitLetterPrompt`, `CancelInvitationWorkPermitLetterPrompt`, `CancelInvitationWorkPermitListPrompt`, `CancelInvitationLetterPrompt`, `CancelInvitationListPrompt`, `CancelVisaListPrompt`, `SeretmezlikLetterPrompt`, `BorcnamaPrompt`, `SahsyKagyzPrompt`. On `seretmezlik` the clonable Case and people letter writes the Seretmezlik number `AFNUM` and date `ADAT`, then the chosen source ministry process date `SRDAT` and result number `SRNUM`, visa period `SRVPR`, and source person total `SRCNT`; each linked person is one numbered line `{{.RNUM}}. {{.PFN}}-{{.PPN}}`; `SRCNT` is the source roster total even when only some people are linked; the recipient, contractor ministry, visa and work-permit extension sentence, and signatory stay printed words. The change-invitation letter writes `AFNUM`, `ADAT`, `TPCNT`/`TPCTX`, invitation issued date `INVS`, and invitation number `INVN`; the signatory stays printed words. On `change_invitation` the Excel list prompt and the Word list prompt are **Daşary ýurt raýatynyň sanawy**: birth date, country, and place; passport number and expiry; **Bilimi we okan ýeri** is `EGIY` only; **Bilimine görä hünäri** is `FMESP`; **Wezipesi** is `RGEL`; **Türkmenistandaky salgysy** is `ADRS`; **Daşary ýurtdaky salgysy** is `PFAC`, `PFAD`; **Barjak serhet ýakasy** is `PBZLN` (the border zone saved on the linked person); the column-header row has no background color; the signatory stays printed words. On `cancel_visa` the Excel list prompt settles three choices so the officer is not asked: **Gelmeginiň maksady** is `RGEL` (`WDUT` is left out), **CO-belgesi** is `VCON` (the CO number of the case that issued the visa, or the copy on the visa), and the signatory stays printed words. It also sets two column widths, **Gelmeginiň maksady** 28 and **Türkmenistandaky salgysy** 32. Generation sets those widths and fills a typed sample CO number on a saved list (`CancelVisaListColumns`). The cancellation letter writes `AFNUM`, `ADAT`, person count `TPCNT`/`TPCTX`, visa count `CVCNT`/`CVCTX`, work-permit count `CWCNT`/`CWCTX`, and signatory `ACPOS`/`ACFNM`. On `cancel_invitation_wp` the case-header letter writes `AFNUM`, `ADAT`, person count `TPCNT`/`TPCTX`, work-permit count `CWCNT`/`CWCTX`, and invitation count `CICNT`/`CICTX`; the recipient stays `Türkmenistanyň Döwlet migrasiýa gullugynyň başlygyna`, and the signatory stays printed words. On `cancel_invitation` the case-header letter writes `AFNUM`, `ADAT`, person count `TPCNT`/`TPCTX`, and invitation count `CICNT`/`CICTX`; the recipient stays `Türkmenistanyň Döwlet migrasiýa gullugynyň başlygyna`, and the signatory stays printed words. On that profile the Excel list prompt and the Word list prompt are **Daşary ýurt raýatlarynyň sanawy**: separate birth date and birth country/place, separate passport number and expiry, `EGIY` only, and invitation number, issued date, and expiry (`CINB`, `CISB`, `CIEB`); two linked invitations print on two lines without `1)` or `2)`; generation recognizes this list by the profile code and removes the numbers from the cancel placeholder values; the column-header row has no background color; the signatory stays printed words. On `cancel_invitation_wp` the Excel list prompt and the Word list prompt are **Daşary ýurt raýatlarynyň sanawy**: `CWAB`, `CWNB`, separate birth date and birth country/place, separate passport number and expiry, `EGIY` only, `CWLB`, `CWEB` as the work-permit end date such as `06.08.2026`, and invitation number, issued date, and expiry (`CINB`, `CISB`, `CIEB`); two linked work permits or invitations print on two lines without `1)` or `2)`; generation recognizes this list by the profile code and removes the numbers from the cancel placeholder values, and leaves `CWEB` as the work-permit end date; the column-header row has no background color; the signatory stays printed words. On `cancel_visa_wp` the Excel list prompt is **Daşary ýurt raýatlarynyň sanawy**: `CWAB`, `CWNB`, birth date, country, and place, passport number and expiry, `EGIY` only, `CWLB`, `CWPB` as start-end on one line such as `22.03.2026-21.09.2026`, and visa number, start, and end; two linked visas or work permits print on two lines without `1)` or `2)`; generation recognizes this list by the profile code and removes the numbers from the cancel placeholder values, and rewrites a saved period cell that still has separate dates; the column-header row has no background color; the signatory stays printed words. The Word list on that profile is the same cancellation list. The passport-change letter writes `AFNUM`, `ADAT`, `TPCNT`, and `TPCTX`; the signatory stays printed words. Field mapping and examples, plus the Gurluşyk **Gelmeginiň maksady** width, which generation also keeps. On `pasport_change` the Excel list prompt and the Word list prompt are the two-table list **Daşary ýurt raýatynyň sanawy**: both tables print birth date, country, and place; **Köne pasport** prints the previous booklet (`PRPN`, `PRED`) and visa start, end, and number (`VSTD`, `VEDT`, `VNUM`); **Täze pasport** prints the new booklet (`PPN`, `PPED`) and leaves the visa cells empty; **Bilimi we okan ýeri** is `EGIY` only; **Bilimine görä hünäri** is `FMESP`; **Wezipesi** is `RGEL`; **Barjak serhet ýakasy** is `ABZLN`; the column headers have no background color; the signatory stays printed words. Generation fills those cells on a saved list that still has the older mapping. When a Word or Excel list cell joins the education level with `EGIY` or `EGIN` by a comma, generation keeps `EGIY` only, so a child prints `Çaga` and not `, Çaga`. BORÇNAMA is one Word file per person: company, signatory, and representative use `{{ds.CODE}}`; the person on that file uses `{{.CODE}}`; Data is **Both**. Do not add a people loop. The company-name line is `ACNAM`, not the address. The finished BORÇNAMA is one A4 page: keep the yellow-marked file’s font sizes, margins, and spacing, and tighten only when the signature block would sit on a second page. ŞAHSY KAGYZ is also one Word file per person and Data **Both**: the person uses `{{.CODE}}`, the photo is `{{IMAGE:PPH}}`, **Wezipesi** is `POSN`, **Maşgala ýagdaýy** is `SKFM`, and the signatory uses `ACNAM`, `ACPOS`, and `ACFNM` |

**Rules every list prompt carries**

| Rule | Excel list | Word list |
|------|-----------|-----------|
| Repeating rows | Only the table-header rows (and a number row) repeat on later pages | Same |
| Signatory never alone on the last page | The last person moves to the next page, table header above, signatory below (`ExcelListLastPage`) | Same (`WordListLastPage`) |
| One person | Stays on page 1 | Same |
| Page margins | 0.64 cm on all four sides | Keep the margins of the uploaded file |
| Font | Times New Roman, 11 pt table and above, 18 pt below the table | Keep the fonts of the uploaded file |

Full format: `visa2026-excel-template-format` and `visa2026-word-letter-format`.

**When adding or changing a rule**

1. Put it in the shared builder method, so every type gets it. Never add a page or format rule to one type's prompt file.
2. If the page layout depends on the number of people, do it when the document is generated, not only in the prompt. A setting on the template's single person row is copied to every person.
3. Keep the prompt, the generator, the two rule files, and this table in step.
4. Extend `List_prompts_carry_the_page_rules_for_every_application_type` in `TemplateAuthorPromptBuilderTests`.
5. Prompts are built at download. No case has to be updated, but an already downloaded prompt keeps the old text.

## Hard boundaries (always enforce)

### Directory — `Resources/Templates` (+ `Templates/Excel`)

| Format | Seed folder | Updater call |
|--------|-------------|--------------|
| **Word** | **`Visa2026.Module/Resources/Templates/*.docx`** | **`EnsureTemplateExists`** (Word extractor/validator) |
| **Excel** | **`Visa2026.Module/Resources/Templates/Excel/*.xlsx`** | **`EnsureExcelTemplateExists`** → same core with **`TemplateOutputFormat.Excel`** |

- **In scope:** user-report **seed** templates above, wired through **`UserReportTemplateUpdater`**. Same **`UserReportTemplate`** BO, **Extract** / **Validate**, **Resminamalar** zip (mixed `.docx` + `.xlsx`).
- **Out of scope:** Any other `.docx` under **`Visa2026.Module/Resources/`** outside **`Templates/`** — code-backed reports removed; use **`visa2026-resminamalar`** for dialog/batch only.
- **Do not** add embedded resources or updater seeds outside **`Templates/`** or **`Templates/Excel/`**.
- **Temporary (2026-09-10):** `UserReportTemplateUpdater.SeedEmbeddedTemplatesEnabled` is **false**. Seed `.docx`/`.xlsx`/maps/scans were removed. Officers add templates from case Resminamalar. Flip the flag only after restoring embedded files.

### `*_map.md` + scan (blocking — before any other skill step)

**Do not** advise placeholders, embed, register seeds, or “fix” a user template until the **map trio** exists for that basename (or the agent is **only** drafting the map from a newly supplied scan).

| File | Path |
|------|------|
| Map | **`Resources/Templates/<Basename>_map.md`** (Excel: **`Templates/Excel/<Basename>_map.md`**) |
| Scan | **`<Basename>.png`** / **`.jpg`** in the **same folder** as the map and `.docx` |
| Template | **`<Basename>.docx`** / **`.xlsx`** — authored **after** map **Approved** |

**Order:** (1) user provides scan → (2) agent writes **`<Basename>_map.md`** from scan (use **`Templates/_map_TEMPLATE.md`**) → (3) **user approves** map → (4) user authors Word/Excel → (5) embed/register.

**No scan** → stop and request it; rare **waiver** must be recorded in the map **Waiver** section and stated in chat.

Full rules: **`reference-map-contract.md`**. Legacy seeds without maps: **backfill before** material changes (see legacy table there).

### Deterministic generation (same input → same output)

All **`*_map.md`** files must follow **`docs/USER_REPORT_MAP_STANDARD.md`** (sections **§0–§15**, fixed order). Copy **`Templates/_map_TEMPLATE.md`**. No alternate map shapes.

| Requirement | Where |
|-------------|--------|
| **Exact placeholder tokens** | Map §6 — copy-paste into Word/Excel; Extract must match §7 |
| **Template family + loops** | Map §1–§2, §7 — drives `UserReportGenerator` / Excel generator |
| **Golden values** | Map §12 — transcribed once from scan; preview/QA only |
| **Map version** | Map §0 — bump on any §6/§7 change; re-Extract template |
| **Verification** | Map §11 — Extract, Validate, preview, visual compare to scan |

Details: **`reference-deterministic-generation.md`**. Agents **must not** suggest tokens that are not listed in the approved map §6.

### Layout and format — never touch

- The agent **must not** change **Word** formatting/layout in `.docx` or **Excel** sheet structure (column widths, merged cells on the data row, styles) in `.xlsx`.
- **Forbidden:** unzip/edit `word/document.xml`; rebuild `.xlsx` with **`ZipFile.CreateFromDirectory`** / **`Compress-Archive`** (breaks ClosedXML — see **`Resources/Templates/Excel/README.md`**); run **`GenerateTemplates`** on user seeds; “fix” ministry layout in the repo.
- **Allowed:** Tell the user **which placeholder token to type** in Word or Excel; user commits the binary. Agent only **embeds**, **registers**, and **maps data** in C#.

### Word vs Excel (authoring)

| | Word | Excel |
|--|------|--------|
| **Design tool** | Microsoft Word | Microsoft Excel |
| **Merge engine** | DocxTemplater (text) + **`WordUserReportImageInjector`** for `{{IMAGE:…}}` photos | ClosedXML (values + row copy only; **no** inline images in v1) |
| **Seed path** | `Resources/Templates/<Name>.docx` | `Resources/Templates/Excel/<Name>.xlsx` |
| **Manifest** | `Visa2026.Module.Resources.Templates.<file>.docx` | `Visa2026.Module.Resources.Templates.Excel.<file>.xlsx` |
| **Placeholder doc** | **`docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md`** | **`docs/EXCEL_PLACEHOLDER_REFERENCE.md`** (+ same property names) |
| **Typical root BO** | `Application` or `ApplicationItem` | **`ApplicationItem`** + **`ExcelMergeMode.ItemList`** (v1) |
| **List pattern** | `{{#ds.rows}}` in its own paragraph | `{{#ds.rows}}` on the **template data row**; `{{.Column}}` in cells |

### Word photos (`byte[]`) — custom injector (required)

**Do not** use DocxTemplater **`:img()`** or **`DocxTemplater.Images`** for user-report seeds — they are unreliable in this repo. Photos use a **two-step** pipeline:

1. **DocxTemplater** — merges text (`{{ds.*}}`, loops, page breaks).
2. **`WordUserReportImageInjector`** — after merge, replaces photo markers with inline PNG/JPEG (`Open XML`).

| Author types in Word | Data | Runtime |
|----------------------|------|---------|
| **`{{IMAGE:Person_Photo}}`** (preferred) | `byte[]` on **`ApplicationItem`** (or header key on bind model) | One marker per row in document order; empty `byte[]` → blank cell |
| Legacy `{{…Person_Photo:img(…)…}}` | same | Still detected by injector |
| Plain `{{.Person_Photo}}` | — | **Forbidden** — prints `System.Byte[]` |

**Loop templates** (`{{#ds.ApplicationItems}}` or `{{#ds.rows}}`): put **`{{IMAGE:Person_Photo}}`** in the photo table cell; set **row height / column width** in Word (e.g. portrait ~35×45 mm). **`Application`** root + **`ApplicationItems`** collection → merge uses **`ApplicationItemPhotoMergeRow`** (`UserReportGenerator.GetCollectionData`).

**Photo roster (canonical pattern)** — see **`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`** (Photos); dev preview: **`PreviewWordReports employee-photo-roster`** (generates template under **`tools/PreviewWordReports/out/`**):

| Item | Value |
|------|--------|
| **Root BO** | **`Application`** (not `ApplicationItem`) |
| **Header** | `{{ds.FullApplicationNumber}}` |
| **Loop** | `{{#ds.ApplicationItems}}` … `{{/ds.ApplicationItems}}` — markers in **their own paragraph** |
| **Name column** | **`{{.Person_FullName}}`** inside the loop — **not** `{{ds.ApplicationItems.Person_FullName}}` (DocxTemplater “could not be replaced”) |
| **Photo column** | **`{{IMAGE:Person_Photo}}`** — **not** `:img()`, **not** `{{.Person_Photo}}` |
| **Multi-person** | Optional `{{:s:}}{{:PageBreak}}` between items |
| **Data** | `Person.Photo` → `ApplicationItem.Person_Photo` (`byte[]`); empty photo → blank cell after inject |

**Runtime (Resminamalar):** `WordReportBundleBuilder` loads items with **`UserReportMergeDataHelper.GetActiveApplicationItems(objectSpace, application)`** and passes them into **`UserReportGenerator.GenerateAsync(..., applicationItems)`**. **`GetCollectionData`** must use that list (not only `application.ApplicationItems` navigation — partial load caused wrong row counts / missing photo bytes). After DocxTemplater: **`WordUserReportMergeImageExtractor.FromBindData`**, fallback **`FromApplicationItems`**, then **`WordUserReportImageInjector`** whenever the template contains **`{{IMAGE:`** (placeholder rows or embedded bytes scan) — injector still runs with empty photos to **clear** literal tokens.

**Validate / Extract:** strip `:img` suffix via **`UserReportPlaceholderBindingHelper`**; row tokens like **`{{.Person_FullName}}`** on **`Application`** root validate against **`ApplicationItem`**. **`IMAGE:Person_Photo`** validates against **`ApplicationItem.Person_Photo`**.

**Preview without Blazor:** `dotnet run --project tools/PreviewWordReports -- employee-photo-roster` (sample PNGs in **`tools/PreviewWordReports/SamplePhotos/`**). Preview OK but app shows literal `{{IMAGE:…}}` → host still on old **`Visa2026.Module.dll`** — stop Blazor/VS, rebuild, restart.

**Code (Module only):** `WordUserReportImageInjector.cs`, `WordUserReportMergeImageExtractor.cs`, `ApplicationItemPhotoMergeRow.cs`, hook in **`UserReportGenerator.RenderTemplateAsync`**. **Do not** add **`DocxTemplater.Images`** for user templates.

**Docs:** **`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`** (Photos), **`docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md`** (`{{IMAGE:Person_Photo}}`).

## Scope

- **User:** Authors **`.docx`** in Word or **`.xlsx`** in Excel (layout + placeholders); commits binaries under **`Templates/`** or **`Templates/Excel/`**.
- **Agent (three jobs):**
  1. **Embed + register** — **`csproj`** embedded resource + **`EnsureTemplateExists`** (Word) or **`EnsureExcelTemplateExists`** (Excel).
  2. **Update seed registration** — edit an existing updater block (metadata, applicability, **`resourceName`**, **`boType`**, **`excelMergeMode`**).
  3. **Placeholder lookup / implement** — Word/Excel reference docs; for Excel list columns also **`UserReportMergeDataHelper.BuildExcelItemListRowDictionary`** (see **Adding a missing placeholder**).

For **code-backed** Word reports (`Resources/*.docx` outside **Templates**, `IWordReportDefinition`, `GenerateTemplates`, `PreviewWordReports`), use **`visa2026-word-reports`**.

**Copy-paste chat prompts:** **`prompts.md`** in this skill folder (create/update seeds, visibility, placeholders, full template).

## Continuous improvement — `learnings.md`

1. **Before** debugging **`{{ds.rows.*}}`** merge failures, many invalid placeholders after Extract, or registration/list seeds (**`Forma_16`**, **`Borcnama`**, **`Contract_Inv`**): read **`learnings.md`** (## Entries).
2. **After** a verified fix in app: **append** a dated entry (symptom, root cause, fix, prevent). Promote repeated lessons into **`SKILL.md`** §6 Common failures only when they become a standing rule.

## Prerequisites gate (run first)

When this skill applies to basename **`<B>`**:

1. **`Templates/<B>_map.md`** (or Excel path) exists → if **no**, demand **`<B>.png`/`.jpg`** scan, then offer to create map from **`_map_TEMPLATE.md`**.
2. **`<B>.png`/`.jpg`** exists (or waiver in map) → if **no**, **stop** — no placeholder list from guessing.
3. Map **Status** is **Approved** (or user explicitly approves in chat this session) → if **Draft**, present map and wait — no `.docx` authoring instructions for production tokens.
4. Then **template family** checklist (**`reference-template-families.md`**) and Extract/validate against **`<B>.docx`** when present.

## Template family — confirm with user (blocking)

**Do not infer** layout from **`RootBoType = ApplicationItem`** alone. **`Borcnama.docx`** uses **`ApplicationItem`** validation but **`ItemRows`** merge (`{{#ds.rows}}` / `{{ds.rows.*}}`), not bare `{{ds.Person_FullName}}`.

Read **`reference-template-families.md`** for the full matrix, filename hints (`*_ItemRows.docx`, `*_App.docx`, …), legacy seed table, and Extract consistency checks.

**Before** embed, register, or telling the user which placeholders to type:

1. Present the **agent checklist** from **`reference-template-families.md`** (layout ID, root BO, Resminamalar output, placeholder style, photos).
2. **Wait for explicit user answers** — if unclear, use **`AskQuestion`** or numbered questions in chat.
3. After Word authoring, run **Extract** and verify tokens match the chosen layout (e.g. `ItemRows` must have `{{#ds.rows}}`).
4. Record layout in the seed **`description`** (e.g. `Word layout: ItemRows; one doc, page per ApplicationItem`) until a **`WordMergeLayout`** DB field exists (phase 2).

| Layout ID | One Resminamalar `.docx` contains | Typical placeholders |
|-----------|-----------------------------------|----------------------|
| **`AppScalar`** | One application letter/form | `{{ds.*}}` on **`Application`** |
| **`ItemRows`** | Same layout repeated per person (page breaks) | `{{#ds.rows}}` + `{{ds.rows.*}}` or `{{.}}` |
| **`ItemRoster`** | One table/list of all items | `{{#ds.ApplicationItems}}` + `{{.}}` / `{{IMAGE:…}}` |
| **`ItemScalar`** | One person (single-item bind) | `{{ds.*}}` on **`ApplicationItem`** — zip uses **`Application`** today; confirm with user |

## After authoring (Word / Excel) — checklist for successful generation

Use this **after** the user finishes layout and placeholders in Word or Excel. Merge only runs when the app has the file, placeholders **validate**, and visibility matches the open application.

### 1. Authoring (before leaving Office)

| Check | Word | Excel (list / ItemList) |
|-------|------|-------------------------|
| Token prefix | `{{ds.PropertyName}}` for headers | Header: `{{ds.…}}`; row cells: `{{.Column}}` |
| Lists | `{{#ds.rows}}` / `{{#ds.ApplicationItems}}` … `{{/…}}` — **start/end in their own paragraph** | `{{#ds.rows}}` on the **template data row**; optional `{{/ds.rows}}` on next row |
| Spellings | **`docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md`** | Same property names + **`docs/EXCEL_PLACEHOLDER_REFERENCE.md`** |
| Photos (Word only) | **`{{IMAGE:PropertyName}}`** in fixed-size cell — not `:img()`, not plain `{{.Person_Photo}}` | Excel v1: text only (no photo injection) |
| Root BO | Pick **`Application`** vs **`ApplicationItem`** (etc.) to match header vs row scope | Header validates on **`Application`**; row tokens on **`ApplicationItem`** |
| File format | `.docx` | `.xlsx` only (Save As from `.xls`; **do not** zip-folder package) |

If a token is not in the reference or fails validation, see **Adding a missing placeholder** (do not guess a different key).

### 2. Register the template in the app

**Path A — Repo seed (committed under `Resources/Templates/` or `Templates/Excel/`):**

1. **`Visa2026.Module.csproj`** — `<None Remove="…"/>` + `<EmbeddedResource Include="…"/>`.
2. **`UserReportTemplateUpdater.cs`** — **`EnsureTemplateExists`** or **`EnsureExcelTemplateExists`** (`boType`, `applicableApplicationTypeNames`, `excelMergeMode` for Excel, `resourceName`, `sortOrder`).
3. **`dotnet build`** `Visa2026.Module`.
4. **Run app / DB update** so the updater seeds the row (**DEBUG:** reloads embedded bytes each run; **Release:** see **Updater behavior** / **`FORCE_XAF_DB_UPDATE`** in **`docs/ENVIRONMENTS.md`**).

**Path B — Upload only (no code change):**

1. **User Report Templates** in the app → attach `.docx` / `.xlsx`.
2. Set **Root Business Object** and visibility (application types, optional project contract / criteria).

### 3. Placeholder pipeline (required)

| Step | When | Why |
|------|------|-----|
| **Extract placeholders** | New/replaced file; or tokens changed | Rebuilds the placeholder grid from `{{…}}` in the file |
| **Validate placeholders** | Always after Extract; also if **Root BO** changed | **`UserReportGenerator`** / Excel merge bind **only `IsValid` rows** — invalid keys stay empty or block a clean merge |
| **Is Active** | Before expecting Resminamalar | Inactive templates are hidden |

- **Repo seeds:** updater runs Extract + Validate when seeding (DEBUG reloads file each time).
- **UI upload:** Extract/Validate are **not** automatic on file attach — run both manually (**`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`**).

### 4. Visibility (Resminamalar)

All must pass (AND):

- **Is Active**
- **Applicable application types** and/or **Applicable application type groups** (both empty = all types; either set → union match)
- Optional **project contracts** / **Visibility criteria**

Configure on the template record (UI) or via **`EnsureTemplateExists`** arguments (seeds). See **Resminamalar visibility** below.

### 5. Test generation

1. Open an **Application** (or item context for item-root templates) that matches visibility and has real data.
2. **Resminamalar** → select template → generate / download.
3. If wrong or blank: open template → placeholder grid → fix **invalid** rows or BO mapping; re-run Extract + Validate after file edits.

### 6. Common failures

| Symptom | Likely cause |
|---------|----------------|
| Not in Resminamalar zip | Inactive, wrong application type/contract/criteria, or seed not deployed |
| Cancel-visa letter `1 (bir)` though People & links Visa is 2/2 | `CVCNT` counted CurrentVisa + NextVisa (future start). Linked Last-N visas are the cancel set |
| Cancel visa+WP letter `1 (bir)` though People & links WP is 2/2 | `CWCNT` counted roster lines + Previous WP. Linked Last-N work permits are the cancel set |
| Cancel invitation letter `3 (üç)` though People & links invitations is 5 | `CICNT` counted distinct invitation headers. Linked invitation items are the cancel set; two people on one header count as two |
| Loop empty / one row | Wrong collection (`rows` vs `ApplicationItems`), no non-deleted items, or Excel row rules broken |
| DocxTemplater error on `ds.ApplicationItems.Person_FullName` | Use **`{{.Person_FullName}}`** inside **`{{#ds.ApplicationItems}}`** |
| Photo shows `System.Byte[]` | Used plain **`{{.Person_Photo}}`** in Word — switch to **`{{IMAGE:Person_Photo}}`** |
| Literal **`{{IMAGE:Person_Photo}}`** in output (name/header OK) | **(1)** Running host not rebuilt after injector changes — restart Blazor. **(2)** Wrong token in DB file vs repo seed — Extract + Validate, re-upload or DEBUG seed reload. **(3)** Pre-fix build skipped injector when `photosByKey` was empty — current code always injects when template has **`{{IMAGE:`** |
| Preview has photos, Resminamalar does not | Preview uses sample PNGs; app uses **`Person.Photo`** — confirm photo bytes on person. If token is literal, restart app (see above) |
| Photo column empty (no literal token) | Person has no **`Photo`** bytes — expected; injector clears marker |
| Wrong root for roster | **`ApplicationItem`** root cannot drive **`{{#ds.ApplicationItems}}`** — use **`Application`** |
| Excel rows not copying | No `{{#ds.rows}}` on data row, merged cells on data row, wrong **`ExcelMergeMode`** |
| Sanaw last column *Goşulmaly hereket çäkleri* empty or shows a person’s old WP areas | Use **AWPLC** (`Application_WorkPermitLocation_NameTm`) — case Work permit location. Not **WPLC** / **CWLB** |
| Passport-change Excel sanaw both tables show the same (latest) booklet | Stacked Kiçirak / Täze tables. Merge expands each prototype; Kiçirak overlays previous passport onto `PPN`. Person must have two linked passports |
| Old file after edit | Release DB kept previous bytes — re-upload, or DEBUG updater / **`FORCE_XAF_DB_UPDATE`** |
| **`'{{ds.rows.X}}' could not be replaced`** on one “new” field (e.g. **`Person_NationalityCode`**) while earlier § fields OK | Wrong **`rows`** dictionary (**labor contract** keys) or **typed POCO rows** instead of **`Dictionary<string, object>`** — see **`learnings.md`** (Forma_16). Not a missing BO property if Validate shows path on **`ApplicationItem`**. |
| Many placeholders **invalid** after Extract (e.g. 65/93) then few valid (66/66) after re-author | Word **split** tokens across runs — retype per map §6 in **one run**; do not add C# for fragment keys |
| Registration **`Forma_16`** blank registration-only fields | Confirm **`EnsureForma16RowsWhenNeeded`** / **`BuildRegistrationForm16RowDictionary`** — not **`BuildLaborContractRowDictionary`** |

**Author guide (UI detail):** **`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`**.

## Placeholder lookup (data mapping)

When the user asks *“which placeholder for X?”* or *“how do I bind Y?”*:

1. **Read** **`docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md`** (canonical property list). For **Excel** list templates, also **`docs/EXCEL_PLACEHOLDER_REFERENCE.md`** (loop-row rules). Prefer **exact** spellings (e.g. `{{ds.Application_CompanyHead_FullName}}`, `{{.Person_FullName}}`).
2. **Match scope to root BO** (same choice as **`boType`** on the template):
   - **`UserReportBoType.Application`** → **Application — Header** section (`{{ds.*}}`). Row tables use **`{{#ds.ApplicationItems}}`** (or another collection named in the doc) with **`{{.Field}}`** inside the loop — see **ApplicationItem — Row Placeholders**.
   - **`UserReportBoType.ApplicationItem`** with Contract-style templates → header fields still **`{{ds.*}}`** on **`Application`** when merged from an application context; per-person table rows often **`{{#ds.rows}}`** / **`{{.Person_FullName}}`** (see reference **Table Loop Pattern** and **`UserReportGenerator`** labor **`rows`**).
   - **`Registration`** / **`BusinessTrip`** roots → use the matching sections in the reference for row keys.
3. **Reply format:** state the **placeholder to type in Word**, the **data it represents** (from the reference Description column), and **syntax** (header `{{ds.…}}` vs loop `{{.…}}` vs conditional `{?{ds.…}}`).
4. If the field is **not** in the reference or **not** on the root BO, go to **Adding a missing placeholder** (do **not** silently substitute a different key).
5. **Syntax reminders** (do not replace the reference): loop markers in **their own paragraph**; always **`ds.`** prefix on top-level tokens per **`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`**.

## Redundancy check (required before any new placeholder)

**Blocking rule:** Do **not** add a new `[NotMapped]` property, reference row, or `BuildLaborContractRowDictionary` key until redundancy check passes. One business fact → **one canonical** placeholder name on the template root (and one row key inside loops).

### How to check

1. **Reference doc** — Search **`docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md`** for the same meaning (description / section), not only the exact name the user suggested.
2. **Root BO file** — Grep **`Application.cs`**, **`ApplicationItem.cs`**, etc. for `[NotMapped]` and persisted members that already expose the same path (e.g. `Application_CompanyHead_FullName` vs `CompanyHead_FullName` on **`ApplicationItem`** vs nested `CompanyHead.FullName`).
3. **Nested vs flat** — If `{{ds.CompanyHead.FullName}}` already validates and merges, **do not** add `Application_CompanyHead_FullName` unless the reference already standardizes the flat name; then tell the user to use the **existing** token.
4. **Cross-type duplicates** — Header on **`Application`** vs snapshot on **`ApplicationItem`** / **`Registration`** (e.g. company head name): pick the token for the template’s **`boType`**; do not add a second Application-level alias if the reference already documents the correct one for that root.
5. **`{{#ds.rows}}`** — Compare with **`UserReportGenerator.BuildLaborContractRowDictionary`** (Contract-style Word), **`UserReportMergeDataHelper.BuildExcelItemListRowDictionary`** (Excel ministry lists / Gurlusyk / 433-ek), and **`BuildSanawyRowDictionary`**; no duplicate keys for the same column.
6. **Formatted variants** — `ApplicationDate` vs `ApplicationDateText`, `CancelPersonCount` vs `CancelPersonCountText`: only add a sibling if the user needs a **different representation** (raw vs words); never duplicate the same format under two names.

### Outcome

| Result | Action |
|--------|--------|
| **Match found** | Give the user the **canonical** `{{ds.…}}` / `{{.…}}` from the reference. **Stop** — no new C# property. |
| **Near match (alias)** | Explain both tokens map to the same data; recommend the reference spelling. Add a new alias **only** if the user explicitly needs backward compatibility for an old template name. |
| **No match** | Proceed to **Adding a missing placeholder** after confirming data source and name. |

## Adding a missing placeholder (implementation)

When redundancy check finds **no** existing token for the same data, implement in the Module (user still types the placeholder in Word themselves).

### 1. Confirm before coding

Ask or confirm:

- **What business data** should appear (source path, e.g. `CompanyHead.Position.NameTm`, computed count, formatted date).
- **Template root** (`UserReportBoType` / which BO **`ValidatePlaceholders`** uses): `Application`, `ApplicationItem`, `Registration`, or `BusinessTrip`.
- **Where in template**: header `{{ds.*}}`; Word loops `{{#ds.ApplicationItems}}` or `{{#ds.rows}}`; Excel **ItemList** — header cells on `Application`, data row with `{{#ds.rows}}` + `{{.…}}` per **`EXCEL_PLACEHOLDER_REFERENCE.md`**.
- **Exact placeholder string** the user will type (prefer names already used in **`WORD_REPORT_PLACEHOLDER_REFERENCE.md`** tables).
- **Redundancy check completed** — note which existing tokens were ruled out and why a new one is needed.

### 2. Add the BO property (typical pattern)

**Photo (`byte[]`):** prefer existing **`ApplicationItem.Person_Photo`** (via **`Person.Photo`**). Author token **`{{IMAGE:Person_Photo}}`** — no new merge formatter. For **`{{#ds.ApplicationItems}}`** on **`Application`** root, ensure **`UserReportGenerator`** supplies **`ApplicationItemPhotoMergeRow`** (already wired for that collection). Only add a new `byte[]` property if the photo is a **different** field.

On the **root BO** (or **`ApplicationItem`** for row fields), add a public property validation can find:

```csharp
/// <summary>Flattened for Word / user-report placeholders (see docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md).</summary>
[XafDisplayName("… (Word)"), VisibleInDetailView(false), VisibleInListView(false)]
[NotMapped]
public string MyPlaceholder_Name => /* map from persisted/nav graph */ ?? string.Empty;
```

- **Naming:** match the reference (`RelatedEntity_Field`, `Application_CompanyHead_FullName`, `VisaPeriod_NameTm`, …).
- **Dates:** if the template needs a **string** (e.g. `dd.MM.yyyy`), expose a `*Text` or documented string property — do not rely on raw `DateTime` formatting in Word unless the user accepts default merge formatting.
- **Counts in words:** reuse existing helpers on **`Application`** (e.g. `NumberToTurkmenWords`) when adding `*CountText` fields.

**Files:** `Visa2026.Module/BusinessObjects/Application.cs` | `ApplicationItem.cs` | `Registration.cs` | `BusinessTrip.cs` (see reference **Source Files** section).

### 3. Special: `{{#ds.rows}}` row keys

When **`RootBoType == ApplicationItem`** and the template uses **`{{#ds.rows}}`**, runtime row keys may come from **dictionary builders**, not only **`ApplicationItem`** reflection:

| Template family | Add key in |
|-----------------|------------|
| Contract / labor **Word** | **`UserReportGenerator.BuildLaborContractRowDictionary`** |
| Registration **Forma 16** **`ItemRows`** | **`UserReportMergeDataHelper.BuildRegistrationForm16RowDictionary`** (+ **`EnsureForma16RowsWhenNeeded`** in **`UserReportGenerator`**) |
| Sanawy ministry **Word** lists | **`UserReportMergeDataHelper.BuildSanawyRowDictionary`** |
| Ministry **Excel** lists (Gurlusyk, 433-ek, Sanaw-style) | **`UserReportMergeDataHelper.BuildExcelItemListRowDictionary`** (often wraps **`BuildSanawyRowDictionary`**) |

**`{{ds.rows.*}}` merge:** row items must be **`Dictionary<string, object>`** (bind as **`IDictionary<string, object>`**). Typed row POCOs are for **`ApplicationItemPhotoMergeRow`** / **`ApplicationItems`** collection only — **not** for **`{{ds.rows.Person_*}}`** (see **`learnings.md`**).

- Add the property on **`ApplicationItem`** if row-scoped.
- **Also** add the dictionary key so Word/Excel merge receives the value.

### 4. Update the reference doc

Add **one** row to **`docs/WORD_REPORT_PLACEHOLDER_REFERENCE.md`** (correct section). Do not list synonymous tokens; if an alias must exist, document **“Prefer `{{ds.CanonicalName}}`”** in Description rather than adding duplicate rows for the same data.

### 5. Verify

- **`dotnet build`** `Visa2026.Module`.
- After seed/updater or in UI: **Extract** + **Validate** on the template; placeholder row should be **valid** with resolved path.
- Tell the user the exact token to type in Word.

**Scope:** implement only the property (and `rows` dict entry if needed) + reference row unless the user also asked to embed/register the `.docx` / `.xlsx`.

## Other references

| Doc | When to open |
|-----|----------------|
| **`docs/USER_REPORT_MAP_STANDARD.md`** | **Canonical** map sections §0–§15 (Word + Excel) |
| **`Visa2026.Module/Resources/Templates/_map_TEMPLATE.md`** | Copy-paste starter for new `*_map.md` |
| **`.cursor/skills/visa2026-user-report-templates/reference-deterministic-generation.md`** | Same input → same output; agent enforcement |
| **`.cursor/skills/visa2026-user-report-templates/reference-map-contract.md`** | Map + scan mandatory workflow; co-located naming |
| **`.cursor/skills/visa2026-user-report-templates/reference-template-families.md`** | Layout vs root BO; filename hints; user confirmation checklist |
| **`.cursor/skills/visa2026-user-report-templates/learnings.md`** | Append-only incidents (**ItemRows**, Extract/Validate, Forma_16) |
| **`.cursor/skills/visa2026-user-report-templates/prompts.md`** | Copy-paste chat prompts (Word + Excel) |
| **`docs/USER_TEMPLATE_AUTHOR_GUIDE.md`** | Word Extract/Validate; loop/tag placement |
| **`docs/EXCEL_PLACEHOLDER_REFERENCE.md`** | Excel list rows, `{{#ds.rows}}` on data row |
| **`docs/EXCEL_TEMPLATE_REPORTING_PLAN.md`** | Excel pipeline design, ClosedXML, unified UI |
| **`docs/WORD_REPORT_GENERATION_IDEA.md`** | Built-in Word pipeline vs user templates |
| **`Visa2026.Module/Resources/Templates/Excel/README.md`** | Excel embed checklist, spike commands, `.xlsx` pitfalls |

## Repo paths

| Path | Role |
|------|------|
| **`Visa2026.Module/Resources/Templates/<Name>.docx`** | Word user seeds |
| **`Visa2026.Module/Resources/Templates/Excel/<Name>.xlsx`** | Excel user seeds (`.xlsx` only) |
| **`Visa2026.Module/Visa2026.Module.csproj`** | `<None Remove="..."/>` + `<EmbeddedResource Include="..."/>` |
| **`Visa2026.Module/DatabaseUpdate/UserReportTemplateUpdater.cs`** | **`EnsureTemplateExists`** / **`EnsureExcelTemplateExists`** |
| **`Visa2026.Module/Services/UserReports/UserReportGenerator.cs`** | Word merge + photo injector; Contract **`{{#ds.rows}}`** |
| **`Visa2026.Module/Services/UserReports/WordUserReportImageInjector.cs`** | Post-merge **`{{IMAGE:…}}`** → inline pictures |
| **`Visa2026.Module/Services/UserReports/WordUserReportMergeImageExtractor.cs`** | Collect ordered **`byte[]`** from bind model |
| **`Visa2026.Module/Services/UserReports/ApplicationItemPhotoMergeRow.cs`** | Typed rows for **`ApplicationItems`** + photos |
| **`tools/PreviewWordReports`** | Local Word preview (`employee-photo-roster` preset) |
| **`Visa2026.Module/Services/ExcelReports/ExcelReportGenerator.cs`** | Excel merge (**`ItemList`** only in v1) |
| **`Visa2026.Module/Services/UserReports/UserReportMergeDataHelper.cs`** | **`BuildExcelItemListRowDictionary`**, shared row helpers |
| **`tools/ExcelTemplateSpike`** | Local merge tests (`test-gurlusyk`, `build-433-ek`, …) |

Manifest names: **`Visa2026.Module.Resources.Templates.<file>.docx`** | **`Visa2026.Module.Resources.Templates.Excel.<file>.xlsx`**.

---

## `EnsureTemplateExists` / `EnsureExcelTemplateExists` — create or update

Applies to **new** seeds and **editing** an existing block. Locate by **`templateName`** or **`resourceName`** in **`UserReportTemplateUpdater.UpdateDatabaseAfterUpdateSchema`**.

- **Word:** **`EnsureTemplateExists`** (word extractor/validator).
- **Excel:** **`EnsureExcelTemplateExists`** — thin wrapper that sets **`TemplateOutputFormat.Excel`** and requires **`excelMergeMode`** (v1 seeds use **`ExcelMergeMode.ItemList`**).

**Do not** add or change a seed without **explicit user confirmation** for every parameter you change (present the checklist below).

### Parameter checklist

| Parameter | Confirm / ask |
|-----------|----------------|
| **`templateName`** | Stable display name in-app (e.g. `"Gurlusyk"`, `"Contract Inv"`). **Lookup key** in DB: changing it **creates a new** row; old name may orphan. |
| **`description`** | One-line provenance + root BO + visibility summary. |
| **`resourceName`** | **`Visa2026.Module.Resources.Templates.<file>.docx`** or **`...Templates.Excel.<file>.xlsx`**. Rename file → sync **`csproj`** + on-disk path. |
| **`boType`** | **`Application`** vs **`ApplicationItem`** (etc.). Changing **`boType`** invalidates validation — user re-validates in UI. |
| **`excelMergeMode`** | **Excel only.** v1 production: **`ItemList`** (Resminamalar on Application). **`SingleItem`** reserved (generator may throw if used). |
| **`applicableApplicationTypeNames`** | **`null`** or empty → clear individual type links. Non-empty → link rows by **`ApplicationType.Name`** (e.g. `App_Inv_And_WP`). Typos skip linking (Debug log only). |
| **`applicableApplicationTypeGroupNames`** | **`null`** or empty → clear group links. Non-empty → link **`ApplicationTypeGroup.Name`** (e.g. `Registration`). Combined with type links as a **union**. |
| **`applicableProjectContractNames`** / **`applicableProjectContractNameTmContains`** | Optional project-contract filter (exact names and/or `NameTm` substring such as `GT-15`). |
| **`visibilityCriteria`** | Optional criteria string or **`null`**. |
| **`sortOrder`** | Resminamalar ordering vs other seeds. |

### Update vs create

| Situation | What to change |
|-----------|----------------|
| **Metadata only** (description, type/contract links, visibility, sort order, `boType`) | Edit the existing **`EnsureTemplateExists`** arguments in place. |
| **New/replaced file** (user edited in Word/Excel) | User replaces binary under **`Templates/`** or **`Templates/Excel/`**; agent updates **`resourceName`** only if needed — **no** layout edits. **DEBUG:** updater reloads bytes. **Release:** see **Updater behavior**. |
| **Rename template file** | User renames `.docx`/`.xlsx`; agent updates **`csproj`**, **`resourceName`**, README tables — **not** sheet/document body. |
| **Legacy `.xls`** | User must **Save As `.xlsx`** in Excel before embed (ClosedXML). |
| **Duplicate seed by mistake** | Do not add a second **`EnsureTemplateExists`** for the same file; merge into one block. |

### After parameters are confirmed

- **Create:** follow **New seed implementation** below.
- **Update:** edit the existing **`EnsureTemplateExists(...)`** block only (no duplicate call unless splitting templates intentionally).
- **`dotnet build`** `Visa2026.Module`.
- Tell user to run app / DB update (or **`FORCE_XAF_DB_UPDATE`**) so changes reach the database; in UI, **Extract + Validate** if they replaced the file outside the updater path.

---

## New seed implementation

### Word

1. **`<Name>.docx`** in **`Resources/Templates/`** (user-authored; agent does not create layout).
2. **`Visa2026.Module.csproj`:** `<None Remove="Resources\Templates\<Name>.docx" />` + `<EmbeddedResource Include="..."/>`.
3. **`UserReportTemplateUpdater`:** append **`EnsureTemplateExists(...)`** (`.GetAwaiter().GetResult()`).
4. Optional: row in **`Resources/Templates/README.md`**.

### Excel

1. **`<Name>.xlsx`** in **`Resources/Templates/Excel/`** (saved from Excel — not folder-zipped).
2. **`Visa2026.Module.csproj`:** `<None Remove="Resources\Templates\Excel\<Name>.xlsx" />` + `<EmbeddedResource Include="..."/>`.
3. **`UserReportTemplateUpdater`:** append **`EnsureExcelTemplateExists(..., excelMergeMode: ExcelMergeMode.ItemList, ...)`**.
4. Placeholders: header `{{ds.*}}` on **`Application`**; one data row with **`{{#ds.rows}}`** and **`{{.Property}}`** per column — **`docs/EXCEL_PLACEHOLDER_REFERENCE.md`**.
5. Optional: **`Resources/Templates/Excel/README.md`** + parent **`Resources/Templates/README.md`** table.
6. Smoke: **`tools/ExcelTemplateSpike`** if a command exists for that layout (see Excel README).

**Shipped Excel seeds (reference):** **Gurlusyk** (`433_gurlusyk_uzt.xlsx`), **433-ek sanawy** (`433-ek_uzt.xlsx`) — WP / visa extension application types.

## Resminamalar visibility (property-based)

Visibility is the **AND** of optional filters (empty = no filter on that axis):

| UI / seed parameter | When empty | When set |
|---------------------|------------|----------|
| **Applicable Application Types** + **Applicable Application Type Groups** | Both empty → all application types | Current app type must match a linked type **or** a member of a linked group (union) |
| **Applicable Project Contracts** | All project contracts | Current contract must match a linked row |
| **Visibility Criteria** | No extra rule | Criteria must pass |

**`ApplicabilityMode`** is obsolete (hidden in UI); do not use it in new seeds.

- All types: **`applicableApplicationTypeNames: null`**, **`applicableApplicationTypeGroupNames: null`** (and no contract/criteria filters unless needed).
- Specific types: **`applicableApplicationTypeNames: new[] { "App_Inv_And_WP", ... }`**.
- Registration group (eight `App_Reg_*`): **`applicableApplicationTypeGroupNames: new[] { ApplicationTypeGroupNames.Registration }`** (seeded by **`ApplicationTypeGroupSeed`**).
- GT-15 ministry letters: **`applicableProjectContractNameTmContains: "GT-15"`** (and usually **`App_Visa_and_WP_Ext`** in type names).

## Updater behavior and DB updates

- **DEBUG:** Embedded bytes (and metadata from **`EnsureTemplateExists`**) refresh every updater run for matching **`templateName`**.
- **Release:** If the template row already has a file, the updater **returns early** — **embedded `.docx`/`.xlsx` and metadata changes in code may not apply** until the row is new, file is null, or the user updates via UI. Plan prod seed changes accordingly.
- Updater not running: **`docs/ENVIRONMENTS.md`** (**`FORCE_XAF_DB_UPDATE`**).
