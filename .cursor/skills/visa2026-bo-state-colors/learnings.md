# Learnings (append-only): Visa2026 BO state colors and ListView appearance

Purpose: this skill **gets smarter over time**. Capture **verified** outcomes from wiring state codes, `[Appearance]` rules, Blazor row CSS, and registry migrations. Agents **read before** similar work; **append after** a lesson is confirmed.

Keep **`SKILL.md`** stable; **promote** repeated lessons into **`SKILL.md`** or [reference.md](./reference.md).

**Do not** delete or rewrite old entries — **append only**.

---

## How to use

**Before** adding state row colors, `ApplicationProgress` appearance, or `BoStateAppearanceColors`: skim **## Entries**.

**After** verified work (manual ListView check, build pass, confirmed appearance bug):

1. Append one entry using the template below.
2. Tag **Outcome**: `positive`, `negative`, or `anti-pattern`.

---

## Entry template

```markdown
### YYYY-MM-DD — [+/−] <short title> (<BO name | Application | registrar>)

- **Outcome**: positive | negative | anti-pattern
- **Context**: (ListView id, nested vs root, Appearance vs controller)
- **What we tried**:
- **What worked / failed**:
- **Reuse next time**:
- **Promote**: pending | done → SKILL.md | reference.md
```

---

## Entries

### 2026-12-17 — [+] List auto-color: hub + CollectionSource.Reload + RefreshViewOnTabFocus

- **Outcome**: positive
- **Context**: Second failure — singleton DI + `grid.Reload` still left list tint stale until toolbar Refresh.
- **What we tried**: Singleton notifier + Invalidate + `DxGrid.Reload` only while list tab often OnDemand-unmounted.
- **What worked / failed**: Officers need the same path as toolbar Refresh. Switched to process-wide `ApplicationProfileInstanceListDisplayHub`, `CollectionSource.Reload()`, grid remount flush, and `RefreshViewOnTabFocus=True`.
- **Reuse next time**: Cross-tab list paint after workspace progress = static hub + `CollectionSource.Reload` (+ tab-focus refresh), not DI events alone.
- **Promote**: pending

### 2026-12-17 — [+] List row tint needed Invalidate + DxGrid.Reload + singleton notifier

- **Outcome**: positive
- **Context**: Case Workspace progress → Application Profile Instance ListView row CSS still required manual Refresh after first ProgressChanged notify.
- **What we tried**: Scoped `IApplicationProfileInstanceDeletedNotifier` + `ObjectSpace.Refresh()` only.
- **What worked / failed**: Scoped left workspace notify and ListView subscribe on different instances. `ObjectSpace.Refresh` keeps the same BO instances so NotMapped `ListRowCssClass` stayed stale; DxGrid did not re-run `CustomizeElement` without `grid.Reload()`. Fixed with singleton notifier, `InvalidateListViewDisplayCache` + preload re-warm, `DxGrid.Reload`, and pending drain on list remount (TabbedMDI OnDemand).
- **Reuse next time**: Cross-tab list paint after workspace writes = singleton event bus + invalidate NotMapped cache + `grid.Reload()`; keep pending ids for OnDemand remount.
- **Promote**: pending

### 2026-12-16 — [+] ListView row color updates after Case Workspace progress

- **Outcome**: positive
- **Context**: Case Workspace Progress advance/revert/correct commits in a separate ObjectSpace; open Application Profile Instance ListViews stayed on the old `visa-progress-row` tint until Refresh.
- **What we tried**: Rely on `ApplicationProfileInstanceProgressRowStateRefreshController` (same ObjectSpace only).
- **What worked / failed**: Same-OS ObjectChanged never fires for workspace saves. Extended `IApplicationProfileInstanceDeletedNotifier` with `ProgressChanged`; workspace editors notify after CommitChanges; `ApplicationProfileInstanceListDeletedRefreshController` calls `ObjectSpace.Refresh()`; color tabs reload + rebuild counts.
- **Reuse next time**: Cross-tab list paint after workspace progress = notify on the scoped list notifier, not AppearanceController alone.
- **Promote**: pending

### 2026-11-26 — [+] Seretmezlik hand-in uses Issued green

- **Outcome**: positive
- **Context**: Application Profile Instance Direct list. Stored step stays `SUBMITTED_MIGRATION`.
- **What we tried**: Leave every hand-in row on `#FFF59D`.
- **What worked / failed**: That yellow is only for profiles that still have a later step. Seretmezlik's last visible step is hand-in, so the row uses `PROCESS_ISSUED` (`#86efac`). Hex registry unchanged.
- **Reuse next time**: Completion green is `visa2026-application-process-steps`. Do not map all `SUBMITTED_MIGRATION` rows to green.
- **Promote**: done → visa2026-application-process-steps

### 2026-10-24 — [+] Whole instance ListView row uses progress tint

- **Outcome**: positive
- **Context**: `Application_ListView_ViaMinistries` Fluent Dark — Progress/Result tinted, other columns stayed dark
- **What we tried**: Set `background-color: var(--dxbl-grid-row-bg) !important` on every `tr.visa-progress-row > td`, not only `lv-plain-cell`.
- **What worked / failed**: `--dxbl-grid-row-bg` on the `<tr>` alone does not paint DxGrid data cells; explicit `td` background is required.
- **Reuse next time**: When officers ask for “whole row” progress color, paint all `td`s; keep Progress/Result on the same variable (no white plate).
- **Promote**: pending

### 2026-09-25 — [+] Instance ListView row tint follows Fluent Dark

