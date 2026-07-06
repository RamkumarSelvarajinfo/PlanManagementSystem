using Microsoft.EntityFrameworkCore;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Domain.Plans;
using PlanManagementSystem.Infrastructure.Persistence.Configurations;

namespace PlanManagementSystem.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext, IApplicationDbContext, IPlanRepository
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Plan> PlansSet => Set<Plan>();

    public IPlanRepository Plans => this;

    public async Task<Plan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await PlansSet
            .Include(p => p.Steps)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Plan>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await PlansSet
            .Include(p => p.Steps)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(PlanName name, CancellationToken cancellationToken = default)
    {
        return await PlansSet
            .AnyAsync(p => p.Name == name, cancellationToken);
    }

    public void Add(Plan plan)
    {
        PlansSet.Add(plan);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new PlanConfiguration());
        modelBuilder.ApplyConfiguration(new StepConfiguration());
    }
}