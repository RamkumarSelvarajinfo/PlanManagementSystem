using MediatR;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Domain.Common;

namespace PlanManagementSystem.Application.Plans.Commands.RemoveStep;

public sealed class RemoveStepCommandHandler : IRequestHandler<RemoveStepCommand, RemoveStepResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;

    public RemoveStepCommandHandler(IApplicationDbContext dbContext, IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
    }

    public async Task<RemoveStepResult> Handle(RemoveStepCommand request, CancellationToken cancellationToken)
    {
        var plan = await _dbContext.Plans.GetByIdAsync(request.PlanId, cancellationToken)
            ?? throw new DomainException($"Plan with id '{request.PlanId}' was not found.");

        plan.RemoveStep(request.StepId);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var planDto = plan.ToDto();

        await _eventPublisher.PublishAsync(
            new StepRemovedIntegrationEvent(plan.Id, request.StepId, planDto),
            cancellationToken);

        return new RemoveStepResult(planDto, request.StepId);
    }
}