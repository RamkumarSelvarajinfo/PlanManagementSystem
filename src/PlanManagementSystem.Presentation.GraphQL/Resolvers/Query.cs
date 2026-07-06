using HotChocolate;
using MediatR;
using PlanManagementSystem.Application.Plans.Queries.GetPlanById;
using PlanManagementSystem.Application.Plans.Queries.GetPlans;
using PlanManagementSystem.Presentation.GraphQL.Schema.Types;

namespace PlanManagementSystem.Presentation.GraphQL.Resolvers;

public sealed class Query
{
    public async Task<IReadOnlyList<PlanView>> GetPlans(
        [Service] IMediator mediator,
        CancellationToken cancellationToken)
    {
        var plans = await mediator.Send(new GetPlansQuery(), cancellationToken);
        return plans.Select(p => p.ToView()).ToList();
    }

    public async Task<PlanView?> GetPlanById(
        Guid planId,
        [Service] IMediator mediator,
        CancellationToken cancellationToken)
    {
        var plan = await mediator.Send(new GetPlanByIdQuery(planId), cancellationToken);
        return plan?.ToView();
    }
}