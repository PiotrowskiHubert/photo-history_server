using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using photo_history_server.Application.Common.DTOs;
using photo_history_server.Application.Photos;

namespace photo_history_server.Api.Controllers;

/// <summary>
/// Endpoints for uploading, browsing, updating and deleting photos.
/// Most endpoints require authentication; map browsing is public.
/// </summary>
[ApiController]
[Route("api/photos")]
[Authorize]
public class PhotosController : ControllerBase
{
    private readonly PhotoService _photoService;

    public PhotosController(PhotoService photoService)
    {
        _photoService = photoService;
    }

    /// <summary>
    /// Upload a photo with metadata. Requires authentication.
    /// </summary>
    /// <param name="request">Multipart form data containing the image file and metadata.</param>
    /// <returns>The created photo details.</returns>
    /// <response code="201">Photo uploaded successfully.</response>
    /// <response code="400">Validation error (missing file, invalid format, size exceeded, bad coordinates).</response>
    /// <response code="401">Missing or invalid JWT token.</response>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(PhotoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Upload([FromForm] UploadPhotoRequest request)
    {
        // Validate file presence
        if (request.File is null || request.File.Length == 0)
            return BadRequest(new { Message = "File is required." });

        // Validate content type
        if (!request.File.ContentType.StartsWith("image/"))
            return BadRequest(new { Message = "Only image files are allowed." });

        // Validate file size (max 10 MB)
        const long maxSize = 10 * 1024 * 1024;
        if (request.File.Length > maxSize)
            return BadRequest(new { Message = "File size must not exceed 10 MB." });

        // Parse latitude and longitude using InvariantCulture to avoid decimal separator issues
        if (!double.TryParse(request.Latitude, NumberStyles.Any,
            CultureInfo.InvariantCulture, out var latitude))
            return BadRequest(new { Message = "Invalid latitude value." });

        if (!double.TryParse(request.Longitude, NumberStyles.Any,
            CultureInfo.InvariantCulture, out var longitude))
            return BadRequest(new { Message = "Invalid longitude value." });

        // Parse TakenAt from ISO 8601 string
        DateTime? takenAt = null;
        if (!string.IsNullOrWhiteSpace(request.TakenAt))
        {
            if (DateTime.TryParse(request.TakenAt, null,
                DateTimeStyles.RoundtripKind, out var parsedDate))
            {
                takenAt = parsedDate;
            }
            else
            {
                return BadRequest(new { Message = "Invalid takenAt date format. Use ISO 8601." });
            }
        }

        // Extract user id from JWT claims
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { Message = "Invalid token." });

        var parsed = new ParsedUploadPhotoRequest(
            request.File, request.Description, takenAt,
            latitude, longitude, request.Address, request.Tags);

