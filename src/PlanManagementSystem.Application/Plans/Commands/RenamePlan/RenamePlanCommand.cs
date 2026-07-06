using MediatR;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Commands.RenamePlan;

public sealed record RenamePlanCommand(Guid PlanId, string Name) : IRequest<PlanDto>;