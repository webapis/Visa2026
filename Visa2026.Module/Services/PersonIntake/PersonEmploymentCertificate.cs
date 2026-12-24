using System;
using System.IO;
using DevExpress.ExpressApp;
using DevExpress.Persistent.BaseImpl.EF;
using Visa2026.Module.BusinessObjects;

namespace Visa2026.Module.Services.PersonIntake;

/// <summary>
/// One current employment certificate file on an employee (<see cref="Person.EmploymentCertificate"/>).
/// Officers upload it from person intake. Empty is allowed.
/// </summary>
public static class PersonEmploymentCertificate
{
    public static bool HasFile(Person person) =>
        person?.EmploymentCertificate is { Size: > 0 }
        || person?.EmploymentCertificate?.Content is { Length: > 0 };

    public static string FileName(Person person) =>
        person?.EmploymentCertificate?.FileName ?? string.Empty;

    public static int MaxSizeMb(IObjectSpace objectSpace) =>
        SystemSettings.TryGetInstance(objectSpace)?.MaxDocumentSizeInMB
        ?? SystemSettings.DefaultMaxDocumentSizeInMB;

    public static bool TryAssign(IObjectSpace objectSpace, Person person, string fileName, byte[] content, out string error)
    {
        error = null;
        if (objectSpace == null || person == null)
        {
            error = "The employment certificate could not be stored.";
            return false;
        }

        if (person.PersonRole != PersonRecordRole.Employee)
        {
            error = "The employment certificate is stored for employees only.";
            return false;
        }

        var probe = new FileData
        {
            FileName = SafeFileName(fileName),
            Content = content,
            Size = content?.Length ?? 0
        };

        if (!TryValidate(objectSpace, probe, out error))
            return false;

        var file = person.EmploymentCertificate ?? objectSpace.CreateObject<FileData>();
        file.FileName = probe.FileName;
        file.Content = content;
        file.Size = content.Length;
        person.EmploymentCertificate = file;
        return true;
    }

    public static void Clear(IObjectSpace objectSpace, Person person)
    {
        if (person == null)
            return;

        var file = person.EmploymentCertificate;
        person.EmploymentCertificate = null;
        if (file != null && objectSpace != null)
            objectSpace.Delete(file);
    }

    public static bool TryValidate(IObjectSpace objectSpace, FileData file, out string error)
    {
        error = null;
        if (file == null)
            return true;

        var maxMb = MaxSizeMb(objectSpace);
        var maxBytes = maxMb * 1024L * 1024L;
        var size = file.Size > 0 ? file.Size : file.Content?.Length ?? 0;
        if (size > maxBytes)
        {
            error = $"The employment certificate exceeds the maximum allowed size of {maxMb} MB.";
            return false;
        }

        return DocumentFileUploadConstraints.TryValidate(file, out error);
    }

    public static string SafeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        return string.IsNullOrWhiteSpace(name) ? "employment-certificate.pdf" : name;
    }
}