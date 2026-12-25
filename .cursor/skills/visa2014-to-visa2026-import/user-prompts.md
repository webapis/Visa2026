# VISA2014 to Visa2026 import - chat openers

Copy-paste into Cursor chat. Reference:

**@visa2014-to-visa2026-import** or **@.cursor/skills/visa2014-to-visa2026-import**

**Sole skill for data migration** (Demo/Prod **targets** on .25 included). Import-only (`--import-visa2014`); no delta Sync.

**Calik Energi source (locked):** legacy **`10.100.128.15` / `VISA2015`** for Import **and** lookup mapping — never Demo/Prod Visa2026 DBs on `.25`.

**In scope:** discovery, Excel preview, lookup resolution, lookup preflight, OData / in-process import, OnPrem-Sync.ps1 Demo/Prod (optional **-IncludeFileWaves** / DocumentCopies), one-time Person.Photo replace on production, reimport history compare, partial reimport (dev), Calik Energi.

**Out of scope:** on-prem IIS publish / ForceUpdate / staging .bak -> @visa2026-windows-iis-deploy ; lookup seed JSON authoring alone -> @visa2026-lookup-data

**Agent should:** read learnings.md first; append after every import attempt (MATURITY.md).

**Locked full-Import order:** lookup resolution -> lookup preflight -> full Import (SKILL.md Full Import order).

---

## Quick start

| You want | Copy this |
|----------|-----------|
| Orient me | @visa2014-to-visa2026-import Summarize migration status and currentFocus from migration-status.yaml + recent learnings. |
| Full Import order | @visa2014-to-visa2026-import Remind me: lookup resolution -> lookup preflight -> full Import. What is still open for Calik Energi? |
| After verified work | @visa2014-to-visa2026-import Append learnings.md for [title] - verified: [one line]. |

---

## Lookup resolution (before Import)

| Intent | Prompt |
|--------|--------|
| Explain process | @visa2014-to-visa2026-import Explain lookup resolution for Calik Energi - LookupCatalogs vs lookup-translations.yaml vs tenant JSON. |
| Audit one catalog | @visa2014-to-visa2026-import Lookup resolution: audit DISTINCT live values for [Catalog] on VISA2015, compare to Visa2026, update lookup-translations (calik overlay if needed). |
| Fix preflight gaps | @visa2014-to-visa2026-import Lookup resolution from Demo preflight report - gap list from report OK, but seed values from VISA2015 on 10.100.128.15 (not Demo DB), then re-run preflight. |
| City / FullAddress | @visa2014-to-visa2026-import Lookup resolution for AddressOfResidence: FullAddress -> Region/City - CityByName gaps from preflight. |
| Calik overlay | @visa2014-to-visa2026-import Review lookup-translations.calik-energi.yaml for [ProjectContract|EducationInstitution|Position|Department] - identityPassThrough vs values[]. |
| Comparison doc | @visa2014-to-visa2026-import Open lookup-comparisons/[Catalog] and sync decisions into lookup-translations.yaml. |

---

## Mapping verify (post-import)

| Need | Say |
|------|-----|
| Design / status | @visa2014-to-visa2026-import Summarize mapping verification tiers and CLI status ([MAPPING_VERIFICATION.md](../../../docs/VISA2014_MIGRATION/MAPPING_VERIFICATION.md)). |
| After Application import | @visa2014-to-visa2026-import Run or stub mapping verify for Application (ApplicationType histograms + sample parity). |
| Implement CLI | @visa2014-to-visa2026-import Implement `--verify-visa2014-mapping` per MAPPING_VERIFICATION.md; pilot Application. |
| After ApplicationProgress import | @visa2014-to-visa2026-import Run mapping verify for ApplicationProgress (State histograms + sample parity). |
| Silent outcomes | @visa2014-to-visa2026-import Run Application mapping verify and summarize Silent / implicit outcomes (buckets + unexpected). |

## Lookup preflight

| Intent | Prompt |
|--------|--------|
| Run Demo preflight | @visa2014-to-visa2026-import Run Preflight-LookupAudit.ps1 for calik-energi-onprem-demo on .25 (C:\visa2026-sync-demo). Summarize blocking gaps. |
| Local preflight | @visa2014-to-visa2026-import Run --preflight-visa2014-lookups --legacy-source calik-energi with local target connection. Exit 0 required. |
| Catalog-only (fast) | @visa2014-to-visa2026-import Lookup preflight --catalog-only for Calik - Phase A sampleQuery only. |
| After fix, re-gate | @visa2014-to-visa2026-import Re-run lookup preflight after catalog/translation fixes - must pass before full Import. |

---

## Demo / Prod Import on .25

