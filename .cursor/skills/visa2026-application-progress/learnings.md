# Application progress — learnings (append-only)

Read **before** progress/approval work; **append** after verified fixes. Promotion rules: [MATURITY.md](./MATURITY.md).

---

## Entries

### 2026-12-28 — Advance showed "A second operation was started on this context instance"

- **Symptom**: Case Workspace Advance showed the red EF Core banner about concurrent use of one `DbContext`.
- **Evidence (prod `10.100.128.26`, `docker logs visa2026-prod-app-1`)**: `AuditData` shows case 2513 saved three steps at 10:34:25.120, 10:34:59.496 and 10:35:21.957 UTC. EF logged this error 226, 174 and 205 ms after each save. Case deletes at 10:29 and 11:20 UTC logged `The current thread is not associated with the Dispatcher` with the full path `DeleteCaseAsync` → `NotifyDeleted` → `RefreshList` → another session's grid. The EF entries carry only the top frame, so no trace names the Advance handler itself. `ApplicationRuntimeLogs` had 0 rows on prod: `ApplicationRuntimeLogBackgroundService` logs persistence failures at Debug only.
- **Cause**: `ApplicationProfileInstanceListDisplayHub` and the singleton list notifier are process-wide, and their handlers ran inline on the advancing officer's thread. Each officer's open list then queried its own `ObjectSpace` from that foreign thread. When the list owner was loading data at the same moment, EF threw. `ApplicationProfileInstanceProgressColorTabsController` had no guard, so the exception reached the Advance `catch` after `CommitChanges` and before the case reload. Likely also the source of the 2026-12-23 stale step.
- **Fix**: `OwnerCircuitDispatcher` captures the list's circuit on activation. The three instance-list controllers post their progress, delete, and special-follow-up reactions to it, and a failed list refresh is logged instead of thrown.
- **Officer**: Redeploy Module + Blazor. Before that, a case showing this banner after Advance has probably saved the step: close and reopen the case before advancing again.
- **Prevent**: A handler of a static or singleton event must not touch a View or ObjectSpace directly. Post through `OwnerCircuitDispatcher`.
- **Verify**: `OwnerCircuitDispatcherTests` and `OfficerShellCaseProgressAdvanceGuardTests`; Blazor host isolated build (session advctx01). Not reproduced or clicked in the running app.
- **Cross-skill**: visa2026-bo-state-colors (list refresh after progress)

### 2026-12-23 — Stale Advance after list refresh showed “already recorded” as a crash

- **Symptom**: Prod Case Workspace Advance saved the step, then the open dialog still showed that step as current. The next Advance showed the red banner `Bu ösüş ädimi eýýäm ýazga alyndy…`. Officers treated it as a crash. Close and reopen cleared it.
- **Cause**: After commit, list auto-refresh (`NotifyListProgressChanged` / `CollectionSource.Reload`) raced the case reload. The first save was already in the database. A second Advance sent the same state code, and `DescribeNotAllowed` returned `ProgressAlreadyRecorded`.
- **Fix**: When the chosen code already matches the latest row, Advance returns `AlreadyAtStep` (success, no new row). The case dialog reloads and the red banner is not shown. Real illegal transitions still fail.
- **Officer**: Redeploy Module + Blazor. Advance a step. If the dialog stays on the same step, click Advance again — the timeline should move to the next step with no red banner.
- **Prevent**: Do not show `ProgressAlreadyRecorded` for a stale retry of a step that is already saved. Still refresh the open case so the officer sees the next step.
- **Verify**: `OfficerShellCaseProgressAdvanceGuardTests` 10 passed; Blazor host isolated build succeeded (session alreadyrec1). Not clicked in the running app.
- **Cross-skill**: visa2026-bo-state-colors (list refresh after progress)

### 2026-12-18 — Advance date before previous showed raw DateCannotBeBeforePrevious key

- **Symptom**: Progress Advance with a date earlier than Office preparation (e.g. 17.12 after 18.12) showed red banner `ApplicationProfileInstanceProgress.DateCannotBeBeforePrevious` instead of a localized field message; Exceptional date could not bypass TransitionHelper.
- **Cause**: (1) `ApplyDateBounds` skipped `EarliestDate` on the current Advance slot (`CanCorrectDate=false`), so client/server `StepDates` never saw a preceding bound and only TransitionHelper rejected. (2) TransitionHelper looked up `ApplicationProfileInstanceProgress.*` keys that are catalogued as `ApplicationProgress.*`. (3) TransitionHelper ignored `ExceptionalDate`.
- **Fix**: Always set chronological bounds on every timeline step; TransitionHelper uses `ApplicationProgress.*` keys and skips the before-previous check when `ExceptionalDate` is true.
- **Officer**: Rebuild Module, hard-refresh. Enter a date before the previous step — red field + localized on/after message; turn on Exceptional date to allow it; Advance then succeeds.
- **Prevent**: Do not gate Advance date bounds on `CanCorrectDate`. Keep TransitionHelper message keys aligned with `ApplicationProgress.*` catalog entries.
- **Verify**: `DateBeforePrevious_IsRejectedUnlessExceptional`, `Finished_step_dates_stay_between_neighbors…`, `SameDayNextStep…` passed (session progdate1a2b).
- **Cross-skill**: —

### 2026-12-17 — Advance showed InvalidForRoute for a Result the Progress UI still offered

- **Symptom**: Prod Case Workspace (Türkmenenergo Tabşyryldy → Ylalaşyldy) showed Turkmen `ApplicationProgress.InvalidForRoute` on Advance.
- **Cause**: (1) `LoadApplicationForAdvance` caught Include failures (often progress file columns) and fell back to bare `GetObjectByKey` with an empty `ProgressHistory`, so allowed-next looked like a first step while the UI still had ministry Result options. (2) Stale double-advance / missing `ApplicationState` row reused the same generic message.
- **Fix**: Tiered load (full → core without files → hydrate history); resolve latest like the timeline (`LatestProgress` fallback, attach into history); specific messages — refresh required, already recorded, catalog missing, or `InvalidTransition` with from→to. Helper `OfficerShellCaseProgressAdvanceGuard`.
- **Officer**: Redeploy Module. If Advance still fails, the banner should say close/reopen, already recorded, missing state code, or `1_REVIEW_STARTED → 1_REVIEW_APPROVED` — not the generic route line.
- **Prevent**: Do not map every Advance failure to `ApplicationProgress.InvalidForRoute`. Do not let file-include schema errors strip progress history.
- **Verify**: `OfficerShellCaseProgressAdvanceGuardTests` 8 passed (session progadv7a2b).
- **Cross-skill**: —

### 2026-12-17 — Auto list color still failed after singleton + grid.Reload

- **Symptom**: Progress advance still required manual ListView Refresh for row tint.
- **Cause**: TabbedMDI OnDemand unmounts the list grid during Case Workspace; `grid.Reload` no-ops; `OnViewControlsCreated` does not re-run on tab return. DI notify alone was also fragile.
- **Fix**: `ApplicationProfileInstanceListDisplayHub` (static); ListView uses `CollectionSource.Reload` (same as toolbar Refresh); remount flush via `ComponentInstanceCaptured`; `RefreshViewOnTabFocus=True` in `Model.xafml`.
- **Officer**: Stop F5, rebuild, hard-refresh (model change). Keep Applications list open, change progress on a case, click the list tab — color should update without pressing Refresh.
- **Prevent**: Do not treat `DxGrid.Reload` as sufficient while the list tab is inactive.
- **Verify**: Isolated build 0 errors (session proglive9e3f). Not clicked in the running app.

### 2026-12-17 — List color still needed Refresh after first ProgressChanged fix

- **Symptom**: After advance/revert in Case Workspace, Applications via ministry row stayed on the previous tint until Refresh.
- **Cause**: (1) Scoped list notifier — workspace `NotifyProgressChanged` and ListView subscribe were different instances. (2) `ObjectSpace.Refresh` / `ReloadObject` without invalidating NotMapped `ListRowCssClass`. (3) DxGrid `CustomizeElement` not re-run without `grid.Reload()`; TabbedMDI OnDemand can unmount the grid during the event.
- **Fix**: Singleton notifier + pending drain on list remount; Blazor `ApplicationProfileInstanceListProgressDisplayRefreshController` reloads, preloads, `grid.Reload()`; Module path invalidates display cache.
- **Officer**: Stop F5, rebuild, hard-refresh. Keep the list open, change progress on a case, switch back — row color and color-tab counts should match without Refresh.
- **Prevent**: Do not rely on `ObjectSpace.Refresh` alone for Blazor progress row CSS; do not register the cross-view list notifier as scoped.
- **Verify**: Isolated build 0 errors (session proglive8d2e). Not clicked in the running app.

### 2026-12-16 — List row color after progress without Refresh

- **Symptom**: Advancing or reverting progress in Case Workspace left the Applications via ministry ListView row on the previous progress tint until the officer clicked Refresh.
- **Cause**: Progress saves use a fresh ObjectSpace; the ListView ObjectSpace never saw Commit, so `ListRowCssClass` stayed cached.
- **Fix**: `NotifyProgressChanged` after Advance / Revert / SaveMigrationSubmission / SaveStepDraft in both workspace property editors; list deleted-refresh controller refreshes the ListView ObjectSpace; color-tab strip rebuilds counts.
- **Officer**: Rebuild and hard-refresh. Keep the list open, open a case, advance progress, switch back to the list tab — the row background should match the new step without Refresh.
- **Prevent**: Do not assume ListView ObjectChanged covers Case Workspace progress writes.
- **Verify**: Isolated build 0 errors (session proglist7c4a). Not clicked in the running app.

### 2026-12-11 — Save stayed off until the officer left the field

- **Symptom**: On a case, Save stayed disabled while the caret was still in a date or a case-summary box. A partial date such as `20. 2026` and a finished date such as `20.10.2026` both waited for tab.
- **Cause**: The date mask commits when the field loses focus, and that event does not bubble. Case-summary text used the blur event.
- **Fix**: Each keystroke in a date is read from the mask. A complete date updates the value immediately. An incomplete date still enables Save; Save then stays on the case and asks for `dd.MM.yyyy`. Case-summary text enables Save on each character.
- **Officer**: Stop F5, rebuild, and hard-refresh. Open a step, change the date without leaving the box. Save enables on the first changed digit.
- **Prevent**: Do not enable the case ribbon Save only from a date's blur callback.
- **Verify**: Isolated build 0 errors (session stepsave). Not clicked in the running app.

