using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PlanManagementSystem.Application.Common.Behaviors;
using Xunit;

namespace PlanManagementSystem.Application.Tests.Common;

public class PipelineBehaviorTests
{
    [Fact]
    public async Task ValidationBehavior_WithInvalidRequest_ThrowsValidationException()
    {
        var validators = new IValidator<TestCommand>[]
        {
            new TestCommandValidator()
        };

        var behavior = new ValidationBehavior<TestCommand, TestResult>(validators);

        var act = () => behavior.Handle(
            new TestCommand(""),
            () => Task.FromResult(new TestResult("ok")),
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ValidationBehavior_WithValidRequest_PassesThrough()
    {
        var validators = new IValidator<TestCommand>[] { new TestCommandValidator() };
        var behavior = new ValidationBehavior<TestCommand, TestResult>(validators);

        var result = await behavior.Handle(
            new TestCommand("valid"),
            () => Task.FromResult(new TestResult("ok")),
            CancellationToken.None);

        result.Value.Should().Be("ok");
    }

    [Fact]
    public async Task ValidationBehavior_WithNoValidators_PassesThrough()
    {
        var behavior = new ValidationBehavior<TestCommand, TestResult>(Array.Empty<IValidator<TestCommand>>());

        var result = await behavior.Handle(
            new TestCommand("anything"),
            () => Task.FromResult(new TestResult("ok")),
            CancellationToken.None);

        result.Value.Should().Be("ok");
    }

    [Fact]
    public async Task LoggingBehavior_OnSuccess_LogsInformation()
    {
        var logger = new ListLogger<LoggingBehavior<TestCommand, TestResult>>();
        var behavior = new LoggingBehavior<TestCommand, TestResult>(logger);

        await behavior.Handle(
            new TestCommand("hello"),
            () => Task.FromResult(new TestResult("ok")),
            CancellationToken.None);

        logger.Records.Should().Contain(r => r.Level == LogLevel.Information && r.Message.Contains("Handling TestCommand"));
        logger.Records.Should().Contain(r => r.Level == LogLevel.Information && r.Message.Contains("Handled TestCommand"));
    }

    [Fact]
    public async Task LoggingBehavior_OnError_LogsError()
    {
        var logger = new ListLogger<LoggingBehavior<TestCommand, TestResult>>();
        var behavior = new LoggingBehavior<TestCommand, TestResult>(logger);

        var act = () => behavior.Handle(
            new TestCommand("hello"),
            () => throw new InvalidOperationException("boom"),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        logger.Records.Should().Contain(r => r.Level == LogLevel.Error && r.Message.Contains("Error handling TestCommand"));
    }

    public sealed record TestCommand(string Value) : IRequest<TestResult>;

    public sealed record TestResult(string Value);

    public sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator()
        {
            RuleFor(x => x.Value).NotEmpty();
        }
    }

    public sealed class ListLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Records { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Records.Add((logLevel, formatter(state, exception), exception));
        }
    }
}