| Intent | Prompt |
|--------|--------|
| Demo full Import (scalar) | @visa2014-to-visa2026-import Demo full Import on .25 after lookup preflight passed. No ContinueOnError. Ask before wipe/restart. |
| Demo Import + document copies | @visa2014-to-visa2026-import Demo full Import on .25 with **-IncludeFileWaves** (DocumentCopies.ps1 after scalar: Photo + Passport/Visa/Education/WorkPermit/Invitation/FamilyProof docs). Ask before wipe/restart. Archive must run after file waves. |
| File waves only (resume) | @visa2014-to-visa2026-import On Demo sync host, run DocumentCopies.ps1 only (or OnPrem-Sync with -IncludeFileWaves after scalars already imported). Use -StartAt [Person-Photo\|PassportDocument\|…] if resuming mid file chain. |
| Watch Demo Import | @visa2014-to-visa2026-import Watch-OnPremImportLive.ps1 -Profile Demo -ViaSsh -ClearScreen |
| Compare reimports (CLI) | @visa2014-to-visa2026-import Archive/compare Demo reimports — history\index.html + Compare-OnPremImportRuns.ps1 (DbCount + file-presence anomalies). |
| Compare in XAF | @visa2014-to-visa2026-import On Demo (Admin): Operations → Import reimport history — compare Left/Right RunIds for DbCounts, file waves, and file presence. Expect “file waves not run” unless archive had -IncludeFileWaves. |
| Resume after fail | @visa2014-to-visa2026-import Import stopped at [Entity] FailedCount>0 - fix mapping/catalogs, then -StartAt [Entity] (-SkipLookupPreflight only if approved). |
| Prod catch-up Import | @visa2014-to-visa2026-import OnPrem-Sync.ps1 -Profile Production -Mode Import for application-domain entities. Ask before running. Add -IncludeFileWaves only when intentional (disk/time). This is the older IIS `.25` path. |
| Next production catch-up on .26 | @visa2014-to-visa2026-import Run the next insert-only catch-up on visa2026_prod (10.100.128.26). Use the prompt in **Production catch-up on .26** below. Do not import application profile instances. |
| One-time photo sync on .26 | @visa2014-to-visa2026-import Run the one-time Person.Photo sync from legacy VISA2015 to visa2026_prod. Use the prompt in **One-time photo sync on .26** below. Dry-run first and halt for confirmation before writing. |
| Single BO by ApplicationType | @visa2014-to-visa2026-import Import --entity [BO] for ApplicationType [App_Inv] only. Inner sequence: header → roster → progress → issued → visa. Do not import Visa before the instance. |
| Single BO mapping check (dev) | @visa2014-to-visa2026-import Development mapping check: --entity [BO] --max-rows [N default 1] --legacy-source calik-energi-local-pg --inprocess. Show one Field / Legacy / Imported / Result table per row; halt until I accept or suggest a mapping change. Then remainder. Not for Demo/Prod full Import. |
| Compare more sample rows (dev) | @visa2014-to-visa2026-import Raise sample to N=[2+] for the current BO and show comparison again. Do not import remainder until I accept. |
| Legacy MCP check | @visa2014-to-visa2026-import Preflight: visa2014-sql-remote to VISA2015 on 10.100.128.15 - SELECT DB_NAME(). |

**Note:** `-IncludeFileWaves` is opt-in. Without it, history shows Files=No / empty document-copy steps; file-presence (Photo, *Document counts) can still be archived from the live DB.

---

## Production catch-up on .26

Copy this to start the next catch-up of `visa2026_prod`. First run completed 2026-10-09. Source stays legacy `10.100.128.15` / `VISA2015`. Do not use staging `visa2026_staging` or the July maps in `id-maps/calik-energi-onprem-prod-stale-202607`.

```text
@visa2014-to-visa2026-import Run the next insert-only catch-up of visa2026_prod on 10.100.128.26 (Docker project visa2026-prod). Source is only legacy 10.100.128.15 / VISA2015, profile calik-energi-onprem-prod, --inprocess. Read learnings.md first. Append learnings after the run, success or failure.

Before importing, rebuild id-maps/calik-energi-onprem-prod from live visa2026_prod (--rebuild-visa2014-id-maps) so officer-created rows are linked. Keep the document id-maps from the last file pass. Do not restore July application or document maps. Do not pass an application id-map. Do not touch visa2026_staging. Do not back up unless I ask.

Insert only. A legacy id already in the id-map is skipped and the Visa2026 row is not updated. Pass --skip-children-of-existing-persons on Person and on every later scalar and file step. Person import writes Person.skip-children.json beside the person id-map. A legacy person already on production is skipped, and so are that person's Passport, Education, EmployeePositionHistory, AddressOfResidence, EmployeeSalary, Photo, PassportDocument, EducationDocument, and FamilyProofDocument. Match a real personal number. When the legacy number is blank, 0, or only dashes and dots, match first name, last name, and birth date. A person who is not already on production is imported with those records. Never update an existing row.

From 2026-10-23 onward: do not import Visa, VisaDocument, WorkPermit, WorkPermitItem, WorkPermitDocument, Invitation, InvitationItem, or InvitationDocument. Officers enter those on production by hand. Do not run --visa-remainder, --work-permit-remainder, or --invitation-remainder. Id-map rebuild may still map rows already on prod; do not POST or file-import those entities.

Do not import ApplicationProfileInstance, roster, or progress on this run. Two approved exceptions are not implemented yet. When they are: import only the latest App_Reg_Check_In per person and visa when that visa is still in force (Valid or Expiring: not cancelled, not changed, expiration empty or still today or later), with the instance, the person, and the current visa link, and do not set the visa issuing instance. Also import every App_Additional_WP_location (Iş Rugsatnama goşmaça barjak ýeri) whose work-permit item is still in force (Active, Expiring soon, or Extension required; skip Expired, Cancelled, and Archived), with the instance, the person, and the current work-permit item link. Do not update the work permit. Do not import progress. Do not import any other application type. Do not run application-type slices or --correct-*. Do not import Rejection, BorderZone, or MedicalRecord.

Scalar order, stop on the first non-zero exit:
Person, Passport, Education, EmployeePositionHistory, AddressOfResidence, EmployeeSalary.

Then files, with the same --skip-children-of-existing-persons flag. Skip photo and scans for a person already on production. For a person imported in this run, fill missing files only and do not replace bytes already stored:
Person Photo, Passport PassportDocument, Education EducationDocument, Person FamilyProofDocument.

If Education fails because an institution or specialty NameTm is missing, insert that exact legacy title into visa2026_prod and the Calik catalog JSON, then re-run Education only. Do not invent labels. If an address fails on a missing lodging, hotel, or hospital, add that site from the legacy row and its city, then re-run AddressOfResidence only.
```