### 2026-12-11 — Save replaced the ribbon with empty buttons

- **Symptom**: Clicking Save on a case turned New, Save, Save and Close, Delete, and Close into empty grey squares while the write finished.
- **Cause**: The ribbon was rebuilt whenever save started or the dirty flag changed. DevExpress paints that rebuild as empty items.
- **Fix**: The ribbon stays mounted. The clicked Save or Save and Close button shows a spinner, and the other buttons stay as they are.
- **Officer**: Rebuild and hard-refresh. Edit a step, click Save. The case and the other ribbon buttons stay put, and Save shows a spinner until the pill says Saved.
- **Prevent**: Do not put the save-busy flag in the ribbon `@key`.
- **Verify**: Isolated build 0 errors (session stepsave). Not clicked in the running app.

### 2026-12-11 — Approval number sat beside the date on a process step

- **Symptom**: On every process step, the Approval number label sat to the right of the date and Exceptional date, and the value field dropped onto the next row.
- **Cause**: `.ct-prog-advance` was a wrapping row, so the label was a flex item beside the date stack.
- **Fix**: That form is a vertical stack. The approval number, and the other step fields, sit full width under the date.
- **Officer**: Hard-refresh. Open a step. Approval number is the next field under Exceptional date, label above the box.
- **Prevent**: Do not put `.ct-prog-advance` in a row with the toolbar actions. The action rows are separate.
- **Verify**: CSS only. Not clicked in the running app.

### 2026-12-11 — Open process step stayed open when its header was clicked

- **Symptom**: A finished step opened for editing (date, exceptional date, files, Cancel) did not collapse when its header was clicked.
- **Cause**: The accordion stays open while the pen editor is active, so clearing the open key left the panel expanded.
- **Fix**: A header click on the open step leaves the editor and collapses the panel. Unsaved edits in that editor are dropped, the same as Cancel.
- **Officer**: Rebuild and hard-refresh. Open a finished step, then click its header. The form closes and the row shows only the title.
- **Prevent**: Do not treat “keep the editor mounted” as “ignore the header click.”
- **Verify**: Isolated build 0 errors (session stepsave). Not clicked in the running app.

### 2026-12-11 — One case save, and the case stays on screen

- **Symptom**: Adding, replacing, or removing a step file wrote immediately. The step still had its own Save changes button, and the migration backfill form had Save submission. After a write, the open case was replaced by the opening screen.
- **Cause**: File changes called `ChangeFile` and committed on their own. `LoadWorkspaceAsync` defaulted to the opening skeleton, which destroys the case window.
- **Fix**: The case ribbon Save and Save and Close are the only writers for later step edits: date, exceptional date, numbers, staged file add/replace/remove, a missing-letter upload, and the migration backfill. Cancel and Discard drop that draft, including chosen files. Advance, Revert, Delete, and link/unlink stay their own confirmed actions. A refresh of a case that is already open does not show the opening screen, and the pen editor stays open. The opening screen is only for the first open of a case.
- **Officer**: Stop F5, rebuild, hard-refresh. On a finished step, add or remove a file and change the date. The ribbon Save turns on, and the file is not stored until Save or Save and Close. The case must stay put: no opening screen, the step stays open, and scroll stays where it was. Advance still moves the case forward without that opening screen.
- **Prevent**: Do not commit a process-step edit from the control that changed. Do not pass the opening-skeleton flag when refreshing a case that is already on screen.
- **Verify**: Isolated build 0 errors (session stepsave). Not clicked in the running app; F5 was still the previous build.

### 2026-12-11 — Pen-edit on a process step did not enable Save

- **Symptom**: On a finished process step, turning on Exceptional date or changing the date, approval number, submission number, or process number left the case ribbon Save disabled. Save and Close closed the case and dropped the edit.
- **Cause**: Those fields lived only in the step editor. The ribbon dirty flag watched case-summary fields. Save and Close skips the write when that flag is clear.
- **Fix**: The step editor reports a draft. The ribbon Save and Save and Close send it through `CorrectStep`, including the date still in the mask. `CorrectStep` calls `SetModified` on the progress row so a later bool or date is in the commit. Cancel and Discard drop the draft. The step stays open while it is being edited.
- **Officer**: Stop F5, rebuild, hard-refresh. Open a case, edit a finished step, turn on Exceptional date, change the date, and click Save. The pill returns to Saved and the date stays after reopen. Save and Close writes, then leaves.
- **Prevent**: Do not keep pen-edit values only inside the step component. The case ribbon is the save for later updates of a step. Advance is still the button that moves the current step forward. File add, replace, and remove still write when chosen.
- **Verify**: Isolated build 0 errors (session stepsave). Not clicked in the running app.

### 2026-11-18 — Invitation CO step vanished on green (Resmileşdirildi)

- **Symptom**: Via-ministry **Çakylyk Almak** showed **CO belgisi alyndy** while on that step, but after deploy the CO/AS node disappeared for green **Resmileşdirildi** cases (and looked missing once `PROCESS_ISSUED` was in history).
- **Cause**: `ProgressSteps` hide Issued/Rejected/Cancelled for via-ministry issuance. `IsHiddenSavedLastStep` then dropped the entire migration/CO node whenever latest migration row was `PROCESS_ISSUED` / rejected / cancelled.
- **Fix**: Stop dropping the CO/AS node when outcome steps are hidden; keep it `done` and still show the process number (from `PROCESS_STARTED` or `Application.ProcessNumber`).
- **Officer**: Redeploy Module, hard-refresh. Open a green Invitation instance — Progress still lists **CO belgisi alyndy** with the CO number.
- **Prevent**: Do not hide the AsNumber timeline node just because Issued is off; Issued off means no separate Issued step, not "erase CO after formalization".
- **Test**: `Build_ViaMinistry_HiddenIssued_KeepsAsNumberAfterProcessIssued`.
- **Cross-skill**: visa2026-application-profile


### 2026-11-18 — Direct Change CO step hid the CO Number field

- **Symptom**: **Çakylygy üýtgetmek** showed **CO belgisi alyndy** but no **CO belgesi** input. Via-ministry templates already recorded CO via `PROCESS_STARTED`.
- **Cause**: Change profiles hide Issued/Rejected/Cancelled in `ProgressSteps`. Direct transitions then had no edge from hand-in except Cancelled, so Advance never selected `PROCESS_STARTED`/`PROCESS_ISSUED` and `ShowProcessNumberOnAdvance` stayed false.
- **Fix**: When Direct Issuance/Change has outcome steps hidden, allow hand-in → `PROCESS_STARTED` and treat that node like via-ministry CO-only Advance (require CO, no Result picker). Issued-visible Direct Change still goes hand-in → `PROCESS_ISSUED`.
- **Officer**: Rebuild Module, hard-refresh. On Change Invitation after hand-in, CO step shows **CO belgesi**; Advance saves the number.
- **Prevent**: Do not leave Direct Change with Mig on and Issued off without a `PROCESS_STARTED` edge.
- **Test**: `Build_DirectChange_HiddenOutcomeSteps_RequiresCoNumber_ViaProcessStarted`, `DirectChange_HiddenOutcomeSteps_HandInGoesToProcessStarted` passed.
- **Cross-skill**: visa2026-application-profile

### 2026-11-17 — Seretmezlik hand-in locked when Office is hidden

- **Symptom**: Seretmezlik Progress showed only **Migrasiýa gullugyna tabşyryldy** as **Garaşylýar** (locked), subtitle still **Ofisde taýýarlyk**, and the standing Advance hint said terminal even though the case had no progress yet.
- **Cause**: Excel/`ProgressSteps` set Office `Visible=false`. Timeline still treated the case as at-office, so the submission slot stayed `pending`. No current step hosted Advance options, so standing Advance fell back to **TerminalBlocked**.
- **Fix**: When Office is hidden and the case is still at office, make the submission step `current`. For DirectEndsAtMigrationSubmission profiles with Office off, first allowed advance is `SUBMITTED_MIGRATION` (not leave-office `1_REVIEW_STARTED`).
- **Officer**: Rebuild Module, hard-refresh. Open a new Seretmezlik case on Progress — hand-in is open with Advance; complete it with date/file as usual.
- **Prevent**: Do not leave submission `pending` behind a hidden Office step. Do not show TerminalBlocked when Advance options exist but no visible current step hosts them.
- **Test**: `Build_DirectHandIn_OfficeHidden_SubmissionIsCurrentWithAdvance` passed.
- **Cross-skill**: visa2026-application-profile

### 2026-11-07 — Progress date must be on/after preceding step

- **Need**: Advance/pen-edit dates earlier than the previous step broke the timeline with no clear field error.
- **Fix**: Validate against preceding (and following) step bounds; same day allowed. Red border + `DateOnOrAfterPrecedingStep` message naming the previous step. Blocks Advance/Save. Live on Advance when order is broken.
- **Officer**: Rebuild, hard-refresh. On Türkmenenergo enter a date before Office preparation — red border and message with Office name; Advance stays blocked until fixed.
- **Prevent**: Do not allow Advance/Save with date before preceding step without field-level feedback.
- **Cross-skill**: visa2026-application-profile

### 2026-11-07 — Pen-edit Progress form matches Advance shell

- **Need**: Pen-edit on finished steps showed a sparse Result number / Date / Save layout unlike the Advance form (Current state / Started on / SLA / Date / CO / files). Officers found it confusing.
- **Fix**: `OfficerShellProgressStepCorrection` uses the same `ct-prog-detail` + `ct-prog-advance` shell. Date, Result number, submission number, CO number, and files stay editable; Save + Revert to here stay on pen-edit. `CorrectStep` can update ProcessNumber.
- **Officer**: Stop F5, rebuild, hard-refresh. Open a finished ministry or CO step, click pen — layout matches Advance; Save keeps changes; Revert to here still available.
- **Prevent**: Do not keep a second sparse correction UI for pen-edit.
- **Cross-skill**: visa2026-application-profile

### 2026-11-07 — Via-ministry CO step for Border Zone / Work Location

