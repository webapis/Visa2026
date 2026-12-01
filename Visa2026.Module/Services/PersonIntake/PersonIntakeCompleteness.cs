using System;
using System.Collections.Generic;
using System.Linq;
using Visa2026.Module.BusinessObjects;
using Visa2026.Module.Services;

namespace Visa2026.Module.Services.PersonIntake;

public enum PersonIntakeItemState
{
    Filled,
    Pending,
    Unresolved
}

public sealed class PersonIntakeFinding
{
    public string TargetKey { get; init; }
    public string AreaKey { get; init; }
    public PersonIntakeItemState State { get; init; }
    public bool CanDefer { get; init; }
}

/// <summary>
/// Decides which person fields and child records are filled, explicitly pending, or still unresolved.
/// </summary>
public static class PersonIntakeCompleteness
{
    private enum Who
    {
        Both,
        Employee,
        Family
    }

    private sealed record Requirement(string TargetKey, string AreaKey, Who Who, bool BlocksWhenEmpty, bool CanDefer);

    private static readonly Requirement[] Requirements =
    [
        new(PersonPendingTargets.FirstName, PersonIncompleteDataLabels.PersonalData, Who.Both, true, false),
        new(PersonPendingTargets.LastName, PersonIncompleteDataLabels.PersonalData, Who.Both, true, false),
        new(PersonPendingTargets.DateOfBirth, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.Gender, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.PersonalNumber, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.BirthPlace, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.CountryOfBirth, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.Nationality, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.MaritalStatus, PersonIncompleteDataLabels.PersonalData, Who.Employee, true, true),
        new(PersonPendingTargets.VisaApplicationFamilyMembersText, PersonIncompleteDataLabels.PersonalData, Who.Employee, true, true),
        new(PersonPendingTargets.ForeignAddress, PersonIncompleteDataLabels.PersonalData, Who.Employee, true, true),
        new(PersonPendingTargets.ForeignAddressCountry, PersonIncompleteDataLabels.PersonalData, Who.Employee, true, true),
        new(PersonPendingTargets.ProjectContract, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.Subcontractor, PersonIncompleteDataLabels.PersonalData, Who.Both, true, true),
        new(PersonPendingTargets.SponsoringEmployee, PersonIncompleteDataLabels.PersonalData, Who.Family, true, true),
        new(PersonPendingTargets.Relationship, PersonIncompleteDataLabels.PersonalData, Who.Family, true, true),
        new(PersonPendingTargets.Photo, PersonIncompleteDataLabels.Photo, Who.Both, true, true),
        new(PersonPendingTargets.Passport, PersonIncompleteDataLabels.Passport, Who.Both, true, true),
        new(PersonPendingTargets.Education, PersonIncompleteDataLabels.Education, Who.Both, true, true),
        // Medical and travel are collected outside this wizard.
        // Address completeness is case-owned (RequireAddress1); not a Person inventory target.
        new(PersonPendingTargets.PersonDocument, PersonIncompleteDataLabels.Cv, Who.Employee, false, true),
        new(PersonPendingTargets.EmployeePositionHistory, PersonIncompleteDataLabels.Other, Who.Employee, false, true),
        new(PersonPendingTargets.WorkDuty, PersonIncompleteDataLabels.Other, Who.Employee, false, true),
        new(PersonPendingTargets.EmployeeSalary, PersonIncompleteDataLabels.Other, Who.Employee, false, true),
        new(PersonPendingTargets.PersonFamilyRelationDocument, PersonIncompleteDataLabels.FamilyDocs, Who.Family, false, true),
    ];

