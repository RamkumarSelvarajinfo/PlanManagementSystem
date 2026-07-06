using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PlanManagementSystem.Domain.Plans;

namespace PlanManagementSystem.Infrastructure.Persistence.Converters;

public sealed class PlanNameValueConverter : ValueConverter<PlanName, string>
{
    public PlanNameValueConverter()
        : base(
            v => v.Value,
            v => PlanName.Create(v))
    {
    }
}