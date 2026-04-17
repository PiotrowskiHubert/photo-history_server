namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// Login credentials.
/// </summary>
/// <param name="EmailOrUsername">User's email address or username.</param>
/// <param name="Password">Account password.</param>
public record LoginRequest(string EmailOrUsername, string Password);
