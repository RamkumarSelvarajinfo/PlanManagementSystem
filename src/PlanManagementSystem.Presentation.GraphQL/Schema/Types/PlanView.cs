namespace PlanManagementSystem.Presentation.GraphQL.Schema.Types;

public sealed class PlanView
{
    public PlanView(Guid id, string name, DateTimeOffset createdAt, IReadOnlyList<StepView> steps)
    {
        Id = id;
        Name = name;
        CreatedAt = createdAt;
        Steps = steps;
    }

    public Guid Id { get; }

    public string Name { get; }

    public DateTimeOffset CreatedAt { get; }

    public IReadOnlyList<StepView> Steps { get; }
}