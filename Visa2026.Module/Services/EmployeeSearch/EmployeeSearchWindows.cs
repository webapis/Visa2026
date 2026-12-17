using System.Collections;
using System.Reflection;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects.EmployeeSearch;

namespace Visa2026.Module.Services.EmployeeSearch;

/// <summary>
/// Finds the Find employees criteria tab and the Search results tab in the main window strip.
/// </summary>
public static class EmployeeSearchWindows
{
    public static Window Find(XafApplication application, bool results)
    {
        if (application == null)
            return null;

        if (Matches(application.MainWindow, results))
            return application.MainWindow;

        var strategy = application.ShowViewStrategy;
        if (strategy == null)
            return null;

        var windows = strategy.GetType()
            .GetProperty("Windows", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetValue(strategy) as IEnumerable;
        if (windows == null)
            return null;

        foreach (var item in windows)
        {
            if (item is Window window && Matches(window, results))
                return window;
        }

        return null;
    }

    public static void Activate(XafApplication application, Window window)
    {
        var strategy = application?.ShowViewStrategy;
        if (strategy == null || window == null)
            return;

        try
        {
            strategy.GetType()
                .GetMethod(
                    "SetActiveWindow",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    new[] { typeof(Window) })
                ?.Invoke(strategy, new object[] { window });
        }
        catch (TargetInvocationException)
        {
        }
    }

    public static bool IsResultsView(View view) =>
        view is DetailView detail
        && !detail.IsDisposed
        && detail.CurrentObject is EmployeeSearchHost host
        && host.IsResults;

    private static bool Matches(Window window, bool results)
    {
        if (window?.View is not DetailView detail || detail.IsDisposed)
            return false;

        return detail.CurrentObject is EmployeeSearchHost host && host.IsResults == results;
    }
}