- **Need**: Serhet Ýaka (and other AS-step profiles that do not produce Inv/WP/Visa) hid **CO belgesi**. Via-ministry Netije showed when outcome steps were off in ProgressSteps. Subtitle **AS (CO) belgisine garaşylýar** was unwanted.
- **Fix**: `ShowProcessNumber` / `RequireProcessNumberWhenProducingIssuedDocuments` include `ProduceBorderZone` and `ProduceWorkLocation`. Via AS step with Issued/Rejected/Cancelled hidden: no Result dropdown, require CO, Advance → `PROCESS_STARTED` then node done. Labels: **CO belgesi** / **CO belgisi alyndy**; drop awaiting subtitle.
- **Officer**: Stop F5, rebuild, hard-refresh. On Serhet Ýaka at **CO belgisi alyndy**, enter CO, Advance — no Netije. Invitation/WP/Visa unchanged for CO visibility.
- **Prevent**: Do not gate CO only on ProduceInvitation/WP/Visa. Do not show Result when ProgressSteps hide outcome keys.
- **Cross-skill**: visa2026-application-profile

### 2026-11-06 — Advance progress keeps the case on screen

- **Need**: Advance progress replaced the case workspace with the opening skeleton, so the officer lost the section and form for a few seconds. The button also gave no sign that the save was still running.
- **Fix**: Advance reloads the snapshot with `showLoading: false` and leaves the workspace mounted. While the save runs, the form button and the rail button switch to **Advancing…** with a spinner and a moving bar (`is-busy`). A second click queued during the save is ignored.
- **Officer**: Stop F5, rebuild, hard-refresh. Advance from the progress form or the right rail. The case stays put; the button reads Advancing… until the next step appears.
- **Prevent**: Do not set `IsLoading` / `WorkspaceLoading` after Advance. Do not leave the Advance button looking idle while the save is in flight.
- **Cross-skill**: visa2026-application-profile

### 2026-11-03 — Dual-list Seretmezlik Via create lost ministry route

- **Need**: Via-created Seretmezlik must use ministry progress graph (TNGIZ etc.), not Direct "Submitted to migration service".
- **Fix**: Mapped `CreationProgressRoute`; `GetProgressRoute` prefers create route then approval-leg evidence; Postgres/SQL heal column + backfill.
- **Officer**: Rebuild + F5. Existing Via Seretmezlik with TNGIZ snapshots heals to Via timeline.
- **Prevent**: Do not rely on in-memory CreationProgressRoute only.
- **Cross-skill**: visa2026-application-profile
### 2026-10-31 — Via ministry last step is AS belgisi alyndy

- **Need**: Via-ministry progress should not show **Işlendi** / **Resmileşdirildi**. That outcome is the application result chips. The last step is **AS belgisi alyndy**.
- **Fix**: The via-ministry migration node label is `AS number received`. `PROCESS_ISSUED` no longer sets a status badge on that step; the process number still shows. Rejected and cancelled badges stay. Direct routes are unchanged. Hereket still lists the issued history row.
- **Test**: `ApplicationWorkspaceProgressTimelineTests` and list-progress tests, 41 passed.
- **Prevent**: Do not put **At the migration service** back as the via-ministry last step. Do not show **Process issued** on that step. Do not drop the process number when the issued badge is hidden.
- **Cross-skill**: visa2026-application-profile

### 2026-10-26 — Document copies on Migrasiýa gullugynda while waiting for the AS number

- **Need**: On **Migrasiýa gullugynda**, while the status is still **AS … belgisine garaşylýar**, the officer stores document copies on the card before **Ýagdaýy ilerletmek**, the same way a ministry step does. After the step is finished, the pencil can still add, replace, or remove those copies. A copy is optional on this step and on the other progress steps (the submission copy was required).
- **Fix**: The waiting migration card shows the multi-file upload. Advance stores the files on the new migration row (`PROCESS_STARTED`, and issued / rejected). The migration slot keeps showing those files after a later outcome row. Submission advance and the submission backfill no longer require a file. The submission document number stays required. Ministry steps still show **Missing** when a letter was not attached; Advance was already allowed without it.
- **Test**: Timeline tests 27 passed. The existing `Finished_step_dates_stay_between_neighbors_and_the_open_step_stays_fixed` failure (`CanEditFiles` on an open `2_REVIEW_STARTED` step) is unchanged. Blazor Debug build: 0 errors. Progress tab was not clicked through in a running browser.
- **Prevent**: Do not require a document copy before Advance. Do not hide the upload on the migration card once the status is no longer the waiting-for-number line. Do not drop the copies when a later issued or rejected row is added.
- **Cross-skill**: visa2026-application-profile

### 2026-10-24 — Revert progress threw ObservableCollection.Clear

- **Symptom**: **Ýagdaýy yzyna öwürmek** showed a red banner: `'ObservableCollection<T>.Clear' is not supported` (`Reset`).
- **Root cause**: Revert deleted the step’s extra files, then called `Files.Clear()`. `Files` is a tracked `ObservableCollection`, and EF rejects `Clear()`.
- **Fix**: Remove each file from `Files`, then delete it. The step row is still deleted.
- **Officer**: Stop the host, rebuild, hard-refresh. On the case that failed, click **Ýagdaýy yzyna öwürmek** again. The latest step should drop with no red banner.
- **Prevent**: Do not call `Clear()` on `ApplicationProfileInstanceProgress.Files` or any other XAF `ObservableCollection` navigation. Use `Remove`.
- **Cross-skill**: visa2026-application-profile

### 2026-10-24 — Advance progress stays enabled after the last step

- **Symptom**: Case workspace **Advance progress** stayed the primary button after Issued (SLA ring Done / complete). Clicking it only stayed on Progress.
- **Root cause**: Overview, Progress, and Application result always rendered the button as enabled. A finished case already has no `CanAdvance` step.
- **Fix**: Those three buttons are disabled when no step can advance. The tooltip uses the blocked reason (terminal state, or no further steps). Revert stays available. Date and file correction on finished steps is unchanged.
- **Test**: `Issued_step_can_correct_its_date_and_files` asserts every step has `CanAdvance` false. Timeline tests: 20 passed. One existing failure in the same class (`Finished_step_dates_stay_between_neighbors_and_the_open_step_stays_fixed`, `CanEditFiles` on an open `2_REVIEW_STARTED` step) is unchanged by this fix. Blazor compile succeeded; copy into `bin` failed because Visual Studio had the host open.
- **Prevent**: Do not leave the rail Advance button enabled when `CanAdvance` is false. The in-timeline form already hides itself; the rail must match.
- **Cross-skill**: visa2026-application-profile

### 2026-10-22 — Office preparation pen must edit files too

- **Symptom**: Pen on **Ofisde taýýarlyk** opened the date only. Ministry steps showed Replace / Remove / Add.
- **Root cause**: Office never set `CanEditFiles`. A pen could open from `Files.Count > 0` while file editing stayed off.
- **Fix**: Every date-correctable step sets `CanEditFiles` in `ApplyDateBounds` (office included). Pen requires `CanCorrectDate` or `CanEditFiles`. File actions use `ProgressId` or `DateProgressId`. Rows that already hold letter files may store more.
- **Prevent**: Do not leave office as date-only when the product allows file correction on every pen step.
- **Cross-skill**: visa2026-application-profile

### 2026-10-21 — Progress file collection must be ObservableCollection

- **Symptom**: Opening the application list throws `InvalidOperationException`: `ApplicationProfileInstanceProgress.Files` is a `List<>` and the EF change tracker is `ChangingAndChangedNotificationsWithOriginalValues`.
- **Fix**: `Files` is `ObservableCollection<ApplicationProfileInstanceProgressFile>`, created in the property initializer. `IList<>` is materialized as `List<>`.
- **Prevent**: New collection navigations on XAF EF objects must be `ObservableCollection<T>`.
- **Cross-skill**: —

### 2026-10-21 — Correct a finished progress step without reverting later rows

- **Need**: Officers must fix a wrong date or a wrong file on a finished step, including after Issued, Rejected, or Cancelled, without deleting later progress rows. Ministry and migration-submission steps must accept several files (images or PDFs), with add, replace, and remove of one file at a time.
- **Fix**: Date and submission number are saved on the existing row. The date must stay on or between the previous step and the next step. The first file stays on the existing `FileData` column. Further files are `ApplicationProfileInstanceProgressFile` rows. The new table is created at host start (`ApplicationProfileInstanceProgressFilesSchemaSql.ApplyIfMissing`) because ModuleUpdater does not run when ModuleInfo is already current. Preview of one file stays that file. Preview all merges the step’s files into one PDF. Unsaved files on the advance form preview from their bytes.
- **Test**: Blazor Debug build, 0 errors. `ApplicationProfileInstanceProgressStepCorrectionTests` plus the two timeline facts: 8 passed. Progress tab was not clicked through in a running browser.
- **Prevent**: Do not insert a new progress row or call Revert to correct a date or a file. Revert still deletes later rows. A current step that can still Advance keeps a single date, the date of the new row. Empty `FileData.ID` is not listed.
- **Cross-skill**: visa2026-application-profile, visa2026-preview-slot

### 2026-10-20 — Migration step title while waiting for the process number

- **Need**: After documents are submitted, the current migration step was **Migrasiýa gullugy** / **Dowam edýär**. Officers need **Migrasiýa gullugynda** with **AS (CO) belgisine garaşylýar** under it until the process number is saved, then the outcome (**Işlenilýär**, **Resmileşdirildi**, **Garşylyk berildi**).
- **Fix**: Timeline label `At the migration service`. Status `Awaiting AS (CO) number` while that slot is current and no process row exists. After `PROCESS_STARTED` / issued / rejected, the status is the outcome. Overview, Progress tab, and the current-step title use those labels. The date stays under them.
- **Test**: `Build_SubmissionRecorded_MigrationWaitsForProcessNumber` and the process-started label assertion. Timeline tests: 19 passed.
- **Prevent**: Do not reuse the workspace word **Issued** / **Rejected** for this line. Those Turkmen strings differ from the lookup titles **Resmileşdirildi** and **Garşylyk berildi**.
- **Cross-skill**: —

### 2026-10-20 — Advance to migration submission shows InvalidForRoute

- **Symptom**: Progress advance with document number and copy filled still shows `ApplicationProfileInstanceProgress.InvalidForRoute`.
- **Root cause**: `ApplicationState.Code` is `varchar(20)`. `SUBMITTED_TO_MIGRATION` is 22 characters, so the lookup row was never inserted and Advance could not resolve the state.
- **Fix**: State code is `SUBMITTED_MIGRATION` (19). Localization key stays `SUBMITTED_TO_MIGRATION`. Host-start `ApplyIfMissing` inserts the row. Local `visa2026` already has it. The error text uses `ApplicationProgress.InvalidForRoute`.
- **Prevent**: New `ApplicationState.Code` values must be at most 20 characters. Do not prefix this step with `MIGRATION_` — that prefix is already treated as the migration-service slot.
- **Cross-skill**: —

