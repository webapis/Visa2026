# Learnings (append-only): Document copies

Purpose: **dialog UX, scan preview, package enqueue, readiness, toast** — not XFA field mapping.

**Read before every task:** skim **## Entries** (newest first).  
**Maturity:** [MATURITY.md](./MATURITY.md).

**PDF field empty/wrong:** [visa2026-pdf-form-mapping/learnings.md](../visa2026-pdf-form-mapping/learnings.md).

**After a verified fix:** append one entry. **Do not** edit or delete prior entries.

```markdown
### YYYY-MM-DD — <short title> (preview | package | readiness | UX)

- **Symptom**:
- **Try**:
- **Test**:
- **Root cause**:
- **Fix**:
- **Prevent**:
- **Cross-skill**: document-copies | pdf-form-mapping | lifecycle-docker | resminamalar | —
```

---

## Entries

### 2027-01-02 — Package ZIP omitted catalog copies that Preview could open (package)

- **Symptom**: On case Document copies, **Download package** finished with a packaging-gaps toast. The ZIP had passport, diploma, photo, and standard application-form files. The catalog also listed the work-permit application form as Ready, and employee employment certificates when a file exists.
- **Cause**: The batch worker filled only the standard XFA and wrote `PDF_Form/`. The packer never wrote `Person.EmploymentCertificate`. The By type catalog also inserted every profile-allowed family, including Visa with no linked visa on the case.
- **Fix**: The worker now also fills the work-permit form into `PDF_Form_WorkPermit/`. The packer writes employee employment-certificate files under `EmploymentCertificate/`. Allowed catalog families appear only when that family has linked rows.
- **Officer**: Stop F5, rebuild, hard-refresh. Download the package again. The ZIP should contain `PDF_Form_WorkPermit/` with one form per person. Address copies stay absent on Çakylyk Almak 10/-2016 until lodging documents are uploaded; packaging notes still list that gap.
- **Prevent**: Keep ZIP contents aligned with catalog families that Preview can generate or that have a stored file. Do not insert an allowed family with zero linked rows.
- **Verify**: Isolated Blazor.Server build (session zipfold), 0 errors. Catalog and package-slot tests: 16 passed. Browser click-through was not completed.
- **Cross-skill**: pdf-form-mapping

### 2027-01-02 — Document copies downloads use the chosen ZIP folder (package | preview)

- **Symptom**: Officers wanted Document copies downloads to use the same folder as the ZIP toast.
- **Cause**: Preview, application form, image, and batch-summary downloads went through `BlazorFileDownloader`, which always used the browser download folder. The package ZIP already used the toast folder after the previous toast fix.
- **Fix**: `BlazorFileDownloader` writes through `visaZipDownload.saveBytes`. **Change folder** is on the Document copies footer and on Preview. The package ZIP toast still uses the same remembered folder.
- **Officer**: Stop F5, rebuild, hard-refresh. On Document copies, click **Change folder**, then download a Preview file or the package ZIP. Both land in that folder.
- **Prevent**: Do not send Document copies downloads through a separate browser-only path. Keep the folder handle shared with the ZIP toast.
- **Verify**: Isolated Blazor.Server build (session zipfold), 0 errors. Browser click-through was not completed.
- **Cross-skill**: resminamalar | person-document-copies

### 2027-01-02 — PDF toast ZIP download flashed a blank window (package)

- **Symptom**: **ZIP göçür** on the PDF toast opened a white window that closed at once.
- **Cause**: The toast link used `target="_blank"` so a refresh would not stay on `/api/PdfBatches/{id}/zip`.
- **Fix**: Shared `ZipDownloadToastActions` fetches the ZIP on the same page. **Change folder** remembers the officer folder for later ZIP files.
- **Officer**: Stop F5, rebuild, hard-refresh. After a Document copies package finishes, **ZIP göçür** stays on the case. **Change folder** picks where the ZIP is stored.
- **Prevent**: Do not restore `target="_blank"` on the PDF toast ZIP button.
- **Verify**: Isolated Blazor.Server build (session zipfold), 0 errors. Browser click-through was not completed.
- **Cross-skill**: resminamalar

