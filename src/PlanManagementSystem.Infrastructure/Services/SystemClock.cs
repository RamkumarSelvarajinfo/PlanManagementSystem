using PlanManagementSystem.Domain.Abstractions;

namespace PlanManagementSystem.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}