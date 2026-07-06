using System.Globalization;
using System.Text.RegularExpressions;
using PlanManagementSystem.Domain.Common;

namespace PlanManagementSystem.Domain.Plans;

public sealed class EstimatedTime : ValueObject
{
    public const int MinMinutes = 1;
    public const int MaxMinutes = 479;

    private static readonly Regex MinutesOnlyPattern =
        new(@"^\s*(?<value>\d+)m\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex HoursOnlyPattern =
        new(@"^\s*(?<value>\d+)h\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex HoursAndMinutesPattern =
        new(@"^\s*(?<hours>\d+)h\s+(?<minutes>\d+)m\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public int TotalMinutes { get; }

    private EstimatedTime(int totalMinutes)
    {
        TotalMinutes = totalMinutes;
    }

    public static EstimatedTime Parse(string input)
    {
        if (input is null)
        {
            throw new DomainException("Estimated time must not be null.");
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            throw new DomainException("Estimated time must not be empty or whitespace.");
        }

        var hoursMatch = HoursAndMinutesPattern.Match(input);
        if (hoursMatch.Success)
        {
            var hours = int.Parse(hoursMatch.Groups["hours"].Value, CultureInfo.InvariantCulture);
            var minutes = int.Parse(hoursMatch.Groups["minutes"].Value, CultureInfo.InvariantCulture);

            if (minutes >= 60)
            {
                throw new DomainException(
                    $"Minutes component in '{input}' must be less than 60 (strict grammar).");
            }

            return FromMinutes((hours * 60) + minutes);
        }

        var hoursOnlyMatch = HoursOnlyPattern.Match(input);
        if (hoursOnlyMatch.Success)
        {
            var hours = int.Parse(hoursOnlyMatch.Groups["value"].Value, CultureInfo.InvariantCulture);
            return FromMinutes(hours * 60);
        }

        var minutesOnlyMatch = MinutesOnlyPattern.Match(input);
        if (minutesOnlyMatch.Success)
        {
            var minutes = int.Parse(minutesOnlyMatch.Groups["value"].Value, CultureInfo.InvariantCulture);
            return FromMinutes(minutes);
        }

        throw new DomainException(
            $"Estimated time '{input}' is not a recognized duration. Accepted forms: '45m', '1h', '1h 30m'.");
    }

    public static EstimatedTime FromMinutes(int totalMinutes)
    {
        if (totalMinutes <= 0 || totalMinutes >= 480)
        {
            throw new DomainException(
                $"Estimated time must satisfy 0 < minutes < 480. Actual: {totalMinutes}.");
        }

        return new EstimatedTime(totalMinutes);
    }

    public string Display
    {
        get
        {
            if (TotalMinutes % 60 == 0)
            {
                return $"{TotalMinutes / 60}h";
            }

            var hours = TotalMinutes / 60;
            var minutes = TotalMinutes % 60;

            return hours > 0 ? $"{hours}h {minutes}m" : $"{minutes}m";
        }
    }

    public override string ToString() => Display;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TotalMinutes;
    }
}