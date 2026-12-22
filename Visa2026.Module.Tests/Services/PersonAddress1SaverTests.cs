using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public sealed class PersonAddress1SaverTests
{
    [Fact]
    public void Apply_SetsNormalizedAddress1()
    {
        var person = new Person();
        Assert.True(PersonAddress1Saver.Apply(person, "  Ahal   welayat  "));
        Assert.Equal("Ahal welayat", person.Address1Text);
    }

    [Fact]
    public void Apply_ClearsWhenEmpty()
    {
        var person = new Person { Address1Text = "Ahal welayat" };
        Assert.True(PersonAddress1Saver.Apply(person, "  "));
        Assert.Null(person.Address1Text);
    }

    [Fact]
    public void Apply_NoChangeWhenSameText()
    {
        var person = new Person { Address1Text = "Ahal welayat" };
        Assert.False(PersonAddress1Saver.Apply(person, "Ahal welayat"));
    }
}