namespace PlanManagementSystem.Application.Plans.Dtos;

public sealed record StepDto(
    Guid Id,
    string Name,
    int Order,
    int TotalMinutes,
    string Display);