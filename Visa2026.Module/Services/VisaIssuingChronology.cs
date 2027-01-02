using System;

namespace Visa2026.Module.Services;

/// <summary>
/// Issued-visa chronology: case date, invitation issued date, and visa issued date
/// may fall on the same calendar day. An earlier day is still rejected.
/// </summary>
public static class VisaIssuingChronology
{
    public static bool IsOnOrAfter(DateTime left, DateTime right) =>
        left.Date >= right.Date;

    public static bool IsValid(
        DateTime issueDate,
        DateTime? caseDate,
        DateTime? invitationIssuedDate)
    {
        if (issueDate == default)
            return true;

        var hasCaseDate = caseDate is DateTime caseDay && caseDay != default;
        var hasInvitationDate = invitationIssuedDate is DateTime invitationDay && invitationDay != default;

        if (hasInvitationDate)
        {
            if (!IsOnOrAfter(issueDate, invitationIssuedDate!.Value))
                return false;
            if (hasCaseDate && !IsOnOrAfter(invitationIssuedDate.Value, caseDate!.Value))
                return false;
            return true;
        }

        if (hasCaseDate)
            return IsOnOrAfter(issueDate, caseDate!.Value);

        return true;
    }
}