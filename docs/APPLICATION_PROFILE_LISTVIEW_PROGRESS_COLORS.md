# Application Profile Instance — ListView progress row colors

> **Status:** **Implemented.** Canonical officer coloring strategy for **Application Profile Instance** ListViews (registry, CSS, precedence, Turkmen labels).
>
> **Related:** [`APPLICATION_LISTVIEW_STATE_COLORS.md`](APPLICATION_LISTVIEW_STATE_COLORS.md) (history / wiring), [`BO_STATE_COLORS.md`](BO_STATE_COLORS.md) (global registry), skill [`visa2026-bo-state-colors`](../.cursor/skills/visa2026-bo-state-colors/SKILL.md).

---

## 1. Purpose

Each ListView row background shows **where the case is in processing now**, from the **latest** `ApplicationProgress` step (plus a few ListView-only overrides such as Via Ministries issuance green and last-approval blue).

Turkmen labels below are the officer-facing names used in seed / localization (`LookupCatalogStrings`, `application-state.json`).

---

## 2. Palette (Turkmen)

| Officer label (tk) | Progress / appearance code | Background | Text |
|--------------------|----------------------------|------------|------|
| **Ofisde** | `IS_BEING_PREPARED` / `AT_OFFICE` | `#FEDEAF` | `#7c4a03` |
| **Ministrlige iberlen** · ara ylalaşyklar | `N_REVIEW_STARTED`, intermediate `N_REVIEW_APPROVED`, `AT_THE_MINISTERY_N` | `#40E0D0` | `#134e4a` |
| **Ministrlikden çykan** | Last-leg `N_REVIEW_APPROVED` → ListView code `LAST_APPROVAL_COMPLETE` | `#4169E2` | `#ffffff` |
| **Migrasiýa gullugyna tabşyryldy** | `SUBMITTED_MIGRATION` | `#FFF59D` (light yellow) | `#854d0e` |
| **CO belgisi alyndy** | `PROCESS_STARTED` | `#FED700` (darker yellow) | `#1a1a1a` |
| **Resmileşdirildi** | `PROCESS_ISSUED` (also Via Ministries green gate) | `#86efac` | `#15803d` |
| **Garşylyk berildi** · **Ministrlikden gelmedi** | `PROCESS_REJECTED` / `N_REVIEW_REJECTED` | `#fca5a5` | `#b91c1c` |
| **Ýüz tutma ýatyryldy** | `PROCESS_CANCELLED` | `#fecaca` | `#991b1b` |

**Yellow pair rule:** Submitted→migration stays **lighter** (`#FFF59D`); AS/CO received stays **darker** (`#FED700`) so the two steps stay distinguishable.

---

## 3. Precedence (ListView appearance)

Resolved in `ApplicationListViewDisplayState.Resolve`. Milestone colors **override** SLA tint for forced steps:

1. **Produce-flag green** — latest is `PROCESS_STARTED` **and** the Result chips for what the profile wizard produces are complete → paint as `PROCESS_ISSUED` (`ApplicationWorkspaceViaMinistryIssuanceGreenGate`). The chips follow Produce invitation, work permit, visa, border zone, and work-permit location. A profile that produces an invitation ignores the Visa chip. The same rule covers via-ministry invitation applications and direct change invitation. **CO belgisi alyndy** stays yellow until those chips are N/N. **Wiza we Iş Rugsatnamasyny Uzaltmak** (`extend_visa_wp`) is also green when every work permit is in and the visa-issue counter is **0 gün** while visas are still missing. The counter and the Wiza pill stay amber. The stored step stays **CO belgisi alyndy**. Report Dashboard is unchanged.
2. **Hand-in is the last visible step** — Seretmezlik (Issued hidden; hand-in is terminal) at `SUBMITTED_MIGRATION` → paint as `PROCESS_ISSUED` (`#86efac`). The stored step stays **Migrasiýa gullugyna tabşyryldy**. Profiles that still show a later step stay on the submitted yellow.
3. **CO belgisi alyndy** — `PROCESS_STARTED` → `#FED700`
4. **Migrasiýa gullugyna tabşyryldy** — `SUBMITTED_MIGRATION` → `#FFF59D`
5. **Ministrlikden çykan** — last ministry leg `N_REVIEW_APPROVED` → `LAST_APPROVAL_COMPLETE` → `#4169E2`
6. **Approval-leg teal** — other `N_REVIEW_STARTED` / intermediate `N_REVIEW_APPROVED` / `AT_THE_MINISTERY_N` → `#40E0D0`
7. **Ofisde peach** — `IS_BEING_PREPARED` / `AT_OFFICE` → `#FEDEAF`
8. Else SLA / completed-route appearance (warning / overdue / other registry codes)

All reject outcomes share one red (`#fca5a5`). Cancelled stays the lighter coral (`#fecaca`).

---

## 4. Code touchpoints

