using MediatR;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Commands.ReorderStep;

public sealed record ReorderStepCommand(
    Guid PlanId,
    Guid StepId,
    int NewOrder) : IRequest<PlanDto>;