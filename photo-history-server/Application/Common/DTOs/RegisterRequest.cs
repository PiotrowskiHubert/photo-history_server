namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// New user registration request.
/// </summary>
/// <param name="Username">Desired display name (must be unique).</param>
/// <param name="Email">Email address (must be unique).</param>
/// <param name="Password">Password (plaintext, will be hashed server-side).</param>
public record RegisterRequest(string Username, string Email, string Password);
