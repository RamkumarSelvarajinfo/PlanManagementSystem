using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Application.Abstractions.Persistence;

public interface IApplicationDbContext
{
    IPlanRepository Plans { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}