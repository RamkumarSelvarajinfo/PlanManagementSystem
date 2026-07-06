using HotChocolate.Execution;
using HotChocolate.Subscriptions;
using PlanManagementSystem.Presentation.GraphQL.Schema.Payloads;
using PlanManagementSystem.Presentation.GraphQL.Schema.Types;

namespace PlanManagementSystem.Presentation.GraphQL.Resolvers;

public sealed class Subscription
{
    [Subscribe(With = nameof(SubscribeOnStepAdded))]
    public StepAddedEvent? OnStepAdded([EventMessage] StepAddedEvent message) => message;

    public ValueTask<ISourceStream<StepAddedEvent>> SubscribeOnStepAdded(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        CancellationToken cancellationToken) =>
        receiver.SubscribeAsync<StepAddedEvent>(
            TopicNames.StepAdded(planId),
            cancellationToken);

    [Subscribe(With = nameof(SubscribeOnStepReordered))]
    public StepReorderedEvent? OnStepReordered([EventMessage] StepReorderedEvent message) => message;

    public ValueTask<ISourceStream<StepReorderedEvent>> SubscribeOnStepReordered(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        CancellationToken cancellationToken) =>
        receiver.SubscribeAsync<StepReorderedEvent>(
            TopicNames.StepReordered(planId),
            cancellationToken);

    [Subscribe(With = nameof(SubscribeOnStepEstimatedTimeUpdated))]
    public StepEstimatedTimeUpdatedEvent? OnStepEstimatedTimeUpdated([EventMessage] StepEstimatedTimeUpdatedEvent message) => message;

    public ValueTask<ISourceStream<StepEstimatedTimeUpdatedEvent>> SubscribeOnStepEstimatedTimeUpdated(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        CancellationToken cancellationToken) =>
        receiver.SubscribeAsync<StepEstimatedTimeUpdatedEvent>(
            TopicNames.StepEstimatedTimeUpdated(planId),
            cancellationToken);

    [Subscribe(With = nameof(SubscribeOnStepRemoved))]
    public StepRemovedEvent? OnStepRemoved([EventMessage] StepRemovedEvent message) => message;

    public ValueTask<ISourceStream<StepRemovedEvent>> SubscribeOnStepRemoved(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        CancellationToken cancellationToken) =>
        receiver.SubscribeAsync<StepRemovedEvent>(
            TopicNames.StepRemoved(planId),
            cancellationToken);

    [Subscribe(With = nameof(SubscribeOnPlanCreated))]
    public PlanView? OnPlanCreated([EventMessage] PlanView message) => message;

    public ValueTask<ISourceStream<PlanView>> SubscribeOnPlanCreated(
        [Service] ITopicEventReceiver receiver,
        CancellationToken cancellationToken) =>
        receiver.SubscribeAsync<PlanView>(TopicNames.PlanCreated, cancellationToken);
}

public static class TopicNames
{
    public static string PlanCreated => "PlanCreated";

    public static string StepAdded(Guid planId) => $"StepAdded:{planId}";

    public static string StepReordered(Guid planId) => $"StepReordered:{planId}";

    public static string StepEstimatedTimeUpdated(Guid planId) => $"StepEstimatedTimeUpdated:{planId}";

    public static string StepRemoved(Guid planId) => $"StepRemoved:{planId}";
}