    /// <summary>
    /// A partial save marks every empty required item Not received, including a missing photo.
    /// Optional empty items stay empty. An unfinished passport or education card is dropped,
    /// and that step is Not received when no complete card remains.
    /// Only first name and last name stay required. Every other empty required item is marked Not received.
    /// </summary>
    public static void AcceptMissingAsNotReceived(Person person, PersonIntakeWizardState state)
    {
        if (person == null || state == null)
            return;

        state.PassportDrafts.RemoveAll(draft => draft == null || !draft.IsComplete);
        state.EducationDrafts.RemoveAll(draft => draft == null || !draft.IsComplete);

        foreach (var finding in Evaluate(person, state.PendingKeys, state.DraftSatisfiedKeys()))
        {
            if (finding.State != PersonIntakeItemState.Unresolved || !finding.CanDefer)
                continue;

            state.PendingKeys.Add(finding.TargetKey);
        }
    }

    public static bool HasPending(Person person, string targetKey) =>
        person?.PendingItems != null
        && person.PendingItems.Any(item =>
            item != null && string.Equals(item.TargetKey, targetKey, StringComparison.Ordinal));

    public static IReadOnlyList<PersonIntakeFinding> Evaluate(Person person) =>
        Evaluate(person, draftPendingKeys: null, draftFilledKeys: null);

    public static IReadOnlyList<PersonIntakeFinding> Evaluate(
        Person person,
        IEnumerable<string> draftPendingKeys) =>
        Evaluate(person, draftPendingKeys, draftFilledKeys: null);

    public static IReadOnlyList<PersonIntakeFinding> Evaluate(
        Person person,
        IEnumerable<string> draftPendingKeys,
        IEnumerable<string> draftFilledKeys)
    {
        HashSet<string> draft = null;
        if (draftPendingKeys != null)
        {
            draft = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in draftPendingKeys)
            {
                if (!string.IsNullOrWhiteSpace(key))
                    draft.Add(key);
            }
        }

