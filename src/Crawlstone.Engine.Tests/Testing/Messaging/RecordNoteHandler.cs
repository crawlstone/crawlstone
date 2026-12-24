using Marten;

namespace Crawlstone.Engine.Tests.Testing.Messaging;

// Saves nothing itself, so a stored note proves the transaction the host's policy adds
public static class RecordNoteHandler
{
    public static void Handle(RecordNote command, IDocumentSession session) =>
        session.Store(new Note(command.Id, command.Text));
}
