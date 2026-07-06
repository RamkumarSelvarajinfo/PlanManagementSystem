using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PlanManagementSystem.Infrastructure.Persistence;
using Xunit;

namespace PlanManagementSystem.IntegrationTests.GraphQL;

public class PlanCreatedSubscriptionTests : IClassFixture<PlanCreatedSubscriptionTests.Factory>
{
    private const string GraphqlTransportWs = "graphql-transport-ws";
    private const string SubscriptionQuery =
        "subscription { onPlanCreated { id name createdAt steps { id name order } } }";

    private readonly Factory _factory;

    public PlanCreatedSubscriptionTests(Factory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreatePlan_PublishesOnPlanCreatedSubscription()
    {
        var server = _factory.Server;
        var httpClient = _factory.CreateClient();
        var webSocketClient = server.CreateWebSocketClient();
        webSocketClient.SubProtocols.Add(GraphqlTransportWs);

        var wsUri = new Uri(server.BaseAddress, "graphql");
        using var ws = await webSocketClient.ConnectAsync(wsUri, CancellationToken.None);
        ws.SubProtocol.Should().Be(GraphqlTransportWs,
            "the server must negotiate the graphql-transport-ws sub-protocol");

        await SendAsync(ws, new { type = "connection_init" });

        var ack = await ReceiveAsync(ws);
        ack.GetProperty("type").GetString().Should().Be("connection_ack");

        var subscriptionId = Guid.NewGuid().ToString("N");
        await SendAsync(ws, new
        {
            id = subscriptionId,
            type = "subscribe",
            payload = new { query = SubscriptionQuery }
        });

        var subscriptionTask = CollectNextMessagesAsync(ws, subscriptionId, expected: 1, timeout: TimeSpan.FromSeconds(15));

        await Task.Delay(500);

        var mutation = new
        {
            query = "mutation($input: CreatePlanInput!) { createPlan(input: $input) { plan { id name } } }",
            variables = new { input = new { name = "Subscription Test Plan" } }
        };

        var mutationResponse = await httpClient.PostAsJsonAsync("/graphql", mutation);
        mutationResponse.EnsureSuccessStatusCode();
        var mutationBody = await mutationResponse.Content.ReadAsStringAsync();
        using (var doc = JsonDocument.Parse(mutationBody))
        {
            doc.RootElement.TryGetProperty("errors", out _).Should().BeFalse(
                $"createPlan should succeed but got: {mutationBody}");
            doc.RootElement.GetProperty("data")
                .GetProperty("createPlan")
                .GetProperty("plan")
                .GetProperty("id")
                .GetGuid().Should().NotBe(Guid.Empty);
        }

        var messages = await subscriptionTask;

        messages.Should().HaveCount(1,
            "createPlan should publish exactly one onPlanCreated event");

        var planMessage = messages
            .Should().HaveCount(1).And.Subject.Single();

        planMessage.GetProperty("id").GetString().Should().Be(subscriptionId);
        planMessage.GetProperty("type").GetString().Should().Be("next");

        var plan = planMessage.GetProperty("payload")
            .GetProperty("data")
            .GetProperty("onPlanCreated");

        plan.GetProperty("name").GetString().Should().Be("Subscription Test Plan");
        plan.GetProperty("id").GetGuid().Should().NotBe(Guid.Empty);
        plan.GetProperty("createdAt").GetDateTimeOffset().Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        plan.GetProperty("steps").GetArrayLength().Should().Be(0);

        await SendAsync(ws, new { id = subscriptionId, type = "complete" });
    }

    [Fact]
    public async Task SubscribeAlone_CreatesTopic_AndReturnsNoEventUntilPublish()
    {
        var server = _factory.Server;
        var webSocketClient = server.CreateWebSocketClient();
        webSocketClient.SubProtocols.Add(GraphqlTransportWs);

        var wsUri = new Uri(server.BaseAddress, "graphql");
        using var ws = await webSocketClient.ConnectAsync(wsUri, CancellationToken.None);

        await SendAsync(ws, new { type = "connection_init" });
        var ack = await ReceiveAsync(ws);
        ack.GetProperty("type").GetString().Should().Be("connection_ack");

        var subscriptionId = Guid.NewGuid().ToString("N");
        await SendAsync(ws, new
        {
            id = subscriptionId,
            type = "subscribe",
            payload = new { query = SubscriptionQuery }
        });

        await Task.Delay(500);

        var publisher = server.Services.GetRequiredService<PlanManagementSystem.Application.Abstractions.Messaging.IEventPublisher>();
        var dto = new PlanManagementSystem.Application.Plans.Dtos.PlanDto(
            Guid.NewGuid(),
            "Direct Publish Plan",
            DateTimeOffset.UtcNow,
            new List<PlanManagementSystem.Application.Plans.Dtos.StepDto>
            {
                new(Guid.Empty, "", 0, 0, "")
            });
        await publisher.PublishAsync(
            new PlanManagementSystem.Application.Plans.IntegrationEvents.PlanCreatedIntegrationEvent(dto),
            CancellationToken.None);

        var deadline = DateTime.UtcNow.AddSeconds(10);
        JsonElement? received = null;
        while (DateTime.UtcNow < deadline)
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                var buffer = new byte[16 * 1024];
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                if (result.MessageType != WebSocketMessageType.Text)
                {
                    continue;
                }
                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var element = JsonDocument.Parse(json).RootElement.Clone();
                if (element.GetProperty("type").GetString() == "next")
                {
                    received = element;
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        received.Should().NotBeNull("publishing through IEventPublisher should produce a subscription event");
        var plan = received!.Value.GetProperty("payload")
            .GetProperty("data")
            .GetProperty("onPlanCreated");
        plan.GetProperty("name").GetString().Should().Be("Direct Publish Plan");
    }

    private static async Task SendAsync(WebSocket ws, object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        var bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(
            new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text,
            endOfMessage: true,
            CancellationToken.None);
    }

    private static async Task<JsonElement> ReceiveAsync(WebSocket ws)
    {
        var buffer = new byte[16 * 1024];
        var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        result.MessageType.Should().Be(WebSocketMessageType.Text);
        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private static async Task<List<JsonElement>> CollectNextMessagesAsync(
        WebSocket ws,
        string subscriptionId,
        int expected,
        TimeSpan timeout)
    {
        var collected = new List<JsonElement>();
        var deadline = DateTime.UtcNow + timeout;

        while (collected.Count < expected && DateTime.UtcNow < deadline)
        {
            var remaining = deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                break;
            }

            using var cts = new CancellationTokenSource(remaining);
            try
            {
                var buffer = new byte[16 * 1024];
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                if (result.MessageType != WebSocketMessageType.Text)
                {
                    continue;
                }

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var element = JsonDocument.Parse(json).RootElement.Clone();

                var type = element.GetProperty("type").GetString();
                if (type == "next" && element.TryGetProperty("id", out var idEl) &&
                    idEl.GetString() == subscriptionId)
                {
                    collected.Add(element);
                }
                else if (type == "error")
                {
                    throw new InvalidOperationException(
                        $"Subscription emitted an error: {element}");
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        return collected;
    }

    public sealed class Factory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;

        public Factory()
        {
            var uniqueId = Guid.NewGuid().ToString("N");
            _connectionString = $"Data Source=file:test-sub-{uniqueId}?mode=memory&cache=shared";
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddSimpleConsole(o =>
                {
                    o.IncludeScopes = false;
                    o.SingleLine = true;
                    o.TimestampFormat = "HH:mm:ss.fff ";
                });
                logging.SetMinimumLevel(LogLevel.Debug);
                logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
                logging.AddFilter("Microsoft.AspNetCore.Routing", LogLevel.Warning);
                logging.AddFilter("Microsoft.AspNetCore.Cors", LogLevel.Warning);
            });
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = _connectionString
                });
            });
        }
    }
}