### 2026-10-20 — SubmissionDocumentFileID missing (42703)

- **Symptom**: Application list `42703: column a0.SubmissionDocumentFileID does not exist` after the migration-submission step. `SubmissionDocumentNumber` was missing too.
- **Root cause**: ModuleUpdater did not run because ModuleInfo was already current. The columns were only in the updater, not in host-start `ApplyIfMissing`.
- **Fix**: `ApplicationProfileInstanceProgressSubmissionDocumentSchemaSql.ApplyIfMissing` from both `Startup` heal sites. Applied both columns on local `visa2026`.
- **Prevent**: New Postgres columns on an existing table need host-start `ApplyIfMissing`. ModuleUpdater alone does not run when the database is already current.
- **Cross-skill**: visa2026-lifecycle-docker

### 2026-10-09 — Progress Date and Application date use dd.MM.yyyy

- **Need**: Case workspace Progress **Date** and Overview **Application date** used the browser date box, so Windows showed month/day/year (`10/09/2026`). Officers type day.month.year.
- **Fix**: Both fields (and the same date control on the profile picker, plus start/end dates on that form) use `OfficerDateEdit` (`dd.MM.yyyy`, advancing caret, calendar). Saved value stays `yyyy-MM-dd`. Business objects already had `DisplayFormat` / `EditMask`.
- **Test**: `Build_AlwaysIncludesApplicationNumberAndDate` (EditorDate `2024-08-25`). Blazor Debug build succeeded (0 errors).
- **Prevent**: Do not put `<input type="date">` back on Application date or the progress advance Date. The browser locale ignores the officer mask.
- **Cross-skill**: visa2026-application-profile

### 2026-09-04 — Upload missing approval letter without Revert

- **Need**: If the approval/disapproval letter was not attached when the ministry was Approved or Unapproved, the officer must upload it on that completed step. Revert is not required. Advance stays allowed (cue only).
- **Fix**: Done `leg-*` decision rows without a file set `MissingMinistryLetter` and `ShowMinistryLetterUpload`. Progress nav shows an amber count. Upload calls `SetMinistryLetter` with `DecisionProgressId` (fallback `ProgressId`) and commits on that history row. Current-step files with no decision row are still pending until Advance. Office / Migration / Cancelled do not require a letter.
- **Test**: `ApplicationWorkspaceProgressLetterCompletenessTests` + `Build_Issued_KeepsMinistryLetterFileNamesOnDoneLegs` / `Build_FirstLegApproved_NextMinistryIsCurrent` / `Build_LastMinistryApproved_MigrationIsCurrent` (27 ApplicationWorkspaceProgress tests passed). Module + Blazor Debug compile to temp succeeded.
- **Prevent**: Do not hide upload on a completed ministry that has no letter. Do not stash that file as pending-until-Advance. Do not block Advance on a missing letter. Do not paint Progress with a green check when the count is 0.
- **Cross-skill**: visa2026-application-profile

### 2026-09-03 — Approval deadline showed localization keys

- **Need**: Applications via ministry **Approval deadline** showed `ApplicationProfileInstanceProgress.Sla.Ok` / `.Warning` / `.Overdue` instead of ministry + day N of max.
- **Fix**: `ApplicationProfileInstanceProgressSlaHelper.FormatStatement` uses catalog keys `ApplicationProgress.Sla.*` (already translated). Missing keys make `VisaUiMessages.Get` return the key itself.
- **Test**: `FormatStatement_UsesCatalogTemplate_NotRawKey` (Ok / Warning / Overdue). Module.Tests compiled to temp (9 passed). Officer: stop F5, rebuild, Ctrl+F5. Via ministry list — Approval deadline like `Energetika: day 3 of 10`, not a key. Issued rows stay blank.
- **Prevent**: After renaming ApplicationProgress → ApplicationProfileInstanceProgress, keep existing `ApplicationProgress.Sla.*` message keys (or add catalog entries before switching). Do not assume a C# type rename updates `VisaUiMessageCatalog`.
- **Cross-skill**: visa2026-application-profile

### 2026-10-30 — Direct migration: Migrasiýa gullugyna tabşyryldy step

- **Need**: Direct Progress jumped Office → At migration. Officers want the same **Migrasiýa gullugyna tabşyryldy** node as via ministry (Date + optional file; Process number later).
- **Fix**: Direct leave-office is `1_REVIEW_STARTED` (Submitted). Timeline always inserts `migration-submitted` for Direct. Advance there → `SUBMITTED_MIGRATION` (Date + optional file; document number **not** required). Then migration → `PROCESS_STARTED` with Process number. `RequireSubmissionDocumentNumber` is via-ministry only.
- **Officer**: Stop F5, rebuild, hard-refresh. New direct case: Office Submitted → **Migrasiýa gullugyna tabşyryldy** (Date, optional file) → At the migration service (Process number). Existing mid-flight cases are unchanged except new advances follow this path.
- **Prevent**: Do not omit the Direct submission timeline when `legs.Count == 0`. Do not require Document number on Direct submission.
- **Cross-skill**: visa2026-application-profile

### 2026-10-30 — Direct final step: AS number received / Issued

- **Need**: Direct has no waiting for AS after hand-in; AS is given when issued. Rename migration node; Issuance/Change require AS number; Registration/Cancellation/Business trip finish without AS.
- **Fix**: Direct `SUBMITTED_MIGRATION` → `PROCESS_ISSUED` (skip `PROCESS_STARTED` for new advances; legacy `PROCESS_STARTED` still finishes). Label **AS number received** (Issuance/Change) or **Issued** (other ActionFamily). No Result dropdown; Cancelled is a separate control. Process number required only when `DirectFinalStepRequiresAsNumber`. Via ministry unchanged.
- **Officer**: Rebuild/hard-refresh. After Migrasiýa gullugyna tabşyryldy: Date + (AS/Process number if Issuance/Change) + optional file → Advance writes Issued. Cancelled button still available.
- **Prevent**: Do not gate Direct AS on Produce*/ShowProcessNumber alone — use ActionFamily. Do not rename via-ministry “At the migration service”.
- **Cross-skill**: visa2026-application-profile

### 2026-10-30 — Direct non–Issuance/Change ends at hand-in

- **Need**: Registration/Cancellation/Business trip Direct should not have an AS/Issued node; Migrasiýa gullugyna tabşyryldy is the last step.
- **Fix**: `DirectEndsAtMigrationSubmission` — omit migration timeline node; `SUBMITTED_MIGRATION` is terminal; no Cancelled on that hand-in; Issuance/Change keep three steps (hand-in → AS number received). Via ministry unchanged; no history backfill.
- **Officer**: Non–Issuance/Change Direct: Office → Migrasiýa (Date + optional file) → done. Issuance/Change unchanged (third AS step).
- **Prevent**: Do not advance non–Issuance/Change Direct from `SUBMITTED_MIGRATION` to `PROCESS_ISSUED`.
- **Cross-skill**: visa2026-application-profile

### 2026-08-28 — Progress Advance errors use red banner and field borders

- Failed Advance on the case Progress tab uses a red error banner (not peach `--warn`) and the same red border on empty required fields (Process number, Result, Date). Duplicate process number also rings the input. Do not restyle all shell `--warn` banners.
- Prevent: Do not leave Process number unhighlighted when the toast says it is required.
- Cross-skill: visa2026-application-profile

### 2026-08-28 — Direct Start process does not write Submitted / process number

- Start process is merge/ready only. Direct-to-migration stays at office until Advance to `PROCESS_STARTED` with the officer-typed Migration Service number. Staged vs in-process uses `HasLeftStagedQueue`, not empty `ProcessNumber`.
- Prevent: Do not allocate `YYYY-NNNN` into `ProcessNumber`. Do not skip the process-number field when Result is Submitted on Migration.
- Cross-skill: visa2026-application-profile

### 2026-08-27 — Application number and date stay editable after office prep

- Case workspace officers must change instance `FullApplicationNumber` / `ApplicationDate` on in-process cases. Header lock no longer includes numbering or date (`LockedApplicationHeaderTargetItems` is type / approval legs / project only). Terminal workflow still blocks all instance saves.
- Test: `ApplicationLockedHeaderScalarsDiffer_IgnoresApplicationNumberAndDateChange`.
- Prevent: Do not put `ApplicationNumber` / `ApplicationDate` back on the office-prep lock. Keep `ProjectContract` / `ApplicationType` locked.
- Cross-skill: visa2026-application-profile

### 2026-08-18 — Submitted stays on the Office progress bar

- After later Approvals, the bar only showed each ministry’s latest result, so Submitted disappeared (Activity still had it). Office now keeps **Submitted** + that row’s date once `1_REVIEW_STARTED` / `PROCESS_STARTED` exists. No extra timeline node.
- Test: `Build_SubmittedThenApproved_OfficeKeepsSubmittedOnBar`. Stop F5, rebuild, F5. On **8/-010** Overview — Office preparation shows Submitted and date; Türkmenenergo stays Approved.
- Prevent: Do not leave Office done with an empty badge after Submit. Do not add a separate Submitted step between Office and the first ministry.
- Cross-skill: visa2026-application-profile

### 2026-08-18 — Submitted stays in progress History

- Submitted was stored as `1_REVIEW_STARTED` but Overview Activity used lookup NameTm (“Sent for agreement”) and only the last 3–4 rows, so it vanished after later Approvals.
- Activity / History now use catalog labels (**Submitted**, **Approved**) and list every progress row. Progress tab shows the same log.
- Test: `Build_Activities_KeepSubmittedAfterLaterApprovals`. Stop F5, rebuild, F5. After Submit then Approve — History still shows Submitted with its date.
- Prevent: Do not label History from `ApplicationState.NameTm`. Do not `Take(3)` the progress log.
- Cross-skill: visa2026-application-profile

### 2026-08-18 — Office Result lists Submitted (leave-office)

- Officers could not pick Submitted on Office; it was a hidden default Advance (`1_REVIEW_STARTED`). Option A: Office Result is Submitted (default) then Cancelled. Advance writes the first-ministry (or Migration `PROCESS_STARTED`) row with the officer Date. After Advance, current is that ministry · Submitted; Office is done without a “Completed” badge.
- Test: `IsResultForStep_Submitted_IsTrueOnOfficeOnly` + `PreferredAdvanceCode_Office_UsesFirstMinistryStarted` + empty-history ResultOptions. Stop F5, rebuild, F5. On **8/-010** Office — Result Submitted, set Date, Advance → first ministry Submitted with that date.
- Prevent: Do not add a separate Submitted timeline node. Do not put Submitted on a ministry Result. Do not write `IS_BEING_PREPARED`.
- Cross-skill: visa2026-application-profile

