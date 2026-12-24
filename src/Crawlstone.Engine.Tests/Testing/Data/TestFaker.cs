using System.Globalization;
using Bogus;
using Xunit.v3;

namespace Crawlstone.Engine.Tests.Testing.Data;

public static class TestFaker
{
    // The published starting value and multiplier of 32-bit FNV-1a, a small and widely used string hash
    private const uint FnvOffsetBasis = 2166136261;

    private const uint FnvPrime = 16777619;

    // Seeded from the running test's name, so a test draws the same values on every run and in every folder
    public static Faker ForCurrentTest() =>
        new()
        {
            Random = new Randomizer(Seed(NameOf(TestContext.Current)))
        };

    // Not xUnit's UniqueID, which holds the path of the assembly
    private static string NameOf(ITestContext context)
    {
        if (context is not { TestMethod: { } method, Test: IXunitTest test }) return "";

        var arguments = test.TestMethodArguments
            .Select(argument => Convert.ToString(argument, CultureInfo.InvariantCulture));

        return $"{method.TestClass.TestClassName}.{method.MethodName}({string.Join(", ", arguments)})";
    }

    // string.GetHashCode differs between processes, FNV-1a gives a test the same seed on every run and machine
    private static int Seed(string identity)
    {
        var hash = FnvOffsetBasis;

        foreach (var character in identity)
        {
            hash = (hash ^ character) * FnvPrime;
        }

        // Randomizer takes an int, a hash past int.MaxValue simply turns negative
        return unchecked((int)hash);
    }
}
