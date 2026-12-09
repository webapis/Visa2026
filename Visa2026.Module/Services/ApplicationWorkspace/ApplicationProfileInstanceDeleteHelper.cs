using System;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Localization;

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Sends an <see cref="ApplicationProfileInstance"/> to the recycle bin.
/// Issued records, a locked workflow, and progress history stay with the case and come back on restore.
/// </summary>
public static class ApplicationProfileInstanceDeleteHelper
{
    public static int CountIssuedRecords(IObjectSpace objectSpace, Guid instanceId)
    {
        if (objectSpace == null || instanceId == Guid.Empty)
            return 0;

        return objectSpace.GetObjectsQuery<Invitation>().Count(i => i.ApplicationProfileInstance != null && i.ApplicationProfileInstance.ID == instanceId)
            + objectSpace.GetObjectsQuery<Visa>().Count(v => v.IssuingApplicationProfileInstance != null && v.IssuingApplicationProfileInstance.ID == instanceId)
            + objectSpace.GetObjectsQuery<WorkPermit>().Count(w => w.ApplicationProfileInstance != null && w.ApplicationProfileInstance.ID == instanceId)
            + objectSpace.GetObjectsQuery<BorderZone>().Count(b => b.ApplicationProfileInstance != null && b.ApplicationProfileInstance.ID == instanceId)
            + objectSpace.GetObjectsQuery<Rejection>().Count(r => r.ApplicationProfileInstance != null && r.ApplicationProfileInstance.ID == instanceId);
    }

    public static bool TryDelete(IObjectSpace objectSpace, Guid instanceId, out string error)
    {
        error = string.Empty;
        var instance = objectSpace == null || instanceId == Guid.Empty
            ? null
            : objectSpace.GetObjectByKey<ApplicationProfileInstance>(instanceId);
        if (instance == null)
        {
            error = VisaUiMessages.Get("ApplicationProfileInstance.Workspace.DeleteCaseNotFound");
            return false;
        }

        if (SecuritySystem.Instance != null
            && !SecuritySystem.IsGranted(new PermissionRequest(
                objectSpace,
                typeof(ApplicationProfileInstance),
                SecurityOperations.Delete,
                instance)))
        {
            error = VisaUiMessages.Get("ApplicationProfileInstance.Workspace.DeleteCaseNotAllowed");
            return false;
        }

        // Hide the case in place. ObjectSpace.Delete would cascade into issued records
        // and hit delete permissions, progress rules, and the terminal-case lock.
        ApplicationProfileInstanceRecycleBin.Prepare(objectSpace!, instance);
        objectSpace!.CommitChanges();
        return true;
    }
}
