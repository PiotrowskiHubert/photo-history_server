namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// Successful authentication response containing a JWT token and basic user info.
/// </summary>
/// <param name="Token">JWT Bearer token.</param>
/// <param name="Username">Authenticated user's display name.</param>
/// <param name="Email">Authenticated user's email.</param>
/// <param name="Role">User role (User, Admin, System).</param>
/// <param name="AvatarUrl">URL to the user's avatar image (optional).</param>
public record AuthResponse(string Token, string Username, string Email, string Role, string? AvatarUrl);
