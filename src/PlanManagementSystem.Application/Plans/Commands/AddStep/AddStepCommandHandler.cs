using MediatR;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Application.Plans.Commands.AddStep;

public sealed class AddStepCommandHandler : IRequestHandler<AddStepCommand, AddStepResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;

    public AddStepCommandHandler(IApplicationDbContext dbContext, IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
    }

    public async Task<AddStepResult> Handle(AddStepCommand request, CancellationToken cancellationToken)
    {
        var plan = await _dbContext.Plans.GetByIdAsync(request.PlanId, cancellationToken)
            ?? throw new DomainException($"Plan with id '{request.PlanId}' was not found.");

        var stepName = StepName.Create(request.Name);
        var estimatedTime = EstimatedTime.Parse(request.EstimatedTime);

        var step = plan.AddStep(stepName, estimatedTime);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var stepDto = step.ToDto();
        var planDto = plan.ToDto();

        await _eventPublisher.PublishAsync(
            new StepAddedIntegrationEvent(plan.Id, stepDto),
            cancellationToken);

        return new AddStepResult(planDto, stepDto);
    }
}