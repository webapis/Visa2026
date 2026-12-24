# AGENTS.md — Visa2026

Guidance for AI coding assistants (Cursor, Claude Code, Copilot, etc.) working in this repository.

## Stack

- **.NET** 8 (`net8.0`)
- **DevExpress / XAF** 25.2.6 (ExpressApp **EF Core**, **Blazor** UI, Security, Reports V2, Validation, Office, Audit Trail, Web API + OData, EasyTest adapter for E2E)
- **Database:** PostgreSQL only (EF Core + Npgsql). Legacy VISA2015 SQL Server is the import source only — not a Visa2026 app DB.
- **PDF:** Spire.PDF (form filling / document workflows)
- **Tests:** xUnit; **Playwright** E2E (EasyTest Blazor adapter **deprecated**); MSBuild config name `EasyTest` remains for host/test project

## Solution layout (`Visa2026.slnx`)

| Project | Role |
|---------|------|
| **Visa2026.Module** | **Primary place for domain logic:** EF `DbContext`, business objects (`BusinessObjects/`), XAF controllers (`Controllers/`), module wiring (`Module.cs`), database update / seeding (`DatabaseUpdate/`), PDF form mapping (`PdfFormMapping*`, `Services/PdfMappingHelper.cs`). Prefer extending patterns here instead of duplicating logic in the web host. |
| **Visa2026.Blazor.Server** | Blazor **application host**: XAF Blazor startup, `Model.xafml` (copy to output), Web API / Swagger as configured. Keep thin; heavy rules belong in the Module. |
| **Visa2026.DataImporter** | Separate tool for data import / maintenance (used with Docker **tools** profile where applicable). |
| **Visa2026.E2E.Tests** | End-to-end tests (**Playwright** canonical; EasyTest legacy until migrated), references the Module. |

## Conventions

- **Match existing code** in `Visa2026.Module` (naming, `ObjectSpace` usage, controllers, validation, EF mappings). When unsure, search for a similar feature and mirror it.
- **XAF model:** `Visa2026.Module` uses embedded `Model.DesignedDiffs.xafml`; the Blazor Server project ships `Model.xafml` to output. Respect how model differences are already organized.
- **PDF / forms:** Business object `PdfFormMapping`, updater `DatabaseUpdate/PdfFormMappingUpdater.cs`, helpers and controllers under `Visa2026.Module` (`PdfFormMappingController`, cache controller, `PdfMappingHelper`). Form templates and assets live under **`Visa2026.Module/Resources/`** (including `FormTemplates/`). Do not invent new mapping storage without following this pipeline.
- **Database updates:** Logic under `Visa2026.Module/DatabaseUpdate/`. Be careful with `ModuleUpdater` / schema compatibility; see `docs/ENVIRONMENTS.md` for **`FORCE_XAF_DB_UPDATE`** when updaters must run once on an “already current” database.
- **Configurations:** Solution uses **Debug**, **Release**, and **EasyTest** (E2E / importer mapping as in `.slnx`).
- **Detail forms — required vs optional:** See **`docs/OPTIONAL_DETAIL_FIELDS.md`** (design principle). User-facing required fields vs gear-hidden fields; save rules may still require logic-filled values (`OnCreated`, defaults, sync). **`ApplicationItem`** uses `ApplicationType.Show*` + gear for registration/travel; other types use gear only where marked `[SupportsOptionalDetailFields]`.

## Local build and test (from repo root)

After a code change, an agent that needs a compile or test check builds into its **own artifacts directory**. Repository `bin/` and `obj/` stay with Visual Studio (F5) and the developer’s build. Two builds writing those folders lock the same DLLs (`MSB3021` / `MSB3027`) and break each other — often looking like a **hung** build (long copy retries + wedged `VBCSCompiler`).

**Preferred wrappers** (fail-fast locks, no shared Roslyn server, stop orphans first):

```powershell
.\scripts\local\Stop-HungBuilds.ps1
.\scripts\local\Build-Isolated.ps1 -SessionId <session>              # default: Blazor.Server → artifacts
.\scripts\local\Build-Isolated.ps1 -BlazorOnly -SessionId <session>  # Razor/CSS only; no Module rebuild
.\scripts\local\Build-Isolated.ps1 -Project Visa2026.slnx -SessionId <session>
```

`Directory.Build.props` applies isolated settings when `--artifacts-path` is set or `-p:VISA2026_ISOLATED_BUILD=1` (analyzers off, `UseSharedCompilation=false`, short copy retries). Global copy retries are also capped (3×400ms) so F5/agent lock fights fail visibly instead of sitting for minutes.

On the first build in a conversation, create one folder and **reuse that exact path** for every later build and test in the same conversation. Put it outside the repo so agent output does not fill the working copy:

