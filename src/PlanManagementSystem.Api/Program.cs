using Microsoft.EntityFrameworkCore;
using PlanManagementSystem.Application;
using PlanManagementSystem.Infrastructure;
using PlanManagementSystem.Infrastructure.Persistence;
using PlanManagementSystem.Presentation.GraphQL;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Missing connection string 'DefaultConnection'.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddPresentation();

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));

var app = builder.Build();

var applyMigrationsOnStartup = builder.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true);
if (applyMigrationsOnStartup)
{
    await ApplyMigrationsAsync(app);
}

app.UseCors();
app.UseWebSockets();
app.MapGraphQL().WithOptions(new HotChocolate.AspNetCore.GraphQLServerOptions
{
    EnableSchemaRequests = true
});
app.MapHealthChecks("/health");

app.MapGet("/", () => Results.Redirect("/graphql"));

app.Run();

static async Task ApplyMigrationsAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

public partial class Program;