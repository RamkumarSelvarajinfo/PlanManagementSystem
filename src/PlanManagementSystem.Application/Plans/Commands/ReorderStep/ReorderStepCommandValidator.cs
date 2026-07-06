using FluentValidation;

namespace PlanManagementSystem.Application.Plans.Commands.ReorderStep;

public sealed class ReorderStepCommandValidator : AbstractValidator<ReorderStepCommand>
{
    public ReorderStepCommandValidator()
    {
        RuleFor(x => x.PlanId).NotEmpty();
        RuleFor(x => x.StepId).NotEmpty();
        RuleFor(x => x.NewOrder).GreaterThan(0);
    }
}