### 2026-12-19 — PHOTOS header Preview opened the missing-scan pane (preview)

- **Symptom**: Preview on a Photos person row opened the sheet, but Preview on the PHOTOS section header showed the missing-scan message for `Photos — N people`.
- **Try**: Person preview used slot `Photos`. Section preview used `Family:Photos`. The preview-only slot treated a family with no scan files as missing.
- **Test**: Officer screenshot after F5: PHOTOS header Preview opened `Photos_3x4.pdf`. Page 1 showed four copies of each ready person, left to right, full name under the photo. The person marked Missing was omitted. Viewer showed 2 pages.
- **Root cause**: `FamilyHasFiles` looked only for uploaded scans. Photos is generated, so `Family:Photos` failed that check and never built the sheet.
- **Fix**: For family `Photos`, the slot treats the preview as ready when any selected person has a photo, then builds the sheet. A person-row Preview prints that person once. Section Preview and the package sheet still print four copies.
- **Prevent**: A generated family has no scan files. Do not send its `Family:` preview through the missing-scan check.
- **Cross-skill**: document-copies | visa2026-preview-slot

### 2026-12-19 — Photos sheet on case Document copies (preview | package)

- **Symptom**: Officers needed printable 3×4 cm photos for people on an Application Profile instance, cut and stuck onto documents.
- **Try**: Case Document copies had Passport, Education, Address, Visa, and Application form only. Person.Photo is stored at 113×151 for mail merge.
- **Test**: `PersonPhotoSheetPdfBuilderTests` and `ApplicationItemDocumentCopiesTypeCatalogTests` passed. Isolated Blazor Debug build succeeded. Rendered sheet: four dashed cut boxes, 3×4 photo, full name in the padding under the photo, person with no photo omitted. Case workspace UI was not open in this session.
- **Root cause**: No generated photo section existed, and the saved photo was too small for print.
- **Fix**: Photos section after Passport. Preview builds an A4 portrait sheet, four copies per person, left to right. Missing photo stays off the sheet. Download package writes `Photos_3x4.pdf`. New uploads also store `Person.PhotoPrint` at 300 DPI; existing small photos are used until the photo is uploaded again.
- **Prevent**: Do not print only the 113×151 mail-merge photo when a print crop exists. Do not put a person with no photo on the sheet. Keep Photos visible even when the profile family filter lists scan types only.
- **Cross-skill**: document-copies | visa2026-preview-slot

### 2026-10-29 — Turkmen UI still showed English Document copies labels (UX)

- **Symptom**: With UI culture `tk-TM`, case workspace Document copies kept English: title, subtitle, PASSPORT/EDUCATION/ADDRESS/APPLICATION FORM, Person column, and header family label "Invitation". Employees top tab also stayed English.
- **Try**: Screenshot of Document copies with Turkmen nav/actions but English catalog chrome.
- **Test**: Regenerated `VisaUiMessageCatalog`; Module build to temp output. Officer: stop F5, rebuild, Ctrl+F5 → Document copies should show Resminama nusgalary / Pasport / Adam / Ýagdaý; chrome "Çakylyk · Başlady …"; Employees tab "Işgärler".
- **Root cause**: Hardcoded English in `OfficerShellCaseDocumentsTab`, `ApplicationItemDocumentCopiesTypeCatalog.FamilyTitle`, `ColumnPerson`, and `OfficerShellTemplateFamily.GetLabel`. Blazor `Model.xafml` Caption="Employees" overrode Module `tk-TM` localization.
- **Fix**: Wire strings through `VisaUiMessages` (`ApplicationItemDocumentCopies.*` + `OfficerShell.TemplateFamily.*`); fix `PersonDocumentCopies.Column.Status` tk to Ýagdaý; drop English Captions on person ListViews in Blazor `Model.xafml`.
- **Prevent**: Do not hardcode officer-visible English in Document copies / shell chrome; add JSON keys and regenerate. Do not set ListView Caption in Blazor `Model.xafml` when Module culture diffs already localize it.
- **Cross-skill**: document-copies | application-profile | —

### 2026-10-07 — Passport and visa default to landscape, scan on the left (preview)

