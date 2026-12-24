using System.Text;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Tests.Testing.Site;

// What a page of the test site can do to its reader
public static class SiteAnswers
{
    public static RequestDelegate Html(string html) => Text(html, "text/html; charset=utf-8");

    public static RequestDelegate Text(string text, string contentType = "text/plain") =>
        async context =>
        {
            context.Response.ContentType = contentType;
            await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes(text), context.RequestAborted);
        };

    // Holds the whole answer back until the gate opens or the reader leaves
    public static RequestDelegate Held(Task gate, RequestDelegate answer) =>
        async context =>
        {
            await gate.WaitAsync(context.RequestAborted);
            await answer(context);
        };

    // Tells the test that the request has come, before it is answered
    public static RequestDelegate Tells(TaskCompletionSource arrived, RequestDelegate answer) =>
        context =>
        {
            arrived.TrySetResult();
            return answer(context);
        };
}
