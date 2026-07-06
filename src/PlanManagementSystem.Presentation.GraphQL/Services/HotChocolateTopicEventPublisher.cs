using HotChocolate.Subscriptions;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Presentation.GraphQL.Resolvers;
using PlanManagementSystem.Presentation.GraphQL.Schema.Types;

namespace PlanManagementSystem.Presentation.GraphQL.Services;

public sealed class HotChocolateTopicEventPublisher : IEventPublisher
{
    private readonly ITopicEventSender _sender;

    public HotChocolateTopicEventPublisher(ITopicEventSender sender)
    {
        _sender = sender;
    }

    public async Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        switch (integrationEvent)
        {
            case PlanCreatedIntegrationEvent e:
                await _sender.SendAsync(TopicNames.PlanCreated, e.Plan.ToView(), cancellationToken);
                break;
            case StepAddedIntegrationEvent e:
                await _sender.SendAsync(
                    TopicNames.StepAdded(e.PlanId),
                    new Schema.Payloads.StepAddedEvent(e.PlanId, e.Step.ToView()),
                    cancellationToken);
                break;
            case StepReorderedIntegrationEvent e:
                await _sender.SendAsync(
                    TopicNames.StepReordered(e.Plan.Id),
                    new Schema.Payloads.StepReorderedEvent(e.Plan.Id, e.Plan.ToView()),
                    cancellationToken);
                break;
            case StepEstimatedTimeUpdatedIntegrationEvent e:
                await _sender.SendAsync(
                    TopicNames.StepEstimatedTimeUpdated(e.PlanId),
                    new Schema.Payloads.StepEstimatedTimeUpdatedEvent(e.PlanId, e.Step.ToView()),
                    cancellationToken);
                break;
            case StepRemovedIntegrationEvent e:
                await _sender.SendAsync(
                    TopicNames.StepRemoved(e.PlanId),
                    new Schema.Payloads.StepRemovedEvent(e.PlanId, e.RemovedStepId, e.Plan.ToView()),
                    cancellationToken);
                break;
        }
    }
}