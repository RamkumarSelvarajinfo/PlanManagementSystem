using MediatR;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Application.Plans.Commands.UpdateStepEstimatedTime;

public sealed class UpdateStepEstimatedTimeCommandHandler : IRequestHandler<UpdateStepEstimatedTimeCommand, UpdateStepEstimatedTimeResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;

    public UpdateStepEstimatedTimeCommandHandler(IApplicationDbContext dbContext, IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
    }

    public async Task<UpdateStepEstimatedTimeResult> Handle(UpdateStepEstimatedTimeCommand request, CancellationToken cancellationToken)
    {
        var plan = await _dbContext.Plans.GetByIdAsync(request.PlanId, cancellationToken)
            ?? throw new DomainException($"Plan with id '{request.PlanId}' was not found.");

        var newEstimatedTime = EstimatedTime.Parse(request.EstimatedTime);
        plan.UpdateStepEstimatedTime(request.StepId, newEstimatedTime);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var step = plan.Steps.First(s => s.Id == request.StepId);
        var stepDto = step.ToDto();
        var planDto = plan.ToDto();

        await _eventPublisher.PublishAsync(
            new StepEstimatedTimeUpdatedIntegrationEvent(plan.Id, stepDto),
            cancellationToken);

        return new UpdateStepEstimatedTimeResult(planDto, stepDto);
    }
}