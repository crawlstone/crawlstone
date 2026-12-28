using System.Reflection;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Runtime;
using Wolverine.Runtime.Agents;

namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Nodes.Support;

// Wolverine as far as it knows nodes: those a test names, until they are deleted or the database is away
public class ScriptedNodes : DispatchProxy
{
    private ScriptedNodes _script = null!;

    private readonly Dictionary<Type, object> _parts = [];

    public WolverineOptions Options { get; } = new();

    public List<WolverineNode> Nodes { get; } = [];

    public List<Guid> Deleted { get; } = [];

    public bool IsAway { get; set; }

    public IWolverineRuntime Runtime => (IWolverineRuntime)_parts[typeof(IWolverineRuntime)];

    public static ScriptedNodes New()
    {
        var script = new ScriptedNodes();
        script.Add<IWolverineRuntime>();
        script.Add<IMessageStore>();
        script.Add<INodeAgentPersistence>();
        script.Add<IAgentRuntime>();

        return script;
    }

    private void Add<T>() where T : class
    {
        var part = Create<T, ScriptedNodes>();
        ((ScriptedNodes)(object)part)._script = this;
        _parts.Add(typeof(T), part);
    }

    protected override object? Invoke(MethodInfo? method, object?[]? arguments) =>
        method!.Name switch
        {
            "get_Options" => _script.Options,
            "get_Storage" or "get_Nodes" or "get_Agents" => _script._parts[method.ReturnType],
            nameof(INodeAgentPersistence.LoadAllNodesAsync) => _script.Load(),
            nameof(INodeAgentPersistence.DeleteAsync) => _script.Delete((Guid)arguments![0]!),
            nameof(IAgentRuntime.KickstartHealthDetectionAsync) => Task.CompletedTask,
            _ => throw new NotSupportedException(method.Name)
        };

    private Task<IReadOnlyList<WolverineNode>> Load() =>
        IsAway
            ? Task.FromException<IReadOnlyList<WolverineNode>>(new IOException("The database is away"))
            : Task.FromResult<IReadOnlyList<WolverineNode>>([.. Nodes]);

    private Task Delete(Guid nodeId)
    {
        Nodes.RemoveAll(node => node.NodeId == nodeId);
        Deleted.Add(nodeId);

        return Task.CompletedTask;
    }
}
