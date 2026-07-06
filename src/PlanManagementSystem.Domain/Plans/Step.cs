using PlanManagementSystem.Domain.Common;

using System.Diagnostics.CodeAnalysis;

namespace PlanManagementSystem.Domain.Plans;

[SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Domain term 'Step' is intentional and matches the planning document.")]
public sealed class Step : Entity<Guid>
{
    private Step()
    {
    }

    private Step(Guid id, StepName name, EstimatedTime estimatedTime)
    {
        Id = id;
        Name = name;
        EstimatedTime = estimatedTime;
    }

    public StepName Name { get; private set; } = default!;

    public EstimatedTime EstimatedTime { get; private set; } = default!;

    public int Order { get; private set; }

    internal void AssignOrder(int order)
    {
        Order = order;
    }

    internal void Rename(StepName newName)
    {
        Name = newName;
    }

    internal void ChangeEstimatedTime(EstimatedTime newEstimatedTime)
    {
        EstimatedTime = newEstimatedTime;
    }

    internal static Step Create(StepName name, EstimatedTime estimatedTime)
    {
        return new Step(Guid.NewGuid(), name, estimatedTime);
    }
}