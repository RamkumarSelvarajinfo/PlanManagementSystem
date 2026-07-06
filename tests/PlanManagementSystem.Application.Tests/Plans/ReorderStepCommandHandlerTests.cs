using FluentAssertions;
using NSubstitute;
using PlanManagementSystem.Application.Abstractions.Messaging;
using PlanManagementSystem.Application.Abstractions.Persistence;
using PlanManagementSystem.Application.Plans.Commands.ReorderStep;
using PlanManagementSystem.Application.Tests.Common;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Application.Tests.Plans;

public class ReorderStepCommandHandlerTests
{
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    public ReorderStepCommandHandlerTests()
    {
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 5, 1, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Handle_ResequencesSteps()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        var a = plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));
        var b = plan.AddStep(StepName.Create("Step Two"), EstimatedTime.FromMinutes(20));
        var c = plan.AddStep(StepName.Create("Step Three"), EstimatedTime.FromMinutes(30));

        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(plan.Id, Arg.Any<CancellationToken>()).Returns(plan);

        var handler = new ReorderStepCommandHandler(ctx, _eventPublisher);

        var result = await handler.Handle(new ReorderStepCommand(plan.Id, c.Id, 1), CancellationToken.None);

        result.Steps.Select(s => s.Id).Should().Equal(new[] { c.Id, a.Id, b.Id });
        result.Steps.Select(s => s.Order).Should().Equal(1, 2, 3);
        await ctx.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithMissingPlan_Throws()
    {
        var ctx = TestDbContextExtensions.CreateWithPlanRepository(out var repo);
        repo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Plan?)null);

        var handler = new ReorderStepCommandHandler(ctx, _eventPublisher);

        var act = () => handler.Handle(new ReorderStepCommand(Guid.NewGuid(), Guid.NewGuid(), 1), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
    }
}