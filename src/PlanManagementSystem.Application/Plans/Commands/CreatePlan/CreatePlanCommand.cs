using MediatR;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Commands.CreatePlan;

public sealed record CreatePlanCommand(string Name) : IRequest<PlanDto>;