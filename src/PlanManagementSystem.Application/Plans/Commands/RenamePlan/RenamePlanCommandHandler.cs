using MediatR;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Dtos;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Application.Plans.Commands.RenamePlan;

public sealed class RenamePlanCommandHandler : IRequestHandler<RenamePlanCommand, PlanDto>
{
    private readonly IApplicationDbContext _dbContext;

    public RenamePlanCommandHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PlanDto> Handle(RenamePlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await _dbContext.Plans.GetByIdAsync(request.PlanId, cancellationToken)
            ?? throw new DomainException($"Plan with id '{request.PlanId}' was not found.");

        var newName = PlanName.Create(request.Name);
        plan.Rename(newName);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return plan.ToDto();
    }
}