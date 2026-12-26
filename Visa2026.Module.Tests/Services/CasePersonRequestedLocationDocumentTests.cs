using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class CasePersonRequestedLocationDocumentTests
{
    private const ApplicationProfileInstancePersonRequestedLocationKind WorkPermit =
        ApplicationProfileInstancePersonRequestedLocationKind.WorkPermit;

    private const ApplicationProfileInstancePersonRequestedLocationKind BorderZone =
        ApplicationProfileInstancePersonRequestedLocationKind.BorderZone;

    private static ApplicationProfileInstance ExtensionCase(bool syncPerson = true) => new()
    {
        MovementPermitLocation = "Akbugdaý etraby, Mary etraby",
        BorderZoneLocation = "Serhetabat etr",
        ApplicationProfile = new ApplicationProfile
        {
            Code = "extend_visa_wp",
            ProduceWorkPermit = true,
            RequireWorkPermitLocation = false,
            RequireBorderZone = false,
            SyncPersonSavedDetails = syncPerson,
            DefaultBorderZoneLocation = "Ýok",
        },
    };

    [Fact]
    public void Dialog_prefill_prints_when_nothing_is_saved_for_the_person()
    {
        var application = ExtensionCase();
        var person = new Person();

        Assert.Equal(
            "Akbugdaý etraby, Mary etraby",
            CasePersonRequestedLocation.ResolveForDocuments(application, person, WorkPermit, null));
        Assert.Equal(
            "Serhetabat etr",
            CasePersonRequestedLocation.ResolveForDocuments(application, person, BorderZone, " — "));
    }

    [Fact]
    public void Person_saved_value_prints_when_this_case_has_none()
    {
        var person = new Person
        {
            WorkPermitLocationText = "Sakarçäge etraby",
            BorderZoneLocationText = "Garabogaz şäheri",
        };

        Assert.Equal(
            "Sakarçäge etraby",
            CasePersonRequestedLocation.ResolveForDocuments(ExtensionCase(), person, WorkPermit, null));
        Assert.Equal(
            "Garabogaz şäheri",
            CasePersonRequestedLocation.ResolveForDocuments(ExtensionCase(), person, BorderZone, null));
        Assert.Equal(
            "Serhetabat etr",
            CasePersonRequestedLocation.ResolveForDocuments(ExtensionCase(syncPerson: false), person, BorderZone, null));
    }

    [Fact]
    public void Value_saved_for_the_person_on_this_case_wins_over_everything()
    {
        var person = new Person { WorkPermitLocationText = "Sakarçäge etraby" };

        Assert.Equal(
            "Mary şäheri",
            CasePersonRequestedLocation.ResolveForDocuments(ExtensionCase(), person, WorkPermit, " Mary şäheri "));
        Assert.Equal(
            "Ýok",
            CasePersonRequestedLocation.ResolveForDocuments(ExtensionCase(), person, BorderZone, "Ýok"));
    }

    [Fact]
    public void Profile_without_the_dialog_row_does_not_print_the_case_value()
    {
        var application = ExtensionCase();
        application.ApplicationProfile.Code = "cancel_visa";
        var person = new Person { WorkPermitLocationText = "Sakarçäge etraby" };

        Assert.Null(CasePersonRequestedLocation.ResolveForDocuments(application, person, WorkPermit, null));
        Assert.Null(CasePersonRequestedLocation.ResolveForDocuments(application, person, BorderZone, null));
        Assert.Equal(
            "Mary şäheri",
            CasePersonRequestedLocation.ResolveForDocuments(application, person, WorkPermit, "Mary şäheri"));
    }
}