---

## One-time photo sync on .26

Copy this to replace production photos that officers updated on the legacy database. Daily catch-up stays insert-only and skips photos for a person already on production. Current `--import-visa2014-files --entity Person --property Photo` also skips a person who already has a photo. This run is a separate approved exception: replace `Person.Photo` (and let save write `PhotoPrint`) for active employees and active family members when the legacy crop differs.

Source stays legacy `10.100.128.15` / `VISA2015`. Target is `visa2026_prod` on `10.100.128.26` through tunnel `127.0.0.1:15432`. Do not use staging. Do not restore July maps.

```text
@visa2014-to-visa2026-import Run the one-time Person.Photo sync from legacy 10.100.128.15 / VISA2015 to visa2026_prod on 10.100.128.26 (Docker project visa2026-prod, tunnel 127.0.0.1:15432). Profile calik-energi-onprem-prod, --inprocess. Read learnings.md first. Append learnings after the dry-run and after the write, success or failure.

This run updates Photo only. Do not run the insert-only catch-up. Do not pass --skip-children-of-existing-persons. Do not import Passport, Education, scans, Visa, WorkPermit, Invitation, ApplicationProfileInstance, roster, or progress. Do not touch visa2026_staging. Do not back up unless I ask. Do not write Visa2026 with SQL UPDATE. Write through headless ObjectSpace so Person.OnSaving crops Photo to 113x151 and writes PhotoPrint.

Scope: live Person rows with ActivePerson = 1 and (IsEmployee = 1 or IsFamilyMember = 1) on VISA2015, matched through id-maps/calik-energi-onprem-prod/Person.json to visa2026_prod People with GCRecord = 0, IsArchived = false, and PersonRole Employee or FamilyMember. Skip archived / inactive people, temporary visitors, and anyone with no id-map.

Before any write:
1. Rebuild only the Person id-map from live visa2026_prod (--rebuild-visa2014-id-maps). Keep document id-maps. Do not restore July maps.
2. If the photo importer still skips a person who already has a photo, add a one-time replace path first. Compare the Visa2026 crop of the current legacy Photo with the stored Photo. Replace when the crop differs or production has no photo. Leave the row unchanged when the crop already matches. Fill PhotoPrint on a replaced row through OnSaving.
3. Inventory production AuditData PropertyName Photo with OperationType ObjectChanged. Those officer photo edits stay on production. List them and skip them, even when legacy also changed. Halt and show that skip list.
4. Dry-run the replace path. Report: in scope, mapped, no legacy blob, crop already matches, would fill missing photo, would replace, skipped officer photo on production, skipped no map, failed. Show a short sample of would-replace rows (legacy Oid, production ID, role, photo byte lengths). Do not print photo bytes. Halt until I confirm the write.

After I confirm: run the same path without --dry-run. Stop on the first non-zero exit. Reconcile production photo counts and spot-check a few replaced people in the UI if asked. Daily catch-up after this run stays insert-only and fill-missing-only.
```

## Discovery / mapping

| Intent | Prompt |
|--------|--------|
| Next BO | @visa2014-to-visa2026-import Next discovery BO from order.yaml - dossier + field-map + lookup catalogs. |
| Excel preview | @visa2014-to-visa2026-import Export Excel preview for [Entity] --legacy-source calik-energi. |
| importConfirmed | @visa2014-to-visa2026-import Review [Entity] for importConfirmed - preview + layer 3 complete? |

---

## Cross-skill

| Intent | Prompt |
|--------|--------|
| IIS / ForceUpdate / staging bak | @visa2026-windows-iis-deploy ... |
| Seed catalog JSON only | @visa2026-lookup-data Add/fix [catalog] seed for Calik gap from lookup resolution. |