        var result = await _photoService.UploadAsync(parsed, userId);
        return Created($"/uploads/{result.FileName}", result);
    }

    /// <summary>
    /// Get photos within a geographic bounding box as lightweight map markers. Public endpoint.
    /// </summary>
    /// <param name="minLat">Minimum latitude of the bounding box (invariant decimal).</param>
    /// <param name="maxLat">Maximum latitude of the bounding box.</param>
    /// <param name="minLng">Minimum longitude of the bounding box.</param>
    /// <param name="maxLng">Maximum longitude of the bounding box.</param>
    /// <param name="fromYear">Optional lower bound year filter.</param>
    /// <param name="toYear">Optional upper bound year filter.</param>
    /// <param name="tags">Optional comma-separated tag filter.</param>
    /// <param name="description">Optional description search text.</param>
    /// <returns>List of photo markers inside the bounding box.</returns>
    /// <response code="200">Returns matching photo markers.</response>
    /// <response code="400">Invalid bounding box or filter parameters.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<PhotoMarkerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string minLat,
        [FromQuery] string maxLat,
        [FromQuery] string minLng,
        [FromQuery] string maxLng,
        [FromQuery] string? fromYear,
        [FromQuery] string? toYear,
        [FromQuery] string? tags,
        [FromQuery] string? description)
    {
        // Parse all four bounds using InvariantCulture
        if (!double.TryParse(minLat, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedMinLat) ||
            !double.TryParse(maxLat, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedMaxLat) ||
            !double.TryParse(minLng, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedMinLng) ||
            !double.TryParse(maxLng, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedMaxLng))
        {
            return BadRequest(new { Message = "Invalid bounding box parameters. Use invariant decimal format." });
        }

        // Parse optional year-range filters
        int? parsedFromYear = null;
        int? parsedToYear = null;

        if (!string.IsNullOrWhiteSpace(fromYear))
        {
            if (!int.TryParse(fromYear, out var fy))
                return BadRequest(new { Message = "Invalid fromYear or toYear value." });
            parsedFromYear = fy;
        }

        if (!string.IsNullOrWhiteSpace(toYear))
        {
            if (!int.TryParse(toYear, out var ty))
                return BadRequest(new { Message = "Invalid fromYear or toYear value." });
            parsedToYear = ty;
        }

        // Parse optional tags filter
        List<string>? parsedTags = null;
        if (!string.IsNullOrWhiteSpace(tags))
        {
            parsedTags = tags.Split(',')
                .Select(t => t.Trim())
                .Where(t => t.Length > 0)
                .ToList();
            if (parsedTags.Count == 0) parsedTags = null;
        }

        string? parsedDescription = null;
        if (!string.IsNullOrWhiteSpace(description))
            parsedDescription = description.Trim();

        var photos = await _photoService.GetInBoundsAsync(
            parsedMinLat, parsedMaxLat, parsedMinLng, parsedMaxLng,
            parsedFromYear, parsedToYear, parsedTags, parsedDescription);
        return Ok(photos);
    }

    /// <summary>
    /// Get full photo details by ID. Public endpoint.
    /// </summary>
    /// <param name="id">Unique photo identifier.</param>
    /// <returns>Full photo details.</returns>
    /// <response code="200">Photo found.</response>
    /// <response code="404">Photo not found.</response>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PhotoDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var photo = await _photoService.GetByIdAsync(id);
        if (photo is null)
            return NotFound(new { Message = "Photo not found." });
        return Ok(photo);
    }

    /// <summary>
    /// Get all photos uploaded by the authenticated user, sorted by upload date descending.
    /// </summary>
    /// <returns>List of the user's photos.</returns>
    /// <response code="200">Returns the user's photos.</response>
    /// <response code="401">Missing or invalid token.</response>
    [HttpGet("my")]
    [ProducesResponseType(typeof(IEnumerable<UserPhotoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMy()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { Message = "Invalid token." });

        var photos = await _photoService.GetByUserAsync(userId);
        return Ok(photos);
    }

    /// <summary>
    /// Update photo metadata (description, takenAt, tags). Only the owner can update.
    /// </summary>
    /// <param name="id">Photo identifier.</param>
    /// <param name="request">Fields to update (all optional).</param>
    /// <response code="204">Photo updated.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="404">Photo not found or not owned by the user.</response>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePhotoRequest request)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { Message = "Invalid token." });

        var ok = await _photoService.UpdateAsync(id, userId, request);
        return ok ? NoContent() : NotFound(new { Message = "Photo not found or not yours." });
    }

    /// <summary>
    /// Replace the photo file and regenerate thumbnail. Only the owner can replace.
    /// </summary>
    /// <param name="id">Photo identifier.</param>
    /// <param name="file">New image file.</param>
    /// <response code="204">Image replaced successfully.</response>
    /// <response code="400">Invalid or missing file.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="404">Photo not found or not owned by the user.</response>
    [HttpPut("{id:guid}/image")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReplaceImage(Guid id, IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { Message = "File is required." });
        if (!file.ContentType.StartsWith("image/"))
            return BadRequest(new { Message = "Only image files are allowed." });

        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { Message = "Invalid token." });

        var ok = await _photoService.ReplaceImageAsync(id, userId, file);
        return ok ? NoContent() : NotFound(new { Message = "Photo not found or not yours." });
    }

    /// <summary>
    /// Delete a photo and its thumbnail from disk and database. Only the owner can delete.
    /// </summary>
    /// <param name="id">Photo identifier.</param>
    /// <response code="204">Photo deleted.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="404">Photo not found or not owned by the user.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { Message = "Invalid token." });

        var ok = await _photoService.DeleteAsync(id, userId);
        return ok ? NoContent() : NotFound(new { Message = "Photo not found or not yours." });
    }
}

