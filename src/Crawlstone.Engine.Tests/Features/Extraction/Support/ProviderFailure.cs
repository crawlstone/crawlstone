using System.ClientModel;
using System.ClientModel.Primitives;

namespace Crawlstone.Engine.Tests.Features.Extraction.Support;

// An error answer of a provider as its library throws it
internal static class ProviderFailure
{
    public static ClientResultException Of(int status, string? retryAfter = null) =>
        new("fake-key-in-a-message", new Response(status, retryAfter));

    private sealed class Response(int status, string? retryAfter) : PipelineResponse
    {
        public override int Status => status;

        public override string ReasonPhrase => "";

        public override Stream? ContentStream { get; set; }

        public override BinaryData Content => BinaryData.FromString("");

        protected override PipelineResponseHeaders HeadersCore => new Headers(retryAfter);

        public override BinaryData BufferContent(CancellationToken cancellationToken = default) => Content;

        public override ValueTask<BinaryData> BufferContentAsync(CancellationToken cancellationToken = default) =>
            new(Content);

        public override void Dispose()
        {
        }
    }

    private sealed class Headers(string? retryAfter) : PipelineResponseHeaders
    {
        public override IEnumerator<KeyValuePair<string, string>> GetEnumerator()
        {
            if (retryAfter is not null) yield return new("Retry-After", retryAfter);
        }

        public override bool TryGetValue(string name, out string? value)
        {
            value = name is "Retry-After" ? retryAfter : null;

            return value is not null;
        }

        public override bool TryGetValues(string name, out IEnumerable<string>? values)
        {
            values = TryGetValue(name, out var value) ? [value!] : null;

            return values is not null;
        }
    }
}
