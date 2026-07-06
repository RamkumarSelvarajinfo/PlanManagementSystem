using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace PlanManagementSystem.Domain.Common;

public static class Guard
{
    public static void AgainstNullOrWhiteSpace(
        [NotNull] string? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{paramName} must not be null, empty, or whitespace.");
        }
    }

    public static void AgainstOutOfRange(
        int value,
        int min,
        int max,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value < min || value > max)
        {
            throw new DomainException($"{paramName} must be between {min} and {max} (inclusive). Actual: {value}.");
        }
    }

    public static void AgainstOutOfRange(
        long value,
        long min,
        long max,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value < min || value > max)
        {
            throw new DomainException($"{paramName} must be between {min} and {max} (inclusive). Actual: {value}.");
        }
    }

    public static void AgainstCondition(
        bool condition,
        string message,
        [CallerArgumentExpression(nameof(condition))] string? paramName = null)
    {
        if (condition)
        {
            throw new DomainException($"{paramName}: {message}");
        }
    }

    public static void AgainstNull(
        [NotNull] object? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value is null)
        {
            throw new DomainException($"{paramName} must not be null.");
        }
    }
}