using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Presentation.Web.Shared;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var id = context.Request.Headers.TryGetValue(HeaderName, out var supplied) && supplied.ToString().Length is > 0 and <= 64
            ? supplied.ToString()
            : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = id;
        context.Response.Headers[HeaderName] = id;

        using (Serilog.Context.LogContext.PushProperty("CorrelationId", id))
        {
            await next(context);
        }
    }
}

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        return next(context);
    }
}

/// <summary>Converts exceptions to RFC 7807 problem responses with a stable <c>code</c> extension.</summary>
public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Request cancelled by client");
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                logger.LogError(ex, "Exception after response started");
                throw;
            }

            await WriteProblemAsync(context, ex);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception ex)
    {
        var problem = new ProblemDetails { Instance = context.Request.Path };
        problem.Extensions["traceId"] = context.TraceIdentifier;

        switch (ex)
        {
            case ValidationException v:
                problem.Status = StatusCodes.Status400BadRequest;
                problem.Title = "Validation failed";
                problem.Extensions["code"] = ErrorCodes.ValidationFailed;
                problem.Extensions["errors"] = v.Errors
                    .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                logger.LogInformation("Validation failed: {Errors}", v.Message);
                break;
            case NotFoundException n:
                Fill(problem, StatusCodes.Status404NotFound, n);
                logger.LogInformation("Not found: {Code}", n.Code);
                break;
            case ConflictException c:
                Fill(problem, StatusCodes.Status409Conflict, c);
                logger.LogInformation("Conflict: {Code}", c.Code);
                break;
            case ConcurrencyConflictException cc:
                Fill(problem, StatusCodes.Status409Conflict, cc);
                logger.LogWarning("Optimistic concurrency conflict on {Path}", context.Request.Path);
                break;
            case UnauthorizedAppException u:
                Fill(problem, StatusCodes.Status401Unauthorized, u);
                logger.LogInformation("Unauthorized: {Code}", u.Code);
                break;
            case ForbiddenException f:
                Fill(problem, StatusCodes.Status403Forbidden, f);
                logger.LogInformation("Forbidden: {Code}", f.Code);
                break;
            case AppException a:
                Fill(problem, StatusCodes.Status422UnprocessableEntity, a);
                logger.LogInformation("Business rule violation: {Code}", a.Code);
                break;
            default:
                problem.Status = StatusCodes.Status500InternalServerError;
                problem.Title = "An unexpected error occurred";
                problem.Extensions["code"] = ErrorCodes.InternalError;
                logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
                break;
        }

        context.Response.StatusCode = problem.Status!.Value;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }

    private static void Fill(ProblemDetails problem, int status, AppException ex)
    {
        problem.Status = status;
        problem.Title = ex.Message;
        problem.Extensions["code"] = ex.Code;
    }
}
