namespace PlanManagementSystem.Presentation.GraphQL.Schema.Inputs;

public sealed record AddStepInput(Guid PlanId, string Name, string EstimatedTime);