- **Symptom**: Fit-to-page did not change the default. A portrait sheet scales an open passport until it fills the page. The wanted default is the scan on the left of a landscape sheet, with the right side blank, for visa as well.
- **Try**: Person preview of a passport. Landscape gives the left-side placement. Portrait fills the sheet.
- **Test**: `DocumentCopyPrintLayoutTests` updated for the landscape default. Restart the app and open a passport and a visa preview. Landscape should already be selected.
- **Root cause**: `DefaultFor` used `Auto`, and `Auto` still built a portrait page.
- **Fix**: Passport and visa defaults are landscape A4. The scan stays at original size on the left. Portrait is still available from the preview header.
- **Prevent**: Do not default passport or visa copies to a portrait page.
- **Cross-skill**: document-copies | visa2026-preview-slot

### 2026-10-07 — Passport and visa preview opens fit-to-page (preview)

- **Symptom**: Passport preview opened zoomed to the scan (about 116%, fit width), so the A4 sheet and the blank side were off screen. The whole-page view (about 64%) is what officers want as the default, for visa as well.
- **Try**: Document copies preview of a passport. Compare fit-width with the whole A4 page.
- **Test**: Not rebuilt in this session; the running app had the output DLLs locked. Restart and open a passport and a visa preview.
- **Root cause**: `createPdfBlobUrl` always appended `#view=FitH`.
- **Fix**: Passport and visa previews use `#view=Fit` so the whole A4 page is visible. Other copies stay fit-to-width.
- **Prevent**: Do not open passport or visa copies fit-to-width. Letters and diplomas stay fit-to-width.
- **Cross-skill**: document-copies | visa2026-preview-slot

### 2026-10-07 — Passport and visa copies sit at original size on the bottom of A4 (preview)

- **Symptom**: After the document-size change, passport and visa scans were still a small box floating in the center of the A4. The source photo has the booklet along the bottom, with the rest of the frame blank.
- **Try**: Document copies preview of an open passport and a visa. Compare with the source photo.
- **Test**: `DocumentCopyPrintLayoutTests` 15 passed.
- **Root cause**: `Measure` fitted the scan into a standard millimetre box and centered that box on the page.
- **Fix**: Passport and visa scans are drawn at their original point size and aligned to the bottom-left of the A4, with a small margin. A scan larger than the page is scaled down to fit and still sits on the bottom. Rotate and portrait/landscape remain. Letters and diplomas stay fit-to-A4 and centered.
- **Prevent**: Do not center a passport or visa scan, and do not rescale it into a fixed millimetre box. Keep the page A4.
- **Cross-skill**: document-copies | visa2026-preview-slot

### 2026-10-07 — Passport and visa copies print at document size (preview)

- **Symptom**: Passport and visa scans in Document copies were scaled to fill an A4 page, so preview and print were larger than the real document. Scans also arrived sideways.
- **Try**: Document copies preview of a passport raster. Header offers rotate, portrait/landscape, and Passport page / Open passport / Visa.
- **Test**: `DocumentCopyPrintLayoutTests` 15 passed. Module compile succeeded.
- **Root cause**: `TryWriteSinglePagePdfFromRasterBytes` always fitted the image to A4 (landscape only for visas).
- **Fix**: Passport and visa slices stay on A4 paper but are drawn at ID-3 (125×88 mm), open passport (176×125 mm), or visa sticker (120×80 mm). Preview passes `DocumentCopyPrintLayout` through the item, person, and header mergers. Package ZIP uses the default size without the preview rotation.
- **Prevent**: Do not scale passport or visa rasters to the full A4 content box. Letters and diplomas stay fit-to-A4.
- **Cross-skill**: document-copies | visa2026-preview-slot

### 2026-09-21 — Child dependent has no Education.Current gap (readiness)

- **Symptom**: Family-member cases treated missing Education as a required diploma slot. Children usually have no Education BO; import does not create one.
- **Try**: Document copies / package readiness on an FM case with a child under 18 and no Education.
- **Test**: `ChildDependentEducationCaptionTests`. Resolver skips `Education.Current` LinkMissing when `ChildDependentEducationCaption.Applies`.
- **Root cause**: `AddEducationGroup` always emitted LinkMissing when `CurrentEducation` was null and the profile shows education.
- **Fix**: Return without a slot when the person is a child dependent and has no Education. If an Education exists, still list diploma files.
- **Prevent**: Do not invent Education records. Do not hide Education for adult dependents.
- **Cross-skill**: document-copies | application-profile

