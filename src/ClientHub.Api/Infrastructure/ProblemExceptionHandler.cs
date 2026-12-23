using System.Text.Json;
using ClientHub.Api.Data;
using ClientHub.Contracts;
using ClientHub.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClientHub.Api.Infrastructure;

/// <summary>
/// The only place that turns failures into HTTP. Endpoints let domain and database exceptions through,
/// so every one of them reports the same problem the same way.
/// </summary>
public sealed class ProblemExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = ToProblem(exception);
        if (problem is null)
            return false;

        context.Response.StatusCode = problem.Status!.Value;
        await problemDetails.WriteAsync(new() { HttpContext = context, ProblemDetails = problem });
        return true;
    }

    private static ProblemDetails? ToProblem(Exception exception) => exception switch
    {
        DomainValidationException validation => new HttpValidationProblemDetails(
            validation.Errors
                .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.Field))
                .ToDictionary(group => group.Key, group => group.Select(error => error.Message).ToArray()))
        {
            Status = StatusCodes.Status400BadRequest,
            Detail = validation.Message,
        },

        DomainRuleException rule => Conflict(rule.Code, rule.Message),

        DbUpdateConcurrencyException => Conflict(
            ProblemCodes.StaleVersion, "Someone else changed this client in the meantime. Reload it and try again."),

        DbUpdateException { InnerException: PostgresException { ConstraintName: ClientHubDbContext.UniqueEmailIndex } } =>
            Conflict(ProblemCodes.EmailTaken, "Another client already uses this email."),

        _ => null,
    };

    private static ProblemDetails Conflict(string code, string message) => new()
    {
        Status = StatusCodes.Status409Conflict,
        Title = "The operation was refused.",
        Detail = message,
        Extensions = { ["code"] = code },
    };
}
