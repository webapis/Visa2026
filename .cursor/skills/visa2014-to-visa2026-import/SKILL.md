---
name: visa2014-to-visa2026-import
description: >-
  VISA2014 → Visa2026 data migration (sole skill for this): Excel preview; lookup resolution;
  lookup preflight; approve strategy; optional local-dev sample (--max-rows N) + human
  comparison before remainder (not required on Demo/Prod full Import); Calik Energi ALWAYS sources import + lookup mapping from
  legacy VISA2015 on 10.100.128.15 (never Demo/Prod Visa2026 DBs); targets on 10.100.128.25
  (OnPrem-Sync.ps1); OData / in-process import; partial reimport (dev); learnings after every
  import attempt. Chat openers: user-prompts.md. Import only (no delta Sync).
disable-model-invocation: false
---

# VISA2014 → Visa2026 import

**Canonical plan:** [docs/VISA2014_MIGRATION.md](../../../docs/VISA2014_MIGRATION.md)

**Import plan and strategy (approve before implementation):** [IMPORT_PLAN_AND_STRATEGY.md](../../../docs/VISA2014_MIGRATION/IMPORT_PLAN_AND_STRATEGY.md) · [import-strategy.yaml](../../../Visa2026.DataImporter/legacy/visa2014/import-strategy.yaml)

**Excel preview (before importConfirmed):** [EXCEL_PREVIEW_EXPORT.md](../../../docs/VISA2014_MIGRATION/EXCEL_PREVIEW_EXPORT.md) — scalar columns only; binary fields use audit stubs, not bytes.

**File/image import (separate wave):** [FILE_AND_IMAGE_IMPORT.md](../../../docs/VISA2014_MIGRATION/FILE_AND_IMAGE_IMPORT.md)

**Dependency order (discovery + import):** [order.yaml](../../../Visa2026.DataImporter/legacy/visa2014/order.yaml)

**Application Type slices (instance import):** [application-type-import-order.yaml](../../../Visa2026.DataImporter/legacy/visa2014/application-type-import-order.yaml) — living type list + inner sequence. Do not import Visa before Application Profile Instance. **Profile template lock:** [application-type-profile-lock.yaml](../../../Visa2026.DataImporter/legacy/visa2014/application-type-profile-lock.yaml) — source composite → target `ApplicationType.Name` → unique `ApplicationProfile` Code/Name (never shared `ApplicationType.Code`).

**Status tracker (done / in progress / issues):** [STATUS.md](../../../docs/VISA2014_MIGRATION/STATUS.md) · [migration-status.yaml](../../../docs/VISA2014_MIGRATION/migration-status.yaml)

**Intentional exclusions (approved skips only):** [import-exclusions.yaml](../../../docs/VISA2014_MIGRATION/import-exclusions.yaml) — why, counts, approver; FailedCount ≠ exclusion

**Post-import mapping verify:** [MAPPING_VERIFICATION.md](../../../docs/VISA2014_MIGRATION/MAPPING_VERIFICATION.md) — expected vs actual after each scalar wave; Application also inventories silent/implicit lookup outcomes (fail only on `actual_without_expected`)

**Three-layer mapping:** [table-mappings.yaml](../../../docs/VISA2014_MIGRATION/table-mappings.yaml) · [field-maps/](../../../Visa2026.DataImporter/legacy/visa2014/field-maps/) · [lookup-translations.yaml](../../../docs/VISA2014_MIGRATION/lookup-translations.yaml)

**Per-BO dossiers:** [discovery/README.md](../../../docs/VISA2014_MIGRATION/discovery/README.md)

**Target OData import patterns:** [visa2026-dataimporter](../visa2026-dataimporter/SKILL.md) · [IMPORTING.md](../../../Visa2026.DataImporter/IMPORTING.md)

**Lookup alignment:** [visa2026-lookup-data](../visa2026-lookup-data/SKILL.md) · [LOOKUP_SEEDING.md](../../../docs/LOOKUP_SEEDING.md) · [LOOKUP_RESOLUTION_STRATEGY.md](../../../docs/VISA2014_MIGRATION/LOOKUP_RESOLUTION_STRATEGY.md)

**Import best practices:** [import-practices.md](./import-practices.md) — **read before Phase 3+**

**Commands and SQL templates:** [reference.md](./reference.md) · **Migration scripts (reuse first):** [scripts/visa2014-migration/README.md](../../../scripts/visa2014-migration/README.md)

**Chat openers:** [user-prompts.md](./user-prompts.md) (`@visa2014-to-visa2026-import`)

---

## Migration scripts — reuse first

**Do not reinvent the wheel.** Before writing a new `.ps1`, search [scripts/visa2014-migration/README.md](../../../scripts/visa2014-migration/README.md) and [reference.md § Orchestration](./reference.md).

