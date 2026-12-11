using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PrivateNotesApi;

var builder = WebApplication.CreateBuilder(args);

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Missing Jwt:Issuer configuration.");
var jwtSecretKey = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("Missing Jwt:SecretKey configuration.");

builder.Services.AddSingleton<InMemoryStore>();
builder.Services.AddSingleton<TokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtIssuer,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

static string? GetUserId(ClaimsPrincipal principal) =>
    principal.FindFirstValue(TokenService.UserIdClaimType);

app.MapPost("/login", (LoginRequest request, InMemoryStore store, TokenService tokenService) =>
{
    var user = store.Users.FirstOrDefault(u =>
        string.Equals(u.Username, request.Username, StringComparison.OrdinalIgnoreCase) &&
        u.Password == request.Password);

    if (user is null)
    {
        return Results.Unauthorized();
    }

    var (accessToken, expiresInSeconds) = tokenService.CreateAccessToken(user);
    var refreshToken = tokenService.CreateRefreshToken();

    store.RefreshTokens[refreshToken] = new RefreshTokenEntry(
        Token: refreshToken,
        UserId: user.UserId,
        ExpiresAtUtc: DateTime.UtcNow.AddDays(7));

    return Results.Ok(new TokenPairResponse(accessToken, refreshToken, expiresInSeconds));
});

app.MapPost("/refresh", (RefreshRequest request, InMemoryStore store, TokenService tokenService) =>
{
    if (string.IsNullOrWhiteSpace(request.RefreshToken))
    {
        return Results.BadRequest(new { error = "Refresh token is required." });
    }

    if (!store.RefreshTokens.TryRemove(request.RefreshToken, out var existingEntry))
    {
        return Results.Unauthorized();
    }

    if (existingEntry.ExpiresAtUtc <= DateTime.UtcNow)
    {
        return Results.Unauthorized();
    }

    var user = store.Users.FirstOrDefault(u => u.UserId == existingEntry.UserId);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    var (newAccessToken, expiresInSeconds) = tokenService.CreateAccessToken(user);
    var newRefreshToken = tokenService.CreateRefreshToken();

    store.RefreshTokens[newRefreshToken] = new RefreshTokenEntry(
        Token: newRefreshToken,
        UserId: user.UserId,
        ExpiresAtUtc: DateTime.UtcNow.AddDays(7));

    return Results.Ok(new TokenPairResponse(newAccessToken, newRefreshToken, expiresInSeconds));
});

var notesGroup = app.MapGroup("/notes").RequireAuthorization();

notesGroup.MapPost("/", (UpsertNoteRequest request, ClaimsPrincipal user, InMemoryStore store) =>
{
    var userId = GetUserId(user);
    if (string.IsNullOrEmpty(userId))
    {
        return Results.Unauthorized();
    }

    var note = new NoteItem(
        Id: store.GetNextNoteId(),
        OwnerId: userId,
        Title: request.Title,
        Content: request.Content);

    store.Notes[note.Id] = note;
    return Results.Created($"/notes/{note.Id}", note);
});

notesGroup.MapGet("/", (ClaimsPrincipal user, InMemoryStore store) =>
{
    var userId = GetUserId(user);
    if (string.IsNullOrEmpty(userId))
    {
        return Results.Unauthorized();
    }

    var userNotes = store.Notes.Values
        .Where(n => n.OwnerId == userId)
        .OrderBy(n => n.Id)
        .ToList();

    return Results.Ok(userNotes);
});

notesGroup.MapGet("/{id:int}", (int id, ClaimsPrincipal user, InMemoryStore store) =>
{
    var userId = GetUserId(user);
    if (string.IsNullOrEmpty(userId))
    {
        return Results.Unauthorized();
    }

    if (!store.Notes.TryGetValue(id, out var note))
    {
        return Results.NotFound();
    }

    if (note.OwnerId != userId)
    {
        return Results.Forbid();
    }

    return Results.Ok(note);
});

notesGroup.MapPut("/{id:int}", (int id, UpsertNoteRequest request, ClaimsPrincipal user, InMemoryStore store) =>
{
    var userId = GetUserId(user);
    if (string.IsNullOrEmpty(userId))
    {
        return Results.Unauthorized();
    }

    if (!store.Notes.TryGetValue(id, out var existingNote))
    {
        return Results.NotFound();
    }

    if (existingNote.OwnerId != userId)
    {
        return Results.Forbid();
    }

    var updatedNote = existingNote with
    {
        Title = request.Title,
        Content = request.Content
    };

    store.Notes[id] = updatedNote;
    return Results.Ok(updatedNote);
});

notesGroup.MapDelete("/{id:int}", (int id, ClaimsPrincipal user, InMemoryStore store) =>
{
    var userId = GetUserId(user);
    if (string.IsNullOrEmpty(userId))
    {
        return Results.Unauthorized();
    }

    if (!store.Notes.TryGetValue(id, out var existingNote))
    {
        return Results.NotFound();
    }

    if (existingNote.OwnerId != userId)
    {
        return Results.Forbid();
    }

    store.Notes.TryRemove(id, out _);
    return Results.NoContent();
});

app.Run();