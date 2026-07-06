namespace PlanManagementSystem.Domain.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}