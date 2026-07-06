namespace PlanManagementSystem.Application.Abstractions.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}