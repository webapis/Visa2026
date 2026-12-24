using System.Linq;
using Visa2026.Module;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.PersonIntake;
using Xunit;

namespace Visa2026.Module.Tests.Services.PersonIntake;

public class PersonIntakeEmploymentCertificateTests
{
    [Fact]
    public void EmployeeIdentity_IncludesEmploymentCertificate()
    {
        var person = new Person();
        PersonRoleHelper.ApplyRole(person, PersonRecordRole.Employee);

        var identity = PersonIntakeStepCatalog.Steps(person).Single(step => step.Id == "identity");

        Assert.Contains(PersonPendingTargets.EmploymentCertificate, identity.FieldKeys);
        Assert.False(PersonIntakeFieldLabels.CanDefer(PersonPendingTargets.EmploymentCertificate));
    }

    [Fact]
    public void FamilyIdentity_OmitsEmploymentCertificate()
    {
        var person = new Person();
        PersonRoleHelper.ApplyRole(person, PersonRecordRole.FamilyMember);

        var identity = PersonIntakeStepCatalog.Steps(person).Single(step => step.Id == "identity");

        Assert.DoesNotContain(PersonPendingTargets.EmploymentCertificate, identity.FieldKeys);
    }

    [Fact]
    public void Completeness_IgnoresEmptyEmploymentCertificate()
    {
        var person = new Person();
        PersonRoleHelper.ApplyRole(person, PersonRecordRole.Employee);

        var findings = PersonIntakeCompleteness.Evaluate(person);

        Assert.DoesNotContain(findings, finding => finding.TargetKey == PersonPendingTargets.EmploymentCertificate);
    }
}