using MediatR;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Dtos;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Domain.Common;

namespace PlanManagementSystem.Application.Plans.Commands.ReorderStep;

public sealed class ReorderStepCommandHandler : IRequestHandler<ReorderStepCommand, PlanDto>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;

    public ReorderStepCommandHandler(IApplicationDbContext dbContext, IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
    }

    public async Task<PlanDto> Handle(ReorderStepCommand request, CancellationToken cancellationToken)
    {
        var plan = await _dbContext.Plans.GetByIdAsync(request.PlanId, cancellationToken)
            ?? throw new DomainException($"Plan with id '{request.PlanId}' was not found.");

        plan.ReorderStep(request.StepId, request.NewOrder);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = plan.ToDto();
        await _eventPublisher.PublishAsync(new StepReorderedIntegrationEvent(dto), cancellationToken);

        return dto;
    }
}