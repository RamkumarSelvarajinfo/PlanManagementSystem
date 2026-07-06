using FluentAssertions;
using NSubstitute;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Common;
using PlanManagementSystem.Domain.Plans;
using Xunit;

namespace PlanManagementSystem.Domain.Tests.Plans;

public class PlanAggregateTests
{
    private readonly IClock _clock = Substitute.For<IClock>();

    public PlanAggregateTests()
    {
        _clock.UtcNow.Returns(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Create_WithValidName_SetsFields()
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);

        plan.Id.Should().NotBe(Guid.Empty);
        plan.Name.Value.Should().Be("Sprint 42");
        plan.CreatedAt.Should().Be(_clock.UtcNow);
        plan.Steps.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithNullName_Throws()
    {
        var act = () => Plan.Create(null!, _clock);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_WithNullClock_Throws()
    {
        var act = () => Plan.Create(PlanName.Create("Plan"), null!);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AddStep_AppendsInOrder()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        plan.AddStep(StepName.Create("Step Alpha"), EstimatedTime.FromMinutes(30));
        plan.AddStep(StepName.Create("Step Beta"), EstimatedTime.FromMinutes(45));

        plan.Steps.Should().HaveCount(2);
        plan.Steps.ElementAt(0).Order.Should().Be(1);
        plan.Steps.ElementAt(0).Name.Value.Should().Be("Step Alpha");
        plan.Steps.ElementAt(1).Order.Should().Be(2);
        plan.Steps.ElementAt(1).Name.Value.Should().Be("Step Beta");
    }

    [Fact]
    public void RemoveStep_ResequencesRemaining()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        var a = plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));
        var b = plan.AddStep(StepName.Create("Step Two"), EstimatedTime.FromMinutes(20));
        var c = plan.AddStep(StepName.Create("Step Three"), EstimatedTime.FromMinutes(30));

        plan.RemoveStep(b.Id);

        plan.Steps.Should().HaveCount(2);
        plan.Steps.ElementAt(0).Id.Should().Be(a.Id);
        plan.Steps.ElementAt(0).Order.Should().Be(1);
        plan.Steps.ElementAt(1).Id.Should().Be(c.Id);
        plan.Steps.ElementAt(1).Order.Should().Be(2);
    }

    [Fact]
    public void RemoveStep_WithUnknownId_Throws()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));

        var act = () => plan.RemoveStep(Guid.NewGuid());

        act.Should().Throw<DomainException>()
            .WithMessage("*was not found in plan*");
    }

    [Fact]
    public void ReorderStep_MovesToNewPosition_AndResequences()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        var a = plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));
        var b = plan.AddStep(StepName.Create("Step Two"), EstimatedTime.FromMinutes(20));
        var c = plan.AddStep(StepName.Create("Step Three"), EstimatedTime.FromMinutes(30));

        plan.ReorderStep(c.Id, 1);

        plan.Steps.Select(s => s.Id).Should().Equal(new[] { c.Id, a.Id, b.Id });
        plan.Steps.Select(s => s.Order).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void ReorderStep_WithZeroOrNegativeOrder_Throws()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        var a = plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));

        var act1 = () => plan.ReorderStep(a.Id, 0);
        var act2 = () => plan.ReorderStep(a.Id, -5);

        act1.Should().Throw<DomainException>();
        act2.Should().Throw<DomainException>();
    }

    [Fact]
    public void ReorderStep_WithOrderBeyondRange_Throws()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        var a = plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));

        var act = () => plan.ReorderStep(a.Id, 5);

        act.Should().Throw<DomainException>()
            .WithMessage("*out of range*");
    }

    [Fact]
    public void ReorderStep_OnEmptyPlan_Throws()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);

        var act = () => plan.ReorderStep(Guid.NewGuid(), 1);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void RenameStep_UpdatesName()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        var step = plan.AddStep(StepName.Create("Old Name"), EstimatedTime.FromMinutes(15));

        plan.RenameStep(step.Id, StepName.Create("New Name Here"));

        step.Name.Value.Should().Be("New Name Here");
    }

    [Fact]
    public void RenameStep_WithUnknownId_Throws()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);

        var act = () => plan.RenameStep(Guid.NewGuid(), StepName.Create("Any Name"));

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void UpdateStepEstimatedTime_UpdatesValue()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        var step = plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(15));

        plan.UpdateStepEstimatedTime(step.Id, EstimatedTime.FromMinutes(120));

        step.EstimatedTime.TotalMinutes.Should().Be(120);
    }

    [Fact]
    public void UpdateStepEstimatedTime_WithUnknownId_Throws()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);

        var act = () => plan.UpdateStepEstimatedTime(Guid.NewGuid(), EstimatedTime.FromMinutes(15));

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AddStep_WithNullArguments_Throws()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);

        var act1 = () => plan.AddStep(null!, EstimatedTime.FromMinutes(10));
        var act2 = () => plan.AddStep(StepName.Create("Valid Name"), null!);

        act1.Should().Throw<DomainException>();
        act2.Should().Throw<DomainException>();
    }

    [Fact]
    public void Steps_CollectionIsReadOnly()
    {
        var plan = Plan.Create(PlanName.Create("Plan"), _clock);
        plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));

        plan.Steps.Should().BeAssignableTo<IReadOnlyCollection<Step>>();
    }
}