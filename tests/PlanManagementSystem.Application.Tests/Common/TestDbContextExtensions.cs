using NSubstitute;
using PlanManagementSystem.Application.Abstractions.Persistence;

namespace PlanManagementSystem.Application.Tests.Common;

internal static class TestDbContextExtensions
{
    public static IApplicationDbContext CreateWithPlanRepository(out IPlanRepository repository)
    {
        repository = Substitute.For<IPlanRepository>();
        var ctx = Substitute.For<IApplicationDbContext>();
        ctx.Plans.Returns(repository);
        return ctx;
    }
}