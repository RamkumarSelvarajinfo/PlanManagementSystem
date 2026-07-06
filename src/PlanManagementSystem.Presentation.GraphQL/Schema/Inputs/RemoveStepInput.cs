namespace PlanManagementSystem.Presentation.GraphQL.Schema.Inputs;

public sealed record RemoveStepInput(Guid PlanId, Guid StepId);