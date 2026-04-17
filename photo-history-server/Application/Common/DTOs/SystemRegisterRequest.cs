namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// Request to register the initial System-level user.
/// </summary>
/// <param name="RegistrationKey">One-time secret key for system user creation.</param>
/// <param name="Username">Desired username.</param>
/// <param name="Email">Email address.</param>
/// <param name="Password">Password (plaintext, will be hashed server-side).</param>
public record SystemRegisterRequest(string RegistrationKey, string Username, string Email, string Password);
