using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.IntegrationEvents;

public sealed record PlanCreatedIntegrationEvent(PlanDto Plan) : IIntegrationEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record StepAddedIntegrationEvent(Guid PlanId, StepDto Step) : IIntegrationEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record StepReorderedIntegrationEvent(PlanDto Plan) : IIntegrationEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record StepEstimatedTimeUpdatedIntegrationEvent(Guid PlanId, StepDto Step) : IIntegrationEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record StepRemovedIntegrationEvent(Guid PlanId, Guid RemovedStepId, PlanDto Plan) : IIntegrationEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}