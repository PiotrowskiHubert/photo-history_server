namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// Response returned after a successful photo upload.
/// </summary>
/// <param name="Id">Unique photo identifier.</param>
/// <param name="FileName">Stored file name on disk.</param>
/// <param name="Url">Public URL to the full-size image.</param>
/// <param name="Description">User-provided description (optional).</param>
/// <param name="TakenAt">Date the photo was originally taken (optional).</param>
/// <param name="Latitude">GPS latitude.</param>
/// <param name="Longitude">GPS longitude.</param>
/// <param name="Address">Reverse-geocoded or user-provided address (optional).</param>
/// <param name="UploadedAt">Server-side upload timestamp.</param>
/// <param name="UserId">ID of the uploading user.</param>
public record PhotoResponse(
    Guid Id,
    string FileName,
    string Url,
    string? Description,
    DateTime? TakenAt,
    double Latitude,
    double Longitude,
    string? Address,
    DateTime UploadedAt,
    Guid UserId);
