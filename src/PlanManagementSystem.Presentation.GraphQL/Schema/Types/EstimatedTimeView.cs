namespace PlanManagementSystem.Presentation.GraphQL.Schema.Types;

public sealed class EstimatedTimeView
{
    public EstimatedTimeView(int totalMinutes, string display)
    {
        TotalMinutes = totalMinutes;
        Display = display;
    }

    public int TotalMinutes { get; }

    public string Display { get; }
}