```powershell
$artifacts = Join-Path $env:LOCALAPPDATA "Visa2026\agent-builds\<session>"
if (-not $artifacts.EndsWith('\')) { $artifacts += '\' }
New-Item -ItemType Directory -Force -Path $artifacts | Out-Null

dotnet build Visa2026.slnx -c Debug --artifacts-path $artifacts -p:VISA2026_ISOLATED_BUILD=1
dotnet build Visa2026.slnx -c EasyTest --artifacts-path $artifacts -p:VISA2026_ISOLATED_BUILD=1
dotnet test Visa2026.E2E.Tests/Visa2026.E2E.Tests.csproj -c EasyTest --artifacts-path $artifacts
```

`<session>` is a short id chosen once for this conversation (for example 8 hex characters). The trailing `\` is required on the .NET 8 SDK in this repo (`8.0.100`); without it, MSBuild concatenates the path onto `bin` and `obj`.

- Pass `--artifacts-path` on `dotnet build` and `dotnet test`. The same flag applies to a single project (`Visa2026.Module`, `Visa2026.Blazor.Server`, `Visa2026.DataImporter`, `Visa2026.Module.Tests`).
- Leave project `OutputPath` unchanged. F5, IIS publish, and import scripts keep using repository `bin/` and `obj/`.
- When the task is to **run** the assembly just built (DataImporter, a unit-test host), start the exe under that artifacts path: `<artifacts>\bin\<Project>\<configuration>\net8.0\`. The configuration folder is lowercase (`debug`, `easytest`).
- Skip the build when the change cannot affect compilation (docs, comments, prompts only).
- Do **not** run E2E, Playwright, or a live browser login/click journey after every code change. Those runs are time consuming. Use them only when the user asks for E2E, UserManual media, or CI triage. See `.cursor/rules/visa2026-no-e2e-every-change.mdc`.
- If a build sits after restore with **no further output** and high CPU: run **`Stop-HungBuilds.ps1`**, then **`Build-Isolated.ps1`**. Do not start a second full Module compile into repo `bin/` while F5 is running.
- Optional hygiene: **`Clean-BuildArtifacts.ps1`** (trim bloated `eXpressAppFramework.log`; `-Full` clears `bin`/`obj`).
- The artifacts folder is disposable. A later cleanup of `%LOCALAPPDATA%\Visa2026\agent-builds` is safe. During a session, leave other sessions’ folders alone.

## Git: “commit” with verification first

If you want the assistant to **build and test before creating a commit** (and **not** commit when checks fail), say so explicitly, for example: **“commit after verify”** or **“commit if the build passes”**.

That workflow is encoded as the Agent **Skill** **`.cursor/skills/commit-after-verify/SKILL.md`**. In **Agent** mode, the model can follow it when your message matches that intent (the skill description includes *commit*, *git commit*, etc.).

For a **standing** reminder in every chat, you can add a one-line **Cursor user rule** (global) or a short **always-on project rule** in `.cursor/rules/`—but the **Skill** stays the right place for the **step-by-step** procedure so `AGENTS.md` does not grow into a script.

## Docker and environments

Authoritative split (prod vs dev on one host, env files, compose project names, SQL volumes): **`docs/ENVIRONMENTS.md`**.

Typical local dev database stack:

```powershell
docker compose -p visa2026-dev --env-file .env.dev -f docker-compose.dev.yml up -d
```

Optional hot reload inside Docker: **`docker-compose.watch.yml`** and **`scripts/local/Start-ComposeWatch.ps1`** (see `docs/ENVIRONMENTS.md` for constraints).

## Secrets and tooling

- **Never commit** real passwords, license keys, or production connection strings. Use `.env.dev` / `.env.prod` (from `*.example` files) for Docker; keep Cursor MCP credentials in **OS user environment** or Cursor settings, not in tracked JSON when avoidable.
- **`.cursorignore`** excludes `bin/`, `obj/`, build artifacts, and local `.env` files from indexing; see that file for details.
- **Cursor MCP (optional):** `.cursor/mcp.json` may define **`dxdocs`** (DevExpress documentation), **`docker-docs`** (official Docker docs at [mcp-docs.docker.com](https://mcp-docs.docker.com/mcp); no local Docker required), **`visa2026-sql-local`** (read-only SQL via `npx`), and **`github`** (official [`ghcr.io/github/github-mcp-server`](https://github.com/github/github-mcp-server) via Docker — **Docker Desktop / Engine must be running** when you use it). Set a Windows **user** environment variable **`GITHUB_PERSONAL_ACCESS_TOKEN`** to a [fine-grained or classic PAT](https://github.com/settings/personal-access-tokens) with the scopes you are comfortable granting (e.g. **Contents** / **Metadata** for private repos, **Actions** read for workflow runs, **Issues** / **Pull requests** as needed). Do not commit the token. `GITHUB_TOOLSETS` in config enables **repos, issues, pull_requests, actions**; trim in `.cursor/mcp.json` if you want fewer surfaces. The SQL MCP **`DATABASE_NAME`** must match the database that actually exists on the SQL instance you point at (dev vs prod compose uses different `DB_NAME` defaults). Adjust MCP env when switching stacks. Use the terminal (or Cursor-approved shell) and **`docs/ENVIRONMENTS.md`** for **`docker compose`** workflows.

## What not to do

- Do not move core business rules only into `Visa2026.Blazor.Server` if the rest of the app keeps them in the Module.
- Do not widen scope of changes beyond the task (avoid drive-by refactors unrelated to the request).
- Do not strip or ignore existing comments and established patterns without a clear reason.

## Agent skills (project plan)

- **One `SKILL.md` ≈ one recurring task** (single workflow family). New recurring work → new `.cursor/skills/<name>/` folder, not a mega-skill.
- **Capture first in docs** (e.g. **`docs/DEPLOYMENT_LIFECYCLE_EXPERIENCE.md`**) for narrative; **promote** to a skill after repeat or when high-risk (funnel spelled out in that doc).
- **AI may draft** skill changes; **developer reviews** before commit—especially prod, secrets, and destructive `docker compose` / volume operations.
- **On-prem deploy skills** (Ubuntu + legacy Windows) use **`learnings.md`** (append-only) and [on-prem-deploy/MATURITY.md](.cursor/skills/on-prem-deploy/MATURITY.md) so repeated try/test/fix on hosts makes the next run faster (promote to **SKILL.md** scenarios after 2+ hits).
- **Structure:** keep `SKILL.md` short (triggers, steps, links); use **`reference.md`** in the same folder for long command blocks. Prefer **linking** between skills (e.g. lifecycle → `ci-failed-triage`) over duplicating procedures.

## Further docs

- **`docs/ENVIRONMENTS.md`** — compose files, ports, volumes, `FORCE_XAF_DB_UPDATE`, watch stack.
- **`docs/BLAZOR_SERVER_LOGGING.md`** — Blazor host runtime logging: levels, `LogError`, what is/is not emitted, Docker grep patterns.
- **`docs/RUNTIME_ERROR_TRACKING_PLAN.md`** — central `ApplicationRuntimeLog` table, `ILoggerProvider`, SignalR real-time hook (planned).
- **`.cursor/skills/visa2026-runtime-error-tracking/SKILL.md`** (+ **`reference.md`**, **`agent-fix-loop.md`**, **`user-prompts.md`**, **`environments.md`**, **`learnings.md`**) — **developer-only**: `ApplicationRuntimeLog` SQL, pull-remote inbox, Cursor hooks, autonomous Agent triage/fix loop (local F5 auto-fix; IIS slots suggest-only unless opted in); not officers, `UserFeedback`, or Audit Trail.
- **`docs/USAGE_LICENSE_LOGIN_BANNER.md`** — login-page **Visa2026 usage / trial license** banner (`UsageLicense` in appsettings); not DevExpress licensing.
- **`docs/CALIK_SPLASH_SCREEN.md`** — **Çalık** startup splash (`CalikSplashScreen`), header logo, `CalikLogo` assets, and progress bar; host-only (`_Host.cshtml` + `site.css`).
- **`docs/ON_PREM_LINUX_SERVER.md`** — company **Ubuntu** on-prem deploy (Docker Engine + `scripts/linux/`, `/opt/visa2026`); **recommended** LAN path.
- **`docs/ON_PREM_WINDOWS_IIS.md`** — **optional** Windows Server **IIS** deploy (no Docker); `scripts/windows-iis/Publish-Visa2026ForIis.ps1`.
- **`docs/legacy/ON_PREM_WINDOWS_SERVER.md`** — **legacy** Windows Server + WSL (`scripts/legacy/on-prem-windows/`); deprecated for new deploys.
- **`docs/COMMA_SEPARATED_MULTI_SELECT.md`** — border-zone and work-permitted catalog multi-select editor (`ApplicationItem`, `WorkPermitItem`).
- **`docs/DATE_EDITING.md`** — officer date UI: `dd.MM.yyyy` mask/display, advancing caret (`DateTimeMaskAdvancingController`, `OfficerDateEdit`).
- **`docs/OPTIONAL_DETAIL_FIELDS.md`** — optional detail-field gear toggle (`IOptionalDetailFields`, `EmployeeSalary`, `Education`, `EmployeePositionHistory`).
- **`docs/PERSON_INCOMPLETE_DATA.md`** — officer soft **Incomplete** flag on `Person` (checkboxes + notes, Mark incomplete / Mark complete); Report Dashboard **Incomplete persons** category (orthogonal to automatic State notifications completeness).
- **`docs/PERSON_DETAIL_NESTED_COLLECTION_TABS.md`** — Person typed DetailView: editable vs issued nested collection tabs (`PersonRecordTabs` / `IssuedDocumentsTabs`, read-only nested ListViews, new-person hint). Cursor rule: `.cursor/rules/visa2026-person-detail-tabs.mdc`.
- **`docs/DEPLOYMENT_LIFECYCLE_EXPERIENCE.md`** — deploy/DB incident log + **plan** (doc → skill funnel, one-skill-one-task, AI-assisted updates).
- **`.cursor/skills/visa2026-lifecycle-docker/SKILL.md`** — optional Agent **Skill**: IDE → Docker → logs/DB triage, MCP hooks (SQL reader, dxdocs, docker-docs, GitHub).
- **`docs/ON_PREM_PREREQUISITES.md`** — on-prem **hardware/software** (Ubuntu recommended; Windows+WSL legacy).
- **`.cursor/skills/setup-docker-engine/SKILL.md`** — optional Agent **Skill**: **Docker Engine on Ubuntu** + Visa2026 **compose** (`/opt/visa2026`, `scripts/linux/`). Runbook: **`docs/ON_PREM_LINUX_SERVER.md`**. Not droplet (`visa2026-droplet-prod-deploy`) or `scripts/local`.
- **`.cursor/skills/legacy-on-prem-windows-setup/SKILL.md`** — **legacy** Windows Server + WSL bootstrap only (`scripts/legacy/on-prem-windows/`).
- **`.cursor/skills/setup-openssh-server/SKILL.md`** — optional Agent **Skill**: **OpenSSH** on company **Ubuntu** on-prem (`scripts/linux/ensure-openssh-server.sh`, pubkey/`ssh-copy-id`). Legacy Windows: `scripts/legacy/on-prem-windows/` Win32 OpenSSH scripts.
- **`.cursor/skills/visa2026-windows-iis-deploy/SKILL.md`** (+ **`user-prompts.md`**, **`reference.md`**, **`learnings.md`**) — optional Agent **Skill**: **Windows Server IIS** three-slot deploy/update (no Docker); `scripts/windows-iis/`, SQL Express, `.bak` restore; runbook **`docs/ON_PREM_WINDOWS_IIS.md`**. Not Ubuntu compose or droplet.
- **`.cursor/skills/visa2026-postgresql/SKILL.md`** (+ **`reference.md`**, **`prompts.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **PostgreSQL** download/install/config on Windows Server for all IIS slots (`visa2026_demo` / `_staging` / `_prod`, `EFCORE_PROVIDER=Postgres`); binaries zip preferred under SSH; script `Install-PostgreSqlForVisa2026.ps1`. Not IIS publish (**visa2026-windows-iis-deploy**) or import.
- **[`docs/VISA2014_MIGRATION.md`](docs/VISA2014_MIGRATION.md)** — **VISA2014 → Visa2026** prod data migration plan (MCP air gap, mapping YAML, OData import).
- **`.cursor/skills/visa2014-to-visa2026-import/SKILL.md`** (+ **`MATURITY.md`**, **`reference.md`**, **`import-practices.md`**, **`user-prompts.md`**, append-only **`learnings.md`**) — **sole** Agent **Skill** for data migration: lookup resolution → preflight → Import (`--import-visa2014`); Calik **source always** legacy **`10.100.128.15` / `VISA2015`** (never Demo/Prod Visa2026 DBs); targets Demo/Prod on `.25` (`OnPrem-Sync.ps1` Import-only); Excel preview; `importConfirmed`; OData / in-process. **No delta Sync** (`--sync-visa2014` removed). Runbook **`docs/VISA2014_MIGRATION/ON_PREM_IIS_MIGRATION_RUNBOOK.md`**. IIS publish remains **visa2026-windows-iis-deploy**.
- **On-prem skill maturity** — **setup-docker-engine**, **setup-openssh-server**, **legacy-on-prem-windows-setup**, **visa2026-windows-iis-deploy**, and **visa2026-postgresql** **accumulate experience** in each folder’s **`learnings.md`**. Migration experience: **visa2014-to-visa2026-import/learnings.md**. Shared on-prem deploy loop: **`.cursor/skills/on-prem-deploy/MATURITY.md`**.
- **`scripts/README.md`** — which scripts are for local workstation vs server/droplet.
- **`.cursor/rules/*.mdc`** — Cursor-only rules (always-on core + file-scoped Module / Blazor host). Same intent as this file, kept short for the agent. **No Domain Components:** `.cursor/rules/visa2026-no-domain-components.mdc`.
- **`.cursor/skills/ci-failed-triage/SKILL.md`** — optional Agent **Skill** for triaging failed **GitHub Actions** (invoke when CI fails or `@` the skill if your Cursor UI supports it).
- **`.cursor/skills/commit-after-verify/SKILL.md`** — optional Agent **Skill**: run **build + tests** before **`git commit`**; skip commit on failure (see **Git: “commit” with verification first** above).
- **`.cursor/skills/visa2026-resminamalar/SKILL.md`** (+ **`prompts.md`**, **`reference.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **Resminamalar** report package dialog (catalog, preview, ZIP); **read learnings before / append after verified fixes**; scenarios promote from experience. Canonical **`docs/APPLICATION_REPORT_PACKAGE.md`**. Edit template / Office Sync: **visa2026-template-edit**.
- **`.cursor/skills/visa2026-template-edit/SKILL.md`** (+ **`prompts.md`**, **`reference.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — **sole** Agent **Skill** for **Edit template**: local sandbox, `visa2026edit` opener, Word/Excel Home **Sync**, **Install on this PC**. Canonical **`docs/TEMPLATE_STAGING_EDIT.md`**. Not catalog/ZIP (**visa2026-resminamalar**) or merge tokens (**visa2026-user-report-templates**).
- **`.cursor/skills/visa2026-preview-slot/SKILL.md`** (+ **`reference.md`**, **`prompts.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: global **`#visa-preview-slot`** shell (Resminamalar, Document copies, Progress letters, file preview); catalog card UX, exclusive preview mode, resize/theme/occupants — not ZIP/readiness domain logic. Canonical **`docs/PREVIEW_SLOT.md`**.
- **`.cursor/skills/visa2026-user-report-templates/SKILL.md`** (+ **`reference*.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: user report template **seeds** under **`Resources/Templates/`** (Word/Excel embed, maps, Extract/Validate, merge families); not dialog UX (see **resminamalar**).
- **`.cursor/skills/visa2026-word-reports/SKILL.md`** (+ **`reference.md`**, **`review-status.md`**) — **deprecated** for new work (code-backed `IWordReportDefinition` removed); historical **`docs/WORD_REPORT_GENERATION_IDEA.md`** / XtraReports notes only.
- **`docs/REPORT_DASHBOARD.md`** — officer Report Dashboard home (charts, Excel, ListView); supersedes removed State Dashboard UI.
- **`docs/EMPLOYEE_SEARCH.md`** — **Find employees** left-nav search: employees only, AND across filters, OR inside one multi-select, 200-row cap, why-matched panel, dossier handoff.
- **`.cursor/skills/visa2026-report-dashboard/SKILL.md`** (+ **`reference.md`**, **`IMPLEMENTATION_PLAN.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **Report Dashboard** prototyping and evolution: add categories/sub-reports, wire mock → SQL view → real `ReportDashboardQueryService`, **Preview ↔ `vw_rd_*` ↔ XAF ListView parity** (one view + ListView per subreport; Excel same population), status CSS classes. Invitation **Open in Excel** is a company workbook on `ReportDashboardExcelTemplate` (not `UserReportTemplate`); see **`docs/REPORT_DASHBOARD.md`** § Excel templates. Canonical **`docs/REPORT_DASHBOARD.md`**.
- **`.cursor/skills/visa2026-analytics-ai-chat/SKILL.md`** (+ **`reference.md`**, **`IMPLEMENTATION_PLAN.md`**, **`prompts.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: officer **AI analytics chat** on Report Dashboard (allow-listed aggregate tools, `None` / Azure providers, panel UX, audit turns). Not `vw_rd_*` promotion (**visa2026-report-dashboard**) or Template Convert AI. Canonical **`docs/ANALYTICS_AI_CHAT.md`** (planned with slices).
- **`docs/STATE_NOTIFICATIONS_IMPLEMENTATION_PLAN.md`** — State notifications inbox (header bell, validity + missing-data alerts, phases after UI prototype); links to state evaluation docs.
- **`docs/OFFICER_TASK_CHAT_IMPLEMENTATION_PLAN.md`** — Officer task chat (application-scoped messaging, 1:1/group, attachments, message marks, SignalR phases); separate developer feedback recommendation (§10).
- **`docs/LOOKUP_SEEDING.md`** — lookup seeding architecture: JSON catalogs (global vs tenant), ApplicationType C# seed, deploy sync, excluded entities, greenfield flow.
- **`docs/LOOKUP_ORGANIZATION_SINGLETONS.md`** — organization singletons (`CompanyProfile`, signatory, representative, numbering, `SystemSettings`): tenant JSON, sync/prune, `TryGetInstance`, reports vs templates.
- **`docs/DEPRECATED.md`** — registry of deprecated/legacy business objects, properties, and removed schema (update when deprecating domain members).
- **`.cursor/skills/visa2026-lookup-data/SKILL.md`** (+ **`reference.md`**) — optional Agent **Skill**: **lookup / ApplicationType** maintenance (links to **`docs/LOOKUP_SEEDING.md`**).
- **`.cursor/skills/visa2026-easytest-e2e/SKILL.md`** (+ **`reference.md`**, **`user-prompts.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **Playwright-only E2E** (`Visa2026.E2E.Tests/Playwright/`, **:5050** / `visa2026_easytest`); DetailView fills **top→bottom**; **EasyTest deprecated**; **UserManual** via **`Build-UserManual.ps1`** ([`docs/USER_MANUAL_PIPELINE.md`](docs/USER_MANUAL_PIPELINE.md)); regression in **`e2e-tests.yml`**.
- **`.cursor/skills/visa2026-bo-state-colors/SKILL.md`** (+ **`reference.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **BO state codes**, how states are determined (flags, dates, evaluators, progress, linkage, SQL views), color families/tones ([`docs/BO_STATE_COLORS.md`](docs/BO_STATE_COLORS.md)), **`DaysRemaining` vs `DaysElapsed`** ([`docs/BO_STATE_TEMPORAL_TYPES.md`](docs/BO_STATE_TEMPORAL_TYPES.md)), ListView row `[Appearance]` and planned `BoStateAppearanceColors` registrar.
- **[`docs/ROLE_PERMISSIONS_GUIDE.md`](docs/ROLE_PERMISSIONS_GUIDE.md)** — XAF **PermissionPolicyRole** matrix, `Ensure*` helpers, fresh-DB vs production role sync (`Updater.cs`).
- **`.cursor/skills/visa2026-security-access/SKILL.md`** (+ **`reference.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **roles and access management**, navigation/type/object permissions, access-denied triage (links to **`docs/ROLE_PERMISSIONS_GUIDE.md`**).
- **[`docs/APPLICATION_PROGRESS_STATE_VALIDATION.md`](docs/APPLICATION_PROGRESS_STATE_VALIDATION.md)** — `ApplicationProgress` workflow: `ApplicationState` + `ApplicationLocation`, SLA days, transition validation, manual officer advance.
- **[`docs/APPLICATION_PROGRESS_APPROVAL_AND_CONTRACT_DEPTH.md`](docs/APPLICATION_PROGRESS_APPROVAL_AND_CONTRACT_DEPTH.md)** — approval step flows (ministry legs, direct migration), `ProjectContract` ministry legs, resolver and business rules.
- **`.cursor/skills/visa2026-application-progress/SKILL.md`** (+ **`reference.md`**, **`prompts.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **`ApplicationProgress`** workflow (transitions, contract/ministry legs, ministry letter file, validation, unit tests) — not ListView row colors (**visa2026-bo-state-colors**).
- **`.cursor/skills/visa2026-application-process-steps/SKILL.md`** (+ **`reference.md`**, **`prompts.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — which progress steps each profile shows, when an instance is complete, and keeping [`docs/APPLICATION_PROFILE_PROGRESS_STEPS.md`](docs/APPLICATION_PROFILE_PROGRESS_STEPS.md) in sync with seed and timeline code. Not transition graphs (**visa2026-application-progress**) or color hex (**visa2026-bo-state-colors**).
- **[`docs/APPLICATION_PROFILE_PLAN.md`](docs/APPLICATION_PROFILE_PLAN.md)** — **Application Profile** live FK model, prototypes, Person M2M (retire ApplicationItem), Person/Dossier start-application; **`ApplicationType` deprecated**.
- **`.cursor/skills/visa2026-application-profile/SKILL.md`** (+ **`reference.md`**, **`IMPLEMENTATION_PLAN.md`**, **`prompts.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — **sole** Agent **Skill** for Application Profile implementation: seed/cutover, wizard, picker, config lock, officer configuration suggestions, slice tracking — not progress transitions (**visa2026-application-progress**), Resminamalar (**visa2026-resminamalar**), or **Create from yellow marks** (**visa2026-template-scan**). Responsive case-workspace layout: **visa2026-responsive-ui**.
- **`.cursor/skills/visa2026-responsive-ui/SKILL.md`** (+ **`reference.md`**, **`prompts.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — officer shell responsive layout: minimum **1280×800**, Overview reflow, tile stretch, XAF left menu on instance detail. Not profile domain rules (**visa2026-application-profile**) or preview-slot shell (**visa2026-preview-slot**).
- **`.cursor/skills/visa2026-template-scan/SKILL.md`** (+ **`reference.md`**, **`prompts.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — **Create from yellow marks**: improve **Word and Excel** merge templates from yellow-marked Word/Excel (OpenXML → tokens on a copy → Approve). PNG/JPG/PDF retired. Not Convert (`TEMPLATE_AI_CONVERT_*`), Resminamalar ZIP, or embedding `#visa-preview-slot` inside the scan wizard. Canonical **`docs/TEMPLATE_AI_SCAN_PRODUCT_SPEC.md`**.
- **[`docs/TEMPLATE_AI_CONVERT_PRODUCT_SPEC.md`](docs/TEMPLATE_AI_CONVERT_PRODUCT_SPEC.md)** — **planned**: officer uploads a filled Word/Excel and it is auto-converted into a profile merge template (candidate check + highlights, no mapping grid, mapping-only chat). Locked officer decisions **L1–L13** (L13 = per-user convert editor switch on the instance); 16 UX prototypes under `docs/prototypes/template-ai-convert-*.png`.
- **[`docs/TEMPLATE_AI_CONVERT_UI_FLOW.md`](docs/TEMPLATE_AI_CONVERT_UI_FLOW.md)** — **interaction scenario**: views **V0–V11**, every control and where it leads, guards (suitability, validation, config lock), discard prompt, confirm dialog, transition map. Implemented in the officer-shell prototype (slice **E7a**); build the Blazor lift (**E7b**) against this, not the PNGs.
- **[`docs/TEMPLATE_AI_CONVERT_ENGINEERING_SPEC.md`](docs/TEMPLATE_AI_CONVERT_ENGINEERING_SPEC.md)** — **read before implementing** the above: Phase 0 service contracts (profile-scoped placeholder set, instance value map, token writer + diff gate, conversion draft, pluggable AI provider, ephemeral validate), locked **E-D1–E-D8**, slices **E0–E10** in the Application Profile tracker. Matching runs **locally**; the AI provider never receives raw instance values.
- **[`docs/DOCUMENT_SCAN_FIELD_EXTRACTION.md`](docs/DOCUMENT_SCAN_FIELD_EXTRACTION.md)** — **planned**: propose BO field values **from** an uploaded document copy (`Passport` first via **MRZ**, then `Visa`, `Invitation`/`WorkPermit` verification-only, `Education`), officer review, then save BO + `FileData` together. Locked **X-D1–X-D13**, slices **X0–X9**; 9 UI prototypes in [`docs/prototypes/document-scan-README.md`](docs/prototypes/document-scan-README.md). **Local-first** — scan bytes do not leave the host by default. Form **layouts are assumed to change** (X-D12: versioned data-driven layout profiles, anchor-relative locators, no pixel geometry). Opposite direction from `PdfFormMapping`; not template authoring (**TemplateScan** / **TemplateConvert**).
- **[`docs/APPLICATION_ITEM_DOCUMENT_COPIES.md`](docs/APPLICATION_ITEM_DOCUMENT_COPIES.md)** — **Document copies** dialog on `ApplicationItem` ListView: improved successor to **Generate PDF** (readiness, preview, package download); same `PdfGenerationBatch` ZIP engine.
- **`.cursor/skills/visa2026-document-copies/SKILL.md`** (+ **`prompts.md`**, **`reference.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **Document copies** dialog (scan preview, package enqueue, PDF toast); **not** XFA mapping — see **pdf-form-mapping**. Canonical **`docs/APPLICATION_ITEM_DOCUMENT_COPIES.md`**. **ApplicationItem scope** (ministry ZIP). Person master-data preview: **`visa2026-person-document-copies`** + **`docs/PERSON_DOCUMENT_COPIES.md`** (Phases 1–2 shipped; 3–4 deferred).
- **`.cursor/skills/visa2026-person-document-copies/SKILL.md`** (+ **`reference.md`**, **`prompts.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **Person-scoped** document copies in preview slot (sectioned catalog, DetailView + ListView entry, preview-first). Phases 3–4 (ApplicationItem cross-link, person ZIP) **deferred**. Ministry ZIP: **document-copies** on ApplicationItem. Canonical **`docs/PERSON_DOCUMENT_COPIES.md`**.
- **[`docs/EMAIL_DOCUMENT_COPIES.md`](docs/EMAIL_DOCUMENT_COPIES.md)** — **Email copies** of scanned documents (Passport, Visa, WorkPermit, Invitation, Education, family proof, MedicalRecord, AddressOfResidence) from Employee / Family member Person lists (type checkboxes, current-only, one PDF per person, split over the size limit); default transport **SMTP** from one shared Office 365 mailbox (officer as Reply-To + Bcc, `SmtpMail` config, password in env), secondary **Microsoft Graph** (`OfficerMail:Provider`); address book, templates, Sent history + Resend.
- **`.cursor/skills/visa2026-person-dossier/SKILL.md`** (+ **`prompts.md`**, **`reference.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **Person dossier** (dosye) read-only 360 page, Screen/Paper, staged loading, director `PersonExportBatch` ZIP; Phase 2 deep-link open. Not Person search (**visa2026-report-dashboard**) or copies catalog (**visa2026-person-document-copies**). Canonical **`docs/PERSON_DOSSIER.md`**.
- **`.cursor/skills/visa2026-invitation-work-permit-document-copies/SKILL.md`** (+ append-only **`learnings.md`**) — optional Agent **Skill**: **Header & item** document copies for **Invitation, WorkPermit, Rejection, BorderZone**. **Border zone:** `BorderZoneDocument` + parent `Documents` (like Invitation/WorkPermit) ships **same release** as preview. **Planned**. **`docs/INVITATION_WORK_PERMIT_DOCUMENT_COPIES.md`**.
- **`.cursor/skills/visa2026-pdf-form-mapping/SKILL.md`** (+ **`prompts.md`**, **`reference.md`**, **`MATURITY.md`**, append-only **`learnings.md`**) — optional Agent **Skill**: **XFA PDF form filling** (`PdfFormMapping`, `PdfMappingHelper`, Spire fill, template); **not** Document copies UI — see **document-copies**.
- **[`docs/APPLICATION_REPORT_PACKAGE.md`](docs/APPLICATION_REPORT_PACKAGE.md)** — **Resminamalar** report package dialog on `Application` detail: improved successor to one-click Word/Excel ZIP (catalog, readiness, selection, preview, **local sandbox template editing**); same `WordReportGenerationBatch` engine. Plan: **[`docs/TEMPLATE_STAGING_EDIT.md`](docs/TEMPLATE_STAGING_EDIT.md)**.
- **[`docs/APPLICATION_LISTVIEW_STATE_COLORS.md`](docs/APPLICATION_LISTVIEW_STATE_COLORS.md)** — **planned** `Application` ListView row background from latest `ApplicationProgress` (`CurrentState`); not implemented.
- **`docs/TESTING_PLAN.md`** — E2E strategy (Playwright; EasyTest deprecated), inventory, backlog IDs, CI notes.
- **`docs/USER_MANUAL_STATUS.md`** — **read first**: snapshot, roadmap summary, what changed, next inline implementation queue.
- **`docs/USER_MANUAL_IMPLEMENTATION_PLAN.md`** — officer-facing web manual (MkDocs, BO catalog generator, guides, screenshots, CI sync); separate from developer `docs/`.
- **`docs/USER_MANUAL_PIPELINE.md`** — unified doc generation (E2E embedded, fail closed, manifest).
- **`docs/USER_MANUAL_ROADMAP.md`** — manual timeline, phases, milestones.
- **`docs/USER_MANUAL_E2E_MEDIA.md`** — contract linking guides to E2E scenarios, `Record-EasyTest.ps1`, and asset paths.
- **`.cursor/skills/visa2026-user-manual/SKILL.md`** (+ **`localization.md`**, **`content-policy.md`**, **`advisory.md`**, **`tracking.md`**, …) — officer manual **en/tr/tk/ru**; advise before implement; pairs with **visa2026-easytest-e2e** for media.
- **[`docs/VISA2014_MIGRATION.md`](docs/VISA2014_MIGRATION.md)** — **VISA2014 → Visa2026** prod data migration plan (MCP air gap, mapping YAML, OData import).
- **[`docs/VISA2014_MIGRATION/IMPORT_PLAN_AND_STRATEGY.md`](docs/VISA2014_MIGRATION/IMPORT_PLAN_AND_STRATEGY.md)** — import waves, environments, cutover; **approve before `--import-visa2014` implementation**.
- **[`docs/VISA2014_MIGRATION/EXCEL_PREVIEW_EXPORT.md`](docs/VISA2014_MIGRATION/EXCEL_PREVIEW_EXPORT.md)** — consolidated **`VISA2015` → Excel** to preview import content before OData (scalar only; no binary bytes).
- **[`docs/VISA2014_MIGRATION/FILE_AND_IMAGE_IMPORT.md`](docs/VISA2014_MIGRATION/FILE_AND_IMAGE_IMPORT.md)** — **binary file/image import** as a separate wave after owning BO id-map (Photo, scans, attachments).
- **[`docs/VISA2014_MIGRATION/LOOKUP_RESOLUTION_STRATEGY.md`](docs/VISA2014_MIGRATION/LOOKUP_RESOLUTION_STRATEGY.md)** — **do not import lookups**; translate legacy values to Visa2026 catalogs (gaps, duplicates, normalization).
- **[`docs/VISA2014_MIGRATION/lookup-comparisons/`](docs/VISA2014_MIGRATION/lookup-comparisons/)** — legacy vs Visa2026 lookup side-by-side (start with MaritalStatus).
- **[`docs/VISA2014_MIGRATION/STATUS.md`](docs/VISA2014_MIGRATION/STATUS.md)** · **[`migration-status.yaml`](docs/VISA2014_MIGRATION/migration-status.yaml)** — migration **done / in progress / issues** tracker.
- **`.cursor/skills/visa2014-to-visa2026-import/SKILL.md`** (+ **`MATURITY.md`**, **`reference.md`**, **`import-practices.md`**, **`user-prompts.md`**, append-only **`learnings.md`**) — **sole** Agent **Skill** for data migration (see bullet above under Further docs / Agent skills).
