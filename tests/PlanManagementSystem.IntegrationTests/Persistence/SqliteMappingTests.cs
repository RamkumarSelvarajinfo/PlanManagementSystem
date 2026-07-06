using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PlanManagementSystem.Domain.Abstractions;
using PlanManagementSystem.Domain.Plans;
using PlanManagementSystem.Infrastructure.Persistence;
using Xunit;

namespace PlanManagementSystem.IntegrationTests.Persistence;

public class SqliteMappingTests : IAsyncLifetime
{
    private SqliteConnection? _connection;
    private AppDbContext? _context;
    private readonly TestClock _clock = new();

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        if (_context is not null)
        {
            await _context.DisposeAsync();
        }

        _connection?.Dispose();
    }

    [Fact]
    public async Task CreatePlan_PersistsAndRoundTrips()
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);
        _context!.Add(plan);
        await _context.SaveChangesAsync();

        _context.Entry(plan).State = EntityState.Detached;

        var loaded = await _context.Plans.GetByIdAsync(plan.Id);

        loaded.Should().NotBeNull();
        loaded!.Name.Value.Should().Be("Sprint 42");
        loaded.CreatedAt.Should().Be(_clock.UtcNow);
        loaded.Steps.Should().BeEmpty();
    }

    [Fact]
    public async Task AddStep_PersistsAndRoundTrips_EstimatedTimeAsMinutes()
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);
        plan.AddStep(StepName.Create("Design step"), EstimatedTime.Parse("1h 30m"));
        plan.AddStep(StepName.Create("Build step"), EstimatedTime.Parse("45m"));

        _context!.Add(plan);
        await _context.SaveChangesAsync();

        _context.Entry(plan).State = EntityState.Detached;

        var loaded = await _context.Plans.GetByIdAsync(plan.Id);

        loaded.Should().NotBeNull();
        loaded!.Steps.Should().HaveCount(2);
        loaded.Steps.ElementAt(0).Order.Should().Be(1);
        loaded.Steps.ElementAt(0).Name.Value.Should().Be("Design step");
        loaded.Steps.ElementAt(0).EstimatedTime.TotalMinutes.Should().Be(90);
        loaded.Steps.ElementAt(1).Order.Should().Be(2);
        loaded.Steps.ElementAt(1).EstimatedTime.TotalMinutes.Should().Be(45);
    }

    [Fact]
    public async Task ReorderStep_PersistsNewOrder()
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);
        var a = plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));
        var b = plan.AddStep(StepName.Create("Step Two"), EstimatedTime.FromMinutes(20));
        var c = plan.AddStep(StepName.Create("Step Three"), EstimatedTime.FromMinutes(30));

        plan.ReorderStep(c.Id, 1);

        _context!.Add(plan);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var loaded = await _context.Plans.GetByIdAsync(plan.Id);

        loaded!.Steps.Select(s => s.Id).Should().Equal(new[] { c.Id, a.Id, b.Id });
        loaded.Steps.Select(s => s.Order).Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task RemovePlan_CascadesToSteps()
    {
        var plan = Plan.Create(PlanName.Create("Sprint 42"), _clock);
        plan.AddStep(StepName.Create("Step One"), EstimatedTime.FromMinutes(10));
        plan.AddStep(StepName.Create("Step Two"), EstimatedTime.FromMinutes(20));

        _context!.Add(plan);
        await _context.SaveChangesAsync();

        _context.PlansSet.Remove(plan);
        await _context.SaveChangesAsync();

        var stepsCount = await _context.PlansSet.IgnoreQueryFilters().SelectMany(p => p.Steps).CountAsync();

        stepsCount.Should().Be(0);
    }

    [Fact]
    public async Task GetAll_ReturnsAllPlansWithoutGuaranteedOrdering()
    {
        _clock.UtcNow = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var p1 = Plan.Create(PlanName.Create("Plan One"), _clock);

        _clock.UtcNow = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);
        var p2 = Plan.Create(PlanName.Create("Plan Two"), _clock);

        _clock.UtcNow = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var p3 = Plan.Create(PlanName.Create("Plan Three"), _clock);

        _context!.AddRange(p1, p2, p3);
        await _context.SaveChangesAsync();

        var all = await _context.Plans.GetAllAsync();

        all.Should().HaveCount(3);
        all.Select(p => p.Name.Value).Should().BeEquivalentTo(new[] { "Plan One", "Plan Two", "Plan Three" });
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }
}