### 2026-09-04 — Missing Document copies rows are warning amber (UX)

- **Symptom**: Missing scan rows and the Document copies nav badge were red, same as Case summary / People gaps.
- **Try**: Case workspace Document copies with Address (or any scan) Missing.
- **Test**: Ctrl+F5 after rebuild. Missing row and nav count are orange; Ready rows unchanged.
- **Root cause**: Completeness slice reused Case-summary red (`#dc2626`).
- **Fix**: Amber warning palette on catalog `--missing` and `cw-nav__badge--warn`. Overview/People keep red.
- **Prevent**: Do not put Document copies on `cw-nav__badge--missing`.
- **Cross-skill**: document-copies | application-profile

### 2026-09-04 — Workspace Document copies missing rows are red (UX)

- **Symptom**: Missing scan rows used the orange `st-expiring` / gray empty look; officers could not see required-copy gaps at a glance.
- **Try**: Case workspace Document copies with a person missing Education or Visa scan.
- **Test**: `ApplicationWorkspaceDocumentCopiesCompletenessTests` 3 passed. Blazor Debug compile to temp succeeded.
- **Root cause**: Shared catalog `--empty` only dashed the row bottom; Missing chip stayed amber in the HTML mock.
- **Fix**: `--missing` boxed dashed red row + red Missing chip. Application form stays Ready (not a gap). Nav count lives in application-profile workspace.
- **Prevent**: Do not treat Application form as a packaging gap for this badge. Do not paint Ready rows green.
- **Cross-skill**: document-copies | application-profile

### 2026-08-17 — Application form Preview FOTO overlay missed the box (preview)

- **Symptom**: Download opened in Foxit showed the person photo in FOTO; `#visa-preview-slot` showed a blank white rectangle. Same filled XFA (e.g. Serdar Nuri Küçükkaya / B/-009).
- **Try**: Overlay already passed `Person.Photo` as a data URI. `findFotoHost` required a leaf whose `textContent` was exactly `FOTO`, then a parent ≥48×48 px. pdf.js XFA often draws that caption as SVG/grouped text, so the overlay never attached. Foxit paints `ImageField1`; pdf.js does not.
- **Test**: Stop F5, rebuild, F5, Ctrl+F5 (`?v=xfaphoto2`). Document copies → Application form Preview: photo sits in the FOTO box; header Download still filled XFA for Foxit.
- **Root cause**: Browser preview cannot rely on pdf.js to paint XFA images, nor on finding the FOTO caption in the HTML tree.
- **Fix**: Pin `.visa-xfa-preview__photo` to template coordinates on `.visa-xfa-preview__page` (ImageField1 on A4, caption 5mm excluded). Cache-bust `visa-xfa-preview.js`.
- **Prevent**: Do not search for `FOTO` text. Cache-bust after overlay/CSS edits. Leave ÇAP ET / QR to Foxit.
- **Cross-skill**: visa2026-pdf-form-mapping | visa2026-preview-slot

### 2026-08-17 — Application form Preview empty Person photo (preview)

- **Symptom**: Şahsy kagyzy preview showed name/passport filled but the FOTO box empty.
- **Try**: ImageField1 maps to Person.Photo and Spire assigns XfaImageField + XmlDatasets/XmlTemplate image XML in memory. SaveToFile drops those mutations (no XFAImages, datasets ImageField1 stays empty). pdf.js only paints `<value><image>` content.
- **Test**: `PdfFormFillerImageFieldTests` (mapping + data URI). Stop F5, rebuild, F5, Ctrl+F5. On **B/-009** Document copies → Application form Preview — FOTO shows the person photo.
- **Root cause**: Spire 12.x does not persist XFA image XML; pdf.js cannot invent the photo from an empty ImageField1.
- **Fix**: Overlay `Person.Photo` as a data URI on the FOTO widget in `visa-xfa-preview.js`.
- **Prevent**: Do not expect SaveToFile to keep XFA image datasets. Cache-bust `visa-xfa-preview.js` after overlay edits.
- **Cross-skill**: visa2026-pdf-form-mapping | visa2026-preview-slot

