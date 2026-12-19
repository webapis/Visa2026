using System.Linq;
using Visa2026.Module.DatabaseUpdate;
using Visa2026.Module.DatabaseUpdate.LookupCatalogs;
using Xunit;

namespace Visa2026.Module.Tests.DatabaseUpdate;

public class ApplicationProfileTenantCatalogHideSalaryMedicalTests
{
    [Fact]
    public void Calik_profiles_hide_salary_and_medical_on_every_template()
    {
        Assert.True(ApplicationProfileTenantCatalogLoader.TryLoadRows(out var rows));
        Assert.NotEmpty(rows);
        Assert.All(rows, row =>
        {
            Assert.False(row.RequirePersonSalary, row.Code);
            Assert.False(row.RequirePersonMedical, row.Code);
        });
    }

    [Fact]
    public void Schema_heal_clears_salary_and_medical_flags()
    {
        Assert.Contains(
            ApplicationProfileSchemaSql.ClearPersonSalaryAndMedicalPostgres,
            ApplicationProfileSchemaSql.EnsureTemplateCatalogColumnsPostgresStatements);
        Assert.Contains("RequirePersonSalary", ApplicationProfileSchemaSql.ClearPersonSalaryAndMedicalPostgres);
        Assert.Contains("RequirePersonMedical", ApplicationProfileSchemaSql.ClearPersonSalaryAndMedicalPostgres);
    }
}