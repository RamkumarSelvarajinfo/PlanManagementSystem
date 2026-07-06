using FluentValidation;

namespace PlanManagementSystem.Application.Plans.Commands.UpdateStepEstimatedTime;

public sealed class UpdateStepEstimatedTimeCommandValidator : AbstractValidator<UpdateStepEstimatedTimeCommand>
{
    public UpdateStepEstimatedTimeCommandValidator()
    {
        RuleFor(x => x.PlanId).NotEmpty();
        RuleFor(x => x.StepId).NotEmpty();
        RuleFor(x => x.EstimatedTime).NotNull().NotEmpty();
    }
}