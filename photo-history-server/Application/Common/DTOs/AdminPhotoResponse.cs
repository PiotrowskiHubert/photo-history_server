namespace photo_history_server.Application.Common.DTOs;

/// <summary>
/// Photo details visible to administrators, including review status.
/// </summary>
/// <param name="Id">Unique photo identifier.</param>
/// <param name="Url">Full-size image URL.</param>
/// <param name="ThumbnailUrl">Thumbnail image URL.</param>
/// <param name="Description">Optional user-provided description.</param>
/// <param name="TakenAt">Date the photo was originally taken (optional).</param>
/// <param name="Address">Reverse-geocoded or user-provided address (optional).</param>
/// <param name="UploadedAt">Upload timestamp.</param>
/// <param name="UploaderUsername">Username of the uploader.</param>
/// <param name="UserId">Uploader's user ID.</param>
/// <param name="ReviewedAt">Timestamp when the photo was reviewed (null if pending).</param>
/// <param name="ReviewedBy">ID of the admin who reviewed the photo (null if pending).</param>
/// <param name="Tags">List of tag names.</param>
public record AdminPhotoResponse(
    Guid Id,
    string Url,           // full image — "/uploads/" + FileName
    string ThumbnailUrl,  // thumbnail — "/uploads/" + ThumbnailName
    string? Description,
    DateTime? TakenAt,
    string? Address,
    DateTime UploadedAt,
    string UploaderUsername,
    Guid UserId,
    DateTime? ReviewedAt,
    Guid? ReviewedBy,
    IReadOnlyList<string> Tags);
