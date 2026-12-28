using Fallout.Common;
using Fallout.Common.Tools.DotNet;
using Fallout.Solutions;
using static Fallout.Common.Tools.DotNet.DotNetTasks;

namespace Components;

interface ICompile : IFalloutBuild
{
    [Solution]
    Solution Solution => TryGetValue(() => Solution);

    Target Compile => _ => _
        .Description("Builds the solution")
        .Executes(() => DotNetBuild(_ => _.SetProjectFile(Solution)));
}
