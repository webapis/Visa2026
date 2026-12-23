using DevExpress.ExpressApp;
using DevExpress.ExpressApp.EFCore;
using Microsoft.EntityFrameworkCore;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services;

/// <summary>
/// Loads passport, visa, work-permit, and position rows for Bulk Address and Travel lists
/// in one batch so scrolling does not wait on a query per person.
/// </summary>
public static class PersonBulkListPrefetch
{
    public static void Load(IObjectSpace? objectSpace, System.Collections.IList? list)
    {
        if (objectSpace is not EFCoreObjectSpace { DbContext: { } db } || list == null || list.Count == 0)
            return;

        var ids = new List<Guid>(list.Count);
        foreach (var item in list)
        {
            if (item is Person person)
                ids.Add(person.ID);
        }

        if (ids.Count == 0)
            return;

        db.Set<Person>()
            .Where(person => ids.Contains(person.ID))
            .Include(person => person.ProjectContract)
            .Include(person => person.Subcontractor)
            .Include(person => person.Relationship)
            .Include(person => person.Passports)
                .ThenInclude(passport => passport.Visas)
            .Include(person => person.WorkPermitItems)
            .Include(person => person.PositionHistory)
                .ThenInclude(history => history.Position)
            .Include(person => person.SponsoringEmployee!)
                .ThenInclude(sponsor => sponsor.PositionHistory)
                    .ThenInclude(history => history.Position)
            .AsSplitQuery()
            .Load();
    }
}