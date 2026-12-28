using Components;
using Fallout.Common;
using Workflows;

[DocsWorkflow]
[ReleaseWorkflow]
class Build : FalloutBuild, ICompile, ITest, IPublish, IDocs
{
    public static int Main() => Execute<Build>(x => ((ICompile)x).Compile);
}
