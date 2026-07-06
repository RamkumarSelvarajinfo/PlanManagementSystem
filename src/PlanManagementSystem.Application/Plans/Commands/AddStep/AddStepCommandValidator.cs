using FluentValidation;

namespace PlanManagementSystem.Application.Plans.Commands.AddStep;

public sealed class AddStepCommandValidator : AbstractValidator<AddStepCommand>
{
    public AddStepCommandValidator()
    {
        RuleFor(x => x.PlanId)
            .NotEmpty()
            .WithMessage("Plan id must not be empty.");

        RuleFor(x => x.Name)
            .NotNull()
            .NotEmpty()
            .WithMessage("Step name must not be null or empty.");

        RuleFor(x => x.EstimatedTime)
            .NotNull()
            .NotEmpty()
            .WithMessage("Estimated time must not be null or empty.");
    }
}