- **Outcome**: positive
- **Context**: `Application_ListView_ViaMinistries` and other `ApplicationProfileInstance` lists (`visa-progress-row`, `lv-plain-cell`, result chips, progress stepper)
- **What we tried**: Keep the registered pastel as the light-mode row. Under `.dxbl-theme-fluent-mode-dark`, mix `--visa-row-hue` 28% into `--dxds-color-surface-neutral-default-rest` and use theme text. Progress and result columns no longer force `#fff` / `#1b2430`.
- **What worked / failed**: Light pastels stay on the same classes. Dark mode was a light green/white grid because those hexes ignored the Fluent surface. `--bs-body-bg` is not the surface token.
- **Reuse next time**: Do not paint instance-list rows, chips, or the progress stepper with raw light hex when the shell is Fluent Dark. Add `--visa-row-hue` on any new `visa-progress-row--state-*` rule so the dark mix picks it up.
- **Promote**: pending

### 2026-08-14 — [+] Case workspace progress stepper uses registry tones for terminal outcomes

- **Outcome**: positive
- **Context**: Application workspace Overview + Progress tab (not ListView `[Appearance]`)
- **What we tried**: Map `PROCESS_ISSUED` / `PROCESS_REJECTED` / `PROCESS_CANCELLED` / `*_REVIEW_REJECTED` to `OutcomeKind` and CSS from `BO_STATE_COLORS.md` (Green T6, Red T6′, Red T6). Approved/completed stay mint green.
- **What worked / failed**: Unit tests for `ResolveOutcomeKind`. Build passed. Manual F5 pending.
- **Reuse next time**: Do not color workspace steppers from slot `done` alone; read the progress `State.Code`.
- **Promote**: pending

### 2026-11-12 — [+] ApplicationProfileInstance progress color filter tabs

- **Outcome**: positive
- **Context**: Every ApplicationProfileInstance ListView; filter by painted row color bucket
- **What we tried**: DxGrid `ToolbarTemplate` tab strip + `CollectionSource.Criteria` on NotMapped `ProgressColorTabKey` (Client data access mode)
- **What worked / failed**: Works with Client mode; counts taken with color criteria cleared; per-ListView localStorage; missing tab → Ähli
- **Prevent next time**: Prefer `ToolbarTemplate` over custom ListEditor for strip-above-grid; map SLA appearance back to primary state for bucket
- **Refs**: `docs/APPLICATION_PROFILE_LISTVIEW_PROGRESS_COLORS.md` §6; prototype `docs/prototypes/application-profile-instance-listview-process-color-tabs-prototype-dark.jpg`

### 2026-12-04 — [+] Person Intake passport rows are a custom DxGrid

- **Outcome**: positive
- **Context**: Person Intake Passports step (`PersonIntakeRecordStep`), not `Passport_ListView`
- **What we tried**: Class `[Appearance]` on `Passport` for the intake row colors
- **What worked / failed**: That grid does not read XAF appearance. Row class is set in `CustomizeElement` from `PersonIntakePassportListToneResolver`. Registry hues: cancelled `#f8d7da`, expired `#fecdd3`, expiring `#ffd8a8`, archived `#e9ecef`. Dark shell mixes the hue into the surface, same as invitation rows. Unit tests passed. Browser check was not run against a restarted host.
- **Reuse next time**: Color this grid in the razor component. Leave the severity-bucket `[Appearance]` for the other Passport lists.
- **Promote**: pending

### 2026-12-05 — [+] Person Intake passport state words

- **Outcome**: positive
- **Context**: Same Person Intake passport grid. Officers asked to read the state, not only the row color.
- **What we tried**: A Ýagdaýy column fed by `PersonIntakePassportListToneResolver.TextKey` (Ýatyryldy, Möhleti geçdi, Möhleti ýakynlaşýar, Öňki, Häzirki).
- **What worked / failed**: Unit test covers the five keys. Blazor build passed. The column is intake-only and sits after Galan gün.
- **Reuse next time**: Keep the words on the same tone as the row color. Do not add the column to other Passport lists unless asked.
- **Promote**: pending

### 2026-12-16 — [+] Ministrlige iberlen teal hex #40E0D0

- **Outcome**: positive
- **Context**: Application Profile Instance ListView approval-leg rows (N_REVIEW_STARTED / intermediate N_REVIEW_APPROVED / AT_THE_MINISTERY_N)
- **What we tried**: Officer asked for #40E0D0 (CSS Turquoise); registry had near-identical #3FE0D0.
- **What worked / failed**: Updated BoStateAppearanceColors, site.css .visa-progress-row--state-*, unit test + docs together.
- **Reuse next time**: Approval-leg teal is one shared hex across all ministry-sent codes; change registry + CSS + ApplicationProfileListViewProgressColorsTests in one pass.
- **Promote**: pending

### 2026-12-16 — [+] Ministrlige iberlen keeps full #40E0D0 under Fluent Dark

- **Outcome**: positive
- **Context**: Via Ministries ListView in Fluent Dark; officer compared muted mixed teal (white text) to reference #40E0D0 with dark text
- **What we tried**: Hex already #40E0D0 in registry/CSS; dark theme still applied color-mix(... 55%, surface) + theme ink
- **What worked / failed**: After the general mix rule, force approval-leg / AT_THE_MINISTERY_* rows to --dxbl-grid-row-bg: #40E0D0 and --visa-row-ink: #134e4a
- **Reuse next time**: Changing a progress hex is not enough in Fluent Dark — check whether the officer wants the unmixed pastel (exempt from the 55% mix)
- **Promote**: pending
