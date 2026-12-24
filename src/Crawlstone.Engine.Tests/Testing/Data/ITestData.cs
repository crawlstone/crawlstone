using Bogus;

namespace Crawlstone.Engine.Tests.Testing.Data;

// A slice's test data in its own Support folder, reached through Data.Of<T>()
public interface ITestData<TSelf> where TSelf : ITestData<TSelf>
{
    static abstract TSelf Create(Faker faker);
}
