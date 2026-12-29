using System.IO.Compression;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Testing.Site;

// What a page of the test site can do to its reader
public static class SiteAnswers
{
    private const string HtmlType = "text/html; charset=utf-8";

    public static RequestDelegate Html(string html, int status = 200) => Text(html, HtmlType, status);

    public static RequestDelegate Text(string text, string contentType = "text/plain", int status = 200) =>
        Bytes(Encoding.UTF8.GetBytes(text), contentType, status);

    public static RequestDelegate Bytes(byte[] content, string? contentType, int status = 200) =>
        async context =>
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = contentType;
            context.Response.ContentLength = content.Length;
            await context.Response.Body.WriteAsync(content, context.RequestAborted);
        };

    public static RequestDelegate Status(int status) =>
        context =>
        {
            context.Response.StatusCode = status;
            return Task.CompletedTask;
        };

    public static RequestDelegate Redirect(string location, int status = 302) =>
        Status(status).With("Location", location);

    public static RequestDelegate Redirect(Uri location, int status = 302) => Redirect(location.AbsoluteUri, status);

    // Each request gets the next answer, the last one from then on
    public static RequestDelegate InTurn(params RequestDelegate[] answers)
    {
        var next = -1;

        return context => answers[Math.Min(Interlocked.Increment(ref next), answers.Length - 1)](context);
    }

    // gzip, x-gzip, br or zstd
    public static RequestDelegate Compressed(byte[] content, string encoding, string contentType = HtmlType) =>
        Bytes(Compress(content, encoding), contentType).With("Content-Encoding", encoding);

    // Holds the whole answer back until the gate opens or the reader leaves
    public static RequestDelegate Held(Task gate, RequestDelegate answer) =>
        async context =>
        {
            await gate.WaitAsync(context.RequestAborted);
            await answer(context);
        };

    // Takes the request and never answers it
    public static RequestDelegate Silent() => Held(new TaskCompletionSource().Task, Status(200));

    // Opens the gate another answer waits for
    public static RequestDelegate Opens(TaskCompletionSource gate) =>
        context =>
        {
            gate.TrySetResult();
            return Status(StatusCodes.Status204NoContent)(context);
        };

    // Tells the test that the request has come, before it is answered
    public static RequestDelegate Tells(TaskCompletionSource arrived, RequestDelegate answer) =>
        context =>
        {
            arrived.TrySetResult();
            return answer(context);
        };

    // Sends the headers of a body that never comes
    public static RequestDelegate HeadersOf(string contentType, Task gate) =>
        async context =>
        {
            context.Response.ContentType = contentType;
            await context.Response.Body.FlushAsync(context.RequestAborted);
            await gate.WaitAsync(context.RequestAborted);
        };

    // Sends the headers and a beginning, then nothing until the gate opens or the reader leaves
    public static RequestDelegate Stalled(Task gate) =>
        async context =>
        {
            context.Response.ContentType = HtmlType;
            await context.Response.WriteAsync("<p>And then", context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
            await gate.WaitAsync(context.RequestAborted);
        };

    // Sends the whole page but no end of it until the gate opens or the reader leaves
    public static RequestDelegate Unfinished(string html, Task gate) =>
        async context =>
        {
            context.Response.ContentType = HtmlType;
            await context.Response.WriteAsync(html, context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
            await gate.WaitAsync(context.RequestAborted);
        };

    // Sends the whole page but no end of it, and breaks the connection off once the gate opens
    public static RequestDelegate BrokenOff(string html, Task gate) =>
        async context =>
        {
            await Unfinished(html, gate)(context);
            context.Abort();
        };

    // Never ends; the task completes once the reader has left
    public static RequestDelegate Endless(TaskCompletionSource left) =>
        async context =>
        {
            var part = Encoding.UTF8.GetBytes(new string('x', 32 * 1024));
            context.Response.ContentType = HtmlType;

            try
            {
                while (true)
                {
                    await context.Response.Body.WriteAsync(part, context.RequestAborted);
                }
            }
            finally
            {
                left.TrySetResult();
            }
        };

    // Promises more than it sends
    public static RequestDelegate CutShort() =>
        async context =>
        {
            context.Response.ContentType = HtmlType;
            context.Response.ContentLength = 10_000;
            await context.Response.WriteAsync("<p>The beginning", context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
            context.Abort();
        };

    public static RequestDelegate Reset() =>
        context =>
        {
            context.Abort();
            return Task.CompletedTask;
        };

    // The body of the request, as it came
    public static RequestDelegate Echo() =>
        async context =>
        {
            context.Response.ContentType = "text/plain";
            await context.Request.Body.CopyToAsync(context.Response.Body, context.RequestAborted);
        };

    // A web socket that sends back what it gets, until the other side closes it
    public static RequestDelegate EchoSocket() =>
        async context =>
        {
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var buffer = new byte[1024];

            while (await socket.ReceiveAsync(buffer, context.RequestAborted) is { CloseStatus: null } message)
            {
                await socket.SendAsync(
                    buffer.AsMemory(0, message.Count), message.MessageType, message.EndOfMessage, context.RequestAborted);
            }
        };

    // Breaks off every HTTP/2 stream and serves HTTP/1.1
    public static RequestDelegate BrokenHttp2(RequestDelegate answer) =>
        context =>
        {
            if (context.Request.Protocol != "HTTP/2") return answer(context);

            context.Abort();
            return Task.CompletedTask;
        };

    extension(RequestDelegate answer)
    {
        public RequestDelegate With(string header, string value) =>
            context =>
            {
                context.Response.Headers[header] = value;
                return answer(context);
            };
    }

    private static byte[] Compress(byte[] content, string encoding)
    {
        using var target = new MemoryStream();
        using (var compressor = CreateCompressor(target, encoding))
        {
            compressor.Write(content);
        }

        return target.ToArray();
    }

    private static Stream CreateCompressor(Stream target, string encoding) =>
        encoding switch
        {
            "gzip" or "x-gzip" => new GZipStream(target, CompressionLevel.Optimal, leaveOpen: true),
            "br" => new BrotliStream(target, CompressionLevel.Optimal, leaveOpen: true),
            "zstd" => new ZstandardStream(target, CompressionLevel.Optimal, leaveOpen: true),
            _ => throw new ArgumentOutOfRangeException(nameof(encoding), encoding, null)
        };
}
