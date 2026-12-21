using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.PersonIntake;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonPreviousSurnameTests
{
    [Theory]
    [InlineData("female", "married", true)]
    [InlineData("Female", "Divorced", true)]
    [InlineData("female", "single", false)]
    [InlineData("female", "widow", false)]
    [InlineData("male", "married", false)]
    [InlineData("female", null, false)]
    public void IsShown_RequiresWomanWhoIsMarriedOrDivorced(string? genderKey, string? maritalKey, bool shown)
    {
        var person = new Person
        {
            Gender = genderKey == null ? null : new Gender { LocalizationKey = genderKey },
            MaritalStatus = maritalKey == null ? null : new MaritalStatus { LocalizationKey = maritalKey },
        };

        Assert.Equal(shown, PersonPreviousSurname.IsShown(person));
    }

    [Fact]
    public void IsShown_AcceptsTurkmenLookupCodes()
    {
        var person = new Person
        {
            Gender = new Gender { Code = "Aýal", LocalizationKey = "female" },
            MaritalStatus = new MaritalStatus { Code = "Öýlenen", LocalizationKey = "married" },
        };

        Assert.True(PersonPreviousSurname.IsShown(person));
    }

    [Fact]
    public void Intake_ShowsSurnameAtBirth_AfterLastName_ForAMarriedWoman()
    {
        var person = Woman("married");
        PersonRoleHelper.ApplyRole(person, PersonRecordRole.FamilyMember);

        var fields = PersonIntakeStepCatalog.Steps(person)
            .Single(step => step.Id == "identity")
            .FieldKeys;

        Assert.Contains(PersonPendingTargets.PreviousSurname, fields);
        Assert.Equal(
            fields.ToList().IndexOf(PersonPendingTargets.LastName) + 1,
            fields.ToList().IndexOf(PersonPendingTargets.PreviousSurname));
    }

    [Fact]
    public void Intake_HidesSurnameAtBirth_ForAMarriedMan()
    {
        var person = new Person
        {
            Gender = new Gender { LocalizationKey = "male" },
            MaritalStatus = new MaritalStatus { LocalizationKey = "married" },
            PreviousSurname = "Karan",
        };
        PersonRoleHelper.ApplyRole(person, PersonRecordRole.Employee);

        var fields = PersonIntakeStepCatalog.Steps(person)
            .Single(step => step.Id == "identity")
            .FieldKeys;

        Assert.DoesNotContain(PersonPendingTargets.PreviousSurname, fields);
    }

    private static Person Woman(string maritalKey) =>
        new()
        {
            Gender = new Gender { LocalizationKey = "female" },
            MaritalStatus = new MaritalStatus { LocalizationKey = maritalKey },
        };
}