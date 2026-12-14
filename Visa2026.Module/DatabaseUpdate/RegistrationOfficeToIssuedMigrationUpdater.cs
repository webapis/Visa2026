using System;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;
using DevExpress.Persistent.Base;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.DatabaseUpdate;

/// <summary>
/// One-shot: Registration instances still at Office (or with no progress) get a
/// <c>PROCESS_ISSUED</c> progress row after Registration profiles become Issued-only.
/// Idempotent — skips rows already at Issued / rejected / cancelled, and mid-pipeline steps.
/// </summary>
public sealed class RegistrationOfficeToIssuedMigrationUpdater : ModuleUpdater
{
    private const int BatchSize = 200;

    public RegistrationOfficeToIssuedMigrationUpdater(IObjectSpace objectSpace, Version currentDBVersion)
        : base(objectSpace, currentDBVersion)
    {
    }

    public override void UpdateDatabaseAfterUpdateSchema()
    {
        base.UpdateDatabaseAfterUpdateSchema();

        var issuedState = ObjectSpace.GetObjectsQuery<ApplicationState>()
            .FirstOrDefault(s => s.Code == ApplicationProfileInstanceProgressStateCodes.ProcessIssued);
        if (issuedState == null)
        {
            Tracing.Tracer.LogWarning(
                "RegistrationOfficeToIssuedMigrationUpdater: PROCESS_ISSUED ApplicationState missing; skipped.");
            return;
        }

        var migrated = 0;
        while (true)
        {
            var officePrepared = ApplicationProfileInstanceProgressStateCodes.IsBeingPrepared;
            var atOffice = ApplicationProfileInstanceProgressLocationCodes.AtOffice;

            var batch = ObjectSpace.GetObjectsQuery<ApplicationProfileInstance>()
                .Include(a => a.ApplicationProfile)
                .Include(a => a.ProgressHistory)
                .Where(a => a.ApplicationProfile != null
                    && a.ApplicationProfile.ActionFamily == ApplicationProfileActionFamily.Registration
                    && (a.LatestPrimaryStateCode == null
                        || a.LatestPrimaryStateCode == string.Empty
                        || a.LatestPrimaryStateCode == officePrepared
                        || a.LatestPrimaryStateCode == atOffice))
                .Take(BatchSize)
                .ToList();

            if (batch.Count == 0)
                break;

            var batchMigrated = 0;
            foreach (var application in batch)
            {
                if (!IsOfficeRegistrationCandidate(application))
                    continue;

                var progress = ObjectSpace.CreateObject<ApplicationProfileInstanceProgress>();
                progress.ApplicationProfileInstance = application;
                progress.Date = DateTime.Today;
                progress.State = issuedState;
                application.ProgressHistory ??=
                    new System.Collections.ObjectModel.ObservableCollection<ApplicationProfileInstanceProgress>();
                if (!application.ProgressHistory.Contains(progress))
                    application.ProgressHistory.Add(progress);

                ApplicationLatestProgressSyncHelper.Sync(application, ObjectSpace);
                batchMigrated++;
                migrated++;
            }

            if (batchMigrated == 0)
                break;

            ObjectSpace.CommitChanges();
        }

        if (migrated > 0)
        {
            Tracing.Tracer.LogText(
                $"RegistrationOfficeToIssuedMigrationUpdater: advanced {migrated} Registration instance(s) from Office to PROCESS_ISSUED.");
        }
    }

    private static bool IsOfficeRegistrationCandidate(ApplicationProfileInstance application)
    {
        var latest = ApplicationLatestProgressSyncHelper.ResolveLatestForDisplay(application);
        if (latest == null)
            return true;

        var code = latest.State?.Code?.Trim();
        if (string.IsNullOrEmpty(code))
            return true;

        if (ApplicationProfileInstanceProgressStateCodes.IsTerminalOutcome(code))
            return false;

        return string.Equals(code, ApplicationProfileInstanceProgressStateCodes.IsBeingPrepared, StringComparison.OrdinalIgnoreCase)
            || string.Equals(code, ApplicationProfileInstanceProgressLocationCodes.AtOffice, StringComparison.OrdinalIgnoreCase);
    }
}