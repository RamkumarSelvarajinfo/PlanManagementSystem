using PlanManagementSystem.Domain.Common;

namespace PlanManagementSystem.Domain.Plans;

public sealed class PlanName : ValueObject
{
    public const int MinLength = 3;
    public const int MaxLength = 100;

    public string Value { get; }

    private PlanName(string value)
    {
        Value = value;
    }

    public static PlanName Create(string value)
    {
        if (value is null)
        {
            throw new DomainException("Plan name must not be null.");
        }

        var trimmed = value.Trim();

        Guard.AgainstNullOrWhiteSpace(trimmed, nameof(value));

        if (trimmed.Length < MinLength || trimmed.Length > MaxLength)
        {
            throw new DomainException(
                $"Plan name length must be between {MinLength} and {MaxLength} characters (after trimming). Actual: {trimmed.Length}.");
        }

        return new PlanName(trimmed);
    }

    public override string ToString() => Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}