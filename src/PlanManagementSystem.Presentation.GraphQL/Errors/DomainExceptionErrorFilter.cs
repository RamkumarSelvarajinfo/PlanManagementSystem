using HotChocolate;
using PlanManagementSystem.Domain.Common;

namespace PlanManagementSystem.Presentation.GraphQL.Errors;

public sealed class DomainExceptionErrorFilter : IErrorFilter
{
    public IError OnError(IError error)
    {
        var exception = error.Exception;

        while (exception is not null)
        {
            if (exception is DomainException domainException)
            {
                var builder = ErrorBuilder.New()
                    .SetMessage(domainException.Message)
                    .SetCode(Classify(domainException))
                    .SetPath(error.Path);

                if (error.Locations is { Count: > 0 } locations)
                {
                    builder = builder.AddLocation(locations[0]);
                }

                return builder.Build();
            }

            exception = exception.InnerException;
        }

        return error;
    }

    private static string Classify(DomainException exception)
    {
        var message = exception.Message.ToLowerInvariant();

        if (message.Contains("not found"))
        {
            return "NOT_FOUND";
        }

        if (message.Contains("out of range") || message.Contains("duplicate") || message.Contains("conflict"))
        {
            return "CONFLICT";
        }

        return "VALIDATION_ERROR";
    }
}