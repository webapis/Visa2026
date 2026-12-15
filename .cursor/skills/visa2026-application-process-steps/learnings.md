# Application process steps — learnings (append-only)

Read **before** step-visibility or completion work; **append** after a verified change. Promotion rules: [MATURITY.md](./MATURITY.md).

Neighbor logs when the fix landed there:

- Timeline / hidden Issued: [visa2026-application-progress/learnings.md](../visa2026-application-progress/learnings.md)
- `ProgressSteps` seed and chips: [visa2026-application-profile/learnings.md](../visa2026-application-profile/learnings.md)
- List row hex: [visa2026-bo-state-colors/learnings.md](../visa2026-bo-state-colors/learnings.md)

---

## Entries


### 2026-12-15 — Invitation % ignores visa; Rejection people excluded from required results

- **Symptom / ask**: Case `9/-1814` (Çakylyk Almak) showed ~55% after CO with invitation 1/2, rejection 1, visa 0/2. Officer: invitation apps must not score visa in the percent; a person on Rejection must not keep invitation/visa expected open. Follow-up: same Rejection exclusion on **every** profile for visa / WP / border zone / location (not invitation-only).
- **Fix**: Phase 2 completion % uses `RequiredChipKeys` (same as green gate — invitation omits visa). `RequiredResultRosterPersonIds` / ListView chips / Result tiles / `FillIssuedDetails` / passport-wait exclude Rejection people from all required produce types; Rejection chip still counts them.
- **Test**: `After_gate_invitation_profile_ignores_visa_in_phase2`, `Invitation_application_percent_ignores_visa_and_scores_rejection_shrunk_invitation`, `Visa_and_work_permit_percent_excludes_rejected_people_from_required_chips`, `Border_zone_percent_excludes_rejected_people_from_required_chips`, `RequiredResultRoster_removes_rejected_people_but_rejection_coverage_keeps_them`, `RequiredResultRoster_excludes_rejected_from_visa_work_permit_and_border_zone_coverage`.
- **Prevent**: Do not score all non-optional chips for % when the green gate already drops visa on invitation profiles. Do not use Seretmezlik-only `RosterPersonIds` for required-result expected. Do not shrink Rejection coverage when excluding rejected people from required chips.
- **Cross-skill**: visa2026-application-profile, visa2026-bo-state-colors

### 2026-12-14 — Registration Issued-only (Office off) + Office auto-advance

- **Symptom / ask**: Registration profiles should show only Issued; Office off; complete/green at PROCESS_ISSUED; existing Office registration instances auto-treated as Issued.
- **Fix**: Calik `ProgressSteps` office=false / issued=true for 8 Registration codes; matrix doc updated; first-state + timeline Issued-only path; `RegistrationOfficeToIssuedMigrationUpdater` appends PROCESS_ISSUED for Office/empty registration instances after catalog seed.
- **Test**: `DirectMigration_Registration_IssuedOnly_StartsAtProcessIssued`, `Build_DirectMigration_Registration_IssuedOnly_ShowsIssuedAsFirstStep`, `Resolve_registration_issued_is_green`.
- **Prevent**: Do not treat Seretmezlik (Office off, Issued off → Submitted) the same as Registration Issued-only. Do not auto-promote mid-pipeline Submitted/ReviewStarted registration rows.
- **Cross-skill**: visa2026-application-profile, visa2026-bo-state-colors
### 2026-12-01 — Change invitation stays yellow at CO until the new invitation is issued

- **Symptom**: `change_invitation` at `PROCESS_STARTED` (CO belgisi alyndy) stayed yellow after the new invitation was added. A first pass painted every Change row green as soon as the CO number was saved.
- **Decision**: CO belgisi alyndy stays yellow. Green uses the same produce-flag chips as an invitation application (`ApplicationWorkspaceViaMinistryIssuanceGreenGate`), including a direct change profile. A profile that produces an invitation ignores visa. Stored step stays `PROCESS_STARTED`.
- **Test**: `Resolve_change_invitation_at_as_number_stays_yellow_until_the_invitation_is_issued`, `Resolve_change_invitation_turns_green_when_the_invitation_is_issued`. Not run — the module test build was stopped.
- **Prevent**: Do not paint Change green from `PROCESS_STARTED` alone.
- **Cross-skill**: visa2026-bo-state-colors

### 2026-11-26 — Seretmezlik list row green at hand-in

- **Symptom**: Seretmezlik instances on the Direct list stayed the submitted yellow (`#FFF59D`) after **Migrasiýa gullugyna tabşyryldy** was done.
- **Cause**: `CompletedRouteAppearance` already mapped a terminal hand-in to `PROCESS_ISSUED`, then the submitted-yellow branch overwrote it.
- **Fix**: `IsCompleteAtHandIn` wins before the submitted yellow. Stored step stays `SUBMITTED_MIGRATION`. Profiles that still show Issued stay yellow at hand-in.
- **Test**: `Resolve_seretmezlik_hand_in_is_green`, `Resolve_submitted_stays_yellow_when_a_later_step_is_still_visible`.
- **Prevent**: Do not paint every `SUBMITTED_MIGRATION` row green. Only when hand-in is the last visible step.
- **Cross-skill**: visa2026-bo-state-colors

### 2026-11-26 — Completion rule locked; code still narrower

- **Decision**: A producing profile (invitation, work permit, visa, border zone, or work-permit location) is complete when the last visible process step is reached and every required result is filled for every person. An invitation profile does not wait on visa. A profile that produces none of those is complete at its last visible step (registration and cancellation/business trip at Issued, change at Migration / AS, Seretmezlik at Submitted). `extend_visa_wp` stays complete at visa-window day 0 when every work permit is in, even if visas are missing. Rejected and cancelled turn green on the list and in the workspace once that outcome is latest. Report Dashboard colors stay unchanged.
- **Code**: Seretmezlik list green at hand-in shipped later the same day. `ApplicationWorkspaceViaMinistryIssuanceGreenGate` still greens only Via Ministries at `PROCESS_STARTED` with chips N/N, plus the `extend_visa_wp` day-0 case. Direct producers and rejected/cancelled green are not implemented.
- **Prevent**: Do not treat the green gate as already matching the full rule. Do not drop the Migration / AS node when Issued is hidden.
- **Cross-skill**: visa2026-application-profile, visa2026-bo-state-colors, visa2026-application-progress
