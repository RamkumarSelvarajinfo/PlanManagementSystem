using MediatR;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Commands.UpdateStepEstimatedTime;

public sealed record UpdateStepEstimatedTimeCommand(
    Guid PlanId,
    Guid StepId,
    string EstimatedTime) : IRequest<UpdateStepEstimatedTimeResult>;

public sealed record UpdateStepEstimatedTimeResult(PlanDto Plan, StepDto Step);