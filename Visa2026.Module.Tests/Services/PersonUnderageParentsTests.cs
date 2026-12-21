using System;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.PersonIntake;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PersonUnderageParentsTests
{
    [Fact]
    public void IsShown_OnlyForFamilyMemberUnder18()
    {
        var child = Family(new DateTime(2014, 9, 12));
        var adult = Family(new DateTime(2000, 1, 1));
        var employee = Family(new DateTime(2014, 9, 12));
        PersonRoleHelper.ApplyRole(employee, PersonRecordRole.Employee);

        Assert.True(PersonUnderageParents.IsShown(child));
        Assert.False(PersonUnderageParents.IsShown(adult));
        Assert.False(PersonUnderageParents.IsShown(employee));
    }

    [Fact]
    public void FormatLine_ReturnsTheStoredParentText()
    {
        var child = Family(new DateTime(2014, 9, 12));
        child.UnderageParentInformation = "KAKASY Soner Temurhan 28.05.1989, EJESI Dilek Temurhan 18.10.1989, TUR.";

        Assert.Equal(
            "KAKASY Soner Temurhan 28.05.1989, EJESI Dilek Temurhan 18.10.1989, TUR.",
            PersonUnderageParents.FormatLine(child));
    }

    [Fact]
    public void FormatDetail_SeparatesParentsAndAddressWithCommaAndSpace()
    {
        Assert.Equal(
            "KAKASY Soner Temurhan 28.05.1989, EJESI Dilek Temurhan 18.10.1989, TUR., Aşgabat şäheriniň 1971-nji köçesi",
            PersonUnderageParents.FormatDetail(
                "KAKASY Soner Temurhan 28.05.1989, EJESI Dilek Temurhan 18.10.1989, TUR.",
                "Aşgabat şäheriniň 1971-nji köçesi"));
    }

    [Fact]
    public void Intake_ShowsOneParentField_ForAnUnderageFamilyMember()
    {
        var fields = PersonIntakeStepCatalog.Steps(Family(new DateTime(2014, 9, 12)))
            .Single(step => step.Id == "identity")
            .FieldKeys;

        Assert.Contains(PersonPendingTargets.UnderageParentInformation, fields);
    }

    [Fact]
    public void Intake_HidesParentField_ForAnAdultFamilyMember()
    {
        var fields = PersonIntakeStepCatalog.Steps(Family(new DateTime(2000, 1, 1)))
            .Single(step => step.Id == "identity")
            .FieldKeys;

        Assert.DoesNotContain(PersonPendingTargets.UnderageParentInformation, fields);
    }

    private static Person Family(DateTime birth)
    {
        var person = new Person { DateOfBirth = birth };
        PersonRoleHelper.ApplyRole(person, PersonRecordRole.FamilyMember);
        return person;
    }
}