using System.Runtime.CompilerServices;
using JasperFx.CommandLine;

namespace Crawlstone.Tests.Testing.Fixtures;

// Before any test: the hosts of the tests start from within Program, and hand their exceptions to the test
internal static class HostStart
{
    [ModuleInitializer]
    internal static void Prepare() => JasperFxEnvironment.AutoStartHost = true;
}