| Layer | Location |
|-------|----------|
| Precedence + CSS class | `Visa2026.Module/BusinessObjects/ApplicationListViewDisplayState.cs` |
| Last-approval / approval-leg helpers | `Visa2026.Module/BusinessObjects/ApplicationProgressLegCodes.cs` |
| Via Ministries green gate | `Visa2026.Module/Services/ApplicationWorkspace/ApplicationWorkspaceViaMinistryIssuanceGreenGate.cs` |
| Hex / XAF registry | `Visa2026.Module/Appearance/BoStateAppearanceColors.cs` |
| Blazor row CSS | `Visa2026.Blazor.Server/wwwroot/css/site.css` (`.visa-progress-row--state-*`) |
| Turkmen state names | `LookupCatalogStrings.json`, `LookupCatalogs/application-state.json` |

---

## 5. Changelog

| Date | Note |
|------|------|
| 2026-11-12 | Strategy captured: palette, Turkmen labels, precedence, yellow pair contrast (`#FFF59D` vs `#FED700`), Ministrlikden çykan blue, Ministrlige iberlen rename |
| 2026-11-12 | Applied: palette/precedence wired; last-approval ListView label Ministrlikden çykan; unit tests lock hex + Resolve |
| 2026-11-16 | `extend_visa_wp`: list row turns green at visa-window day 0 with visas still missing. Controls stay amber. Stored step stays CO belgisi alyndy |
| 2026-11-26 | Seretmezlik list row turns green when the latest step is Migrasiýa gullugyna tabşyryldy (hand-in is the last visible step). Stored step unchanged |
| 2026-12-01 | Produce-flag green (the invitation-application rule) also applies on a direct route. CO belgisi alyndy stays yellow until the wizard’s produce chips are N/N |
| 2026-12-16 | Case Workspace progress commit notifies open instance ListViews (`ProgressChanged`) so row tint updates without Refresh |
| 2026-12-16 | Ministrlige iberlen / approval-leg teal `#40E0D0` (was `#3FE0D0`) |
| 2026-12-16 | Ministrlige iberlen rows keep full `#40E0D0` + `#134e4a` ink under Fluent Dark (no 55% surface mix) |

## 6. Color filter tabs (ListView)

Above every Application Profile Instance ListView grid:

- **Ähli** always; color buckets for the ListView route always visible (count may be **0**; empty grid when selected)
- **Direct migration** ListView (`Application_ListView_DirectMigration` / Ylalaşyk zerur bolmadyk): hides **Ministrlige iberlen** and **Ministrlikden çykan**; Via Ministries and other instance lists keep the full strip
- One tab **per painted color** (swatch + Turkmen label + count) — **no** Cancelled / Ýüz tutma ýatyryldy tab (cancelled rows stay under Ähli)
- **Last tab** is the officer watch list: Turkmen **Ýörite gözegçilik**, Turkish **Özel takip**, English **Special follow-up**, Russian **Особый контроль**. It lists instances whose case-header switch is on, at any progress step. Those rows keep their progress color on the other tabs. The switch does not change the step, the row color, or notifications.
- Filter uses `ProgressColorTabKey` (Via Ministries green gate and Ministrlikden çykan included). The watch tab filters `IsSpecialFollowUp = True` instead.
- **Garşylyk berildi** = Application Result has **≥1** `Rejection` header (not progress-rejected alone)
- Remembers last tab **per ListView id** in browser `localStorage`; unknown key → fall back to **Ähli**
- Left nav (Via ministry / Direct migration) unchanged
- **Gözleg/Search** tab: appears when searching (auto-selected); count = matches across all colors; clearing the box keeps Search at 0 until a color tab is chosen; color tabs stay visible
- **State** column (`ProgressColorTabDisplay`): same labels as the color tabs (Ofisde, Resmileşdirildi, …); sortable by **tab / process-step order** (not alphabet; cancelled after last color tab); shown **only on Ähli**, immediately before **State preview**

| Layer | Location |
|-------|----------|
| Bucket map / labels | `ApplicationProfileInstanceProgressColorTab` |
| BO key | `ApplicationProfileInstance.ProgressColorTabKey` / `ProgressColorTabDisplay` (Ähli State column) |
| UI + criteria | `ApplicationProfileInstanceProgressColorTabsController` + `ApplicationProfileInstanceProgressColorTabs.razor` |
| Persistence | `wwwroot/js/progress-color-tabs.js` |

Prototype: [`docs/prototypes/application-profile-instance-listview-process-color-tabs-prototype-dark.jpg`](prototypes/application-profile-instance-listview-process-color-tabs-prototype-dark.jpg)

| 2026-11-12 | Color filter tabs: per-ListView localStorage, Ähli fallback, one tab per painted color |
| 2026-11-12 | Always show zero-count color tabs (incl. Rejected/Cancelled); click keeps filter / empty grid |
| 2026-11-16 | Drop Cancelled tab; Garşylyk berildi = ≥1 Application Result Rejection |
| 2026-11-17 | Last tab Ýörite gözegçilik / Özel takip: case-header switch, any progress step |
| 2026-11-27 | Ähli-only sortable **State** column (ProgressColorTabDisplay) before State preview |
| 2026-11-28 | State sort uses tab strip order via `ProgressColorTabSortOrder` (cancelled after last color tab) |
| 2026-12-14 | Direct migration ListView hides ministry approval color tabs |
