---
name: visa2026-application-profile
description: >-
  Sole Agent skill for Visa2026 Application Profile: live FK configuration model,
  wizard UX, profile picker at create (via-ministry Approval-legs step), ApplicationType
  deprecation/cutover, seeding, Appearance/progress wiring, Person M2M DetailView
  (retire ApplicationItem), config lock state A, officer configuration suggestions,
  and Blazor officer shell (staged/in-process queues, case workspace tabs, preview-slot
  catalog routing). Instances are created only from Application Profile Instances lists —
  not Person or Dossier. Use for ApplicationProfile BO, profile defaults, dual-read with
  ApplicationType, prototypes in docs/prototypes/, or APPLICATION_PROFILE_PLAN work.
  Always read learnings.md first; append after verified changes; update IMPLEMENTATION_PLAN.md.
disable-model-invocation: false
---

# Visa2026 — Application Profile

**User prompts:** [prompts.md](./prompts.md)

## Agent workflow (every task — mandatory)

1. **Read** [learnings.md](./learnings.md) (**## Entries**, newest first), [IMPLEMENTATION_PLAN.md](./IMPLEMENTATION_PLAN.md) (slice status), and **Scenarios** below.
2. **Classify** — profile config / binding (**this skill**) vs progress transitions (**[visa2026-application-progress](../visa2026-application-progress/SKILL.md)**) vs deprecated Type seed (**[visa2026-lookup-data](../visa2026-lookup-data/SKILL.md)**) vs Resminamalar templates (**[visa2026-resminamalar](../visa2026-resminamalar/SKILL.md)**).
3. **Re-read locked decisions** in [`docs/APPLICATION_PROFILE_PLAN.md`](../../../docs/APPLICATION_PROFILE_PLAN.md) §2 before changing binding, defaults, or lock rules.
4. **Implement** in **Visa2026.Module** (BOs, helpers, controllers, updaters) — Blazor only for wizard / custom DetailView / picker UX.
5. **Verify** — `dotnet build Visa2026.slnx -c Debug`; add tests when resolver/seed/lock logic changes.
6. **Record** — append [learnings.md](./learnings.md) after **verified** work ([MATURITY.md](./MATURITY.md)).
7. **Track** — update slice row in [IMPLEMENTATION_PLAN.md](./IMPLEMENTATION_PLAN.md) and §12 in canonical plan when a slice ships or scope changes.
8. **Suggest** — when officer asks how to configure a profile, use **Configuration suggestions** below + Excel E–H classification ([reference.md](./reference.md)).

## Canonical docs & prototypes

| Doc / artifact | Topic |
|----------------|--------|
| [`docs/APPLICATION_PROFILE_PLAN.md`](../../../docs/APPLICATION_PROFILE_PLAN.md) | Locked decisions, migration, §9 prototype inventory, §12 progress |
| [`docs/DEPRECATED.md`](../../../docs/DEPRECATED.md) | `ApplicationType` / `ApplicationTypeFilter` deprecation |
| [`docs/prototypes/`](../../../docs/prototypes/) | **22 PNG UX mockups** (2026-08-10) — shell, staged, in-process workspace, templates, wizard |
| [`docs/APPLICATION_PROFILE_HTML_PROTOTYPE_PLAN.md`](../../../docs/APPLICATION_PROFILE_HTML_PROTOTYPE_PLAN.md) | PNG → interactive HTML plan (future custom UI) |

**Prototype groups** (all under `docs/prototypes/`):

| Group | Key files |
|-------|-----------|
| App shell | `visa2026-custom-left-navigation-shell-mockup.png` |
| Staged queue | `staged-profiles-listview-table-mockup.png`, `staged-profiles-grid-cards-mockup.png` |
| In process | `process-started-profiles-listview-table-mockup.png`, `process-started-application-profile-workspace-mockup.png`, `process-started-nav-*.png` |
| Templates | `application-profile-templates-listview-mockup.png`, `application-profile-template-overview-mockup.png`, `application-profile-template-wizard*.png` |
| Approval leg versions (2026-08-18) | `application-profile-wizard-approval-leg-versions-prototype.png`, `application-profile-instance-create-choose-approval-legs-prototype.png` |
| Approval leg slot CRUD (2026-08-27) | `approval-leg-profile-slot-01-catalog.png` … `-05-new.png` |
| Choose Approval legs manage (2026-09-03) | `choose-approval-legs-manage-01-picker.png` … `-05-slot-edit.png` — shipped |
| Case summary instance fields (2026-08-18) | `application-profile-instance-case-summary-overview-properties-prototype.png`, `application-profile-instance-case-summary-edit-properties-prototype.png` |
| Case Organization catalogs (2026-09-03) | `application-profile-instance-create-choose-organization-prototype.png`, `application-profile-instance-organization-overview-prototype.png`, `application-profile-instance-organization-edit-prototype.png`, `application-profile-organization-catalogs-prototype.png` — live FKs **10z2**; Config **10z3**; inline **+ New / Edit** (**10z4**: create gear, case section Edit) |
| Create Case summary (2026-09-04) | `application-profile-instance-create-case-summary-prototype.png` — last create step after Organization; same Use fields as Overview Edit; picker **10x-create** |
| People & links missing / complete (2026-09-03) | `application-profile-instance-people-links-missing-prototype.png`, `application-profile-instance-people-links-complete-prototype.png` — red short tiles + nav count; green check when complete |
| Overview missing / complete Case summary (2026-09-03) | `application-profile-instance-overview-missing-prototype.png`, `application-profile-instance-overview-complete-prototype.png` — empty required tiles + Overview nav red count / green check |
| Document copies missing / complete (2026-09-03) | `application-profile-instance-document-copies-missing-prototype.png`, `application-profile-instance-document-copies-complete-prototype.png` — amber warning Missing rows + nav count of missing required slots; green check when all required scans are present |

**Retired:** HTML/Excel/`images/` prototypes removed 2026-08-10 — see plan §9.

**Slice tracker:** [IMPLEMENTATION_PLAN.md](./IMPLEMENTATION_PLAN.md) · **File map:** [reference.md](./reference.md) · **Experience:** [learnings.md](./learnings.md) · **Maturity:** [MATURITY.md](./MATURITY.md)

**Related skills:**

| Topic | Skill |
|-------|--------|
| Progress transitions, ministry legs on **Application** (not profile embed yet) | [visa2026-application-progress](../visa2026-application-progress/SKILL.md) |
| Which `ProgressSteps` are visible, completion, list/workspace green | [visa2026-application-process-steps](../visa2026-application-process-steps/SKILL.md) |
| `ApplicationType` JSON seed, lookup catalogs | [visa2026-lookup-data](../visa2026-lookup-data/SKILL.md) |
| Field visibility / `[Appearance]` on Application today | grep `ApplicationType.Show*` — migrate to profile in slice 2 |
| Resminamalar / nested Word–Excel on profile | [visa2026-resminamalar](../visa2026-resminamalar/SKILL.md) |
| **Create from yellow marks** (yellow-marked Word/Excel) | [visa2026-template-scan](../visa2026-template-scan/SKILL.md) |
| Document copies on roster (`ApplicationPerson` scope) | [visa2026-document-copies](../visa2026-document-copies/SKILL.md) |
| Case tab catalog vs `#visa-preview-slot` preview-only | [visa2026-preview-slot](../visa2026-preview-slot/SKILL.md) |
| Case workspace responsive layout (widths, tile stretch, left menu) | [visa2026-responsive-ui](../visa2026-responsive-ui/SKILL.md) |
| Wizard **Person data** checkboxes | This skill. Templates (this-profile + Shared ON/OFF) live on **case Resminamalar**, not the wizard |
| Person dossier (read-only 360; no Start application) | [visa2026-person-dossier](../visa2026-person-dossier/SKILL.md) |
| Schema deploy / `FORCE_XAF_DB_UPDATE` | [visa2026-lifecycle-docker](../visa2026-lifecycle-docker/SKILL.md) |
| VISA2014 import / dual-read Type FK | [visa2014-to-visa2026-import](../visa2014-to-visa2026-import/SKILL.md) |
| Report Dashboard SQL / Open ListView (instances + profiles, not ApplicationItem) | [visa2026-report-dashboard](../visa2026-report-dashboard/SKILL.md) |

---

## Scope

| In scope | Out of scope |
|----------|----------------|
| `ApplicationProfile`, `ApplicationProfileApprovalLeg`, `ApplicationProfileTemplate` | Full profile deep-clone (rejected) |
| `Application.ApplicationProfile` live FK + default seeding at create | Unrelated BO refactors |
| Config lock state A (`ApplicationProfileLockHelper`) | ListView row colors → **bo-state-colors** |
| Wizard + profile picker UX | PDF XFA mapping → **pdf-form-mapping** |
| Seed / cutover from `ApplicationType` | New `ApplicationType` `Show*` flags (forbidden) |
| Blazor officer shell + case workspace (B0–B8) | Preview slot shell CSS/resize → **preview-slot**; **Create from yellow marks** → **visa2026-template-scan** |
| Switch Appearance / progress reads to profile | ApplicationProgress transition graph edits (unless profile-driven route) |
| Person M2M + hard-remove `ApplicationItem` (phase B) | User manual prose unless officer-facing rule changes |

---

## Mental model (locked)

1. **Live FK** — `Application.ApplicationProfile` points at shared config. **No** full profile clone on Application.
2. **Two field classes** — **Configuration-related** (live from profile; not edited on Application) vs **per-Application** (persistent values; defaults copied once at create).
3. **Immutable profile pick** — FK set **only at create** from Application Profile Instances lists. Never switch profile on existing Application. Do not add Person/Dossier Start application.
4. **Config lock A** — When any linked Application leaves office prep (`OFFICE_PREPARATION` / `DRAFT` excluded), profile **configuration** becomes read-only **except this template's Default approval-leg version** (chains live in Configuration; instances keep a snapshot). Configure **Unlock** lifts the lock for that wizard session after a warning that saves apply live to every linked case. New Applications may still pick locked profile. Per-Application fields stay editable.
5. **ApplicationType deprecated** — Dual-read during migration. Do **not** add new Type capability flags; converge on profile.
6. **ApplicationItem retiring** — Target is Person M2M + auto-resolve children; until then do not expand ApplicationItem-only features.

```mermaid
flowchart LR
  P[ApplicationProfile config]
  A[Application]
  P -->|live FK| A
  P -->|defaults once at create| V[Per-Application values]
  V --> A
  Lock[App past lock state A] -->|blocks profile config edits| P
```

---

## Scenarios (check first)

| Symptom | First step | Likely fix area |
|---------|------------|-----------------|
| Recycle bin is hard to find a deleted case | Drawer search matches number, profile, or person. Default sort is newest deleted. Cards show `dd.MM.yyyy HH:mm` | `ApplicationProfileInstanceRecycleBinHost`; `FilterAndSort`; drawer `min(44rem, 100vw)` |
| Case opens as its own tab | The instance screen is the custom workspace component, not the native DetailView | `ApplicationWorkspaceOpenHelper.Show` uses `NewWindow` (Tabbed MDI tab). Do not use `NewModalWindow` for Case. Do not open `ApplicationProfileInstance_DetailView` |
| Refresh on an instance list clears Application progress and Application result (`—`) | Toolbar Refresh recreates the collection via `CollectionChanged`, not `CollectionReloaded` | `ApplicationListViewPreloadController` fills the new rows from the id cache |
| Start process on Person or Dossier | Hidden by design — create only from Application Profile Instances | Do not re-enable `PersonStartApplication` / `PersonDossierStartApplication` |
| Profile picker empty / wrong rows | `IsActive`, audience flags | Profile list controller / criteria |
| Defaults not applied on create | `Application.ApplyDefaultsForApplicationProfile` | Profile default FKs; ImmediatePostData |
| Officer can change profile on detail | `[Appearance]` read-only on DetailView | Enforce create-only in controller |
| Config still editable after submit | `ApplicationProfile.IsConfigLocked` + wizard | `ApplicationProfileLockHelper`, `LatestPrimaryStateCode`. Officer can **Unlock** on Configure for that session |
| Locked profile cannot change Default approval legs | Default is a lock carve-out (snapshots) | Wizard Identity **Default** only; `HasConfigurationScalarsChanged` ignores `DefaultApprovalLegProfileId`; chains: Choose Approval legs **+ New** / **Open** |
| Visibility still follows ApplicationType | grep `Show*` / `ApplicationType` in Appearance | Slice 2: profile-driven rules |
| Progress route ignores profile | `ApplicationType.ApplicationProgressRoute` still used | Wire `ApplicationProfile.ProgressRoute` in resolver |
| Type required but Profile optional | Dual-read phase | Seed profiles; backfill FK; document in IMPLEMENTATION_PLAN |
| Template list on Application | Nested `ApplicationProfileTemplate` | Read-only child list on Application detail |
| Link on People & links feels frozen | Yield `Task.Delay(16)` then overlay **Linking {name}…** | `OfficerShellPersonLinkPickerComponent`; Last-N resolver is sync |
| Join leaves an empty Linked records dialog | Window stayed mounted after the person fields were cleared | Render the review window only while a person id is set. Do not write the success line into that dialog |
| Just-linked person is hard to find | People table is name order | `LastLinkedPersonId` pins that row first and highlights it |
| People search runs only after Search or Enter | Same pause as the list search box (1200 ms after the last key) | `OfficerShellPersonLinkPickerComponent` `SearchInputDelayMs`; Enter and **Search** still run now |
| Link enabled for person with no / expired / cancelled passport | Picker row `CanLink` + `BlockReason`; `ApplicationProfileInstancePersonLinkPassportGate` | Disable **Link**; show reason on the row |
| Expired visa/WP/invitation/border zone/medical auto-linked | `ApplicationProfileInstancePersonValidItems.CanLink*` | Officer §10.2 gate; import (`IsDataImport`) is exempt; sticky existing links stay. **Passport expiration is not checked.** |
| Template needs last 2 passports / last 2–3 invitations | Wizard **Last 1–3** next to Passport / Visa / Invitation / WP / Border zone | `Person*LastCount`; resolver Take(N); unique index includes `LinkedObjectId` |
| Import sets Type only | VISA2014 mapper | Map Type → Profile FK in import wave |
| Case tab Preview opens duplicate catalog in slot | `OpenPreviewOnly` on slot request | Tab owns catalog; slot viewer only — **preview-slot** |
| Wizard Templates Preview should look filled | No live application in Configure | File occupant + office-to-PDF of the **master** (placeholders) |
| Document copies preview fails on roster line | `TryBuildMergedPdfForRoster` | Roster IDs are `ApplicationPerson`, not `ApplicationItem` |
| Person detail crashes after Open from case | `PersonDetailOpenHelper` | Do not dispose ObjectSpace before `ShowView` |
| Case summary tiles empty / Edit does not save | Profile `Require*` off (number/date are always shown); officer-shell `HeaderFieldChanged`; post-prep lock on type/contract only | `ApplicationWorkspaceCaseHeaderFieldsHelper`; `OfficerShellPropertyEditor.SaveHeaderFieldAsync` |
| Unchecking the last border zone rechecks an earlier etrap | Empty draft was rehydrated from the saved string. Stop F5, rebuild, hard-refresh. Clear all → **Selected: 0**, OK stores `Ýok` | `CommaSeparatedMultiSelectComponent`; `BorderZoneLocationField` |
| Create still lands on empty Case summary | Picker finishes on **Case summary**. Via ministry: click an approval-leg card. Direct: profile click | `EnterCaseSummaryAsync` loads the draft; tenant Default organization is applied on create |
| Create application stays disabled until required fields are filled | The button stays available. A click with empty required fields shows a warning on each of those fields and moves the first one into view | `HighlightMissingRequired` on the picker; do not disable the button for `CanCreate` |
| Create wizard is a white card in Fluent Dark | Bind to `--dxds-color-surface-*` / `--dxds-color-content-*`. `--bs-body-bg` stays `#fff` on this host | `wwwroot/css/application-profile-picker.css` |
| Configure Application Profile wizard shows white Review cards or light Results fields | `.ap-wizard__sum-card` is `#fbfcfd`; table inputs and tags are light | `application-profile-wizard.css`; cards and fields use `--ap-*` |
| Case workspace sections stay light in Fluent Dark | Remap `--os-*` on `.officer-case-workspace`; dark mode retints hard-coded `#fff` panels | `wwwroot/css/officer-shell/case-workspace.css` |
| People & links **Link existing** search row and person rules stay light | Picker shell is `#f8fafc`, row rules `#f1f5f9`, and host `.os-btn` is `#fff` | `case-tabs.css` `.os-person-link-picker`; keep Search / Cancel on `--os-panel` |
| **Link existing person** dialog shows cream blocked rows on Fluent Dark | DxWindow portals to `body`, so `:root` `--os-warn-soft` stays `#fff4e5` | Remap `--os-*` on `.os-link-review-popup`; blocked rows mix amber into `--os-panel` |
| Section switch shows a light “Opening …” pane | `.cw-tab-loading` veil is `rgba(248, 250, 252, 0.78)` | `case-workspace.css`; veil is the theme panel, track is `--os-line` |
| First open of a case shows white skeleton bars | `.cw-loading` bars use `#e2e8f0` / `#f8fafc` | `case-workspace.css`; bars shimmer between `--os-line` and the panel |
| Organization letterhead fields stay white | Disabled `.cw-summary-field__input` is `#f8fafc` | `case-workspace.css`; Organization inputs use `--os-panel` |
| Case summary right-side number/date card stays white | `.cw-summary-identity` is `#f8fafc` | `case-workspace.css`; the card uses `--os-surface`, fields use `--os-panel` |
| Progress header “In progress” / “Result needed” is hard to read on Fluent Dark | Those labels use `--os-warn`, which stays dark amber | `case-workspace.css`; dark theme uses `#fde68a` |
| Wizard still has Company, Signatories | Removed 2026-09-03 — not profile config. Create picker does not ask either | Case Organization edits the tenant Default rows applied at create |
| Template overview lists Approval legs catalog | Removed — shared catalog, not profile config | **Choose Approval legs** (pick / Catalog / Make default) |
| Can leave Overview with empty Case summary | Office preparation + red tiles | `ApplicationWorkspaceCaseSummaryCompletenessGate`; People & links stay open |
| People & links zeros look like filled tiles | Short tiles red; nav red count or green check | `ApplicationWorkspacePeopleLinksCompleteness`; `cw-link-tile.is-empty` |
| Cancel-visa People & links Education is red 0 | Education is off for `cancel_visa` / `cancel_visa_wp`. Restart after rebuild so catalog sync writes the locked template | Tenant JSON + `ApplicationProfileEducationPolicy` |
| Cancellation create/overview still asks for Address 1 | Case Address 1 is off for every Cancellation template (visa, invitation, work permit, border zone, application, Seretmezlik). People address is on only for `cancel_visa` | Tenant JSON `RequireAddress1` false + `ClearCancellationRequireAddressPostgres`; linked person `RequirePersonAddressOfResidence` + `ClearCancellationPersonAddressPostgres` |
| FM child Education tile is red 0 | Child dependent (age under 18 or Çaga) does not need an Education BO. Caption-only **Çaga**; do not turn RequirePersonEducation off | `ChildDependentEducationCaption` + CaseBuilder |
| Family member Education red on Linked Records | Child shows Çaga (caption only). Adult with no Education shows the Orta default and Join creates it; red means birth country, date of birth, or a lookup is missing, or Education is marked pending | `PersonLinkReview.ChildEducationCaptionLine` / `FamilyMemberDefaultEducationLine`; `FamilyMemberDefaultEducation.CanEnsure` |
| Family member Wezipesi empty on Linked Records | Dependents have no Position history. Show sponsor position + name-ň relationship; missing sponsor position still completes when name and relationship exist | `FamilyMemberSponsorPositionCaption`; `PersonLinkReview.FamilyMemberPositionCaptionLine` |
| Family member Address 1 is not the sponsor's | An address saved or linked for the family member on the case wins. Otherwise the sponsor's Address 1 shows (case, then person record). Empty sponsor address falls back to the family member's own or the case default | `PersonLinkReview.ResolveAddress1Text` |
| Adult FM has no Education after create | Creating an 18+ family member should auto-add Orta / Orta mekdep / Orta bilim. Children stay empty | `FamilyMemberDefaultEducation` |
| FM Education shows Tehniki howpsuzlyk… instead of Orta bilim | Adult FM lookups are forced to Orta / Orta mekdep / Orta bilim. Rebuild DataImporter and run `--correct-visa2014-family-member-education` | `calikFamilyMemberAdultEducationDefaults` |
| Cancel-visa People & links Travel history is red 0 | Travel history is **Registration only**. Restart after rebuild so catalog sync writes the locked template | Tenant JSON + `ApplicationProfileTravelHistoryPolicy` |
| Visa+WP extension People & links Travel history is red 0 | Same — off on `extend_visa_wp`. Restart after rebuild | Tenant JSON + `ApplicationProfileTravelHistoryPolicy` |
| Cancel-visa People & links shows only one of two valid visas | Cancellation links the visa already in force and the next issued visa that has not started yet. Still at most **2**. A future start date was skipped. Restart, Relink on an open case | `CanLinkVisa(includeNotYetStarted)` when `CancelVisas` |
| Cancel visa+WP People & links Work permit 1/2 with two valid WPs | `cancel_visa_wp` / `cancel_workpermit` / `cancel_invitation_wp` WP Last **2** (ceiling). Restart, Relink — do not Unlink first | `PersonWorkPermitItemLastCount` + Calik Last-N seeds |
| Relink shows the same visa twice / Visa 3/2 | Refresh then Ensure did not see in-memory links. Restart, Relink once — duplicates are deleted | `MergeTrackedLinks` + `RemoveDuplicateResolvedLinks` |
| Unlink then Relink only one of two valid visas (1/2) | Tile counts visas from the DB; Relink used `Passport.Visas` in memory (often current only). Restart, Relink — no Unlink needed | `ResolveVisas(IObjectSpace, …)` |
| Link existing pins only one visa; Relink then makes 2/2 | First Link only Refresh'd the picker person. Restart, Link again — both valid visas should appear without Relink | `LinkPerson` → `RelinkPerson` + profile Last-N load |
| Unlink then Link existing fails “saving entity changes” | Soft-deleted ResolvedLinks occupied the unique index. Restart after rebuild so the GCRecord-filtered index heals. Then Link again | `ApplicationProfileInstancePersonResolvedLink` unique + unlink |
| Picker shelf seed: Column 'GCRecord' is null | Host-start created `ApplicationProfilePickerShelves` with nullable `GCRecord`. Stop F5, rebuild, F5 so the heal sets NOT NULL DEFAULT 0 before the shelf insert | `ApplicationProfilePickerShelfSchemaSql` |
| Picker create: Column ''GCRecord'' is null (Address 1/2) | Host-start created `ApplicationProfileSavedAddresses` with nullable `GCRecord`. Local heal applied; stop F5, rebuild, F5 so create-with-address succeeds | `ApplicationProfileSavedAddressSchemaSql` |
| Address 1/2 suggestions missing across apps/profiles | Suggestions are tenant-wide (Field+TextKey). Rebuild + F5 so unique index heal runs; do not filter List by profile/project | `CaseSavedAddress` + `ApplicationProfileSavedAddressSchemaSql` |
| Linked Records Address 1/2 still shows Recently used / AoR picker | Free-text autocomplete ships in this change; stop F5, rebuild, F5 | AddressAutocompleteField + CasePersonAddress2Note |
| Overview silent when Case summary has empty required fields | Empty tiles already red; Overview nav was blank | `ResolveOverviewNav` / `MissingRequiredCount`; same red-count / green-check as People |
| Case workspace stays on “Loading case workspace…” for several seconds | Split EF query (`AsSplitQuery`); do not load org catalogs / document-copy nav on first paint | `ApplicationWorkspaceQueryService.LoadInstance`; `ApplicationWorkspaceLinkableActiveCounts` |

---

## Implementation order (do not skip ahead without user approval)

See [IMPLEMENTATION_PLAN.md](./IMPLEMENTATION_PLAN.md) for status. **Default next slice:**

1. ~~**Seed profiles from ApplicationType**~~ — **Done** (`ApplicationProfileSeedSync` + mapper + updater + startup gate).
2. ~~**Switch Appearance / progress to profile**~~ — **Done**.
3. ~~**Config lock on profile edit**~~ — **Done** (read-only DetailView + save guard + Clone).
4. ~~**Wizard UX**~~ — **Done**.
5. ~~**Profile picker at create**~~ — **Done**.
5b. ~~**Custom catalog home**~~ — **Done** (slice 8c; native List/Detail not officer UI).
6. **Person M2M DetailView** — skip-navigation `People` (no roster-line BO); F5 heal after Wave 2b (heal DROP CASCADE). `ApplicationItem` hard-remove already shipped.
7. **Person/Dossier Start application** — **removed**; create only from Application Profile Instances picker.
8. **Remove `Application.ApplicationType` FK** — after cutover + import.

**Blazor officer shell (B0–B8):** tracked in [IMPLEMENTATION_PLAN.md](./IMPLEMENTATION_PLAN.md) — staged/in-process queues, templates catalog, 6-tab case workspace, immersive chrome, progress tab, person link picker, preview-slot routing for Resminamalar + Document copies.

When starting a slice, set its row to **In progress** in IMPLEMENTATION_PLAN; set **Done** only after build + manual officer path (or test) verified.

### Case workspace preview routing (locked)

| Entry point | Main area | `#visa-preview-slot` |
|-------------|-----------|----------------------|
| Configure profile → Templates **Preview** | Wizard list / Edit modal | **File occupant** (`OpenFileAsync` master PDF) |
| Case workspace tab → **Preview** | Catalog / list | **Viewer only** (`OpenPreviewOnly` + focus key) |
| Choose Approval legs **+ New** / **Open** (or leftover wizard open) | Picker stays | **Approval-leg catalog** (`OpenApprovalLegCatalogAsync`) |
| Case workspace Progress → ministry letter filename | Timeline (current file name) | **Viewer only** (`ProgressLettersSlotRequest.OpenPreviewOnly` + `FocusProgressId`) |
| Rail / legacy DetailView action | — | Full catalog in slot |

Resminamalar: `ResminamalarSlotRequest`. Document copies: `DocumentCopiesSlotRequest` (`FocusSlotKey`, `ApplicationPerson` roster scope; workspace Preview may pass one person). Progress letters: `ProgressLettersSlotRequest` (`FocusProgressId`). Shell behaviour: **visa2026-preview-slot**. Case workspace Document copies: header chips filter people; **By type** catalog only — **visa2026-document-copies**.

---

## Configuration suggestions (officer / admin)

Use when user asks *how should I configure this profile?* — tailor to **Action family** and **route**.

### Action family (Related to) — exclusive

| Family | Typical use | Suggest |
|--------|-------------|---------|
| **Issuance** | New visa / permit / invitation | Enable matching **Produce** flags; person toggles for passport + position; via-ministry route if contract-driven |
| **Cancellation** | Cancel existing documents | Enable **Cancel** flags for target doc types; fewer produce flags. Document is cancelled only after the instance reaches **PROCESS_ISSUED** |
| **Change** | Change existing documents | Enable **Change** flags for target doc types. Document is changed only after **PROCESS_ISSUED**; cancelled wins over changed |
| **Registration** | Check-in / check-out / info change / reg extension | Set **Check in**, **Check out**, **Info change**, or **Reg extension**; **Position** always on; **Urgency** never used; **For family member** when FM |
| **Business trip** | Short trip | **Business trip** family; region / trip address per-App fields; lighter person matrix |

### Route (Directed to)

| Route | Suggest |
|-------|---------|
| **Via ministries** | Set **Default** shared approval-leg version on Identity (edit chains in Configuration); officers pick a version at create (snapshot); set **Project** on Results if instances need a contract; profile-specific templates can bind to a Project contract |
| **Direct migration** | No ministry legs on profile; migration SLA; profile-specific templates can bind to a Migration service |

### Person-config toggles

- Always **Passport** for issuance unless exceptional legacy type. Use **Last 2** on **passport-change** (`pasport_change`) only — old + new booklet (expired previous is OK). If only one passport exists, **flag** (`1/2`); **do not block create**. Registration passport-info-change stays Last 1.
- **Invitation / work permit / visa Last 2** means **up to 2 valid rows** (person may have 1 or 2). Missing expected rows are flagged; create is not blocked. Calik: `cancel_invitation` invitation Last 2; `cancel_invitation_wp` invitation + WP Last 2; `cancel_visa` / `cancel_visa_wp` visa Last 2; `cancel_workpermit` WP Last 2. Visa cancellation also links the next **issued** visa whose start date is still in the future (current + next). It does not link a third.
- **extend_visa_wp** (`App_Visa_and_WP_Ext`, Wiza we Iş Rugsatnamasyny Uzaltmak) — **Work permit item** on (the `WorkPermitItem` being extended) plus **Visa**. Last 1 unless officers ask for Last 2. Produce Work permit is the new letter; it does not replace linking the existing item.
- **get_invitation_wp** (`App_Inv_And_WP`, Çakylyk we Iş Rugsatnamasyny Almak) — **Work permit item** off. This is first issuance of invitation + work permit; do not pin an existing `WorkPermitItem`. May produce Work permit stays on. Requested work-permit location stays on Case summary and Linked Records.
- **Address of residence** and **Position** (`EmployeePositionHistory`) — on for **every** template. **Çakylygy üýtgetmek** (`change_invitation` / `App_Change_Inv`) keeps **Position** on and shows Address 1 and Address 2 on the linked person (`PersonAddressOfResidenceMaxCount` 2, `SyncPersonSavedDetails` on). Case summary Address 1 and Address 2 stay off, so there is no Case stay to copy. Requested border zone also shows on the linked person only. Case `RequireBorderZone` stays off. `Ýok` counts as filled; an empty zone stays missing. The list prints that person value as `PBZLN`. **Invitation address** and **Invitation place** are on for invitation-receiving templates: Çakylyk Almak, Çakylyk we Iş Rugsatnamasyny Almak, Çakylyk Almak FM, and Iş Rugsatnama görä Çakylyk Almak — **not** Çakylygy üýtgetmek. Invitation address is region, city, and optional other places. Invitation place is the address type plus the matching lodging, hotel, hospital, other site, or private house. Region, city, address type, and that place are required on Case summary. Other invitation places stay optional. Work visa does not collect them. Calik tenant catalog + `ApplyRow` / type mapper force Position on everywhere; force Address of residence from the catalog row; force Invitation address and Invitation place on for the four stay-collecting templates. Non-stay templates take invitation address/place from the catalog row (change invitation is false). Config lock does not block this seed sync. A person with no address of residence gets one from the case summary when the stay is complete. A person who already has an address keeps it; the tick adds a new address and relinks. A later case-summary change does not rewrite copied addresses. The link overview shows Case summary defaults and has no tick. Join accepts them. For address of residence, Join creates a new `AddressOfResidence` from the Case summary stay and links it, unless the person's last address already matches that stay (region, city, type, and place). A match does not insert another row and does not change the last address. Link-dialog: `docs/prototypes/application-profile-instance-linked-records-dialog-README.md`. Join opens that overview as its own popup, then links the person and calls `InvitationStayAddressCopy.AcceptOnJoin`. The address row always has a pen. The pen declines the automatic Case summary insert and opens an address to edit (the newest address, or a new row from the stay when the person has none). Join then links that address and does not insert a second copy.
- **Registration** profiles also never use **Urgency**.
- Turn on **Education** when templates use that `{{…}}` pack or readiness checks need it.
- **TravelHistory** — **Registration templates only** (check-in / check-out / info change / reg extension). Hidden on issuance (including `extend_visa_wp`), invitation, cancel, change, and business trip. Calik tenant catalog + `ApplyRow` / type mapper / resolver force the flag; People & links hides the Travel history tile.
- Before publish: if nested template references a person pack, corresponding `RequirePerson*` should be on (plan §2.5 recommendation).

### Per-Application defaults

- Set defaults for high-friction lookups (**Visa Type**, **Category**, **Period**, **Urgency**, **Entry check point**) when type always uses same values.
- Leave dates (**Start/End**, **Entry**) without defaults — officer fills per case.
- Company / Signatory / Representative are **tenant catalogs**, not profile defaults. Create applies the tenant **Default** rows. Officers change them on the case Organization section. Do not put them on the profile wizard or the create picker.

### Lock awareness

- Warn before editing a profile with **Config locked** — Unlock on Configure, then save. Changes apply live to every linked case. Clone remains available for a separate variant.
- Locked profiles remain valid for **new** Applications.

---

## Common tasks

### Add or change a profile scalar / toggle

1. Confirm Excel E–H class in draft workbook ([reference.md](./reference.md)).
2. Add property on `ApplicationProfile.cs` (configuration) or ensure Application field exists (per-App).
3. EF mapping in `Visa2026DbContext.cs` if FK/index needed.
4. Permissions in `Updater.cs` if new child type.
5. If officer-visible: `UiStrings` / `entities.json` + regenerate localization.
6. Update plan §2.2/§2.3 if classification changes.

### Seed from ApplicationType

1. Map Type → Profile by `SelectionCode` or stable code.
2. Copy route, audience, produce/cancel flags, SLA, person toggles from Type configuration JSON / row.
3. Backfill `Application.ApplicationProfile` where `ApplicationType` set.
4. Idempotent updater — safe on deploy.
5. Log mapping gaps in learnings.md.

### Enforce config lock on wizard

1. `ApplicationProfile.IsConfigLocked` → disable save on configuration fields.
2. Controller on `ApplicationProfile` DetailView / future wizard.
3. Allow read-only view + **duplicate profile** action (suggest to officer).

### Officer UX: suggest profile for scenario

1. Ask: issuance vs cancel vs change vs registration vs trip; employee vs FM; ministry vs direct.
2. Filter active profiles by audience + applicability criteria.
3. Annotate: used before, open app warn, config locked badge (plan §11).

---

## Definition of done

- [ ] Matches locked decisions in `APPLICATION_PROFILE_PLAN.md` §2
- [ ] Logic in **Module**; Blazor only for wizard / picker / custom Application DetailView
- [ ] No new `ApplicationType` capability flags
- [ ] Dual-read documented if Type FK still required
- [ ] `IMPLEMENTATION_PLAN.md` + plan §12 updated when slice completes
- [ ] Append [learnings.md](./learnings.md) when non-obvious
- [ ] Cross-skill note if progress, import, or templates touched

---

## Additional resources

- [reference.md](./reference.md) — file map, E–H field table, open questions
- [IMPLEMENTATION_PLAN.md](./IMPLEMENTATION_PLAN.md) — slice status tracker
- [prompts.md](./prompts.md) — copy-paste chat openers
- [MATURITY.md](./MATURITY.md) — promotion ladder
