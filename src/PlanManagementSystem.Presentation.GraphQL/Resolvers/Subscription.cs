using System.Runtime.CompilerServices;
using HotChocolate;
using HotChocolate.Subscriptions;
using HotChocolate.Types;
using PlanManagementSystem.Presentation.GraphQL.Schema.Payloads;
using PlanManagementSystem.Presentation.GraphQL.Schema.Types;

namespace PlanManagementSystem.Presentation.GraphQL.Resolvers;

public sealed class Subscription
{
    [Subscribe(MessageType = typeof(StepAddedEvent))]
    public async IAsyncEnumerable<StepAddedEvent?> OnStepAdded(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var stream = await receiver.SubscribeAsync<StepAddedEvent>(
            TopicNames.StepAdded(planId),
            cancellationToken);
        await foreach (var message in stream.ReadEventsAsync().WithCancellation(cancellationToken))
        {
            yield return message;
        }
    }

    [Subscribe(MessageType = typeof(StepReorderedEvent))]
    public async IAsyncEnumerable<StepReorderedEvent?> OnStepReordered(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var stream = await receiver.SubscribeAsync<StepReorderedEvent>(
            TopicNames.StepReordered(planId),
            cancellationToken);
        await foreach (var message in stream.ReadEventsAsync().WithCancellation(cancellationToken))
        {
            yield return message;
        }
    }

    [Subscribe(MessageType = typeof(StepEstimatedTimeUpdatedEvent))]
    public async IAsyncEnumerable<StepEstimatedTimeUpdatedEvent?> OnStepEstimatedTimeUpdated(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var stream = await receiver.SubscribeAsync<StepEstimatedTimeUpdatedEvent>(
            TopicNames.StepEstimatedTimeUpdated(planId),
            cancellationToken);
        await foreach (var message in stream.ReadEventsAsync().WithCancellation(cancellationToken))
        {
            yield return message;
        }
    }

    [Subscribe(MessageType = typeof(StepRemovedEvent))]
    public async IAsyncEnumerable<StepRemovedEvent?> OnStepRemoved(
        Guid planId,
        [Service] ITopicEventReceiver receiver,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var stream = await receiver.SubscribeAsync<StepRemovedEvent>(
            TopicNames.StepRemoved(planId),
            cancellationToken);
        await foreach (var message in stream.ReadEventsAsync().WithCancellation(cancellationToken))
        {
            yield return message;
        }
    }

    [Subscribe(MessageType = typeof(PlanView))]
    public async IAsyncEnumerable<PlanView?> OnPlanCreated(
        [Service] ITopicEventReceiver receiver,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var stream = await receiver.SubscribeAsync<PlanView>(TopicNames.PlanCreated, cancellationToken);
        await foreach (var message in stream.ReadEventsAsync().WithCancellation(cancellationToken))
        {
            yield return message;
        }
    }
}

public static class TopicNames
{
    public static string PlanCreated => "PlanCreated";

    public static string StepAdded(Guid planId) => $"StepAdded:{planId}";

    public static string StepReordered(Guid planId) => $"StepReordered:{planId}";

    public static string StepEstimatedTimeUpdated(Guid planId) => $"StepEstimatedTimeUpdated:{planId}";

    public static string StepRemoved(Guid planId) => $"StepRemoved:{planId}";
}