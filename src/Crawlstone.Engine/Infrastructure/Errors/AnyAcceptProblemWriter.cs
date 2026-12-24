namespace Crawlstone.Engine.Infrastructure.Errors;

// The framework's writer steps back from an `Accept` without JSON, and its fallbacks drop the code and the request id
public sealed class AnyAcceptProblemWriter : IProblemDetailsWriter
{
    private const string ContentType = "application/problem+json";

    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        Problems.Complete(context);

        var problem = context.ProblemDetails;
        await context.HttpContext.Response.WriteAsJsonAsync(
            value: problem,
            type: problem.GetType(),
            options: null,
            contentType: ContentType,
            cancellationToken: context.HttpContext.RequestAborted);
    }
}
