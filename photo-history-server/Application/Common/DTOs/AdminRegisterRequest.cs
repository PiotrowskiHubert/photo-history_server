namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// Request to register an admin account with a secret registration key.
/// </summary>
/// <param name="RegistrationKey">Secret key required to create an admin account.</param>
/// <param name="Username">Desired username.</param>
/// <param name="Email">Email address.</param>
/// <param name="Password">Password (plaintext, will be hashed server-side).</param>
public record AdminRegisterRequest(
    string RegistrationKey,
    string Username,
    string Email,
    string Password);
