namespace PrivateNotesApi;

public sealed record LoginRequest(string Username, string Password);

public sealed record RefreshRequest(string RefreshToken);

public sealed record TokenPairResponse(string AccessToken, string RefreshToken, int ExpiresInSeconds);

public sealed record RefreshTokenEntry(string Token, string UserId, DateTime ExpiresAtUtc);

public sealed record DemoUser(string UserId, string Username, string Password);