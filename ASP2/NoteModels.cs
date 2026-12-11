namespace PrivateNotesApi;

public sealed record NoteItem(int Id, string OwnerId, string Title, string Content);

public sealed record UpsertNoteRequest(string Title, string Content);