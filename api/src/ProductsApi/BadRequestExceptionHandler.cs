using Microsoft.AspNetCore.Diagnostics;

namespace ProductsApi;

// Turns ArgumentException from the service layer into a 400 ProblemDetails.
// Anything else falls through to the default handler (500).
public class BadRequestExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not ArgumentException argument)
        {
            return false;
        }

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Title = "Invalid request", Detail = argument.Message, Status = 400 },
        });
    }
}
