using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Common;

namespace PlanManagementSystem.Domain.Plans;

public sealed class Plan : AggregateRoot<Guid>
{
    private readonly List<Step> _steps = new();

    private Plan()
    {
    }

    private Plan(Guid id, PlanName name, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        CreatedAt = createdAt;
    }

    public PlanName Name { get; private set; } = default!;

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<Step> Steps => _steps.AsReadOnly();

    public static Plan Create(PlanName name, IClock clock)
    {
        Guard.AgainstNull(name, nameof(name));
        Guard.AgainstNull(clock, nameof(clock));

        return new Plan(Guid.NewGuid(), name, clock.UtcNow);
    }

    public void Rename(PlanName newName)
    {
        Guard.AgainstNull(newName, nameof(newName));
        Name = newName;
    }

    public Step AddStep(StepName name, EstimatedTime estimatedTime)
    {
        Guard.AgainstNull(name, nameof(name));
        Guard.AgainstNull(estimatedTime, nameof(estimatedTime));

        var step = Step.Create(name, estimatedTime);
        _steps.Add(step);
        Resequence();
        return step;
    }

    public void RenameStep(Guid stepId, StepName newName)
    {
        Guard.AgainstNull(newName, nameof(newName));

        var step = FindStepOrThrow(stepId);
        step.Rename(newName);
    }

    public void UpdateStepEstimatedTime(Guid stepId, EstimatedTime newEstimatedTime)
    {
        Guard.AgainstNull(newEstimatedTime, nameof(newEstimatedTime));

        var step = FindStepOrThrow(stepId);
        step.ChangeEstimatedTime(newEstimatedTime);
    }

    public void RemoveStep(Guid stepId)
    {
        var step = FindStepOrThrow(stepId);
        _steps.Remove(step);
        Resequence();
    }

    public void ReorderStep(Guid stepId, int newOrder)
    {
        if (newOrder < 1)
        {
            throw new DomainException($"Step order must be a positive integer. Actual: {newOrder}.");
        }

        if (_steps.Count == 0)
        {
            throw new DomainException("Cannot reorder steps of an empty plan.");
        }

        if (newOrder > _steps.Count)
        {
            throw new DomainException(
                $"Step order {newOrder} is out of range. Plan has {_steps.Count} step(s); valid order range is 1..{_steps.Count}.");
        }

        var step = FindStepOrThrow(stepId);
        _steps.Remove(step);
        _steps.Insert(newOrder - 1, step);
        Resequence();
    }

    private Step FindStepOrThrow(Guid stepId)
    {
        var step = _steps.FirstOrDefault(s => s.Id == stepId);
        if (step is null)
        {
            throw new DomainException($"Step with id '{stepId}' was not found in plan '{Id}'.");
        }

        return step;
    }

    private void Resequence()
    {
        for (var i = 0; i < _steps.Count; i++)
        {
            _steps[i].AssignOrder(i + 1);
        }
    }
}