### 2026-08-17 — Application form browser preview via pdf.js XFA (preview)

- **Symptom**: Chrome/Edge iframe showed the XFA “Please wait / Adobe Reader” sheet (then a red preview error; then a black page with white labels). Download in Foxit/Adobe was the real Şahsy kagyzy.
- **Try**: Spire ToPdfA / SaveAsImage still snapshots the placeholder. Iframe raw XFA cannot work. pdf.js `enableXfa` + `XfaLayer.render({ xfaHtml })` (not `xfa`). Pass blob URLs, not `byte[][]`. Serve `.mjs` as `text/javascript`. Page paper is an SVG `<rect fill>` — do not skip SVG when remapping dark fills.
- **Test**: Stop F5, rebuild, F5, Ctrl+F5. On **B/-009** Document copies → Application form Preview: white paper, emblem, filled name/passport/company; header **Download** still filled XFA.
- **Root cause**: PDFium cannot paint XFA. Flattening does not replace the placeholder content stream. pdf.js XFA rectangles use `style.fill` on SVG, not CSS `background-color`.
- **Fix**: Local `wwwroot/lib/pdfjs/` + `visa-xfa-preview.js`; `DocumentCopiesInlinePreview` host div; `TryGetFilledApplicationFormPreview` returns filled XFA bytes (`XfaDocuments`); remap dark SVG rect fills to white after render. Removed `XfaPdfBrowserPreviewHelper`.
- **Prevent**: Do not iframe XFA. Do not Spire-merge filled forms. Do not rasterize for Chrome. Do not skip SVG rects when fixing paper color. Cache-bust `visa-xfa-preview.js` after edits.
- **Cross-skill**: visa2026-preview-slot | visa2026-pdf-form-mapping

### 2026-08-17 — Application form Preview in By person / By type (preview | UX)

- **Symptom**: Application form only lived in a bottom section and **Preview** downloaded the XFA instead of opening `#visa-preview-slot` like passport/visa rows.
- **Try**: Add a generated Application form row under each person and an **Application form** type section (last). Preview uses existing `OpenPreviewOnly`. Rasterize filled XFA pages for the iframe; header **Download** still returns the filled XFA (or ZIP for several people).
- **Test**: `ApplicationItemDocumentCopies*` tests (12 passed). `dotnet build` Blazor Debug. Stop F5, rebuild, F5. On **8/-009** Document copies: By person → Gabriel Application form Preview opens the side viewer; By type → Application form Preview opens selected people; Download from the preview header is the printable form.
- **Root cause**: Form preview was a download-only path so Chrome would not show empty XFA. Catalog never treated the form as a person/type row.
- **Fix**: `ApplicationItemDocumentCopiesTypeCatalog.ApplicationForm*` + person row; `DocumentCopiesInlinePreview` form branch; `XfaPdfBrowserPreviewHelper` static preview PDF (no `MergeFiles` on XFA).
- **Prevent**: Do not iframe raw XFA. Do not Spire-merge filled application forms. Do not add a second catalog in the slot.
- **Cross-skill**: visa2026-preview-slot | visa2026-pdf-form-mapping

### 2026-08-15 — Workspace Document copies By person / By type switcher

- **Symptom**: Officers needed a type-first catalog (Passport / Education / Visa …) without losing the person-first view or changing package/chips.
- **Try**: Page-header segmented **By person** (default) / **By type**. Type sections list Person | Record | Files | Status. Section Preview merges Ready files of that family for chip-selected people (`Family:{family}` → `TryGetMergedFamilyPdf`).
- **Test**: `ApplicationItemDocumentCopiesTypeCatalogTests` (4) + existing person-catalog tests (10 total). `dotnet build Visa2026.slnx -c Debug`. Stop F5, rebuild, F5. Open 8/-007 Document copies: By person unchanged; By type shows Passport/Education/Visa; Passport Preview opens both ready passports; hide a chip and that person drops from both views.
- **Root cause**: Catalog was person-only after the workspace person-first pass. No family grouping or family merge path.
- **Fix**: `ApplicationItemDocumentCopiesTypeCatalog` + `GroupByDocumentType` on the catalog; switcher on `OfficerShellCaseDocumentsTab` (not case chrome); reuse `TryBuildMergedPdfForRoster` with `familyKey + "."`.
- **Prevent**: Do not put the switcher in case header chips. Do not add person-section “preview all” or per-row checkboxes. ListView stays slot-first (`GroupByPerson`/`GroupByDocumentType` both false).
- **Cross-skill**: visa2026-preview-slot | visa2026-application-profile

