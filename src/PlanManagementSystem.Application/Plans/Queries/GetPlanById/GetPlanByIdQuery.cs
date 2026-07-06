using MediatR;
using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Application.Plans.Queries.GetPlanById;

public sealed record GetPlanByIdQuery(Guid PlanId) : IRequest<PlanDto?>;