### 2026-08-18 — Office Cancelled officer-verified

- Officer confirmed: after Advance with Result Cancelled on Office preparation, the Office node shows Cancelled (not Office preparation / In process).
- Cross-skill: visa2026-application-profile

### 2026-08-18 — Office Cancelled stays on Office after Advance

- Result Cancelled on Office preparation wrote `PROCESS_CANCELLED` (History was correct) but the Office node always showed `OfficeLabel` / “In process”. `SlotAnchorForCurrent` has no previous row from implied office, so the cancelled overlay never ran (`BuildOfficeStep` had no latest overlay; chrome skipped office result labels).
- Office now overlays the cancelled row (label, outcome, date, Revert). Chrome is `Office preparation · Cancelled`. Header Cancelled badge follows `OutcomeKind`.
- Test: `Build_OfficeCancelled_ShowsCancelledOnOffice`. Stop F5, rebuild, F5. On **8/-010** after revert to office — Result Cancelled → Advance → Office badge Cancelled; ministries stay Pending; Revert still works.
- Prevent: Do not keep Office `CurrentStateLabel` as the step name when latest is `PROCESS_CANCELLED`. Do not drop office result labels in `FormatChromeCurrentStep`.
- Cross-skill: visa2026-application-profile

### 2026-08-18 — Cancelled Result stays on the current ministry

- Selecting Cancelled on Tarkusenergo (Submitted) left the badge on Submitted. After Advance, `PROCESS_CANCELLED` was treated as Migration (`SlotKeyFor` / ministry-catalog match) so the wrong node changed.
- Cancelled is a Result of the current slot (preview + Advance). Timeline uses the previous row to keep Cancelled on that ministry, not Migration.
- Test: `IsResultForStep_Cancelled_IsTrueOnCurrentSlot` + `Build_FirstLegStartedThenCancelled_KeepsCancelledOnThatMinistry` + `Build_FirstLegApprovedThenCancelled_KeepsCancelledOnNextMinistry`. Stop F5, rebuild, F5. On **8/-006** Tarkusenergo — Result Cancelled updates that badge; Advance Cancelled stays on Tarkusenergo.
- Prevent: Do not map `PROCESS_CANCELLED` to Migration or always to leg 1. Do not preview the first Result option when Cancelled is selected.
- Cross-skill: visa2026-application-profile

### 2026-08-17 — Result includes Cancelled last on every current step

- Officers needed **Cancelled** (`PROCESS_CANCELLED`) next to Approved / Disapproved (Unapproved). It was already a legal next state but hidden from Result.
- Result lists same-slot decisions, then Cancelled last. Default Advance stays Approved (or Submitted on Office / Migration enter). Picking Cancelled writes that row.
- Test: `PreferredAdvanceCode_Ministry_DefaultsToApprovedNotCancelled` + timeline ResultOptions last code. Stop F5, rebuild, F5. On **B/-008** Energetika Result — Approved, Unapproved, Cancelled.
- Prevent: Do not default Advance to Cancelled when it is the last Result option. Do not put first-ministry Submitted on Office Result.
- Cross-skill: visa2026-application-profile

### 2026-08-17 — Letter upload only on the current ministry edit form

- Completed ministries each showed a dashed Upload file box (Issued 8/-005). Officers only need that control on the step they are recording.
- Upload stays on the current ministry Result form. Done nodes keep **View letter** only.
- Test: `Build_FirstLegApproved_NextMinistryIsCurrent` — done leg `ShowMinistryLetterUpload` false; current true. Stop F5, rebuild, F5. On **8/-005** Progress — no upload on Approved ministries; View letter still opens the slot.
- Prevent: Do not set `ShowMinistryLetterUpload` from `decisionRow != null` on done legs.
- Cross-skill: visa2026-application-profile

### 2026-08-17 — Ministry letter Preview still iframed compressed XFA

- View letter on a filled Application form showed Please wait + Spire evaluation (Chrome PDF viewer). `/XFA` was only inside a Flate stream, so the occupant iframed the bytes.
- Progress letter PDFs always go through pdf.js now; detection also inflates streams. Scans still canvas-render. Download unchanged.
- Test: `PdfXfaDocumentTests`. Stop F5, rebuild, F5, Ctrl+F5. **B/-010** Progress → View letter.
- Prevent: Do not iframe ministry-letter PDFs. Do not Spire-flatten for Chrome.
- Cross-skill: visa2026-preview-slot | visa2026-document-copies

### 2026-08-17 — Approval letter upload on the ministry Result step

- After Result belonged to the current ministry, upload hid because that node often has no decision row yet (`ShowMinistryLetterUpload` required `IsMinistryDecisionStep` on latest). Officers need to attach the approval/disapproval letter on Energetika (and other ministries) before Advance.
- Upload shows when the current ministry has a Result (Approved/Disapproved). The file is held until Advance and stored on the new decision row. Completed ministries with a decision row can still upload onto that row (`DecisionProgressId`).
- Test: `Build_FirstLegApproved_NextMinistryIsCurrent` expects `ShowMinistryLetterUpload`. Stop F5, rebuild, F5. On **8/-010** Energetika — upload a letter, Advance Approved — letter sits on Energetika; View letter still works.
- Prevent: Do not require a saved decision row before showing upload on a ministry Result step. Do not attach a pending letter to the previous ministry’s latest row.
- Cross-skill: visa2026-application-profile | visa2026-preview-slot

### 2026-08-17 — Progress Result belongs to the current node

- **Next step** sat on Office / an approved ministry but the values were the following node (Submitted, or the next ministry’s Approved/Disapproved). Officers should set **this** step’s result.
- **Result** dropdown = same-slot decisions only (Approved / Disapproved / Issued / Rejected). Office has no Result — Advance starts the first ministry as Submitted. After a ministry is Approved, that node is done and the next ministry (or Migration) becomes current. Started/Cancelled are not Result values.
- Test: `ApplicationWorkspaceProgressAdvancePreviewTests` + `Build_FirstLegApproved_NextMinistryIsCurrent` + `Build_LastMinistryApproved_MigrationIsCurrent`. Stop F5, rebuild, F5. On **8/-010** Office — no Result dropdown; Advance → Türkmenenergo Submitted. On a ministry — Result Approved/Disapproved updates that ministry’s badge.
- Prevent: Do not label a following ministry’s state as Next step on the current node. Do not keep current on an already-Approved ministry while the dropdown sets the next one.
- Cross-skill: visa2026-application-profile

### 2026-08-17 — Next step dropdown previews the current ministry badge

- Changing Next step to Disapproved left the Energetika badge and header on Approved (recorded state). For the current slot, the badge, header, and Current state now follow the selected Next step when that choice is a result of the same ministry/migration (not the following step).
- Test: `ApplicationWorkspaceProgressAdvancePreviewTests`. Stop F5, rebuild, F5. On **8/-010** Progress → Energetika → Next step Disapproved — badge and “current step: Energetika · Disapproved” update before Advance.
- Prevent: Do not keep CurrentStateLabel on the current node when the officer has picked a same-slot result. Do not retarget the badge when Next step is the following ministry.
- Cross-skill: visa2026-application-profile

### 2026-08-17 — Revert to here stays hidden until Revert progress

- Revert to here on every completed node made a rare jump look like a daily action. **Revert progress** stays visible (current step + Progress rail). **Revert to here** appears only after a successful Revert, for this case visit. Advance, Back to list, or opening another case hides it again.
- Verify: stop F5, rebuild, F5. On **8/-006** Progress — only Revert progress at first; after one revert, Revert to here on completed steps; Advance hides them again.
- Prevent: Do not show Revert to here on first paint. First click of Revert progress must still delete the latest row.
- Cross-skill: visa2026-application-profile

### 2026-08-17 — Ministry letter Preview paints XFA via pdf.js

- Officers often attach a filled Application form (XFA) as the approval letter. Slot iframe showed Please wait. Same pdf.js path as Document copies Application form Preview (`PdfXfaDocument.ContainsXfa`).
- Test: `PdfXfaDocumentTests`. Stop F5, rebuild, F5, Ctrl+F5. Progress letter filename → slot shows the form; Download still XFA for Foxit.
- Prevent: Do not iframe XFA letters. Scanned non-XFA PDFs keep the iframe.
- Cross-skill: visa2026-preview-slot | visa2026-document-copies

### 2026-08-17 — Workspace Advance records officer-entered step date

- Advance always wrote `DateTime.Today`. Officers need the real ministry/migration date on each new `ApplicationProfileInstanceProgress` row. Progress tab Advance now has a Date field (default today); rail Advance from Overview opens Progress first so the date can be set. Still blocked if the date is before the previous row (`DateCannotBeBeforePrevious`).
- Verify: stop F5, rebuild, F5. On **8/-009** Progress — set Date to a past day, Advance; timeline shows that date. Date before the previous step is rejected.
- Prevent: Do not silently overwrite officer Date with today after the picker is set.
- Cross-skill: visa2026-application-profile

### 2026-08-17 — Workspace Progress can revert backward to office

- Officers needed to undo a mistaken Advance (wrong step or wrong ministry letter). History stays append-only: revert **deletes** later rows, it does not rewrite them. **Revert progress** removes the latest row (repeatable through Issued/Rejected/Cancelled). **Revert to here** on a completed slot (including Office preparation) drops every row after that slot. Empty history is implied office again; People lock follows the new latest row. Nested ListView still allows delete-last only.
- Test: `ApplicationProgressRevertHelperTests` + timeline CanRevert flags. Stop F5, rebuild, F5, Ctrl+F5. On **8/-009** Progress: Revert from Migration → previous ministry; Revert to here on Office → implied office; Advance still works.
- Prevent: Do not insert compensating “reverted” rows. Do not iframe/flatten for this. Repeat Revert until office; do not skip-delete older rows except via Revert to here.
- Cross-skill: visa2026-application-profile

### 2026-08-14 — Approval letters stay visible after the ministry step is done

- Upload still attaches `MinistryLetterFile` to the decision row. Case workspace now lists that filename on completed ministry nodes (Progress + Overview) and opens the preview slot. Previously the name was only copied onto the current step.
- Prevent: Do not treat letter preview as current-step-only UI.
- Cross-skill: visa2026-application-profile | visa2026-preview-slot