### 2026-08-15 — Workspace passport/visa Preview failed when person is on multiple cases

- **Symptom**: B/-007 Document copies showed Passport K1450236 and Visa A7883333 Ready; Preview said “Could not load this file for preview.”
- **Try**: Pass the open case `ApplicationProfileInstanceId` into `TryGetMergedSlotPdf` / `TryBuildMergedPdfForRoster`. Catalog already loaded with that id; merge used `Guid.Empty` and required exactly one shared application.
- **Test**: `dotnet build` Module + Blazor Debug. Stop F5, rebuild, F5. Open B/-007 Document copies → Andy Preview on passport and visa.
- **Root cause**: Andy is on more than one imported instance. Person-scoped Preview could not pick a single shared application, so merge returned false even though files exist.
- **Fix**: Thread `ApplicationProfileInstanceId` from the workspace/slot into FileAccess, merger, form PDF, and download API.
- **Prevent**: Do not call `TryLoadSharedApplicationPeople(..., applicationId: Guid.Empty)` for a known case workspace. Empty id is only for ListView multi-select that shares one application.
- **Cross-skill**: visa2026-preview-slot | visa2026-application-profile

### 2026-08-15 — Workspace copies are linked records, not Current/Previous slots

- **Symptom**: Document copies listed ApplicationItem-era slots (Current/Previous passport, Current/Next visa, …) as Missing even when People & links showed Passport X1453316 and Visa A3303830.
- **Try**: Resolve from `ApplicationProfileInstancePersonResolvedLink` only. Label each row with the record number (`Passport {n}`, `Visa {n}`). Omit unlinked kinds. Preview slot key is `Passport.{guid}` (package include rules use the family prefix).
- **Test**: 9 Module.Tests (person catalog + linked-record slot keys). Stop F5, rebuild, F5. Open 8/-007 Document copies — Andy should show Passport X1453316, Visa A3303830, Education … — not Current/Previous/Next.
- **Root cause**: `ApplicationPersonLinkedDocumentsResolver` hydrated `ApplicationRosterMergeLine` Current* FKs and `ResolveProjection` always emitted Current/Previous slots.
- **Prevent**: Do not add Current/Previous/Next document-copy slots for Application Profile Instances. Copies follow linked records.
- **Cross-skill**: visa2026-application-profile | document-copies

### 2026-08-15 — Workspace person catalog labels after first officer pass

- **Symptom**: Person grouping worked, but names showed `ANDY PRAMASTA -`, the form card said `APPLICATIONPROFILEINSTANCE FORM`, and the footer still said “application line(s)”.
- **Try**: Keep person sections; fix display only. `DisplayPersonName` drops standalone `-` tokens (legacy empty LastName). Person titles use normal case. English catalog strings stay “Application form”. GroupByPerson footer/form summary say “people”.
- **Test**: `ApplicationItemDocumentCopiesPersonCatalogTests` (6). Blazor copy failed while F5 held DLLs (MSB3021) — stop F5, rebuild, F5 to confirm 8/-007.
- **Root cause**: Instance-rename leftover in `VisaUiMessageCatalog.g.cs`; section titles inherit `text-transform: uppercase`; imported LastName `-`.
- **Prevent**: Do not rewrite officer “Application form” to `ApplicationProfileInstance form`. Do not uppercase person names.
- **Cross-skill**: visa2026-application-profile | document-copies

### 2026-08-15 — Workspace Document copies is person-first

