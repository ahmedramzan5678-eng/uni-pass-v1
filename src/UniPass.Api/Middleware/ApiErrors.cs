using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace UniPass.Api.Middleware;

public class ApiException(int status) : Exception
{
    public int Status { get; } = status;
}

public sealed class ApiErrors(RequestDelegate next, ILogger<ApiErrors> log)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            int status = error switch
            {
                ApiException failure => failure.Status,
                ValidationException or ArgumentException => 400,
                BadHttpRequestException bad => bad.StatusCode,
                KeyNotFoundException => 404,
                DbUpdateConcurrencyException or InvalidOperationException => 409,
                DbUpdateException or DbException when error.GetBaseException() is SqlException
                    { Number: 2601 or 2627 or 547 or 1205 } => 409,
                DbException or DbUpdateException or TimeoutException => 503,
                _ => 500
            };
            log.Log(status >= 500 ? LogLevel.Error : LogLevel.Information,
                "HTTP {Status} {FailureType} trace {TraceId}", status, error.GetType().Name, context.TraceIdentifier);
            context.Response.Clear();
            context.Response.Headers.CacheControl = "no-store";
            await WriteAsync(context, status, error is UniPass.Api.Application.AlreadyRecordedException);
        }
    }

    public static Task WriteAsync(HttpContext context, int status, bool duplicate = false)
    {
        ProblemDetails body = status == 400
            ? new ValidationProblemDetails(new Dictionary<string, string[]> { ["request"] = ["Invalid request."] })
            : new ProblemDetails();
        body.Status = status;
        body.Title = duplicate ? UniPass.Api.Domain.AttendanceVocabulary.DuplicateMessage : ReasonPhrases.GetReasonPhrase(status);
        body.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(body, options: null, contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }

    public static IActionResult InvalidInput(ActionContext context)
    {
        var errors = context.ModelState.Where(x => x.Value?.Errors.Count > 0)
            .Select(x => x.Key.StartsWith('$') ? "request" : x.Key)
            .Distinct().ToDictionary(k => k, _ => new[] { "Invalid or missing value." });
        var problem = new ValidationProblemDetails(errors) { Status = 400, Title = "Bad Request" };
        problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }
}
