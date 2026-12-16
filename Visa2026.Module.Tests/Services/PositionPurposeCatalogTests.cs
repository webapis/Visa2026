using System;
using System.Collections.Generic;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class PositionPurposeCatalogTests
{
    [Fact]
    public void Normalize_trims_and_treats_dash_as_empty()
    {
        Assert.Equal("Gurulyş", PositionPurposeCatalog.Normalize("  Gurulyş  "));
        Assert.Equal(string.Empty, PositionPurposeCatalog.Normalize("—"));
        Assert.Equal(string.Empty, PositionPurposeCatalog.Normalize("   "));
    }

    [Fact]
    public void FoldKey_is_case_insensitive()
    {
        Assert.Equal(
            PositionPurposeCatalog.FoldKey("Gurulyş işleri"),
            PositionPurposeCatalog.FoldKey("  GURULYŞ İŞLERİ "));
    }

    [Fact]
    public void HasEmployeeWorkDuties_requires_real_choice_id()
    {
        Assert.False(PersonLinkReview.HasEmployeeWorkDuties(null));
        Assert.False(PersonLinkReview.HasEmployeeWorkDuties(new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.WorkDuty,
            Choices = Array.Empty<PersonLinkReviewChoice>(),
        }));
        Assert.False(PersonLinkReview.HasEmployeeWorkDuties(new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.WorkDuty,
            Choices = new[]
            {
                new PersonLinkReviewChoice { ObjectId = Guid.Empty, Label = "—" },
            },
        }));
        Assert.True(PersonLinkReview.HasEmployeeWorkDuties(new PersonLinkReviewLine
        {
            Kind = ApplicationProfileInstancePersonLinkKind.WorkDuty,
            Choices = new[]
            {
                new PersonLinkReviewChoice { ObjectId = Guid.NewGuid(), Label = "Purpose" },
            },
        }));
    }

    [Fact]
    public void ResolveVisaReportPosition_without_object_space_is_null()
    {
        Assert.Null(PersonLinkReview.ResolveVisaReportPosition(null, null, new Person()));
    }

    [Fact]
    public void BuildCreateForm_work_duty_without_position_purposes_is_description_only()
    {
        var form = PersonLinkReview.BuildCreateForm(
            null!,
            ApplicationProfileInstancePersonLinkKind.WorkDuty,
            "Gelmeginiň maksady");

        Assert.Null(form.Error);
        var field = Assert.Single(form.Fields);
        Assert.Equal("description", field.Key);
        Assert.Equal("textarea", field.Editor);
    }

    [Fact]
    public void List_null_args_returns_empty()
    {
        Assert.Empty(PositionPurposeCatalog.List(null!, null));
    }
}