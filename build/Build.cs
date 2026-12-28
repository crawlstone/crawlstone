using Fallout.Common;
using Fallout.Common.Tools.DotNet;
using Fallout.Solutions;
using static Fallout.Common.Tools.DotNet.DotNetTasks;

partial class Build : FalloutBuild
{
    [Solution]
    readonly Solution Solution;

    public static int Main() => Execute<Build>(x => x.Compile);

    Target Compile => _ => _
        .Description("Builds the solution")
        .Executes(() => DotNetBuild(_ => _.SetProjectFile(Solution)));
}
