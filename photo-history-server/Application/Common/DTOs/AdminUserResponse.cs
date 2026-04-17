namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// User details visible to administrators.
/// </summary>
/// <param name="Id">Unique user identifier.</param>
/// <param name="Username">Display name.</param>
/// <param name="Email">Email address.</param>
/// <param name="Role">User role (User, Admin, System).</param>
/// <param name="CreatedAt">Account creation timestamp.</param>
/// <param name="LastLoginAt">Last login timestamp (null if never logged in).</param>
/// <param name="LastLogoutAt">Last logout timestamp (null if never logged out).</param>
/// <param name="IsActive">Whether the account is active.</param>
/// <param name="IsBanned">Whether the account is banned.</param>
public record AdminUserResponse(
    Guid Id,
    string Username,
    string Email,
    string Role,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    DateTime? LastLogoutAt,
    bool IsActive,
    bool IsBanned);
