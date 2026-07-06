using PlanManagementSystem.Application.Plans.Dtos;

namespace PlanManagementSystem.Presentation.GraphQL.Schema.Types;

internal static class ViewMapping
{
    public static StepView ToView(this StepDto dto) =>
        new(dto.Id, dto.Name, dto.Order, new EstimatedTimeView(dto.TotalMinutes, dto.Display));

    public static PlanView ToView(this PlanDto dto) =>
        new(dto.Id, dto.Name, dto.CreatedAt, dto.Steps.Select(s => s.ToView()).ToList());
}