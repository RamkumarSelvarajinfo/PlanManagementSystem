using HotChocolate;
using MediatR;
using PlanManagementSystem.Application.Plans.Commands.AddStep;
using PlanManagementSystem.Application.Plans.Commands.CreatePlan;
using PlanManagementSystem.Application.Plans.Commands.RemoveStep;
using PlanManagementSystem.Application.Plans.Commands.ReorderStep;
using PlanManagementSystem.Application.Plans.Commands.UpdateStepEstimatedTime;
using PlanManagementSystem.Presentation.GraphQL.Schema.Inputs;
using PlanManagementSystem.Presentation.GraphQL.Schema.Payloads;
using PlanManagementSystem.Presentation.GraphQL.Schema.Types;

namespace PlanManagementSystem.Presentation.GraphQL.Resolvers;

public sealed class Mutation
{
    public async Task<CreatePlanPayload> CreatePlan(
        CreatePlanInput input,
        [Service] IMediator mediator,
        CancellationToken cancellationToken)
    {
        var dto = await mediator.Send(new CreatePlanCommand(input.Name), cancellationToken);
        return new CreatePlanPayload(dto.ToView());
    }

    public async Task<AddStepPayload> AddStep(
        AddStepInput input,
        [Service] IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new AddStepCommand(input.PlanId, input.Name, input.EstimatedTime),
            cancellationToken);
        return new AddStepPayload(result.Plan.ToView(), result.Step.ToView());
    }

    public async Task<ReorderStepPayload> ReorderStep(
        ReorderStepInput input,
        [Service] IMediator mediator,
        CancellationToken cancellationToken)
    {
        var dto = await mediator.Send(
            new ReorderStepCommand(input.PlanId, input.StepId, input.NewOrder),
            cancellationToken);
        return new ReorderStepPayload(dto.ToView());
    }

    public async Task<UpdateStepEstimatedTimePayload> UpdateStepEstimatedTime(
        UpdateStepEstimatedTimeInput input,
        [Service] IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new UpdateStepEstimatedTimeCommand(input.PlanId, input.StepId, input.EstimatedTime),
            cancellationToken);
        return new UpdateStepEstimatedTimePayload(result.Plan.ToView(), result.Step.ToView());
    }

    public async Task<RemoveStepPayload> RemoveStep(
        RemoveStepInput input,
        [Service] IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RemoveStepCommand(input.PlanId, input.StepId), cancellationToken);
        return new RemoveStepPayload(result.Plan.ToView(), result.RemovedStepId);
    }
}