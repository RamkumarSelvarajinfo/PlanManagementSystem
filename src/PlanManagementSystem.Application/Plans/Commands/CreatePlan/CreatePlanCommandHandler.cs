using MediatR;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Dtos;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Application.Plans.Commands.CreatePlan;

public sealed class CreatePlanCommandHandler : IRequestHandler<CreatePlanCommand, PlanDto>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IEventPublisher _eventPublisher;

    public CreatePlanCommandHandler(
        IApplicationDbContext dbContext,
        IClock clock,
        IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _clock = clock;
        _eventPublisher = eventPublisher;
    }

    public async Task<PlanDto> Handle(CreatePlanCommand request, CancellationToken cancellationToken)
    {
        var name = PlanName.Create(request.Name);
        var plan = Plan.Create(name, _clock);

        _dbContext.Plans.Add(plan);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = plan.ToDto();
        await _eventPublisher.PublishAsync(new PlanCreatedIntegrationEvent(dto), cancellationToken);

        return dto;
    }
}