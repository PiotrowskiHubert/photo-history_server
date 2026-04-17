using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using photo_history_server.Application.Common.DTOs;
using photo_history_server.Application.Users;

namespace photo_history_server.Api.Controllers;

/// <summary>
/// Administration endpoints for managing users and moderating photos.
/// Requires Admin or System role.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin,System")]
public class AdminController : ControllerBase
{
    private readonly AdminUserService _adminUserService;

    public AdminController(AdminUserService adminUserService)
    {
        _adminUserService = adminUserService;
    }

    /// <summary>
    /// Get all registered users.
    /// </summary>
    /// <returns>List of all users with their account details.</returns>
    /// <response code="200">Returns the user list.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Caller is not Admin or System.</response>
    [HttpGet("users")]
    [ProducesResponseType(typeof(IEnumerable<AdminUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _adminUserService.GetAllUsersAsync();
        return Ok(users);
    }

    /// <summary>
    /// Get all photos from all users, sorted by upload date descending.
    /// </summary>
    /// <returns>List of all photos with admin-level details.</returns>
    /// <response code="200">Returns all photos.</response>
    /// <response code="401">Not authenticated.</response>
    /// <response code="403">Caller is not Admin or System.</response>
    [HttpGet("photos")]
    [ProducesResponseType(typeof(IEnumerable<AdminPhotoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPhotos()
    {
        var photos = await _adminUserService.GetAllPhotosAsync();
        return Ok(photos);
    }

    /// <summary>
    /// Returns the count of photos awaiting review.
    /// </summary>
    /// <response code="200">Returns the unreviewed count.</response>
    [HttpGet("photos/unreviewed-count")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreviewedCount()
    {
        var count = await _adminUserService.GetUnreviewedCountAsync();
        return Ok(new { count });
    }

    /// <summary>
    /// Mark a photo as reviewed (approved) by the current admin.
    /// </summary>
    /// <param name="id">Photo identifier.</param>
    /// <response code="204">Photo reviewed.</response>
    /// <response code="401">Invalid token.</response>
    /// <response code="404">Photo not found.</response>
    [HttpPost("photos/{id:guid}/review")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReviewPhoto(Guid id)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var adminId))
            return Unauthorized(new { Message = "Invalid token." });

        var ok = await _adminUserService.ReviewPhotoAsync(id, adminId);
        return ok ? NoContent() : NotFound(new { Message = "Photo not found." });
    }

    /// <summary>
    /// Revert a photo to unreviewed status.
    /// </summary>
    /// <param name="id">Photo identifier.</param>
    /// <response code="204">Review reverted.</response>
    /// <response code="404">Photo not found.</response>
    [HttpDelete("photos/{id:guid}/review")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnreviewPhoto(Guid id)
    {
        var ok = await _adminUserService.UnreviewPhotoAsync(id);
        return ok ? NoContent() : NotFound(new { Message = "Photo not found." });
    }

    /// <summary>
    /// Ban a user. Cannot ban Admin or System users.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <response code="204">User banned.</response>
    /// <response code="403">Cannot ban Admin or System users.</response>
    /// <response code="404">User not found.</response>
    [HttpPost("users/{id:guid}/ban")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BanUser(Guid id)
    {
        var result = await _adminUserService.BanUserAsync(id);
        return result switch
        {
            AdminActionResult.Success => NoContent(),
            AdminActionResult.Forbidden => StatusCode(403, new { Message = "Cannot ban Admin or System users." }),
            _ => NotFound(new { Message = "User not found." })
        };
    }

    /// <summary>
    /// Deactivate a user. Cannot deactivate Admin or System users.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <response code="204">User deactivated.</response>
    /// <response code="403">Cannot deactivate Admin or System users.</response>
    /// <response code="404">User not found.</response>
    [HttpPost("users/{id:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateUser(Guid id)
    {
        var result = await _adminUserService.DeactivateUserAsync(id);
        return result switch
        {
            AdminActionResult.Success => NoContent(),
            AdminActionResult.Forbidden => StatusCode(403, new { Message = "Cannot deactivate Admin or System users." }),
            _ => NotFound(new { Message = "User not found." })
        };
    }

    /// <summary>
    /// Unban a previously banned user.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <response code="204">User unbanned.</response>
    /// <response code="403">Cannot modify Admin or System users.</response>
    /// <response code="404">User not found.</response>
    [HttpPost("users/{id:guid}/unban")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnbanUser(Guid id)
    {
        var result = await _adminUserService.UnbanUserAsync(id);
        return result switch
        {
            AdminActionResult.Success => NoContent(),
            AdminActionResult.Forbidden => StatusCode(403,
                new { Message = "Cannot modify Admin or System users." }),
            _ => NotFound(new { Message = "User not found." })
        };
    }

    /// <summary>
    /// Activate a previously deactivated user.
    /// </summary>
    /// <param name="id">User identifier.</param>
    /// <response code="204">User activated.</response>
    /// <response code="403">Cannot modify Admin or System users.</response>
    /// <response code="404">User not found.</response>
    [HttpPost("users/{id:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateUser(Guid id)
    {
        var result = await _adminUserService.ActivateUserAsync(id);
        return result switch
        {
            AdminActionResult.Success => NoContent(),
            AdminActionResult.Forbidden => StatusCode(403,
                new { Message = "Cannot modify Admin or System users." }),
            _ => NotFound(new { Message = "User not found." })
        };
    }

    /// <summary>
    /// Delete (reject) a photo and remove its files from disk.
    /// </summary>
    /// <param name="id">Photo identifier.</param>
    /// <response code="204">Photo rejected and deleted.</response>
    /// <response code="404">Photo not found.</response>
    [HttpDelete("photos/{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectPhoto(Guid id)
    {
        var ok = await _adminUserService.RejectPhotoAsync(id);
        return ok ? NoContent() : NotFound(new { Message = "Photo not found." });
    }
}