        HashSet<string> filled = null;
        if (draftFilledKeys != null)
        {
            filled = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in draftFilledKeys)
            {
                if (!string.IsNullOrWhiteSpace(key))
                    filled.Add(key);
            }
        }

        return Evaluate(person, draft, filled);
    }

    private static IReadOnlyList<PersonIntakeFinding> Evaluate(
        Person person,
        HashSet<string> draftPendingKeys,
        HashSet<string> draftFilledKeys)
    {
        if (person == null)
            return Array.Empty<PersonIntakeFinding>();

        var role = person.PersonRole;
        var findings = new List<PersonIntakeFinding>(Requirements.Length);
        foreach (var requirement in Requirements)
        {
            if (!Applies(requirement.Who, role))
                continue;

            PersonIntakeItemState state;
            if (IsPending(person, requirement.TargetKey, draftPendingKeys))
                state = PersonIntakeItemState.Pending;
            else if (IsFilled(person, requirement.TargetKey)
                     || (draftFilledKeys != null && draftFilledKeys.Contains(requirement.TargetKey)))
                state = PersonIntakeItemState.Filled;
            else if (requirement.BlocksWhenEmpty)
                state = PersonIntakeItemState.Unresolved;
            else
                state = PersonIntakeItemState.Filled;

            findings.Add(new PersonIntakeFinding
            {
                TargetKey = requirement.TargetKey,
                AreaKey = requirement.AreaKey,
                State = state,
                CanDefer = requirement.CanDefer
            });
        }

        return findings;
    }

    /// <summary>
    /// Wizard saves pass the officer's current marks. A row left from the last save
    /// must not keep a field pending after the officer has turned that mark off and entered a value.
    /// </summary>
    private static bool IsPending(Person person, string targetKey, HashSet<string> draftPendingKeys) =>
        draftPendingKeys != null
            ? draftPendingKeys.Contains(targetKey)
            : HasPending(person, targetKey);

    public static bool IsLegacyOnly(Person person)
    {
        if (person == null || !person.IsDataIncomplete)
            return false;

        return person.PendingItems == null
            || !person.PendingItems.Any(item => item != null && !string.IsNullOrWhiteSpace(item.TargetKey));
    }

    /// <summary>
    /// Area labels already checked on a person who was marked incomplete before pending rows existed.
    /// Does not write.
    /// </summary>
    public static IReadOnlyList<string> LegacyAreaKeys(Person person)
    {
        if (!IsLegacyOnly(person))
            return Array.Empty<string>();

        var areas = new List<string>(9);
        if (person.IncompleteMissingPersonalData) areas.Add(PersonIncompleteDataLabels.PersonalData);
        if (person.IncompleteMissingPassport) areas.Add(PersonIncompleteDataLabels.Passport);
        if (person.IncompleteMissingCv) areas.Add(PersonIncompleteDataLabels.Cv);
        if (person.IncompleteMissingPhoto) areas.Add(PersonIncompleteDataLabels.Photo);
        if (person.IncompleteMissingEducation) areas.Add(PersonIncompleteDataLabels.Education);
        if (person.IncompleteMissingMedical) areas.Add(PersonIncompleteDataLabels.Medical);
        if (person.IncompleteMissingAddress) areas.Add(PersonIncompleteDataLabels.Address);
        if (person.IncompleteMissingFamilyDocs) areas.Add(PersonIncompleteDataLabels.FamilyDocs);
        if (person.IncompleteMissingOther) areas.Add(PersonIncompleteDataLabels.Other);
        return areas;
    }

    /// <summary>Writes one legacy pending row per checked area. No-op unless <see cref="IsLegacyOnly"/>.</summary>
    public static void MaterializeLegacy(Person person)
    {
        if (!IsLegacyOnly(person))
            return;

        person.PendingItems ??= new System.Collections.ObjectModel.ObservableCollection<PersonPendingItem>();
        foreach (var area in LegacyAreaKeys(person))
        {
            person.PendingItems.Add(new PersonPendingItem
            {
                Person = person,
                TargetKey = PersonPendingTargets.LegacyPrefix + area,
                AreaKey = area,
                Note = person.IncompleteNotes
            });
        }
    }

    /// <summary>
    /// A pending scalar is stored empty. Personal number stays null rather than the sentinel "0".
    /// Child records are not created or deleted here.
    /// Uses the rows currently on the person.
    /// </summary>
    public static void ClearPendingScalars(Person person)
    {
        if (person?.PendingItems == null)
            return;

        ClearPendingScalars(
            person,
            person.PendingItems
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.TargetKey))
                .Select(item => item.TargetKey));
    }

    /// <summary>
    /// Clears only the marks the officer is saving. A value entered after the previous
    /// Not received row is left as the officer typed it.
    /// </summary>
    public static void ClearPendingScalars(Person person, IEnumerable<string> pendingKeys)
    {
        if (person == null || pendingKeys == null)
            return;

        var keys = pendingKeys as HashSet<string> ?? new HashSet<string>(pendingKeys, StringComparer.Ordinal);
        if (keys.Contains(PersonPendingTargets.DateOfBirth))
            person.DateOfBirth = default;
        if (keys.Contains(PersonPendingTargets.Gender))
            person.Gender = null;
        if (keys.Contains(PersonPendingTargets.PersonalNumber))
            person.PersonalNumber = null;
        if (keys.Contains(PersonPendingTargets.BirthPlace))
            person.BirthPlace = null;
        if (keys.Contains(PersonPendingTargets.CountryOfBirth))
            person.CountryOfBirth = null;
        if (keys.Contains(PersonPendingTargets.Nationality))
            person.Nationality = null;
        if (keys.Contains(PersonPendingTargets.MaritalStatus))
            person.MaritalStatus = null;
        if (keys.Contains(PersonPendingTargets.VisaApplicationFamilyMembersText))
            person.VisaApplicationFamilyMembersText = null;
        if (keys.Contains(PersonPendingTargets.ForeignAddress))
            person.ForeignAddress = null;
        if (keys.Contains(PersonPendingTargets.ForeignAddressCountry))
            person.ForeignAddressCountry = null;
        if (keys.Contains(PersonPendingTargets.ProjectContract) && person.PersonRole != PersonRecordRole.FamilyMember)
            person.ProjectContract = null;
        if (keys.Contains(PersonPendingTargets.Subcontractor))
            person.Subcontractor = null;
        if (keys.Contains(PersonPendingTargets.SponsoringEmployee))
            person.SponsoringEmployee = null;
        if (keys.Contains(PersonPendingTargets.Relationship))
            person.Relationship = null;
        if (keys.Contains(PersonPendingTargets.Photo))
            person.Photo = null;
    }

    private static bool Applies(Who who, PersonRecordRole role) => who switch
    {
        Who.Employee => role == PersonRecordRole.Employee,
        Who.Family => role == PersonRecordRole.FamilyMember,
        _ => role == PersonRecordRole.Employee || role == PersonRecordRole.FamilyMember
    };

    private static bool IsFilled(Person person, string targetKey) => targetKey switch
    {
        PersonPendingTargets.FirstName => HasText(person.FirstName),
        PersonPendingTargets.LastName => HasText(person.LastName),
        PersonPendingTargets.DateOfBirth => person.DateOfBirth != default,
        PersonPendingTargets.Gender => person.Gender != null,
        PersonPendingTargets.PersonalNumber => HasText(person.PersonalNumber),
        PersonPendingTargets.BirthPlace => HasText(person.BirthPlace),
        PersonPendingTargets.CountryOfBirth => person.CountryOfBirth != null,
        PersonPendingTargets.Nationality => person.Nationality != null,
        PersonPendingTargets.MaritalStatus => person.MaritalStatus != null,
        PersonPendingTargets.VisaApplicationFamilyMembersText =>
            VisaFamilyMemberLinesHelper.IsNoneValue(person.VisaApplicationFamilyMembersText)
            || (!string.IsNullOrWhiteSpace(person.VisaApplicationFamilyMembersText)
                && !VisaFamilyMemberLinesHelper.IsManualVisaFamilyEmpty(person.VisaApplicationFamilyMembersText)),
        PersonPendingTargets.ForeignAddress => HasText(person.ForeignAddress),
        PersonPendingTargets.ForeignAddressCountry => person.ForeignAddressCountry != null,
        PersonPendingTargets.ProjectContract => person.ProjectContract != null
            || (person.PersonRole == PersonRecordRole.FamilyMember && person.SponsoringEmployee?.ProjectContract != null),
        PersonPendingTargets.Subcontractor => person.Subcontractor != null,
        PersonPendingTargets.SponsoringEmployee => person.SponsoringEmployee != null,
        PersonPendingTargets.Relationship => person.Relationship != null,
        PersonPendingTargets.Photo => person.Photo is { Length: > 0 },
        PersonPendingTargets.Passport => HasAny(person.Passports),
        PersonPendingTargets.Education => HasAny(person.Educations),
        PersonPendingTargets.MedicalRecord => HasAny(person.MedicalRecords),
        PersonPendingTargets.AddressOfResidence => HasAny(person.AddressesOfResidence),
        PersonPendingTargets.PersonDocument => HasAny(person.Documents),
        PersonPendingTargets.EmployeePositionHistory => HasAny(person.PositionHistory),
        PersonPendingTargets.TravelHistory => HasAny(person.TravelHistories),
        PersonPendingTargets.WorkDuty => HasAny(person.WorkDuties),
        PersonPendingTargets.EmployeeSalary => HasAny(person.Salaries),
        PersonPendingTargets.PersonFamilyRelationDocument => HasAny(person.FamilyRelationDocuments),
        _ => false
    };

    private static bool HasText(string value) => !string.IsNullOrWhiteSpace(value);

    private static bool HasAny<T>(IList<T> items) => items != null && items.Any(item => item != null);
}
