using System;
using Visa2026.Module.Services.PersonIntake;
using Xunit;

namespace Visa2026.Module.Tests.Services.PersonIntake;

public class PersonIntakePassportListToneTests
{
    private static readonly DateTime Today = new(2026, 12, 4);

    [Fact]
    public void Cancelled_Wins_Even_When_A_Newer_Passport_Exists()
    {
        var older = Draft(new DateTime(2020, 1, 1), new DateTime(2030, 1, 1), cancelled: true);
        var newer = Draft(new DateTime(2024, 6, 1), new DateTime(2034, 6, 1));

        Assert.Equal(PersonIntakePassportListTone.Cancelled, Tone(older, older, newer));
        Assert.Equal(PersonIntakePassportListTone.None, Tone(newer, older, newer));
    }

    [Fact]
    public void Older_Passport_Is_Archived_Unless_Cancelled()
    {
        var older = Draft(new DateTime(2018, 3, 1), new DateTime(2020, 3, 1));
        var newer = Draft(new DateTime(2024, 6, 1), new DateTime(2034, 6, 1));

        Assert.Equal(PersonIntakePassportListTone.Archived, Tone(older, older, newer));
    }

    [Fact]
    public void Current_Passport_Uses_Expiration()
    {
        var expired = Draft(new DateTime(2015, 1, 1), new DateTime(2026, 12, 1));
        var expiring = Draft(new DateTime(2024, 1, 1), Today.AddDays(10));
        var active = Draft(new DateTime(2024, 1, 1), Today.AddDays(400));

        Assert.Equal(PersonIntakePassportListTone.Expired, Tone(expired, expired));
        Assert.Equal(PersonIntakePassportListTone.Expiring, Tone(expiring, expiring));
        Assert.Equal(PersonIntakePassportListTone.None, Tone(active, active));
    }

    [Fact]
    public void Cancelled_Current_Passport_Stays_Cancelled_When_Expired()
    {
        var passport = Draft(new DateTime(2015, 1, 1), new DateTime(2020, 1, 1), cancelled: true);
        Assert.Equal(PersonIntakePassportListTone.Cancelled, Tone(passport, passport));
    }

    [Fact]
    public void TextKey_Covers_Every_Tone()
    {
        Assert.Equal("Passport.State.Cancelled", PersonIntakePassportListToneResolver.TextKey(PersonIntakePassportListTone.Cancelled));
        Assert.Equal("Passport.State.Expired", PersonIntakePassportListToneResolver.TextKey(PersonIntakePassportListTone.Expired));
        Assert.Equal("Passport.State.Expiring", PersonIntakePassportListToneResolver.TextKey(PersonIntakePassportListTone.Expiring));
        Assert.Equal("Passport.State.Previous", PersonIntakePassportListToneResolver.TextKey(PersonIntakePassportListTone.Archived));
        Assert.Equal("Passport.State.Current", PersonIntakePassportListToneResolver.TextKey(PersonIntakePassportListTone.None));
    }

    [Fact]
    public void Passport_Without_Issue_Date_Is_Not_Archived()
    {
        var passport = Draft(null, new DateTime(2030, 1, 1));
        Assert.Equal(PersonIntakePassportListTone.None, Tone(passport, passport));
    }

    private static PersonIntakePassportListTone Tone(
        PersonIntakePassportDraft draft,
        params PersonIntakePassportDraft[] all) =>
        PersonIntakePassportListToneResolver.Resolve(draft, all, expiringSoonDays: 30, Today);

    private static PersonIntakePassportDraft Draft(DateTime? issued, DateTime? expires, bool cancelled = false) =>
        new()
        {
            IssueDate = issued,
            ExpirationDate = expires,
            IsCancelled = cancelled,
            ExistingId = Guid.NewGuid()
        };
}
