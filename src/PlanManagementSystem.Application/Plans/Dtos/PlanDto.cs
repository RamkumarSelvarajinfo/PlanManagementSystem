namespace PlanManagementSystem.Application.Plans.Dtos;

public sealed record PlanDto(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    IReadOnlyList<StepDto> Steps);