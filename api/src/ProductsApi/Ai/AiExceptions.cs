using System.ClientModel;
using Microsoft.AspNetCore.Diagnostics;

namespace ProductsApi.Ai;

// The AI feature is switched on but not set up (e.g. no API key). Maps to 503.
public sealed class AiNotConfiguredException(string message) : Exception(message);

// The model answered, but not in the shape we asked for. Maps to 502.
public sealed class AiInvalidOutputException(string message) : Exception(message);

// The request would cost more than Ai:Budget:MaxUsdPerRequest. Maps to 422.
public sealed class AiBudgetExceededException(string message) : Exception(message);

// Turns AI failures into ProblemDetails instead of a bare 500 - the web app shows the detail to the user.
public sealed class AiExceptionHandler(IProblemDetailsService problemDetails, ILogger<AiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        (int status, string title, string detail)? problem = exception switch
        {
            AiNotConfiguredException e => (StatusCodes.Status503ServiceUnavailable, "AI is not configured", e.Message),
            AiInvalidOutputException => (StatusCodes.Status502BadGateway, "AI returned invalid output", "The model answer could not be parsed. Try again."),
            AiBudgetExceededException e => (StatusCodes.Status422UnprocessableEntity, "AI cost budget exceeded", e.Message),
            ClientResultException e => (StatusCodes.Status502BadGateway, "AI provider error", $"The AI provider returned HTTP {e.Status}."),
            HttpRequestException => (StatusCodes.Status502BadGateway, "AI provider unreachable", "Could not reach the AI provider. Is it running?"),
            _ => null,
        };

        if (problem is not { } p)
        {
            return false;
        }

        logger.LogWarning(exception, "AI request failed: {Title}", p.title);
        context.Response.StatusCode = p.status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Title = p.title, Detail = p.detail, Status = p.status },
        });
    }
}
