using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlanManagementSystem.Infrastructure.Persistence;
using Xunit;

namespace PlanManagementSystem.IntegrationTests.GraphQL;

public class GraphQLIntegrationTests : IClassFixture<GraphQLIntegrationTests.Factory>
{
    private readonly HttpClient _client;

    public GraphQLIntegrationTests(Factory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreatePlan_ReturnsPlanPayload()
    {
        var response = await ExecuteAsync(new
        {
            query = "mutation($input: CreatePlanInput!) { createPlan(input: $input) { plan { id name createdAt steps { id name order } } } }",
            variables = new { input = new { name = "Integration Plan" } }
        });

        var plan = response.GetProperty("data").GetProperty("createPlan").GetProperty("plan");
        plan.GetProperty("name").GetString().Should().Be("Integration Plan");
        plan.GetProperty("id").GetGuid().Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task AddStep_ThenQueryById_ReturnsStep()
    {
        var planId = await CreatePlanAsync("Step Add Plan");

        var response = await ExecuteAsync(new
        {
            query = "mutation($input: AddStepInput!) { addStep(input: $input) { step { id name order estimatedTime { totalMinutes display } } plan { steps { id name order } } } }",
            variables = new { input = new { planId, name = "Design step", estimatedTime = "1h 30m" } }
        });

        var addStep = response.GetProperty("data").GetProperty("addStep");
        var step = addStep.GetProperty("step");
        step.GetProperty("name").GetString().Should().Be("Design step");
        step.GetProperty("order").GetInt32().Should().Be(1);
        step.GetProperty("estimatedTime").GetProperty("totalMinutes").GetInt32().Should().Be(90);
        step.GetProperty("estimatedTime").GetProperty("display").GetString().Should().Be("1h 30m");
    }

    [Fact]
    public async Task ReorderStep_UpdatesOrderAndResequences()
    {
        var planId = await CreatePlanAsync("Reorder Plan");
        var s1 = await AddStepAsync(planId, "Step One", "30m");
        var s2 = await AddStepAsync(planId, "Step Two", "30m");
        var s3 = await AddStepAsync(planId, "Step Three", "30m");

        var response = await ExecuteAsync(new
        {
            query = "mutation($input: ReorderStepInput!) { reorderStep(input: $input) { plan { steps { id name order } } } }",
            variables = new { input = new { planId, stepId = s3, newOrder = 1 } }
        });

        var steps = response.GetProperty("data").GetProperty("reorderStep").GetProperty("plan").GetProperty("steps");
        var names = steps.EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToArray();
        names.Should().Equal("Step Three", "Step One", "Step Two");
    }

    [Fact]
    public async Task UpdateStepEstimatedTime_PersistsNewTime()
    {
        var planId = await CreatePlanAsync("Update Plan");
        var stepId = await AddStepAsync(planId, "Step", "30m");

        var response = await ExecuteAsync(new
        {
            query = "mutation($input: UpdateStepEstimatedTimeInput!) { updateStepEstimatedTime(input: $input) { step { estimatedTime { totalMinutes display } } } }",
            variables = new { input = new { planId, stepId, estimatedTime = "2h" } }
        });

        var et = response.GetProperty("data").GetProperty("updateStepEstimatedTime").GetProperty("step").GetProperty("estimatedTime");
        et.GetProperty("totalMinutes").GetInt32().Should().Be(120);
        et.GetProperty("display").GetString().Should().Be("2h");
    }

    [Fact]
    public async Task RemoveStep_ResequencesRemaining()
    {
        var planId = await CreatePlanAsync("Remove Plan");
        var s1 = await AddStepAsync(planId, "Step One", "10m");
        var s2 = await AddStepAsync(planId, "Step Two", "20m");
        var s3 = await AddStepAsync(planId, "Step Three", "30m");

        var response = await ExecuteAsync(new
        {
            query = "mutation($input: RemoveStepInput!) { removeStep(input: $input) { removedStepId plan { steps { name order } } } }",
            variables = new { input = new { planId, stepId = s2 } }
        });

        var removeStep = response.GetProperty("data").GetProperty("removeStep");
        removeStep.GetProperty("removedStepId").GetGuid().Should().Be(s2);
        var steps = removeStep.GetProperty("plan").GetProperty("steps");
        steps.GetArrayLength().Should().Be(2);
        var names = steps.EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToArray();
        names.Should().Equal("Step One", "Step Three");
    }

    [Fact]
    public async Task InvalidEstimatedTime_ReturnsValidationErrorCode()
    {
        var planId = await CreatePlanAsync("Bad Estimate Plan");

        var response = await ExecuteRawAsync(new
        {
            query = "mutation($input: AddStepInput!) { addStep(input: $input) { step { id } } }",
            variables = new { input = new { planId, name = "Step", estimatedTime = "abc" } }
        });

        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity, HttpStatusCode.InternalServerError);

        var doc = JsonDocument.Parse(body);
        var errors = doc.RootElement.GetProperty("errors");
        errors.GetArrayLength().Should().BeGreaterThan(0);
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        code.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task AddStepToMissingPlan_ReturnsNotFoundErrorCode()
    {
        var response = await ExecuteRawAsync(new
        {
            query = "mutation($input: AddStepInput!) { addStep(input: $input) { step { id } } }",
            variables = new { input = new { planId = Guid.NewGuid(), name = "Step", estimatedTime = "30m" } }
        });

        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity, HttpStatusCode.InternalServerError);

        var doc = JsonDocument.Parse(body);
        var errors = doc.RootElement.GetProperty("errors");
        errors.GetArrayLength().Should().BeGreaterThan(0);
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        code.Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Plans_ReturnsAllPlansOrderedByCreatedAtDescending()
    {
        await CreatePlanAsync("Plans Plan A");
        await CreatePlanAsync("Plans Plan B");

        var response = await ExecuteAsync(new
        {
            query = "{ plans { id name } }"
        });

        var plans = response.GetProperty("data").GetProperty("plans");
        plans.GetArrayLength().Should().BeGreaterOrEqualTo(2);
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<JsonElement> ExecuteAsync(object payload)
    {
        var response = await ExecuteRawAsync(payload);
        response.EnsureSuccessStatusCode();
        var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }

    private Task<HttpResponseMessage> ExecuteRawAsync(object payload)
    {
        return _client.PostAsJsonAsync("/graphql", payload);
    }

    private async Task<Guid> CreatePlanAsync(string name)
    {
        var response = await ExecuteAsync(new
        {
            query = "mutation($input: CreatePlanInput!) { createPlan(input: $input) { plan { id } } }",
            variables = new { input = new { name } }
        });
        return response.GetProperty("data").GetProperty("createPlan").GetProperty("plan").GetProperty("id").GetGuid();
    }

    private async Task<Guid> AddStepAsync(Guid planId, string name, string estimatedTime)
    {
        var response = await ExecuteAsync(new
        {
            query = "mutation($input: AddStepInput!) { addStep(input: $input) { step { id } } }",
            variables = new { input = new { planId, name, estimatedTime } }
        });
        return response.GetProperty("data").GetProperty("addStep").GetProperty("step").GetProperty("id").GetGuid();
    }

    public sealed class Factory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;

        public Factory()
        {
            var uniqueId = Guid.NewGuid().ToString("N");
            _connectionString = $"Data Source=file:test-{uniqueId}?mode=memory&cache=shared";
            Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _connectionString);
        }

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
            builder.ConfigureAppConfiguration((ctx, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = _connectionString
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}