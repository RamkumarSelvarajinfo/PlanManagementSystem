using FluentAssertions;
using NSubstitute;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Commands.AddStep;
using PlanManagementSystem.Application.Plans.Commands.ReorderStep;
using PlanManagementSystem.Application.Tests.Common;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Application.Tests.Plans;

public class MutationRollbackTests
{
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    public MutationRollbackTests()
    {
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 5, 1, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task AddStep_FailingValidation_DoesNotPersist()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));

        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(plan.Id, Arg.Any<CancellationToken>()).Returns(plan);

        var handler = new AddStepCommandHandler(ctx, _eventPublisher);

        var act = () => handler.Handle(new AddStepCommand(plan.Id, "New Step", "abc"), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();

        await ctx.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _eventPublisher.DidNotReceive().PublishAsync(Arg.Any<IIntegrationEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReorderStep_WithUnknownPlan_DoesNotPersistOrPublish()
    {
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Plan?)null);

        var handler = new ReorderStepCommandHandler(ctx, _eventPublisher);

        var act = () => handler.Handle(new ReorderStepCommand(Guid.NewGuid(), Guid.NewGuid(), 1), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
        await ctx.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _eventPublisher.DidNotReceive().PublishAsync(Arg.Any<IIntegrationEvent>(), Arg.Any<CancellationToken>());
    }
}