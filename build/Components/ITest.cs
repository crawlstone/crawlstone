using Fallout.Common;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.DotNet;
using static Fallout.Common.Tools.DotNet.DotNetTasks;

namespace Components;

interface ITest : ICompile, ITestEnvironment
{
    Target Test => _ => _
        .Description("Runs every test, which needs Docker and takes 10 to 17 minutes")
        .DependsOn(Compile, SetUpTestEnvironment)
        .Executes(() => DotNetTest(_ => _
            .EnableNoBuild()
            .Apply(TestEnvironment)
            .SetProcessAdditionalArguments("--solution", Solution)));
}
