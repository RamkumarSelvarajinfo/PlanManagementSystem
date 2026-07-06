namespace PlanManagementSystem.Presentation.GraphQL.Schema.Inputs;

public sealed record UpdateStepEstimatedTimeInput(Guid PlanId, Guid StepId, string EstimatedTime);