using MediatR;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Commands.RemoveStep;

public sealed record RemoveStepCommand(Guid PlanId, Guid StepId) : IRequest<RemoveStepResult>;

public sealed record RemoveStepResult(PlanDto Plan, Guid RemovedStepId);