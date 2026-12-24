using System.Text;
using Bogus;

namespace Crawlstone.Engine.Tests.Infrastructure.Blobs.Support;

public class BlobTestData(Faker faker) : ITestData<BlobTestData>
{
    // Longer than a few buffers, so both directions really stream
    public byte[] Page { get; } = Encoding.UTF8.GetBytes(faker.Lorem.Paragraphs(2000));

    public byte[] Image { get; } = faker.Random.Bytes(300_000);

    public static BlobTestData Create(Faker faker) => new(faker);
}
