using Bogus;

namespace Flint.Tests.Features.Fetching.Support;

public class FetchingTestData(Faker faker) : ITestData<FetchingTestData>
{
    public string Title { get; } = faker.Lorem.Sentence();

    // Well over what the judge takes for a short page
    public string Article { get; } = string.Concat(
        faker.Lorem.Paragraphs(12).Split('\n').Select(text => $"<p>{text}</p>"));

    // A page nothing is wrong with
    public string Page => $"<!doctype html><html><head><title>{Title}</title></head><body>{Article}</body></html>";

    // Below the judge's limits
    public string Notice { get; } = faker.Lorem.Sentence(6);

    public string Secret { get; } = faker.Random.AlphaNumeric(24);

    public static FetchingTestData Create(Faker faker) => new(faker);
}
