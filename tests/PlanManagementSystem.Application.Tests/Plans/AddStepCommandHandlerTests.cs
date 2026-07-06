using FluentAssertions;
using NSubstitute;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Commands.AddStep;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Application.Tests.Common;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Application.Tests.Plans;

public class AddStepCommandHandlerTests
{
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    public AddStepCommandHandlerTests()
    {
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 5, 1, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Handle_AppendsStepAndPersists()
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(plan.Id, Arg.Any<CancellationToken>()).Returns(plan);

        var handler = new AddStepCommandHandler(ctx, _eventPublisher);

        var result = await handler.Handle(
            new AddStepCommand(plan.Id, "Design step", "45m"),
            CancellationToken.None);

        result.Plan.Steps.Should().HaveCount(1);
        result.Step.Name.Should().Be("Design step");
        result.Step.TotalMinutes.Should().Be(45);
        result.Step.Order.Should().Be(1);
        await ctx.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PublishesStepAddedEvent()
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(plan.Id, Arg.Any<CancellationToken>()).Returns(plan);

        var handler = new AddStepCommandHandler(ctx, _eventPublisher);

        await handler.Handle(
            new AddStepCommand(plan.Id, "Build step", "1h 30m"),
            CancellationToken.None);

        await _eventPublisher.Received(1).PublishAsync(
            Arg.Is<StepAddedIntegrationEvent>(e => e.PlanId == plan.Id && e.Step.TotalMinutes == 90),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithMissingPlan_Throws()
    {
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Plan?)null);

        var handler = new AddStepCommandHandler(ctx, _eventPublisher);

        var act = () => handler.Handle(new AddStepCommand(Guid.NewGuid(), "Step", "30m"), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a duration")]
    [InlineData("0m")]
    [InlineData("1h 60m")]
    public async Task Handle_WithInvalidEstimatedTime_Throws(string estimate)
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(plan.Id, Arg.Any<CancellationToken>()).Returns(plan);

        var handler = new AddStepCommandHandler(ctx, _eventPublisher);

        var act = () => handler.Handle(new AddStepCommand(plan.Id, "Step", estimate), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
    }
}