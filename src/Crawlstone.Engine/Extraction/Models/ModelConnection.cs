using System.Collections.Concurrent;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Extraction.Models;

// The client in use, and what was learned about its provider
internal sealed class ModelConnection(ModelAddress address, IChatClient client, TimeProvider time)
{
    private readonly FormRecord _schemas = new(time);

    private readonly FormRecord _json = new(time);

    private readonly FormRecord _text = new(time);

    // A model that takes only 1 refuses the 0 of the settings
    private readonly ConcurrentDictionary<float, FormRecord> _temperatures = new();

    public ModelAddress Address { get; } = address;

    public IChatClient Client { get; } = client;

    public FormRecord RecordOf(AnswerForm form) =>
        form switch
        {
            AnswerForm.Schema => _schemas,
            AnswerForm.Json => _json,
            _ => _text
        };

    public FormRecord RecordOf(float temperature) => _temperatures.GetOrAdd(temperature, _ => new FormRecord(time));
}
