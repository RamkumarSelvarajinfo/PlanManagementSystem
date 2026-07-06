using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Infrastructure.Persistence.Converters;

public sealed class EstimatedTimeValueConverter : ValueConverter<EstimatedTime, int>
{
    public EstimatedTimeValueConverter()
        : base(
            v => v.TotalMinutes,
            v => EstimatedTime.FromMinutes(v))
    {
    }
}