- **Symptom**: Case workspace Document copies was slot-first (Linked documents + Application form merged across the whole roster). Header Andy/Katie chips were display-only. Officers could not preview or package one person.
- **Try**: Header chips toggle include/exclude (default all). Catalog regroups by person (`N of M ready` + Ready/Missing + Preview). Preview/package use the filtered `Person.ID` set; a person-row Preview passes that one id into `DocumentCopiesSlotRequest` with `OpenPreviewOnly`.
- **Test**: `dotnet build Visa2026.slnx -c Debug`; `ApplicationItemDocumentCopiesPersonCatalogTests` (5). Stop F5, rebuild, F5. Open an in-process case with two people → Document copies shows a section per person. Click a header chip to hide one; Preview on a slot opens the side viewer for that person only; Download package uses the remaining people.
- **Root cause**: Catalog used `MergeBySlot` across all roster ids; chips were not wired to the tab.
- **Fix**: `ApplicationItemDocumentCopiesPersonCatalog` filter/readiness helpers; `GroupByPerson` + `PersonLines` on `ApplicationItemDocumentCopiesComponent`; workspace chips + `SelectedPersonIds` on `OfficerShellCaseDocumentsTab`. ListView/slot catalog stays slot-first.
- **Prevent**: Do not invent a new ZIP merge for arbitrary file checkboxes. Do not put a second catalog in `#visa-preview-slot` from this tab.
- **Cross-skill**: visa2026-application-profile | visa2026-preview-slot | document-copies

### 2026-08-14 — Workspace Document copies passed renamed instance id

- **Symptom**: Opening case workspace Document copies (or the preview-slot catalog) threw `InvalidOperationException`: `ApplicationItemDocumentCopiesComponent` has no property `ApplicationProfileInstanceId`.
- **Try**: Parents (`OfficerShellCaseDocumentsTab`, `DocumentCopiesSlotPanel`) already pass `ApplicationProfileInstanceId` after the instance rename; the catalog component still declared `ApplicationId`.
- **Test**: Stop F5, rebuild, open an in-process case → Document copies tab (and slot catalog) load without the parameter exception.
- **Root cause**: Blazor parameter name mismatch after `Application` → `ApplicationProfileInstance`.
- **Fix**: Rename `[Parameter] ApplicationId` → `ApplicationProfileInstanceId` on `ApplicationItemDocumentCopiesComponent`.
- **Prevent**: When renaming instance id parameters, grep both the component `[Parameter]` and every caller attribute.
- **Cross-skill**: visa2026-application-profile | document-copies

### 2026-06-06 — Inline footer batch progress removed (toast only)

- **Symptom**: Dialog footer showed Completed / 100% / Download ZIP; polling unreliable; redundant with PDF toast.
- **Try**: Compare `PdfBatchToastHost` vs dialog `fetchJson` polling on `{batchId}/status`.
- **Test**: Download package → progress and ZIP link only in bottom-right toast; footer shows subtitle + actions only (optional enqueue notice).
- **Root cause**: Duplicate progress surfaces; dialog polling added complexity without officer benefit.
- **Fix**: Removed batch polling from `ApplicationItemDocumentCopiesComponent`; keep `visaPdfBatchToast.setCurrentBatchId` on enqueue.
- **Prevent**: Package progress = toast only; document in `APPLICATION_ITEM_DOCUMENT_COPIES.md`.
- **Cross-skill**: —

### 2026-06-06 — Application form Preview — no second modal

- **Symptom**: Application form Preview opened redundant “Document preview: Application form” popup after download already started.
- **Try**: Click Application form Preview on main dialog only.
- **Test**: Row progress → browser download; no `DxPopup`; footer notice optional.
- **Root cause**: `OpenFilledApplicationFormAsync` set `_visible = true` on preview dialog after triggering download.
- **Fix**: Download inline in component via `DocumentFileAccess` + `IFileDownloader`; preview dialog scan-only.
- **Prevent**: Application form never opens preview modal; mapping issues → pdf-form-mapping skill.
- **Cross-skill**: pdf-form-mapping (if fields wrong after download)

### 2026-06-06 — Preview row progress aligned with Resminamalar

