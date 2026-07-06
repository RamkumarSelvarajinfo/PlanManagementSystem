using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Infrastructure.Persistence.Converters;

public sealed class StepNameValueConverter : ValueConverter<StepName, string>
{
    public StepNameValueConverter()
        : base(
            v => v.Value,
            v => StepName.Create(v))
    {
    }
}