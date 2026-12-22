using System;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services.PersonDossier;
using Xunit;

namespace Visa2026.Module.Tests.Services.PersonDossier;

public class PersonDossierAddressesSectionTests
{
    [Fact]
    public void Shows_person_intake_address1_and_ignores_address_of_residence()
    {
        var person = new Person
        {
            ID = Guid.NewGuid(),
            Address1Text = "  Mary welayat, Magtymguly sayoly  ",
        };
        person.AddressesOfResidence.Add(new AddressOfResidence
        {
            ID = Guid.NewGuid(),
            Type = ResidenceType.PrivateHouse,
        });

        var section = PersonDossierResolver.BuildAddresses(person);

        Assert.Equal("addresses", section.SectionId);
        Assert.Equal("Address of residence", section.SectionLabel);
        Assert.Single(section.ColumnHeaders);
        var row = Assert.Single(section.Records);
        Assert.Equal("Mary welayat, Magtymguly sayoly", row.Cells[0]);
        Assert.True(row.IsCurrent);
        Assert.Equal(typeof(Person), row.SourceObjectType);
        Assert.DoesNotContain(row.RecordKey, "AddressOfResidence", StringComparison.Ordinal);
        Assert.True(PersonDossierResolver.IncludeSection(section));
    }

    [Fact]
    public void Blank_address1_is_missing_and_the_tab_stays()
    {
        var person = new Person { ID = Guid.NewGuid(), Address1Text = "   " };

        var section = PersonDossierResolver.BuildAddresses(person);

        var row = Assert.Single(section.Records);
        Assert.Equal("-", row.Cells[0]);
        Assert.False(row.IsCurrent);
        Assert.Equal("Not on file", row.StatusLabel);
        Assert.True(PersonDossierResolver.IncludeSection(section));
    }
}