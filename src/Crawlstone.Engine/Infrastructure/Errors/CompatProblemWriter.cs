namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// Writes the answer wherever the framework would write problem+json under <c>/v2</c>.
/// </summary>
public sealed class CompatProblemWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => CompatErrors.IsCompat(context.HttpContext.Request);

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var http = context.HttpContext;
        await CompatErrors.WriteBareAsync(http, http.RequestAborted);
    }
}
