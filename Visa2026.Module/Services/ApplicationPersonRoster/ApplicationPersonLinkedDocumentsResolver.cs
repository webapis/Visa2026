using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.ApplicationItemLinkedDocuments;

namespace Visa2026.Module.Services.ApplicationPersonRoster;

/// <summary>
/// Document copies for skip-navigation People via resolved links
/// (successor to per-line <see cref="ApplicationRosterMergeLine"/> FK snapshots).
/// </summary>
public static class ApplicationPersonLinkedDocumentsResolver
{
    public static ApplicationItemLinkedDocumentsSnapshot Resolve(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person)
    {
        if (objectSpace == null || application == null || person == null)
        {
            return new ApplicationItemLinkedDocumentsSnapshot
            {
                ApplicationItemId = Guid.Empty,
                Groups = Array.Empty<ApplicationItemLinkedDocumentGroup>()
            };
        }

        var links = ApplicationProfileInstancePersonResolver.LoadLinks(
            objectSpace,
            application.ID,
            person.ID);
        return ApplicationItemLinkedDocumentsLinkedRecordResolver.Resolve(
            objectSpace,
            person,
            links);
    }

    public static ApplicationItemLinkedDocumentsLineSnapshot ResolveLine(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        Person person)
    {
        if (person == null)
        {
            return new ApplicationItemLinkedDocumentsLineSnapshot
            {
                ApplicationItemId = Guid.Empty,
                Groups = Array.Empty<ApplicationItemLinkedDocumentGroup>()
            };
        }

        person = objectSpace.GetObject(person);
        application = objectSpace.GetObject(application);
        var snapshot = Resolve(objectSpace, application, person);
        var photo = person.PhotoPrint is { Length: > 0 } ? person.PhotoPrint : person.Photo;
        return new ApplicationItemLinkedDocumentsLineSnapshot
        {
            ApplicationItemId = person.ID,
            LineLabel = ApplicationItemDocumentCopiesPersonCatalog.DisplayPersonName(person.FullName),
            Groups = snapshot.Groups,
            HasPhoto = photo is { Length: > 0 }
        };
    }

    public static IReadOnlyList<ApplicationItemLinkedDocumentsLineSnapshot> ResolveMany(
        IObjectSpace objectSpace,
        ApplicationProfileInstance application,
        IEnumerable<Person> people)
    {
        ArgumentNullException.ThrowIfNull(objectSpace);
        if (application == null || people == null)
            return Array.Empty<ApplicationItemLinkedDocumentsLineSnapshot>();

        return people
            .Where(person => person != null)
            .Select(person => ResolveLine(objectSpace, application, person!))
            .ToList();
    }
}