### 2026-08-14 — Workspace Progress letter preview uses preview slot, not download

- Officer clicks the uploaded ministry letter on the case Progress tab → `#visa-preview-slot` `ProgressLetters` occupant (`OpenPreviewOnly` + `FocusProgressId`). File bytes still come from `ApplicationProfileInstanceProgressMinistryLetterFileAccess` / `ProgressLettersInlinePreview`.
- Prevent: Do not open `target="_blank"` for workspace letter preview. ListView grid `.app-progress-letter-link` still opens the slot catalog.
- Cross-skill: visa2026-preview-slot | visa2026-application-profile

### 2026-08-14 — Officer workspace steps come from Application Profile, not 1_REVIEW_STARTED labels

- Workspace Progress nodes and badges use Application Profile Approval legs + Process & SLA display names (Submitted / Approved). `ApplicationState` codes such as `1_REVIEW_STARTED` remain on history rows for storage/import only. Slot matching uses template display order (1..N), not snapshot Sequence vs parsed `N_REVIEW_*`.
- Prevent: Do not build officer Advance options from ApplicationProgress transition lists when the instance has an Application Profile.
- Cross-skill: visa2026-application-profile

### 2026-08-14 — Workspace Advance ignored embedded profile legs

- First Advance from implied office failed (often silently) when the instance used `ApplicationProfile.ApprovalLegs` instead of `ApprovalLegProfile`. `TryValidateApprovalLegProfileForProgress` required the lookup BO; ministry SLA required `MinistryReviewSlaSettings` even when the profile had `MinistrySlaDays`. Rail Advance with 2+ next steps was a tab switch only.
- Validation now accepts embedded legs/snapshots; profile ministry SLA days satisfy the first `1_REVIEW_STARTED` check. New rows in `ProgressHistory` use latest existing history as previous when the current row is unsaved (same-day advance).
- Prevent: Do not require `ApprovalLegProfile` when the live Application Profile already has approval legs.
- Cross-skill: visa2026-application-profile

### 2026-08-14 — Workspace Progress tab: implied office notes + real timeline

- Empty `ProgressHistory` is implied office (no `IS_BEING_PREPARED` row). The case workspace Progress tab now lists that office step plus real history rows, not four PNG buckets. Officer notes at office persist on `ApplicationProfileInstance.OfficePreparationNotes` and copy onto the first explicit progress row on advance.
- Schema: `OfficePreparationNotes` text/nvarchar(max) via host-start `ApplicationProfileSchemaSql` (`ADD COLUMN IF NOT EXISTS`).
- Prevent: Do not seed a prepare row to make notes work.
- Cross-skill: visa2026-application-profile

### 2026-07-25 — Hide Approval/Migration deadline on Direct migration ListView

- **Request**: Hide **Approval deadline** (`ProgressSlaStatement`) and **Migration deadline** (`MigrationSlaStatement`) on `Application_ListView_DirectMigration` only.
- **Approach**: `Index="-1"` in Blazor `Model.xafml`; `CustomViewClonerUpdater.SetColumnVisibility(..., false)` after DirectMigration clone so cloned defaults from `Application_ListView` do not re-show them. Left Via ministries / default Application lists unchanged.
- **Prevent**: Do not set `[VisibleInListView(false)]` on the BO properties — that would hide deadlines on Via ministries too.
- **Cross-skill**: —

### 2026-07-23 — Postgres ProcessNumber column missing (42703)

- **Symptom**: `Npgsql.PostgresException 42703: column a.ProcessNumber does not exist` on Application ListView (PostgreSQL Demo).
- **Root cause**: ModuleUpdater SQL used `DO $$` blocks; XAF may skip updaters when ModuleInfo is current, and Postgres host-start `ApplyIfMissing` helpers were SQL Server–only.
- **Fix**: Applied columns + backfill on local `visa2026`; switched ensure SQL to `ADD COLUMN IF NOT EXISTS`; added `ApplicationProgressProcessNumberSchemaSql.ApplyIfMissing` and call it from Blazor `Startup` for **both** providers.
- **Prevent**: New Postgres additive columns need host-start `ApplyIfMissing` (or `FORCE_XAF_DB_UPDATE` once), not ModuleUpdater alone; avoid DO-block SQL for simple ADD COLUMN.
- **Cross-skill**: visa2026-lifecycle-docker | —

### 2026-07-23 — Application DisplayCaption + ProcessNumber field

- **Request**: Application DefaultProperty should include migration process number when present (not from "last" progress state).
- **Decision**: Real `ApplicationProgress.ProcessNumber`; denormalized `Application.ProcessNumber` synced from `PROCESS_STARTED` (fallback: Description on that step for pre-field imports). `[DefaultProperty(DisplayCaption)]` → `FullApplicationNumber · ProcessNumber`.
- **Schema**: `ApplicationProgressProcessNumberSchemaUpdater` (SQL Server + Postgres) + Description→ProcessNumber backfill on PROCESS_STARTED.
- **Import**: synthesis writes ProcessNumber (not Description) for PROCESS_STARTED / direct-migration PROCESS_ISSUED.
- **Prevent**: Do not resolve process number from latest progress alone (issued/cancelled often lack it).
- **Cross-skill**: visa2014-to-visa2026-import

### 2026-07-21 — Import: ProcessDate/ProcessNumber on PROCESS_STARTED only

### 2026-07-21 — Import completion from Invitations / WorkPermits

- **Decision**: `PROCESS_ISSUED` when legacy has issued invitation (`ApplicationResult` + `PersonInInvitation`) or work permit (`PersonInApplication.WorkPermit`). Date/number from latest invitation or work-permit evidence; cancelled/rejected apps skip issued.
- **Cross-skill**: visa2014-to-visa2026-import (`Visa2014ApplicationProgressCompletionIndex`).


- **Decision**: Legacy `ProcessDate` + `ProcessNumber` = **Işlenilýär** start, not **Resmileşdirildi**. Import puts `ProcessNumber: …` on `PROCESS_STARTED`; no `PROCESS_ISSUED` from these fields until completion source is mapped.
- **Example**: App `12/-7010` — ministry steps then `PROCESS_STARTED` @ ProcessDate with `ProcessNumber: AS538188`.
- **Cross-skill**: visa2014-to-visa2026-import


### 2026-07-20 — Office implied (no IS_BEING_PREPARED seed)

- **Decision**: Do not write `IS_BEING_PREPARED` progress rows. Empty history = at office until first explicit step (`1_REVIEW_STARTED` / `PROCESS_STARTED`). Catalog code kept for ListView implied label (Ofisde) and legacy rows.
- **Transitions**: First step from empty history is `Ylalaşyga Iberildi` (via ministries) or `PROCESS_STARTED` (direct). Legacy prep rows can still advance.
- **Import**: No synthetic prepare step.
- **Prevent**: Do not re-enable `ApplicationProgressInitializer` seeding.
- **Cross-skill**: visa2014-to-visa2026-import

### 2026-07-20 — Legacy-aligned naming + remove Location from progress

- **Decision**: Restore first-leg-only `1_REVIEW_STARTED` ("Ministrlige iberilen"); legs 2–5 stay approval/rejection only. Drop `ApplicationProgress.Location` — labels are state (+ ministry short name). Keep `ApplicationLocation` catalog unused by progress.
- **Labels**: Ofisde / Sent to ministry / Received from ministry / Processing / Issued (tk+en in `application-state.json` + `LookupCatalogStrings.json`).
- **Transitions**: `prep → 1_REVIEW_STARTED → 1_REVIEW_APPROVED`; later legs from prior approved; suggested next after prep = `1_REVIEW_STARTED`.
- **Import**: synthesize `1_REVIEW_STARTED` then approvals; no Location payload.
- **Schema**: `ApplicationProgressLocationDropSchemaUpdater` drops `LocationID`.
- **Prevent**: Do not re-add `2..5_REVIEW_STARTED` for new progress; do not require Location on progress save.
- **Cross-skill**: visa2014-to-visa2026-import

### 2026-07-17 — ApprovalLegProfile column on Applications (via ministry) ListView

- **Request**: Show **Approval leg profile** on `Application_ListView_ViaMinistries` only (not Direct migration / default Application list).
- **Approach**: Keep `[VisibleInListView(false)]` on `Application.ApprovalLegProfile`; enable the column via model `Index` on ViaMinistries + `CustomViewClonerUpdater.SetColumnVisibility`; captions in DesignedDiffs + tr/ru/tk localization; Blazor `Model.xafml` column width/index.
- **Preload**: `ApplicationListViewPreloadController` Includes `ApprovalLegProfile.MinistryLegs.ApprovingMinistry` so `DefaultProperty` `MinistriesLabel` (e.g. Türkmenenergo-Energetika) renders without N+1.
- **Prevent**: Do not flip `VisibleInListView(true)` globally — that would pollute Direct migration lists; mirror Person TemporaryVisitors `ProjectContract` pattern (view-specific Index).
- **Cross-skill**: —
### 2026-07-10 — Ministrlik empty on ApplicationProgress (missing snapshots)

- **Symptom**: Progress detail **Ministrlik** blank; Progress list status shows `1st ministry review approved` without `- Energetika` (or similar).
- **Root cause**: `MinistryStepLabel` / `StatusListLabel` only read `Application.ApprovalLegSnapshots`. Snapshots are created when the officer changes **ApprovalLegProfile** in the Application detail controller, or during data-import `OnSaving`. Imported / older apps often have a profile + ministry progress rows but **empty snapshots**.
- **Fix (runtime)**: `GetMinistryShortNameForLeg` falls back to live `ApprovalLegProfile.MinistryLegs` → `ApprovingMinistry.ShortNameTm`. `EnsureSnapshots` heals incomplete snapshots on every Application / Progress save.
- **Fix (migrated data)**: `patch/Application-ApprovalLegSnapshots.ps1` / `--backfill-application-approval-leg-snapshots` — do **not** use `ApplicationProgress-MinistryLegs.ps1` (deletes progress).
- **Prevent**: Do not resolve ministry labels from snapshots alone when `ApprovalLegProfile` is set; keep snapshot heal on save for SLA / persistence.
- **Cross-skill**: visa2014-to-visa2026-import | visa2026-onprem-legacy-sync

### 2026-06-15 — Migration service SLA (Phase 2)

