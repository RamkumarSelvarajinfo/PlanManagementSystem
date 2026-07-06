using MediatR;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Commands.AddStep;

public sealed record AddStepCommand(
    Guid PlanId,
    string Name,
    string EstimatedTime) : IRequest<AddStepResult>;

public sealed record AddStepResult(PlanDto Plan, StepDto Step);