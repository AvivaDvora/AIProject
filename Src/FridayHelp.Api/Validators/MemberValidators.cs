using FluentValidation;
using FridayHelp.Api.Dtos;

namespace FridayHelp.Api.Validators;

public class MemberRequestValidator : AbstractValidator<MemberRequest>
{
    public MemberRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("שם חובה")
            .MaximumLength(100).WithMessage("שם עד 100 תווים");

        RuleFor(x => x.BirthYear)
            .InclusiveBetween(1930, 2027).WithMessage("שנת לידה בין 1930 ל-2027");

        RuleFor(x => x.MemberType)
            .NotEmpty().WithMessage("סוג משתמש חובה")
            .Must(t => t is "parent" or "child").WithMessage("סוג משתמש חייב להיות parent או child");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("סיסמה חובה")
            .Length(8, 72).WithMessage("סיסמה בין 8 ל-72 תווים")
            .Must(p => p != null && p.Any(char.IsLetter) && p.Any(char.IsDigit))
            .WithMessage("הסיסמה חייבת להכיל אות וספרה")
            .Must((req, p) => p == null || string.IsNullOrEmpty(req.FullName) || !p.Contains(req.FullName, StringComparison.OrdinalIgnoreCase))
            .WithMessage("הסיסמה אינה יכולה להכיל את שם המשתמש")
            .When(x => !string.IsNullOrEmpty(x.Password));
    }
}

public class RoleRequestValidator : AbstractValidator<RoleRequest>
{
    public RoleRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("שם תפקיד חובה")
            .MaximumLength(80).WithMessage("שם תפקיד עד 80 תווים");

        RuleFor(x => x.MinAge)
            .GreaterThanOrEqualTo(0).WithMessage("גיל מינימלי חייב להיות ≥ 0");

        RuleFor(x => x.MaxAge)
            .GreaterThanOrEqualTo(x => x.MinAge)
            .When(x => x.MaxAge.HasValue)
            .WithMessage("גיל מקסימלי חייב להיות ≥ גיל מינימלי");

        RuleFor(x => x.MinPeopleRequired)
            .GreaterThanOrEqualTo(1).WithMessage("מספר נדרש חייב להיות ≥ 1");

        RuleFor(x => x.CertificationValidMonths)
            .NotNull().WithMessage("משך תוקף הסמכה חובה כשנדרשת הסמכה")
            .GreaterThan(0).WithMessage("משך תוקף הסמכה חייב להיות > 0")
            .When(x => x.RequiresCertification);
    }
}

public class SlotRequestValidator : AbstractValidator<SlotRequest>
{
    public SlotRequestValidator()
    {
        RuleFor(x => x.SlotDate)
            .NotEmpty().WithMessage("תאריך חובה")
            .Must(d => d >= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("תאריך המשבצת חייב להיות היום או בעתיד");

        RuleFor(x => x.StartTime)
            .NotEmpty().WithMessage("שעת התחלה חובה");

        RuleFor(x => x.EndTime)
            .NotEmpty().WithMessage("שעת סיום חובה");

        RuleFor(x => x)
            .Must(x => TimeOnly.TryParse(x.StartTime, out var s) && TimeOnly.TryParse(x.EndTime, out var e) && e > s)
            .WithMessage("שעת הסיום חייבת להיות אחרי שעת ההתחלה");

        RuleFor(x => x.RoleId)
            .GreaterThan(0).WithMessage("תפקיד חובה");
    }
}

public class MemberRoleRequestValidator : AbstractValidator<MemberRoleRequest>
{
    public MemberRoleRequestValidator()
    {
        RuleFor(x => x.MemberId).GreaterThan(0).WithMessage("אדם חובה");
        RuleFor(x => x.RoleId).GreaterThan(0).WithMessage("תפקיד חובה");
        RuleFor(x => x.CertifiedOn)
            .NotEmpty().WithMessage("תאריך הסמכה חובה")
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("תאריך ההסמכה לא יכול להיות בעתיד");
    }
}

public class AssignmentRequestValidator : AbstractValidator<AssignmentRequest>
{
    public AssignmentRequestValidator()
    {
        RuleFor(x => x.SlotId).GreaterThan(0).WithMessage("משבצת חובה");
        RuleFor(x => x.MemberId).GreaterThan(0).WithMessage("אדם חובה");
    }
}
