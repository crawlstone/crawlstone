using Crawlstone.Engine.Features.Content.Documents;

// .NET looks for this name in no namespace and calls it before `Main`, in a process whose DOTNET_STARTUP_HOOKS asks
#pragma warning disable CA1050
internal static class StartupHook
{
    public static void Initialize() => DocumentWorker.Run();
}
