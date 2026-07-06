namespace PlanManagementSystem.Presentation.GraphQL.Schema.Payloads;

public sealed class CreatePlanPayload
{
    public CreatePlanPayload(Types.PlanView plan)
    {
        Plan = plan;
    }

    public Types.PlanView Plan { get; }
}

public sealed class AddStepPayload
{
    public AddStepPayload(Types.PlanView plan, Types.StepView step)
    {
        Plan = plan;
        Step = step;
    }

    public Types.PlanView Plan { get; }
    public Types.StepView Step { get; }
}

public sealed class ReorderStepPayload
{
    public ReorderStepPayload(Types.PlanView plan)
    {
        Plan = plan;
    }

    public Types.PlanView Plan { get; }
}

public sealed class UpdateStepEstimatedTimePayload
{
    public UpdateStepEstimatedTimePayload(Types.PlanView plan, Types.StepView step)
    {
        Plan = plan;
        Step = step;
    }

    public Types.PlanView Plan { get; }
    public Types.StepView Step { get; }
}

public sealed class RemoveStepPayload
{
    public RemoveStepPayload(Types.PlanView plan, Guid removedStepId)
    {
        Plan = plan;
        RemovedStepId = removedStepId;
    }

    public Types.PlanView Plan { get; }
    public Guid RemovedStepId { get; }
}

public sealed class StepAddedEvent
{
    public StepAddedEvent(Guid planId, Types.StepView step)
    {
        PlanId = planId;
        Step = step;
    }

    public Guid PlanId { get; }
    public Types.StepView Step { get; }
}

public sealed class StepReorderedEvent
{
    public StepReorderedEvent(Guid planId, Types.PlanView plan)
    {
        PlanId = planId;
        Plan = plan;
    }

    public Guid PlanId { get; }
    public Types.PlanView Plan { get; }
}

public sealed class StepEstimatedTimeUpdatedEvent
{
    public StepEstimatedTimeUpdatedEvent(Guid planId, Types.StepView step)
    {
        PlanId = planId;
        Step = step;
    }

    public Guid PlanId { get; }
    public Types.StepView Step { get; }
}

public sealed class StepRemovedEvent
{
    public StepRemovedEvent(Guid planId, Guid removedStepId, Types.PlanView plan)
    {
        PlanId = planId;
        RemovedStepId = removedStepId;
        Plan = plan;
    }

    public Guid PlanId { get; }
    public Guid RemovedStepId { get; }
    public Types.PlanView Plan { get; }
}