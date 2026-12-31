using FridayHelp.Api.Middleware;
using FridayHelp.Api.Models;

namespace FridayHelp.Api.Services;

public record EligibilityResult(bool IsEligible, string? Code, string? Message, object? Details);

/// <summary>
/// The single place where the three assignment conditions are evaluated.
/// Used by the API (AssignmentService) and, in a later phase, by the MCP server.
/// </summary>
public interface IEligibilityService
{
    /// <summary>Age at the slot date, by birth year difference (no month/day).</summary>
    int CalculateAge(int birthYear, DateOnly slotDate);

    /// <summary>Condition 1 — age range.</summary>
    EligibilityResult CheckAge(HouseholdMember member, Role role, DateOnly slotDate);

    /// <summary>Condition 2 — certification presence and validity at the slot date.</summary>
    EligibilityResult CheckCertification(HouseholdMember member, Role role, DateOnly slotDate, MemberRole? certification);

    /// <summary>Condition 3 — no overlapping slot for the same member on the same date.</summary>
    EligibilityResult CheckOverlap(FridaySlot newSlot, IEnumerable<FridaySlot> existingSlots);

    /// <summary>Runs all three conditions in order and stops at the first failure.</summary>
    EligibilityResult CheckAll(
        HouseholdMember member,
        Role role,
        FridaySlot slot,
        MemberRole? certification,
        IEnumerable<FridaySlot> existingSlots);
}

public class EligibilityService : IEligibilityService
{
    public int CalculateAge(int birthYear, DateOnly slotDate)
        => slotDate.Year - birthYear;

    public EligibilityResult CheckAge(HouseholdMember member, Role role, DateOnly slotDate)
    {
        var age = CalculateAge(member.BirthYear, slotDate);
        var ageOk = age >= role.MinAge && (role.MaxAge is null || age <= role.MaxAge);

        if (ageOk) return new EligibilityResult(true, null, null, null);

        var maxText = role.MaxAge is null ? "ללא הגבלה" : role.MaxAge.Value.ToString();
        return new EligibilityResult(
            false,
            "AGE_NOT_ELIGIBLE",
            $"גיל {age} — התפקיד דורש {role.MinAge}+ (מקסימום: {maxText})",
            new { memberAge = age, minAge = role.MinAge, maxAge = role.MaxAge });
    }

    public EligibilityResult CheckCertification(HouseholdMember member, Role role, DateOnly slotDate, MemberRole? certification)
    {
        if (!role.RequiresCertification)
        {
            return new EligibilityResult(true, null, null, null);
        }

        if (certification is null)
        {
            return new EligibilityResult(
                false,
                "CERTIFICATION_MISSING",
                $"אין הסמכה לתפקיד '{role.Name}'",
                new { memberId = member.Id, roleId = role.Id });
        }

        if (certification.ExpiresOn < slotDate)
        {
            return new EligibilityResult(
                false,
                "CERTIFICATION_EXPIRED",
                $"ההסמכה של {member.FullName} לתפקיד '{role.Name}' פגה ב-{certification.ExpiresOn:yyyy-MM-dd}",
                new { memberId = member.Id, roleId = role.Id, expiresOn = certification.ExpiresOn });
        }

        return new EligibilityResult(true, null, null, null);
    }

    public EligibilityResult CheckOverlap(FridaySlot newSlot, IEnumerable<FridaySlot> existingSlots)
    {
        var conflict = existingSlots.FirstOrDefault(s =>
            s.Id != newSlot.Id &&
            s.SlotDate == newSlot.SlotDate &&
            s.StartTime < newSlot.EndTime &&
            s.EndTime > newSlot.StartTime);

        if (conflict is null) return new EligibilityResult(true, null, null, null);

        return new EligibilityResult(
            false,
            "TIME_OVERLAP",
            $"חפיפה עם משבצת {conflict.StartTime:HH:mm}–{conflict.EndTime:HH:mm}",
            new
            {
                conflictingSlotId = conflict.Id,
                conflictingStartTime = conflict.StartTime.ToString("HH:mm"),
                conflictingEndTime = conflict.EndTime.ToString("HH:mm")
            });
    }

    public EligibilityResult CheckAll(
        HouseholdMember member,
        Role role,
        FridaySlot slot,
        MemberRole? certification,
        IEnumerable<FridaySlot> existingSlots)
    {
        var age = CheckAge(member, role, slot.SlotDate);
        if (!age.IsEligible) return age;

        var cert = CheckCertification(member, role, slot.SlotDate, certification);
        if (!cert.IsEligible) return cert;

        return CheckOverlap(slot, existingSlots);
    }
}
