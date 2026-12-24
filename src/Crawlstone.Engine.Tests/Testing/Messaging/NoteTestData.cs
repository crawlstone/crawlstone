using Bogus;

namespace Crawlstone.Engine.Tests.Testing.Messaging;

public sealed record NoteTestData(string Text) : ITestData<NoteTestData>
{
    public static NoteTestData Create(Faker faker) => new(faker.Lorem.Sentence(wordCount: 3));
}