- **Scope**: `ApplicationMigrationSlaProfile` tenant lookup + per-`ApplicationType` FK; runtime via `ApplicationMigrationSlaHelper`; ListView columns `WorkingDaysInMigrationStep`, `MigrationSlaStatement`; row tint merged into `ProgressSlaAppearanceCode` (ministry first, then migration).
- **Clock**: `PROCESS_STARTED` @ `AT_MIGRATION_SERVICE` → terminal `PROCESS_ISSUED` / `PROCESS_REJECTED` / `PROCESS_CANCELLED`; Mon–Fri `WorkingDaysHelper`.
- **Validation**: Block progress save to migration step when type lacks profile or `MaxDaysInReview` ≤ 0; warn (non-blocking) on `ApplicationType` save without profile; block profile delete when referenced (`DeleteBehavior.Restrict` + controller).
- **Seed**: `tenant/application-migration-sla-profile.json` (manifest v13); `MigrationSlaProfileCode` on all rows in `ApplicationTypeConfigurationCatalog.json`; wired in `ApplicationTypeConfigurationUpdater` after `LookupCatalogSyncUpdater`.
- **Docs**: [`docs/APPLICATION_PROGRESS_MIGRATION_SLA.md`](../../../docs/APPLICATION_PROGRESS_MIGRATION_SLA.md). Office prep SLA not in scope.
- **Prevent**: Do not add new `ApplicationState` for migration SLA — computed signal only (same as ministry). Reuse `APP_PROGRESS_SLA_*` appearance keys.
- **Cross-skill**: visa2026-bo-state-colors (row CSS) | visa2026-lookup-data (tenant catalog)

### 2026-06-13 — MinistryLetterFileID schema drift (Invalid column name)

- **Symptom**: `SqlException: Invalid column name 'MinistryLetterFileID'` when opening Applications (via ministry) list — stack through lazy-loaded `ProgressHistory` and `PrimaryStateCode`.
- **Try**: Reproduce on DB that existed before `MinistryLetterFile` property; check `ApplicationProgresses` columns.
- **Test**: Restart app after updater; confirm column + FK exist; list loads without SQL error.
- **Root cause**: EF model mapped `MinistryLetterFile` before SQL column existed on upgraded databases.
- **Fix**: `ApplicationProgressMinistryLetterFileSchemaUpdater` + idempotent SQL in `ApplicationProgressMinistryLetterFileSchemaSql`; register in `Module.GetModuleUpdaters` **before** schema sync.
- **Prevent**: Any new scalar FK on `ApplicationProgress` → pre-schema SQL updater pattern; see [reference.md](./reference.md) § Ministry decision letter.
- **Cross-skill**: lifecycle-docker (deploy) | —

### 2026-06-13 — ApprovalLegSnapshots Clear() breaks EF tracking

- **Symptom**: Exception or lost snapshots when replacing ministry legs on contract change.
- **Root cause**: `ObservableCollection.Clear()` sends Reset notification; EF Core change tracker rejects it on aggregated children.
- **Fix**: Delete existing snapshot rows via `ObjectSpace.Delete` in a loop (`ProjectContractMinistryHelper.ApplySnapshot`).
- **Prevent**: Never `Clear()` on XAF aggregated collections — delete entities individually.
- **Cross-skill**: —

### 2026-06-13 — Active contract SLA fields required (Option C)

