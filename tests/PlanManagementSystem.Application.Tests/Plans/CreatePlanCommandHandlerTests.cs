using FluentAssertions;
using NSubstitute;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Commands.CreatePlan;
using PlanManagementSystem.Application.Plans.IntegrationEvents;
using PlanManagementSystem.Application.Tests.Common;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Application.Tests.Plans;

public class CreatePlanCommandHandlerTests
{
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    public CreatePlanCommandHandlerTests()
    {
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 5, 1, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Handle_CreatesPlanAndPersists()
    {
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);

        var handler = new CreatePlanCommandHandler(ctx, _clock, _eventPublisher);

        var result = await handler.Handle(new CreatePlanCommand("Sprint 42"), CancellationToken.None);

        result.Name.Should().Be("Sprint 42");
        result.Steps.Should().BeEmpty();
        repo.Received(1).Add(Arg.Is<Plan>(p => p.Name.Value == "Sprint 42"));
        await ctx.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PublishesPlanCreatedEvent()
    {
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out _);

        var handler = new CreatePlanCommandHandler(ctx, _clock, _eventPublisher);

        await handler.Handle(new CreatePlanCommand("Sprint 42"), CancellationToken.None);

        await _eventPublisher.Received(1).PublishAsync(
            Arg.Is<PlanCreatedIntegrationEvent>(e => e.Plan.Name == "Sprint 42"),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public async Task Handle_WithInvalidName_Throws(string name)
    {
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out _);

        var handler = new CreatePlanCommandHandler(ctx, _clock, _eventPublisher);

        var act = () => handler.Handle(new CreatePlanCommand(name), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
    }
}