- **Symptom**: Preview clicks lacked consistent feedback on document copy rows.
- **Try**: Compare `ApplicationReportPackageComponent` preview progress markup/CSS.
- **Test**: Generating label + `app-report-package__*` indeterminate bar on active row; 1.5s minimum visible duration.
- **Root cause**: Document copies had no shared progress pattern.
- **Fix**: Reuse Resminamalar CSS classes and `ApplicationReportPackage.Preview.Downloading` message key.
- **Prevent**: UX parity changes should reuse `app-report-package__*` — do not invent parallel progress CSS.
- **Cross-skill**: resminamalar

### 2026-06-06 — Package enqueue ItemKeyType must be Guid

- **Symptom**: Package download failed with invalid cast String → ApplicationItem.
- **Try**: Inspect queued `PdfGenerationBatch.ItemKeyType` and `ItemKeysJson`.
- **Test**: Batch processes; worker resolves keys as Guid.
- **Root cause**: Enqueue stored `typeof(ApplicationItem)` instead of `typeof(Guid)`.
- **Fix**: `ApplicationItemPdfBatchEnqueueService` uses `typeof(Guid)`; worker `ResolveKeyType` treats legacy rows.
- **Prevent**: Never store BO type when keys are serialized GUID strings.
- **Cross-skill**: lifecycle-docker (if worker still fails after fix)

## 2026-07-31 - AppItem catalog uses shared sectioned chrome

**Ask:** Unify document-copies look with Person/dossier-adjacent catalog.

**Fix:** `ApplicationItemDocumentCopiesComponent` Linked documents + Application Form sections use `.doc-copies-catalog` rows; package options / Download package footer unchanged.

**Prevent:** Keep ministry ZIP semantics in this skill; catalog presentation follows PREVIEW_SLOT chrome contract.

### 2026-07-31 — Prototype A nav across all document-copies catalogs

- **Ask**: Apply Foxit-style vertical nav layout across all document copies in the project.
- **Fix**: Shared `DocumentCopiesCatalogNavIcons`; Person/Header/ApplicationItem section heads use `__section-head--nav` + Open/Close; exclusive expand (AppItem/Person multi-section); Header single Documents card collapsed by default.
- **Prevent**: Do not keep flat always-open section heads on Header/AppItem while Person has nav cards.
- **Cross-skill**: person-document-copies | document-copies | invitation-work-permit-document-copies | preview-slot

### 2026-07-31 — Dedicated Document copies brand mark (smiling paperclip)

- **Ask**: Use a dedicated icon/label for Document copies across the project (pill + smiling paperclip).
- **Fix**: `DocumentCopies.svg` (XAF ImageName), `document-copies-clip.svg` + `document-copies-brand.css`, `DocumentCopiesBrandMark`; wired toolbar actions (Person/Header/AppItem), ListView Copies pills, dossier button, slot titles.
- **Prevent**: Do not reuse `BO_FileAttachment` for document-copies entry points; use `DocumentCopies` / `.doc-copies-brand*`.
- **Cross-skill**: person-document-copies | document-copies | invitation-work-permit-document-copies | preview-slot | person-dossier
### 2026-11-10 — Spire evaluation warning on scan preview pages

- **Symptom**: Document copies / Passports preview PDF showed Spire evaluation warning on each page.
- **Fix**: `SupportingDocumentsPdfSharpHelper` composes passport/visa/raster slices with PdfSharpCore only (no Spire save). Shared by Person / Header / ApplicationItem mergers and ZIP packer.
- **Prevent**: Do not reintroduce Spire `SaveToStream` for scan layout pages.
- **Cross-skill**: document-copies | person-document-copies | preview-slot
### 2026-11-10 — Left-nav Document copies filtered by RequirePerson*

- **Ask**: Same profile Required person-related data filter as People submenu; missing → preview upload.
- **Fix**: `AllowedFamilyKeys` on `ApplicationItemDocumentCopiesComponent`; `TypeCatalog.Build` includes empty required families; empty family preview empty-state + Upload on `DocumentCopiesSlotPanel`.
- **Prevent**: Do not drop Application form from By-type catalog when filtering person-related families.
- **Cross-skill**: document-copies | person-document-copies | application-profile
