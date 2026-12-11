using System.Collections.Concurrent;

namespace PrivateNotesApi;

public sealed class InMemoryStore
{
    private int _nextNoteId;

    public List<DemoUser> Users { get; } =
    [
        new DemoUser("user-1", "alice", "pass123"),
        new DemoUser("user-2", "bob", "pass456")
    ];

    public ConcurrentDictionary<string, RefreshTokenEntry> RefreshTokens { get; } = new();

    public ConcurrentDictionary<int, NoteItem> Notes { get; } = new();

    public int GetNextNoteId() => Interlocked.Increment(ref _nextNoteId);
}