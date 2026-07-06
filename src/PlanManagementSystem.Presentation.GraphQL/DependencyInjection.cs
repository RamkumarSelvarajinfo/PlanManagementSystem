using Microsoft.Extensions.DependencyInjection;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Presentation.GraphQL.Errors;
using PlanManagementSystem.Presentation.GraphQL.Resolvers;
using PlanManagementSystem.Presentation.GraphQL.Schema.Payloads;
using PlanManagementSystem.Presentation.GraphQL.Schema.Types;
using PlanManagementSystem.Presentation.GraphQL.Services;

namespace PlanManagementSystem.Presentation.GraphQL;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services
            .AddGraphQLServer()
            .AddQueryType<Query>()
            .AddMutationType<Mutation>()
            .AddSubscriptionType<Subscription>()
            .AddType<PlanView>()
            .AddType<StepView>()
            .AddType<EstimatedTimeView>()
            .AddType<CreatePlanPayload>()
            .AddType<AddStepPayload>()
            .AddType<ReorderStepPayload>()
            .AddType<UpdateStepEstimatedTimePayload>()
            .AddType<RemoveStepPayload>()
            .AddType<StepAddedEvent>()
            .AddType<StepReorderedEvent>()
            .AddType<StepEstimatedTimeUpdatedEvent>()
            .AddType<StepRemovedEvent>()
            .AddInMemorySubscriptions()
            .AddErrorFilter<DomainExceptionErrorFilter>();

        services.AddSingleton<IEventPublisher, HotChocolateTopicEventPublisher>();

        return services;
    }
}