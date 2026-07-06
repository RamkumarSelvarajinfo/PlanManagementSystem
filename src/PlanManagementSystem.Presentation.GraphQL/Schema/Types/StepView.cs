namespace PlanManagementSystem.Presentation.GraphQL.Schema.Types;

public sealed class StepView
{
    public StepView(Guid id, string name, int order, EstimatedTimeView estimatedTime)
    {
        Id = id;
        Name = name;
        Order = order;
        EstimatedTime = estimatedTime;
    }

    public Guid Id { get; }

    public string Name { get; }

    public int Order { get; }

    public EstimatedTimeView EstimatedTime { get; }
}