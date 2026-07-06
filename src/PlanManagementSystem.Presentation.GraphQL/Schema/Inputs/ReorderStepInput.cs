namespace PlanManagementSystem.Presentation.GraphQL.Schema.Inputs;

public sealed record ReorderStepInput(Guid PlanId, Guid StepId, int NewOrder);