- **Requirement**: Admin must set expected working days per ministry leg before a `ProjectContract` can be saved as active; officers see SLA warning/overdue on Application ListView.
- **Model**: `ProjectContractMinistryLeg.MaxDaysInReview` + optional `WarningDaysBeforeMax`; copied to `ApplicationApprovalLegSnapshot` on contract selection.
- **Validation**: `ProjectContractMinistryController` + `ProjectContractMinistryHelper.TryValidateLegSla` block commit when `IsActive` and any leg lacks `MaxDaysInReview > 0` or warning ≥ max. Class-level `RuleCriteria` for positive values and warning &lt; max; no `RuleRequiredField` on leg (allows draft leg setup).
- **SLA clock**: Triggers on `{n}_REVIEW_APPROVED` (elapsed days anchored on previous step's date); Mon–Fri via `WorkingDaysHelper`; `ApplicationProgressSlaHelper` + ListView fields `WorkingDaysInCurrentStep`, `ProgressSlaStatement`; row tint via `APP_PROGRESS_SLA_WARNING` / `APP_PROGRESS_SLA_OVERDUE` (overrides workflow color in `ApplicationProgressRowAppearanceController`). Legacy `_REVIEW_STARTED` rows handled for backward compat.
- **Seed/backfill**: Defaults max 10 / warn 8 in `ProjectContractMinistrySeedUpdater` + `ProjectContractMinistryLegSlaBackfillUpdater`.
- **Prevent**: Do not auto-advance progress for overdue; do not add new `ApplicationState` for SLA — computed signal only.
- **Cross-skill**: visa2026-bo-state-colors (row CSS) | —

### 2026-06-13 — RuleCriteria on scalar property breaks login

- **Symptom**: `InvalidOperationException: The 'RuleCriteria' rule can be applied only to class or collection property` on `ProjectContractMinistryLeg.MaxDaysInReview` — app fails at startup / login.
- **Root cause**: `[RuleCriteria]` was placed on scalar `int?` properties; XAF only allows it on the class or on collection properties.
- **Fix**: Move SLA leg rules to **class-level** `[RuleCriteria]` on `ProjectContractMinistryLeg` (same pattern as `WorkPermitItem`, `ApplicationProgress`). Active-contract `MaxDaysInReview` requirement stays in `ProjectContractMinistryController` / `TryValidateLegSla`.
- **Prevent**: Never put `[RuleCriteria]` on scalar members — use class-level criteria or `[RuleValueComparison]` for single-field checks.
- **Cross-skill**: —

### 2026-06-13 — ProjectContractMinistryLeg FK on new contract save

- **Symptom**: `SaveAndClose` on new **Configuration → Project contract** with ministry legs fails: `FK_ProjectContractMinistryLegs_ProjectContracts_ProjectContractId`.
- **Root cause**: Explicit `ProjectContractId` scalar stayed `Guid.Empty` while nested list only populated `MinistryLegs` collection (no back-reference). EF persisted the empty scalar. `OnSaving` alone was insufficient when navigation was null.
- **Fix**: Restore explicit `ProjectContractId`; sync in `WireMinistryLegs` / `PrepareLegsForCommit` / `OnSaving`. App-wide `ProjectContractMinistryLegSaveController` (`WindowController` + `ObjectSpaceCreated`) wires legs on every commit — shadow-only FK inserted NULL under XAF EF.
- **Prevent**: Child BOs with aggregated nested lists — navigation-only parent FK (like `ProjectContractImage`) or wire back-reference before commit.
- **Cross-skill**: —

## 2026-06-15 — ProjectContract ministry leg FK (navigation-only follow-up)

- **Symptom**: SaveAndClose on Project Contract still failed with `FK_ProjectContractMinistryLegs_ProjectContracts_ProjectContractId` after scalar sync attempts.
- **Root cause**: Explicit `ProjectContractId` on the leg let EF insert the child with a FK scalar before the parent relationship was tracked (wrong insert order on new contracts).
- **Fix**: Drop `ProjectContractId` / `ApprovingMinistryId` from `ProjectContractMinistryLeg` BO; EF shadow FK columns via fluent API (`HasForeignKey("ProjectContractId")`). Wire `leg.ProjectContract` only; `PrepareLegsForCommit` calls `SetModified(parent)`. Added `ProjectContractMinistryLegNestedController` for nested ListView `ObjectCreated`.
- **Prevent**: Match `ProjectContractImage` pattern for aggregated children — navigation FK only, no explicit parent scalar on BO.

## 2026-06-15 — ProjectContract ministry leg New (ObjectSpace 1021)

- **Symptom**: New ministry leg from nested list → error 1021 “object belongs to another ObjectSpace” in `CreateDetailView`.
- **Root cause**: `ProjectContractMinistryLegNestedController` `ObjectCreated` assigned `MasterObject` contract and `MinistryLegs.Add(leg)` across object spaces before popup detail opened.
- **Fix**: Removed nested ListView `ObjectCreated` handler. Added `ProjectContractMinistryLegDetailDefaultsController` on leg DetailView — wire parent via `ObjectSpace.GetObject(masterContract)` when opened from `Link` + `PropertyCollectionSource`.
- **Prevent**: Never assign `MasterObject` directly to a child in `ObjectCreated`; resolve with `GetObject` in the **same** ObjectSpace as the child detail view, or rely on commit-time `WireMinistryLegs`.

## 2026-06-15 — ProjectContract ministry leg save NULL ProjectContractId

- **Symptom**: Save on leg popup → `Cannot insert NULL into column 'ProjectContractId'`.
- **Root cause**: Shadow-only FK did not populate when `ProjectContract` navigation was unset; leg popup save did not always run parent wiring before commit.
- **Fix**: Restore explicit `ProjectContractId` / `ApprovingMinistryId` + `SyncForeignKeys()` / `OnSaving`. `TryAttachLegToParent` on commit + leg detail `Committing`. Keep navigation wiring + `SetModified(parent)` for insert order.

## 2026-06-16 — Manual UI create vs JSON seed (parent already exists)

- **Symptom**: Seeded `project-contract.json` legs sync fine; manual **New** contract + ministry leg from UI → `FK_ProjectContractMinistryLegs_ProjectContracts_ProjectContractId`.
- **Root cause**: Seed attaches legs to **persisted** contracts (`FindContract`); UI creates parent + legs together. Explicit `ProjectContractId` scalar on the BO let EF insert the leg before the parent; Blazor leg popup can commit in a separate session.
- **Fix**: Navigation-only parent FK (shadow column) failed under XAF Blazor — NULL `ProjectContractId` on insert. Restored mapped `ProjectContractId` with deferred sync while parent `IsNewObject`; `EnsureLegInObjectSpace` copies popup-session legs into the parent root session; `[RuleRequiredField]` on `ProjectContract` navigation.
- **Prevent**: No mapped parent FK scalar on aggregated children; leg popup on unsaved parent must commit root `ObjectSpace`, not popup session.

## 2026-06-16 — ProjectContract ministry leg FK on Save (scalar pre-fill)

- **Symptom**: Save / SaveAndClose on new **Project contract** with ministry legs → `FK_ProjectContractMinistryLegs_ProjectContracts_ProjectContractId`.
- **Root cause**: `ProjectContractId` scalar was set while the parent contract was still unsaved, so EF inserted the leg before the parent row. Commit-batch detection also missed the parent when legs lived only on `MinistryLegs` (not in `GetObjectsToSave(false)`).
- **Fix**: `SyncForeignKeys` clears `ProjectContractId` until the parent is persisted; `PrepareLegsForCommit` collects legs from nested collections + `GetObjectsToSave(true)` and always `SetModified` on contracts in batch; restore parent-in-batch detection via root object space.
- **Prevent**: Never pre-fill parent FK scalar on aggregated children while parent `IsNewObject`; include nested-collection legs in commit prep (not only `GetObjectsToSave(false)`).

## 2026-06-15 — Blazor NestedFrame parent resolution

- **Symptom**: Leg popup Save still NULL `ProjectContractId`; Link-only wiring missed Blazor nested list.
- **Root cause**: `ApplicationItemCreationContext` pattern — Blazor nested UI uses `NestedFrame` + `PropertyCollectionSource`, not `Link` owner chain.
- **Fix**: `ProjectContractMinistryLegCreationContext` (NestedFrame ViewItem / ListView master / Link). Leg detail controller uses `Frame` on ObjectSaving + Committing. Object-space hooks moved to `Module.Setup` (always subscribed). `FindParentContract` falls back to single `ModifiedObjects` contract.

## 2026-06-15 — Ministry leg popup Save on new contract (nested ObjectSpace FK)

- **Symptom**: Save on ministry leg popup from **new** `ProjectContract` → `FK_ProjectContractMinistryLegs_ProjectContracts_ProjectContractId` (leg commits with `ProjectContractId` set but parent row not inserted).
- **Root cause**: Blazor leg popup can commit in a **nested** `ObjectSpace` while the unsaved parent contract lives in the **root** session — leg-only batch inserts the child before the parent exists.
- **Fix**: `ObjectSpaceHelper.GetRootObjectSpace` (reflection parent chain when present) and `ObjectSpaceHelper.Get(parent)` for EF Core popup sessions. `PrepareLegsForCommit` / `TryFinalizeLegCommit` wire legs on the parent session, `SetModified(parent)`, and redirect leg-only commits to `parentObjectSpace.CommitChanges()`. `WouldOrphanLegForeignKey` detects new parent missing from batch. Last resort: `ProjectContract.SaveBeforeMinistryLeg` user message.
- **Prevent**: Aggregated child popup saves on unsaved parents — resolve parent in **root** OS (`ApplicationItemPersonLinkedDefaults` pattern); do not re-add `ProjectContractMinistryLegNestedController` (`ObjectSpace` 1021).

## 2026-06-16 — Save and Close on leg popup (friendly exception before wire)

- **Symptom**: Save and Close on ministry leg popup from new contract → `UserFriendlyException`: “Save the project contract before saving this ministry leg.”
- **Root cause**: Global `ProjectContractMinistryLegObjectSpaceHooks.OnCommitting` called `TryFinalizeLegCommit` **before** `ProjectContractMinistryLegDetailDefaultsController` could wire parent from `Frame` / main window. `SaveGuard` only hooked `SaveAction`, not `SaveAndCloseAction`.
- **Fix**: Hooks `OnCommitting` → `PrepareLegsForCommit` only; leg detail `Committing` wires parent then `TryCommitParentWithLeg` then `TryFinalizeLegCommit`. `SaveGuard` hooks both Save and Save and Close. `TryFinalizeLegCommit` retries `TryCommitParentWithLeg` per leg; `FindParentContract` searches root `CollectContractsInCommitBatch`.
- **Prevent**: Global object-space hooks must not throw on leg commit before frame-aware controllers run; hook **both** Save and SaveAndClose for popup guard controllers.

## 2026-06-16 — SaveGuard throws before parent resolved (cross-session new contract)

- **Symptom**: Save / Save and Close on leg popup → `UserFriendlyException` in `ProjectContractMinistryLegSaveGuardController.SaveAction_Executing` (not Committing).
- **Root cause**: `TryBringIntoObjectSpace` returned false for an **unsaved** parent contract in the main-window session when the leg popup used a different `ObjectSpace` (`IsNewObject(source)` on target space is false). Parent never wired → `CanCommitLeg` failed in Executing.
- **Fix**: `TryBringIntoObjectSpace` returns the source instance for new parents (callers resolve owning space via `ObjectSpaceHelper.ResolveObjectSpace`). Walk parent `Frame` chain (`Parent` / `TemplateFrame`). `AttachLegInSpace` always targets the parent's session. SaveGuard wires + `TryCommitParentWithLeg` only (no throw in Executing); finalize stays on leg detail `Committing`.
- **Prevent**: Cross-session parent resolution for aggregated children must not require `GetObject` on unsaved parents; defer hard guard to Committing after frame wiring.

## 2026-06-16 — StackOverflow on ministry leg Save (reentrant CommitChanges)

- **Symptom**: `System.StackOverflowException` when Save / Save and Close on ministry leg popup (no usable stack trace in VS).
- **Root cause**: Leg `Committing` redirected to `parentObjectSpace.CommitChanges()`, which re-entered the same leg `Committing` / finalize path (`TryCommitParentWithLeg` → `CommitChanges` loop). `SaveGuard` also called `TryCommitParentWithLeg` from `Executing`, doubling entry points.
- **Fix**: `LegCommitRedirectScope` (`AsyncLocal` depth) around parent `CommitChanges`; leg detail `Committing` skips redirect when scope active; `SaveGuard` only wires parent in `Executing` (redirect stays on `Committing`).
- **Follow-up (still overflowed)**: Nested leg `ObjectSpace` still ran `PrepareLegsForCommit` / `EnsureLegInObjectSpace` / `Delete` during parent redirect; `TryFinalizeLegCommit` duplicated redirect calls; `GetRootObjectSpace` had no cycle guard.
- **Follow-up fix**: `ShouldPrepareLegsOnCommit` skips nested popup OS during redirect; per-OS `PrepareLegsForCommitScope`; `TryFinalizeLegCommit` validates only (no second redirect); no `Delete` on leg copy during redirect; cycle-safe `GetRootObjectSpace` + frame walk.
- **Prevent**: Never call `CommitChanges` from ministry-leg save handlers without a reentrancy guard; one redirect entry point (`Committing`), not `Executing` + `Committing`.

## 2026-06-16 — Save contract without ministry legs

- **Symptom**: Officers cannot save active `ProjectContract` (e.g. GT-16) until ≥1 ministry leg is configured.
- **Root cause**: `ProjectContractMinistryController` blocked commit when `IsActive && !HasConfiguredLegs`.
- **Fix**: Removed contract-save legs-required check. SLA validation (`TryValidateLegSla`) still runs when legs exist. `ApplicationProgressProfileResolver.TryValidateProjectContractOnApplication` still blocks via-ministries applications without legs once progress moves past office preparation.
- **Prevent**: Do not require ministry legs on contract save; enforce at application progress / contract selection time instead.

## 2026-06-16 — Application header lock scope + gear StackOverflow

- **Symptom**: `StackOverflowException` when clicking optional-fields gear on `ApplicationItem_DetailView` after ministry progress; officers could not edit gear-hidden registration fields on in-progress applications.
- **Root cause (gear)**: `OptionalDetailFieldsController.RefreshAfterToggle` called `AppearanceController.Refresh()`, which recursively `ToggleReadOnly` on XAF synthetic layout member `AdditionalFields`.
- **Root cause (lock)**: `ApplicationReadOnlyAfterOfficePreparation` and `TryValidateApplicationUnchangedAfterProgress` locked visa/travel fields, child tabs, and all `ApplicationItem` saves once progress left office prep — too broad for fields filled later in the workflow.
- **Fix**: Gear toggle uses imperative `OptionalDetailFieldsVisibilityApplicator` only (+ reentrancy guard). Lock narrowed to `ApplicationProgressProfileResolver.LockedApplicationHeaderTargetItems` (numbering, date, type, contract); child collection commit blocking removed.
- **Docs**: [`docs/APPLICATION_PROGRESS_APPROVAL_AND_CONTRACT_DEPTH.md`](../../../docs/APPLICATION_PROGRESS_APPROVAL_AND_CONTRACT_DEPTH.md) §3.4; [`docs/OPTIONAL_DETAIL_FIELDS.md`](../../../docs/OPTIONAL_DETAIL_FIELDS.md) — interaction + pitfall #6.
- **Prevent**: Do not add workflow/child fields to header lock without product sign-off; do not call `AppearanceController.Refresh()` from optional-fields gear toggle on Blazor.

### 2026-11-12 — Progress step editor placement UX

- **Need**: Officers saw redundant Progress title, ambiguous Advance/Revert far from context, unclear pen-edit, crowded date/number/file controls, green checks on current step, mixed date formats.
- **Fix**: Sticky Progress actions with disabled Advance hint + Revert confirm; Edit text + Cancel/Save on correction; Approval number label; Exceptional date under Date; per-file preview + danger Remove confirm + compact Add; amber current marker/badge; timeline dates `dd.MM.yyyy`; drop Progress h2; Case tab caption `Case: {profile}`.
- **Officer**: Hard-refresh Progress tab. Expand a finished ministry step — Edit → change → Cancel/Save; Remove asks confirm; sticky Revert confirms; current step rail is amber dot not check.
- **Prevent**: Do not put Advance beside Revert with equal weight; do not use completion check for current step.
- **Cross-skill**: visa2026-application-profile

### 2026-12-17 — Cancellation İşlendi stayed grey after PROCESS_ISSUED

- **Symptom**: Cancel visa/WP cases (e.g. `12/-2443`) showed header **İşlendi** and terminal "reached final status", but the Progress timeline left the last **İşlendi** node grey/empty and chrome still read Migrasiýa gullugyna tabşyryldy.
- **Cause**: Issued-completion state used `submissionRecorded` from the *current* slot code. After `PROCESS_ISSUED` that flag is false, so the node became `pending` even with a saved Issued row.
- **Fix**: In `ApplicationWorkspaceProgressTimeline`, mark Issued completion `done` when a `PROCESS_ISSUED` history row exists; detect hand-in from submission history / `latestOnMigration` when deciding pending vs current.
- **Officer**: Rebuild + hard-refresh. Open a finished cancel case Progress tab — İşlendi should show as completed (green), not grey.
- **Prevent**: Do not key Issued-completion pending/done only on whether the current slot code is `SUBMITTED_MIGRATION`.
- **Verify**: `Build_Cancellation_ProcessIssued_MarksIssuedCompletionDone` + existing cancel completion fact; isolated Module.Tests build (session issdone17a).