| Need | Use (in order) |
|------|----------------|
| Import one BO | `dotnet run … --import-visa2014 --entity <BO>` |
| Resume / full local chain | `import/Run-HeadlessChain.ps1` (`-StartAt`) |
| **On-prem Demo / Staging / Prod Import** | `import/OnPrem-Sync.ps1` (`-Profile Demo\|Staging\|Production`) · sync host `C:\visa2026-sync*` on `.25` · [ON_PREM_IIS_MIGRATION_RUNBOOK.md](../../../docs/VISA2014_MIGRATION/ON_PREM_IIS_MIGRATION_RUNBOOK.md) |
| **Local PG import (this PC)** | `artifacts/local-pg-import/Run-LocalPgScalarChain.ps1` · watch `Watch-OnPremImportLive.ps1 -Profile Local` (not Demo — Demo is `.25 :8081`) |
| **Reimport history / compare** | Auto-archive under `history\runs\<RunId>\` · `Compare-OnPremImportRuns.ps1` · dashboard `history\index.html` · manual `Archive-OnPremImportRun.ps1` |
| Tenant JSON before Application | `import/Invoke-TenantCatalogGeneration.ps1` |
| **Lookup resolution** (audit → translate → seed) | [LOOKUP_RESOLUTION_STRATEGY.md](../../../docs/VISA2014_MIGRATION/LOOKUP_RESOLUTION_STRATEGY.md) · `lookup-translations.yaml` (+ company overlay) · `LookupCatalogs/` / tenant JSON |
| **Lookup preflight** (gate before full Import) | `import/Preflight-LookupAudit.ps1` / `--preflight-visa2014-lookups` |
| **Mapping verify** (after each scalar wave) | `--verify-visa2014-mapping` / `import/Verify-Mapping.ps1` · [MAPPING_VERIFICATION.md](../../../docs/VISA2014_MIGRATION/MAPPING_VERIFICATION.md) (Application + ApplicationProgress) |
| Dev: fix one BO after delete | `reimport/<Entity>.ps1` + `cleanup/*.sql` |
| Same script, different scope | Add **parameters** (`-MaxRows`, `-DryRun`, `-TargetConnection`) — not a new file |

**New script only** when no CLI flag, orchestrator, or existing helper covers the workflow — then add one README row and append [learnings.md](./learnings.md). Prefer C# in `Visa2026.DataImporter` over duplicate PowerShell wrappers.

**Experience loop:** [MATURITY.md](./MATURITY.md) — **read before every task** · [learnings.md](./learnings.md) — **append after every import attempt** (success **or** failure)

---

## Full Import order (locked)

Before any full / Demo / on-prem **Import** chain:

```text
1. Lookup resolution   — audit live VISA2015 DISTINCT values on 10.100.128.15 (Calik)
                         → translate (lookup-translations.yaml + company overlay)
                         → seed gaps into Visa2026 LookupCatalogs / tenant JSON + ForceUpdate
2. Lookup preflight    — Preflight-LookupAudit.ps1 / --preflight-visa2014-lookups (exit 0)
3. Full Import         — OnPrem-Sync.ps1 / Run-HeadlessChain / --import-visa2014 waves
                         (reads same VISA2015; writes Demo/Prod targets on .25 only)
```

**Development only (optional):** `pilotThenHumanVerify` — sample `--max-rows N` (default 1; reviewer may ask for 2+) + **one Field | Legacy | Imported | Result table per row** (accept or suggest mapping change) **before** remainder of that BO. Not a required step on Demo/Prod full Import.

| Name | Role |
|------|------|
| **Lookup resolution** | Human + YAML + catalog seed work ([LOOKUP_RESOLUTION_STRATEGY.md](../../../docs/VISA2014_MIGRATION/LOOKUP_RESOLUTION_STRATEGY.md)). Audit **legacy** DISTINCT only. Do **not** bulk-import legacy lookup tables. Do **not** copy labels from Demo/Prod Visa2026 DBs. |
| **Lookup preflight** | Automated gate; `OnPrem-Sync.ps1` runs it unless `-SkipLookupPreflight`. |
| **Import-time translate** | During POST, resolve FKs via layer 3 only — no inventing catalog rows mid-wave. |

**Çalik Enerji:** base `lookup-translations.yaml` + overlay `lookup-translations.calik-energi.yaml` (see `legacy-sources.yaml` `calik-energi*`). Source SQL for audits + Import: **`10.100.128.15` / `VISA2015`**.

Do **not** run full Import first and “fix lookups after FailedCount” — resolve + preflight first.

---

## On-prem hosts (Calik Energi) — under this skill

All Demo/Prod migration chat and agent work uses **this** skill. Orchestrator `OnPrem-Sync.ps1` is **Import-only** (`--import-visa2014`). Delta Sync (`--sync-visa2014`, nightly Sync task, LegacySyncDashboard) was **removed**.

### Hard rule — Calik Energi data source (do not violate)

For **Çalik Enerji** (`calik-energi*`), **import rows** and **lookup mapping / resolution** (DISTINCT audits, gap labels, catalog seed text, translation overlays, EducationInstitution/Specialty and all other NameTm labels) **must** come from the **legacy** database only:

| Role | Host | Database | Notes |
|------|------|----------|--------|
| **Source (only)** | **`10.100.128.15`** | **`VISA2015`** | Read-only. System of record. MCP **`visa2014-sql-remote`**. Sync env `VISA2014_SQL_CONNECTION`. |
| **Targets (never source)** | **`10.100.128.25`** | Demo / Staging / Prod (`Visa2026Db*` or Postgres `visa2026_*`) | Visa2026 IIS + sync host. Import **destination** only. |

**Forbidden as import or lookup-mapping source** (even when faster):

- Demo / Staging / Prod Visa2026 SQL or Postgres on `.25` (including `visa2026_demo` → `visa2026_prod` dump/restore as a substitute for Import)
- Copying catalog rows from one Visa2026 target into another instead of seeding from `VISA2015` DISTINCT / `lookup-translations*.yaml` / Generate-* scripts
- LocalDB / other company snapshots when working Calik on-prem profiles

**Allowed:** use Demo/Prod as **target** for Import, preflight against the chosen target catalogs, and ForceUpdate after seeding from legacy-derived JSON. Gap *reports* from Demo preflight are fine; the **values to seed** still come from `.15` / `VISA2015`.

Confirm connection before Import: `Server=10.100.128.15;Database=VISA2015;…` in `C:\visa2026-sync*\config\sync.env` (not a Visa2026 DB).

| Slot | URL | Target database (Visa2026) | Legacy source id | Sync host |
|------|-----|----------------------------|------------------|-----------|
| **Demo** | `http://10.100.128.25:8081` | `Visa2026DbDemo` / `visa2026_demo` | `calik-energi-onprem-demo` | `C:\visa2026-sync-demo` on `.25` |
| **Staging** | `:8080` | `Visa2026DbStaging` | (refresh from prod `.bak` — IIS skill) | `C:\visa2026-sync-staging` on `.25` |
| **Production** | `:80` / HTTPS | `Visa2026DbProd` / `visa2026_prod` | `calik-energi-onprem-prod` | `C:\visa2026-sync` on `.25` |
| **Local** | local F5 / localhost PG | `visa2026` (this PC Postgres) | `calik-energi-local-pg` | repo `artifacts/local-pg-import` (no SSH) |

| Need | How |
|------|-----|
| Legacy SQL (source) | MCP **`visa2014-sql-remote`** → **`10.100.128.15`** / **`VISA2015`** |
| Lookup preflight on Demo | `Preflight-LookupAudit.ps1` / published DI on sync-demo · [user-prompts.md](./user-prompts.md) |
| Full Import (on-prem) | `OnPrem-Sync.ps1 -Profile Demo\|Production` (preflight auto; still reads `.15`) |
| Watch Import (on-prem Demo) | `Watch-OnPremImportLive.ps1 -Profile Demo -ViaSsh` |
| Watch Import (**local PG**) | `Watch-OnPremImportLive.ps1 -Profile Local -ClearScreen` — **not** `-Profile Demo` |
| Local PG scalar chain | `artifacts/local-pg-import/Run-LocalPgScalarChain.ps1` |
| IIS / ForceUpdate / staging bak | [visa2026-windows-iis-deploy](../visa2026-windows-iis-deploy/SKILL.md) |

**Hard rules for Import:** no `-ContinueOnError` on full/Demo Import; zero FailedCount unless [import-exclusions.yaml](../../../docs/VISA2014_MIGRATION/import-exclusions.yaml); lookup resolution → preflight → Import; **source always `.15` / `VISA2015`**.

---

## Import chain gate — order.yaml + Application Type slices (mandatory)

**BO topology:** [`order.yaml`](../../../Visa2026.DataImporter/legacy/visa2014/order.yaml) `entities[]` — every `dependsOn` appears earlier.

**Application Profile Instance execution** is **not** a flat walk of all headers then all issued BOs. Walk [`application-type-import-order.yaml`](../../../Visa2026.DataImporter/legacy/visa2014/application-type-import-order.yaml):

```text
person-domain (Person, Passport, Education, … — NO Visa)
for each ApplicationType in bands (living list; App_Inv first):
  header     ApplicationProfileInstance   (that type only)
  roster     ApplicationProfileInstancePerson
  progress   ApplicationProfileInstanceProgress
  issued     Invitation + InvitationItem     if type generates invitation
             WorkPermit + WorkPermitItem     if type generates work permit
  visa       Visa                            if that instance generates Visa
             (no --visa-remainder on this step)
next type
after ALL types:
  Rejection + RejectionItem
  BorderZone documents
  Visa remainder (--entity Visa --visa-remainder; no --application-type)
  PIA document-link pin (--correct-visa2014-application-person-document-links)
attachments last:
  Person.Photo
  PassportDocument
  VisaDocument
  EducationDocument
  MedicalRecordDocument
  WorkPermitDocument
  InvitationDocument
  Person.FamilyProofDocument
```

**Hard rules:**

- **Visa never before** its `IssuingApplicationProfileInstance`. Do not run `--entity Visa` after Passport as a person-domain wave.
- Invitation-producing types **must not require Visa** on roster create.
- Dual-issue types: Invitation header+items, then WorkPermit header+items, then Visa.
- Band 2 BorderZone **instances** use the inner sequence without an in-slice BorderZone step; **BorderZone documents** wait with Rejection.
- **Never `--visa-remainder` on a type slice.** Per-type Visa is `--entity Visa --application-type <Name>` only. Remainder is **after all types**, no type filter.
- **Past, not today:** all imported applications are historical. Roster links must match `PersonInApplication` snapshots (Passport / Visa / WorkPermitItem). Do **not** attach latest-N / `PersonCurrentItems` during import (`IsDataImport` skips auto-link). Pin documents at roster; `--correct-visa2014-application-person-document-links` also pins WorkPermitItem. **Calik (2026-09-14):** `App_Visa_and_WP_Ext` / `extend_visa_wp` requires the **WorkPermitItem being extended** (`RequirePersonWorkPermitItem`); re-run document-link correction after that flag turns on. Education / Position / AddressOfResidence / TravelHistory are pinned when the instance profile `RequirePerson*` is on — via PIA id-map when present, then a roster SQL backfill of each person's own imported child row (`--epa-roster-backfill-only` for that step alone). **Calik (2026-09-11):** Address and Position are required on **every** profile, including **App_Change_Inv**. After document-link correction, **always** run `--epa-roster-backfill-only`; **re-run EPA** if `RequirePerson*` turned on after a prior pin. Position pin is employees only. TravelHistory pin is Registration ActionFamily SQL only (`--travel-roster-backfill-only`). Officer Relink may still use today.
- **PIA vs linked gap** is **only** expected when the source Oid is not in the id-map yet (typical: Visa until remainder). Then pin. Never leave latest-N in place of a mapped PIA FK.
- Do **not** run remainder **before** later types’ headers if first POST must set `IssuingApplicationProfileInstance` (remainder POSTs leftovers with a null issuing FK).
- Append the next `ApplicationType.Name` to the living list when that type is locked — do not invent the rest of the list.

**Stop-before-next:**

1. Import **one** inner step (or person-domain BO) at a time.
2. **Development mapping check (optional):** when the reviewer asks, POST `--max-rows N` (**N = 1** unless they ask for more). Show **one Markdown table per sample row**: Field | Legacy (VISA2015) | Imported (Visa2026) | Result (`Match` / `Not match` / `Expected difference`). **Halt** for **accept** or **suggested mapping change**. Skip this on Demo/Prod full Import unless asked.
3. Mapping fixes are **permanent** (field-maps / lookup-translations / importer C#). Never patch only the sample rows in the target DB.
4. **Do not start** the next step/type until the current wave **succeeds** (exit **0** and **FailedCount = 0**; skipped rows only via approved [import-exclusions.yaml](../../../docs/VISA2014_MIGRATION/import-exclusions.yaml)).
5. On failure: **halt**, fix, resume at the failed step — never “continue for speed.”
6. **Never omit** a parent the next step needs (example: `InvitationItem` before Visa on invitation-producing types).

**Why:** issued Invitation / WorkPermit / Visa rows hang off the instance; later types consume those issued documents. A Passport-first Visa wave cannot set issuing instance FKs.

**Agent checklist before any chain:**

- [ ] Person-domain has **no** Visa wave.
- [ ] Current type + inner step match `application-type-import-order.yaml` (headers **and** items when issued).
- [ ] No `-ContinueOnError` / silent skip of failed waves.
- [ ] After each wave: check exit code + Posted/Failed; mapping verify when available; only then start the next step. On **local development**, if the reviewer asked for a mapping check: sample `--max-rows N` + human accept **before** remainder.

---

## Experience loop (mandatory)

Follow [MATURITY.md](./MATURITY.md) on **every** migration session. The skill **accumulates experience** from each importing action — not only when things go well.

1. **READ** [learnings.md](./learnings.md) (`## Entries`), [migration-status.yaml](../../../docs/VISA2014_MIGRATION/migration-status.yaml) (`currentFocus`, open `issues`), and [import-strategy.yaml](../../../Visa2026.DataImporter/legacy/visa2014/import-strategy.yaml) `status`. Skim recent import entries for the BO you are about to run.
2. **WORK** — discovery, strategy draft, or import (respect gates below).
3. **RECORD** (required after **every** import run):
   - **Success** — append [learnings.md](./learnings.md) with counts, reconciliation, log path, what worked.
   - **Failure / partial success** — append with exit code, error snippet, root cause (or hypothesis), next fix, log path. Update [migration-status.yaml](../../../docs/VISA2014_MIGRATION/migration-status.yaml) `issues` when the run blocks progress.
   - Also record when a dossier closes, strategy locks, or a mapping fix is verified (without a full import).
4. **PROMOTE** — same issue **2+** times → update Troubleshooting or a scenario here; **3+** → [reference.md](./reference.md).

Do not skip step 1 or 3. Skipping failure entries guarantees the next session repeats the same mistake.

**Import modes that must be logged:** end-to-end chain, single-entity first load, partial reimport, correction CLI, file wave — each attempt counts.

---

## Preflight (every session)

0. **Read** [migration-status.yaml](../../../docs/VISA2014_MIGRATION/migration-status.yaml) (`currentFocus`, open `issues`) and [learnings.md](./learnings.md); check **`import-strategy.yaml`** → `status` (`approved` required before any import **implementation**).
1. Workspace root is **Visa2026** — not VISA2014.
2. **`visa2014-sql-local`** → **`VISA2015`** — **legacy source of truth** (schema, data, lookup values). Read-only.
3. **`visa2026-sql-local`** → Visa2026 DB (target validation only).
4. **`visa2014-readonly-files`** → VISA2014 repo — **supplementary** (BO names, EF hints). Never write. If repo ≠ **`VISA2015`**, trust the database.
5. Prefer checked-in artifacts:
   - **`order.yaml`** — BO dependency topology
   - **`application-type-import-order.yaml`** — living ApplicationType bands + inner sequence
   - **`application-type-profile-lock.yaml`** — source composite → target ApplicationType.Name → ApplicationProfile template
   - **`table-mappings.yaml`** — layer 1 tables
   - **`field-maps/{Entity}.yaml`** — layer 2 columns
   - **`lookup-translations.yaml`** — layer 3 lookup values
   - `discovery/{Entity}.yaml`, `entity-inventory.yaml`, `property-gap-registry.yaml`
   - **`IMPORT_PLAN_AND_STRATEGY.md`**, **`import-strategy.yaml`**
6. First imports: **Visa2026DbDev** — not production Visa2026. Read [import-practices.md](./import-practices.md) before Phase 3+.
7. **One BO at a time** — only one `discoveryStatus: in_progress`.
8. **Dependency order** — never discover or import a BO before its `dependsOn` dossiers are closed.
8b. **Import chain gate** — never start the next inner step or type until the previous wave succeeds (exit 0 + FailedCount 0). See § Import chain gate.
9. **Strategy before code** — do **not** implement `--import-visa2014` until [IMPORT_PLAN_AND_STRATEGY.md](../../../docs/VISA2014_MIGRATION/IMPORT_PLAN_AND_STRATEGY.md) is **`approved`** in `import-strategy.yaml`.
10. **Document before implement** — do **not** POST OData for an entity until dossier + `order.yaml` have **`importConfirmed: true`**.

---

## Decision: which phase?

```
Need local VISA2015?
  → § Restore legacy backup

First time on this backup?
  → § Bootstrap (once) — global table index

Draft or review import plan / waves / cutover?
  → § Phase 0 — Import plan and strategy (before any import code)

Discover next Business Object?
  → § Phase 1 — pick from order.yaml in dependency order

BO documented — export consolidated preview to Excel?
  → § Phase 1c — Excel preview export

BO preview reviewed — ready for human sign-off?
  → § Phase 1b — Import confirmation (importConfirmed)

Binary photos / scans / attachments after scalar BO import?
  → § File and image import (FILE_AND_IMAGE_IMPORT.md)

Strategy approved + BO confirmed — build importer?
  → § Phase 2 — Implementation (shell then per entity)

Legacy lookup values / catalog gaps before Import?
  → § Full Import order (locked) — **lookup resolution** then **lookup preflight**
  → § Phase 2 (lookup) · LOOKUP_RESOLUTION_STRATEGY.md

One entity end-to-end (Person pilot)?
  → § Phase 3 — Pilot OData import (after lookup resolution for that BO’s catalogs)

Full transactional import?
  → § Full Import order (locked) · Phase 4+ · import-practices.md
  → lookup preflight must pass first

Import run / upsert / reconciliation?
  → § Import best practices (import-practices.md)
  → after each wave: mapping verify ([MAPPING_VERIFICATION.md](../../../docs/VISA2014_MIGRATION/MAPPING_VERIFICATION.md))

Need to run import / reimport / catalog step?
  → scripts/visa2014-migration/README.md (reuse existing script or CLI first — § Reuse scripts first)
  → reference.md orchestration table · only create new .ps1 if nothing fits

Partial reimport one BO during migration implementation (local dev)?
  → import-practices.md § Partial reimport · scripts/visa2014-migration/reimport/
  → Application header fix: § Full application domain (not Applications.ps1 alone)
  → Respect application-type-import-order.yaml inner sequence — instance before issued before Visa; re-run downstream if parent changed

End-to-end migration (Demo / staging / prod cutover)?
  → import/OnPrem-Sync.ps1 or import/Run-HeadlessChain.ps1 · order.yaml — § On-prem hosts
  → not reimport/ · IIS slot work: visa2026-windows-iis-deploy

End of session with verified outcome?
  → Append learnings.md (MATURITY.md loop)
```

---

## Phase 0 — Import plan and strategy (before implementation)

**No `--import-visa2014` code and no OData load until strategy is approved.**

| Artifact | Role |
|----------|------|
| [IMPORT_PLAN_AND_STRATEGY.md](../../../docs/VISA2014_MIGRATION/IMPORT_PLAN_AND_STRATEGY.md) | Waves, environments, cutover, open decisions, implementation blueprint |
| [import-strategy.yaml](../../../Visa2026.DataImporter/legacy/visa2014/import-strategy.yaml) | `status: draft` \| `review` \| `approved` |

### Agent workflow

1. Read existing plan and [learnings.md](./learnings.md) for prior strategy notes.
2. Fill **open decisions** table and wave scope as discovery progresses.
3. Keep `import-strategy.yaml` in sync with locked decisions.
4. **May** draft plan updates; **must not** set `status: approved` unless user explicitly approves.
5. When user approves: set `status: approved`, `approvedAt`, `approvedBy`, `implementationBlocked: false`; append learnings entry.

### What strategy covers (vs discovery)

| Discovery (Phase 1) | Strategy (Phase 0) |
|---------------------|-------------------|
| Per-BO table/column/lookup maps | Global waves, environments, cutover |
| `field-maps/{Entity}.yaml` | `--import-visa2014` shell design |
| One entity at a time | When to build code vs when to run pilots |

Discovery can run in parallel while strategy is `draft`. **Implementation** waits for `approved`.

---

## Restore legacy backup (optional)

If **`VISA2015`** already exists on your SQL instance (e.g. `localhost\SQLEXPRESS` in SSMS), skip restore and verify MCP → `SELECT DB_NAME()` = `VISA2015`.

**Docker dev SQL** (alternative): restore from `.bak`:

```powershell
.\scripts\visa2014-migration\setup\Restore-LegacyDatabase.ps1
# or
.\scripts\visa2014-migration\setup\Restore-LegacyDatabase.ps1 -BackupFile D:\backups\visa2015-prod.bak
```

Verify via **`visa2014-sql-local`**: `SELECT DB_NAME()` (see [reference.md](./reference.md)).

---

## Bootstrap (once per restore)

Before any per-BO dossier:

1. Run global table list + row counts via **`visa2014-sql-local`** ([reference.md](./reference.md) § Bootstrap SQL).
2. Write results to **`docs/VISA2014_MIGRATION/schema-snapshot.md`** only.
3. Set `bootstrapOnce[0].status: complete` in **`order.yaml`**.

---

## Phase 1 — Atomic per-BO discovery (dependency order)

**Rules:**

- Complete one dossier (`complete` | `blocked` | `skip`) before the next eligible BO.
- **Same order as import** — person-domain from [`order.yaml`](../../../Visa2026.DataImporter/legacy/visa2014/order.yaml); Application Profile Instances by ApplicationType from [`application-type-import-order.yaml`](../../../Visa2026.DataImporter/legacy/visa2014/application-type-import-order.yaml).
- Do not skip ahead to a convenient BO if its `dependsOn` are not closed.

### 1. Pick next BO

1. Read **`order.yaml`** → `entities`.
2. Select the **first** row where:
   - `discoveryStatus` ∉ `complete`, `blocked`, `skip`
   - every entity in `dependsOn` has `discoveryStatus` ∈ `complete`, `blocked`, `skip`
3. If no row qualifies, either all done or a **blocked** dependency is stopping the chain — read upstream dossiers.
4. Open **`discovery/{Entity}.yaml`** (copy [`_template.yaml`](../../../docs/VISA2014_MIGRATION/discovery/_template.yaml) if missing).
5. Set dossier + **`order.yaml`** row `discoveryStatus: in_progress`.

### 2. Execute checklist (single BO)

| # | Layer | Step | Output |
|---|-------|------|--------|
| 1 | — | Review **Visa2026** BO | `BusinessObjects/{Entity}.cs` |
| 2 | — | **Legacy schema (authoritative)** — tables, columns, PK, FKs, counts | **`visa2014-sql-local`** → **`VISA2015`** |
| 3 | — | **Legacy BO hints (optional)** — class/file; reconcile with step 2 | `visa2014-readonly-files` → dossier `legacy.boClass`, `legacy.boPath` |
| 4 | **1** | **Table mapping** | [`table-mappings.yaml`](../../../docs/VISA2014_MIGRATION/table-mappings.yaml) |
| 5 | **2** | **Column mapping** — each legacy column → target property | [`field-maps/{Entity}.yaml`](../../../Visa2026.DataImporter/legacy/visa2014/field-maps/) |
| 6 | **3** | **Lookup value mapping** — DISTINCT legacy values → target catalog values | [`lookup-translations.yaml`](../../../docs/VISA2014_MIGRATION/lookup-translations.yaml) |
| 7 | — | Property gaps, dedupe, defaults | `propertyGaps`, `deduplication` |
| 8 | — | Sync inventory + gap registry | `entity-inventory.yaml`, `property-gap-registry.yaml` |
| 9 | — | Close dossier + `order.yaml` | checklist flags |

**Do not mark `complete` without layers 1–3** (or documented `skip`/`blocked`).

Use [`field-maps/_template.yaml`](../../../Visa2026.DataImporter/legacy/visa2014/field-maps/_template.yaml).

### 3. Close session

- **`order.yaml`** row must match dossier status.
- **Append [learnings.md](./learnings.md)** — required when dossier reaches `complete`, `blocked`, or `skip` (see [MATURITY.md](./MATURITY.md)).
- **Stop** after one BO unless the user asked for multiple **and** the next BO is dependency-eligible.

### Adding a new BO

1. Decide **`dependsOn`** from Visa2026 FK / collection relationships.
2. **Insert** a new row in `order.yaml` **after** all dependencies, **before** first dependent (maintain topological order).
3. Add `discovery/{Entity}.yaml` and `entity-inventory.yaml` row.

Current seed order: **Person** → **Passport** → person children → **ApplicationProfileInstance** by ApplicationType (see `order.yaml` + `application-type-import-order.yaml`). **Visa** is inside each type slice, not after Passport.

---

## Phase 1b — Import confirmation (document before implement)

**Gate between discovery and import.** A BO with `discoveryStatus: complete` is **not** authorized for import until a human sets **`importConfirmed: true`**.

Canonical detail: [VISA2014_MIGRATION.md § Import confirmation gate](../../../docs/VISA2014_MIGRATION.md).

### When to run

After Phase 1 closes a dossier (`discoveryStatus: complete`) and all mapping YAML is synced.

### Agent rules

- **May:** remind user to review; summarize mapping artifacts; fix YAML from review feedback.
- **Must not:** implement `--import-visa2014` handler for the entity; run OData POST/PATCH; set `importConfirmed: true` unless the user explicitly confirms in this session.

### Human sign-off checklist

Review dossier + `field-maps/{Entity}.yaml` + related `lookup-translations.yaml` rows + **Excel preview workbook**:

- [ ] **Excel preview** reviewed ([EXCEL_PREVIEW_EXPORT.md](../../../docs/VISA2014_MIGRATION/EXCEL_PREVIEW_EXPORT.md))
- [ ] Legacy schema from **`VISA2015`**, not repo guesses
- [ ] Layers 1–3 complete (or documented `skip`/`blocked`)
- [ ] `propertyGaps`, `deduplication`, upsert keys acceptable
- [ ] `dependsOn` entities `importConfirmed: true` or waived

### Record confirmation

Update **both** dossier `importConfirmation` and matching **`order.yaml`** row:

```yaml
importConfirmed: true
importConfirmedAt: 2026-06-20
importConfirmedBy: <reviewer name>
```

Sync `entity-inventory.yaml` `importConfirmed`.

Only then proceed to Phase 2 (implementation), Phase 3 (pilot), or Phase 4+ (batch).

---

## Phase 1c — Excel preview export (see before you import)

**Purpose:** Show **consolidated, import-ready** data in Excel — same transforms as OData load, **no target writes**.

**Canonical spec:** [EXCEL_PREVIEW_EXPORT.md](../../../docs/VISA2014_MIGRATION/EXCEL_PREVIEW_EXPORT.md)

### When to run

After **`discoveryStatus: complete`** and `field-maps/{Entity}.yaml` has column mappings. **Before** **`importConfirmed: true`**.

Does **not** require Blazor or OData. Requires read access to **`VISA2015`**.

### Planned CLI

```powershell
dotnet run --project Visa2026.DataImporter -- `
  --export-visa2014-preview `
  --entity Person `
  --output Visa2026.DataImporter/legacy/visa2014/preview-export/Person-preview.xlsx
```

*(Not implemented until strategy `approved` and shared transform shell exists — see Phase 2.)*

### Workbook (summary)

| Sheet | Content |
|-------|---------|
| `{Entity}` | Target property columns = values after dedupe + transform + lookup translation |
| `_Skipped` | Rows that would not import |
| `_UnmappedLookups` | Legacy lookup values still missing from layer 3 |
| `_DedupeSummary` | Duplicate groups and canonical row |

Output: `legacy/visa2014/preview-export/` — **`.xlsx` gitignored** (PII).

### After export

1. Reviewer opens workbook ([EXCEL_PREVIEW_EXPORT.md § Review checklist](../../../docs/VISA2014_MIGRATION/EXCEL_PREVIEW_EXPORT.md)).
2. Set `field-maps/{Entity}.yaml` → `export.lastExportedAt`, `lastExportPath`.
3. Set dossier checklist `excel_preview_exported: true`.
4. Proceed to Phase **1b** confirmation (or fix mapping and re-export).

**Binary fields:** Photo and file attachments are **not** in Excel cells — stub columns only. Import bytes in a **file follow-up pass** after scalar OData ([FILE_AND_IMAGE_IMPORT.md](../../../docs/VISA2014_MIGRATION/FILE_AND_IMAGE_IMPORT.md)).

**Append [learnings.md](./learnings.md)** if export surfaced mapping gaps or surprise row counts.

---

## File and image import (after scalar BO + id-map)

**Canonical spec:** [FILE_AND_IMAGE_IMPORT.md](../../../docs/VISA2014_MIGRATION/FILE_AND_IMAGE_IMPORT.md)

### When to run

After owning BO scalar import reconciled and `id-map/` populated. **Person.Photo** immediately after Person pilot; `PassportCopy` / scans in **attachments** wave last.

### Rules

- Excel preview never embeds bytes — `_hasPhoto`, `_photoByteLength`, `_photoSha256` stubs only.
- CLI: `--import-visa2014-files --inprocess` (required). Writes via headless ObjectSpace — not OData PATCH/POST.
- Planned: `FamilyProofDocument` → `PersonDocument` / `PersonFamilyRelationDocument` on same headless path.
- Idempotency via hash + byte length; quarantine corrupt/oversize files.
- Production one-time Photo replace (active employees and family members) is a separate approved run. Daily catch-up stays fill-missing-only. Procedure: [user-prompts.md](./user-prompts.md) **One-time photo sync on .26**.
- Resolve `openDecisions.file-blob-strategy` before prod cutover.

---

## Phase 2 — Implementation (after strategy approved + per-BO confirmed)

**Gates:**

1. **`import-strategy.yaml`** → `status: approved`
2. Entity **`importConfirmed: true`**
3. Read [IMPORT_PLAN_AND_STRATEGY.md § 5](../../../docs/VISA2014_MIGRATION/IMPORT_PLAN_AND_STRATEGY.md) for shell vs per-entity checklist

### 2a. Shell (once, after strategy approved)

Build shared `--import-visa2014` infrastructure only — no entity POST until that entity is confirmed:

- CLI wiring on `Visa2026.DataImporter`
- **`--export-visa2014-preview`** + **`--import-visa2014`** sharing one transform pipeline
- Read `order.yaml`, field-maps, lookup-translations
- Pipeline stub: extract → dedupe → transform → upsert → reconcile
- `--dry-run`, `--verbose`, `--entity`

Append learnings when shell builds and dry-run succeeds.

### 2b. Per entity (after `importConfirmed`)

- Entity extract + transforms from `field-maps/{Entity}.yaml`
- Pilot on dev → Phase 3

---

## Three-layer mapping (tables, columns, lookup values)

**Never assume** VISA2014 table/column/lookup strings match Visa2026. Map explicitly:

| Layer | File | Discover |
|-------|------|----------|
| 1 Tables | `table-mappings.yaml` | Legacy `dbo.*` + BO → `target.odataEntity` |
| 2 Columns | `field-maps/{Entity}.yaml` | `fields[].source` (column) → `fields[].target` (property) |
| 3 Lookup values | `lookup-translations.yaml` | `catalogs[].values`: `{ legacy: "X", target: "Y" }` same meaning |

### Layer 3 workflow (per lookup field)

1. Field map sets `transform: lookup` + `lookupCatalog: Department` (etc.).
2. Sample **every distinct legacy value** ([reference.md](./reference.md) § Lookup sampling).
3. Add row to `lookup-translations.yaml` under that `targetCatalog`:
   - `legacy` — exact value stored in VISA2014 (string, code, or resolved label from FK)
   - `target` — existing Visa2026 catalog `Name` or `Code`
4. Set `unmappedPolicy` for stragglers (`block_row` recommended for required lookups).

**Import transform path:** read legacy column → translate via `values[]` → resolve Visa2026 lookup OData reference by `targetMatchProperty`.

---

## Data quality — gaps, defaults, mismatches, dedupe

Canonical detail: [VISA2014_MIGRATION.md](../../../docs/VISA2014_MIGRATION.md) § Data quality.

### Bidirectional gaps (per BO)

| Direction | Record in | Action |
|-----------|-----------|--------|
| Legacy column, no Visa2026 property | `propertyGaps.legacyOnly` | Usually `disposition: drop` + note |
| Visa2026 property, no legacy column | `propertyGaps.targetOnly` | Set `default` + `missingBehavior: use_default` |
| Both exist, different shape | `propertyGaps.mismatches` or `fields[].transform` | Document transform; do not guess at import |

Update **`property-gap-registry.yaml`** when the dossier closes (counts + `deduplicationEnabled`).

### Missing values on import

Per field or target-only gap:

- `use_default` — apply `defaultValue` / `default` kind
- `allow_null` — when validation allows
- `skip_row` — legacy row not imported (log count). **Requires** an **`approved`** entry in [import-exclusions.yaml](../../../docs/VISA2014_MIGRATION/import-exclusions.yaml) (why, how many, who approved). Unapproved skips are bugs; `FailedCount > 0` is never an exclusion.
- `block_import` / `block_entity` — stop until mapping fixed

Never invent ministry/legal catalog values — use `lookup-translations.yaml` or block.

### Duplicate consolidation (legacy)

Before OData POST for an entity:

1. Group legacy rows by `deduplication.keys` (business identity).
2. Pick **one canonical row** per group (`canonicalRule`).
3. Optionally **merge** non-null values from duplicates into canonical (`mergeBeforeImport: coalesce_non_null`).
4. Import **one** OData record per group; map **all** legacy IDs in the group to the same new ID in `id-map/`.

Run duplicate probe SQL during discovery; record `duplicateGroups` in dossier `mapping`.

---

## Phase 2 (lookup) — Lookup resolution (layer 3)

**Name:** **lookup resolution** — audit → translate → seed (not “import lookups”).

Part of each BO dossier (step 6); **required for all catalogs** before a full Import (see § Full Import order):

1. For each `lookupCatalog` in field-maps, ensure `lookup-translations.yaml` (and company overlay) has a `catalogs[]` entry.
2. Every distinct legacy value used in live data has a `values[]` row **or** documented `unmappedPolicy` / `identityPassThrough`.
3. Target values exist in Visa2026 — global [`LookupCatalogs/`](../../../Visa2026.Module/DatabaseUpdate/LookupCatalogs/) and/or tenant JSON ([`LOOKUP_SEEDING.md`](../../../docs/LOOKUP_SEEDING.md), [`visa2026-lookup-data`](../visa2026-lookup-data/SKILL.md)). Add missing rows via seed path, then map.
4. **ApplicationType** targets use catalog `Name` keys (`App_Inv`, not display title).
5. Run **lookup preflight** (`Preflight-LookupAudit.ps1`) — exit 0 before full Import.

Canonical strategy: [LOOKUP_RESOLUTION_STRATEGY.md](../../../docs/VISA2014_MIGRATION/LOOKUP_RESOLUTION_STRATEGY.md) · comparisons: [lookup-comparisons/](../../../docs/VISA2014_MIGRATION/lookup-comparisons/).

Do not import lookup FKs by matching strings between databases. Do not POST new global lookup rows during transactional import.

---

## Import best practices (Phase 3+)

**Full guide:** [import-practices.md](./import-practices.md) — aligns with [visa2026-dataimporter](../visa2026-dataimporter/SKILL.md) and [IMPORTING.md](../../../Visa2026.DataImporter/IMPORTING.md).

### Before any POST

0. **`import-strategy.yaml`** → `status: approved`.
1. **`importConfirmed: true`** on dossier + `order.yaml` for this entity (Phase 1b).
2. Target = **Visa2026DbDev** (or disposable DB) on first runs.
3. **Lookup resolution complete** for catalogs used by this batch (§ Full Import order) — then **lookup preflight** exit 0 for full chains.
4. **Blazor.Server / Module updaters** — lookups + org singletons seeded ([LOOKUP_SEEDING.md](../../../docs/LOOKUP_SEEDING.md)).
5. **Server ready** — wait for `https://localhost:5001` (DataImporter pattern) when using OData.
6. **Prerequisite lookups** verified via OData GET / SQL — abort if critical catalogs empty.
7. **BO exposed** in `WebApiServiceExtensions.cs` (OData path).
8. **Layer 3 complete** for all `lookupCatalog` fields in the batch.
9. **Application** imports: ApplicationType visibility preflight ([visa2026-dataimporter](../visa2026-dataimporter/SKILL.md)) — do not skip on prod migration without sign-off.

### ETL pipeline (every entity)

```text
SQL extract → dedupe → transform (columns + lookup values) → resolve id-map FKs → upsert OData → reconcile
```

- **Dedupe** legacy rows before POST ([import-practices.md](./import-practices.md) § ETL).
- **Translate lookups** via `lookup-translations.yaml` **before** OData `$filter` on target catalog.
- **Upsert** on natural keys (`PassportNumber`, …) — GET → PATCH or POST; update `id-map/`.
- **Cache** lookup OData resolves per run (`BaseImporter` pattern).
- **Log** success / failed / skipped / dedupeMerged — no silent `skip_row`.

### Pilot pattern (required before full run)

1. One BO (`Person`) on dev DB.
2. `--verbose` (or equivalent) on first run.
3. **Reconcile** counts + spot-check via id-map ([import-practices.md](./import-practices.md) § Reconciliation).
4. **Append [learnings.md](./learnings.md)** — required.
5. Only then next entity in `order.yaml` — and only if this wave **succeeded** (§ Import chain gate).

### Do not

Direct SQL into Visa2026 · raw legacy strings on target lookups · import children before parent id-map · **import Visa after Passport / before instance** · **start the next inner step after a failed / incomplete parent wave** · omit parent item BOs from a chain · parallel cross-entity POST · invent catalog rows · first run on production · **implement import before strategy `approved`** · **POST OData before `importConfirmed: true`** · **skip learnings append after verified work**.

---

## Phase 3 — Pilot (Person)

Requires **`import-strategy.yaml`** `approved`, **Person** `discoveryStatus: complete`, **`importConfirmed: true`**. Follow [import-practices.md](./import-practices.md).

1. Pre-flight § Before any POST (dev DB, Blazor up, lookups verified).
2. **`field-maps/Person.yaml`** — dedupe + upsert keys defined.
3. **Person** in `WebApiServiceExtensions.cs`.
4. Import with **verbose** logging; upsert on `PassportNumber`.
5. **Reconcile** — legacy distinct passports vs OData count; spot-check 5 records.
6. Set `importStatus: pilot`; **append [learnings.md](./learnings.md)** (required — success or failure).

---

## Phase 4+ — Full import

Follow [import-practices.md](./import-practices.md) for every batch.

1. Entity row: `discoveryStatus: complete` | `skip` | `blocked` **and** **`importConfirmed: true`** (or parent skip waiver).
2. Import person-domain in `entities[]` order (**skip Visa**). Then ApplicationType slices per `application-type-import-order.yaml` — one inner step at a time until reconciled.
3. Per batch: dedupe → transform → upsert → **reconcile before next entity**.
4. Log summary: success / failed / skipped / dedupeMerged.
5. **`id-map/`** updated continuously; attachments **last**.
6. Prod cutover only after staging UAT + DB rollback plan ([import-practices.md](./import-practices.md) § Safety).
7. **After each entity batch** (and after each failed attempt): append [learnings.md](./learnings.md) per [MATURITY.md](./MATURITY.md) — do not wait until the full chain finishes.

---

## Troubleshooting (short)

| Symptom | Likely fix |
|---------|------------|
| Started import code without plan | Complete [IMPORT_PLAN_AND_STRATEGY.md](../../../docs/VISA2014_MIGRATION/IMPORT_PLAN_AND_STRATEGY.md); get `import-strategy.yaml` `approved` |
| Repeated mistake across sessions | Read **learnings.md** first; append after **every** import attempt, including failures ([MATURITY.md](./MATURITY.md)) |
| New `.ps1` for every import task | Search [scripts/visa2014-migration/README.md](../../../scripts/visa2014-migration/README.md); use CLI or `-StartAt` / `-MaxRows` on existing scripts first |
| Import run without user sign-off | Set **`importConfirmed: true`** only after human review (Phase 1b) |
| Agent wrote importer before mapping done | Complete Phase 1 + confirmation gate first |
| Wrong BO discovered first | Use **`order.yaml`** pick algorithm — do not choose by convenience |
| Application before Person | Invalid — `dependsOn` not satisfied |
| Visa after Passport / before instance | Forbidden — Visa needs IssuingApplicationProfileInstance; wipe local PG Visa and reimport per type |
| Next type before current inner sequence finishes | Forbidden — full slice per type, then next type |
| `--visa-remainder` on `--application-type` | Forbidden — remainder is postAllTypeSlices only; type Visa has no remainder flag |
| PIA document ≠ linked (passport/visa/WP) | Must match PIA snapshot, not today; pin roster + `--correct-visa2014-application-person-document-links`. Gap OK only until source Oid is in id-map |
| Invitation before Progress on a type | Forbidden — inner order is header → roster → progress → issued → visa |
| Next BO after failed parent wave | Forbidden — § Import chain gate; halt, fix, resume at failed entity |
| Invitation Visa roster required | Forbidden — invitation-producing types must not require Visa on roster create |
| ApplicationItem without WorkPermitItem / InvitationItem | Forbidden — omitted parent item BOs; fix orchestrator step list |
| `--inprocess` host fails: ValueManager.ValueManagerType | Fresh Debug DB after DROP DATABASE: template seed ran before `UseXaf()`. Skip seed for headless (`VISA2026_HEADLESS_IMPORT`); do not start a second Person wave |
| Invitation posted with null instance FK | Type-slice skip: do not create when Application is not in current `ApplicationProfileInstance.json` (other types wait) |
| WorkPermit posted with null instance FK | Type-slice skip: same as Invitation — do not create when Application is not in current instance id-map |
| Visa posted with null issuing instance | Type-slice skip: do not create when IssuingApplicationProfileInstance is not in current instance id-map (remainder after all types) |
| Two BOs `in_progress` | Finish or reset one |
| Blocked dependency | Fix upstream dossier or document waiver before downstream |
| OData 400 | BO missing from `WebApiServiceExtensions.cs` |
| Duplicate persons in Visa2026 after import | Enable `deduplication`; verify probe SQL; upsert keys |
| Required field null on POST | Add `targetOnly` default or `missingBehavior: skip_row` |
| Legacy data lost silently | Check `propertyGaps.legacyOnly` — use `archive_in_notes` if needed |
| Adult FM Education is Tehniki howpsuzlyk we zähmeti goramak | Forced triple Orta / Orta mekdep / Orta bilim — run `--correct-visa2014-family-member-education` |
| Unmapped legacy lookup value | Add to `catalogs[].values` or set `unmappedPolicy` |
| Import duplicates on re-run | Upsert on natural keys; maintain id-map |
| Silent missing rows | Check import summary counters; enforce `skip_row` logging |
| Prod import first try | Use Visa2026DbDev pilot + import-practices.md |
| Application cleanup deleted 0 rows | `ImportedApplications.sql` must match `GCRecord = 0` (not `NULL` only) — see [import-practices § Full application domain](./import-practices.md) |
| Reimport skipped all rows (“already imported”) | Stale downstream id-maps / orphan WorkPermit or Invitation rows after Application wipe — purge BO tables + id-maps before re-import |
| Direct-migration apps have ministry progress | `reimport/ApplicationProgress.ps1` only — do **not** run `--correct-application-progress-ministry-legs` after that fix |
| Progress **Ministrlik** empty (status missing `- Energetika`) | `patch/Application-ApprovalLegSnapshots.ps1` — backfills snapshots only; **not** `ApplicationProgress-MinistryLegs.ps1` (that deletes/regens progress) |
| `Applications.ps1` only — items/progress empty | Re-run the **current ApplicationType** inner sequence (roster → progress → issued → visa) — [import-practices](./import-practices.md) |

Longer fixes → [learnings.md](./learnings.md) · [import-practices.md](./import-practices.md).
