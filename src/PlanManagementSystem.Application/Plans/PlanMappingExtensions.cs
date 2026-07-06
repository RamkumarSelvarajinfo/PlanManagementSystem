using PlanManagementSystem.Application.Plans.Dtos;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Application.Plans;

internal static class PlanMappingExtensions
{
    public static StepDto ToDto(this Step step) =>
        new(step.Id, step.Name.Value, step.Order, step.EstimatedTime.TotalMinutes, step.EstimatedTime.Display);

    public static PlanDto ToDto(this Plan plan)
    {
        var steps = plan.Steps
            .OrderBy(s => s.Order)
            .Select(s => s.ToDto())
            .ToList();

        return new PlanDto(plan.Id, plan.Name.Value, plan.CreatedAt, steps);
    }
}