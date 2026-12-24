namespace Crawlstone.Engine.Infrastructure.Errors;

// Takes over wherever the framework would write problem+json under `/v2`: a bare status or an unknown exception
public sealed class CompatProblemWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => CompatErrors.IsCompat(context.HttpContext.Request);

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var http = context.HttpContext;
        await CompatErrors.WriteBareAsync(http, http.RequestAborted);
    }
}
