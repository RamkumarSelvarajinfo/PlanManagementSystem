using MediatR;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Queries.GetPlanById;

public sealed class GetPlanByIdQueryHandler : IRequestHandler<GetPlanByIdQuery, PlanDto?>
{
    private readonly IApplicationDbContext _dbContext;

    public GetPlanByIdQueryHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PlanDto?> Handle(GetPlanByIdQuery request, CancellationToken cancellationToken)
    {
        var plan = await _dbContext.Plans.GetByIdAsync(request.PlanId, cancellationToken);
        return plan?.ToDto();
    }
}