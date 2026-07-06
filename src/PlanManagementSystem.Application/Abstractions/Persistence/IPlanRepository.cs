using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Application.Abstractions.Persistence;

public interface IPlanRepository
{
    Task<Plan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Plan>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(PlanName name, CancellationToken cancellationToken = default);

    void Add(Plan plan);
}