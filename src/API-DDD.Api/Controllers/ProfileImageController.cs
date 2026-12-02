using System.Security.Claims;
using API_DDD.Application.Services.Images;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_DDD.Controllers;

[ApiController]
[Authorize]
[Route("api/users/me/profile-image")]
public sealed class ProfileImageController(UploadProfileImageHandler uploadHandler) : ControllerBase
{
    private const long MaxRequestBytes = 6 * 1024 * 1024; // a bit above the 5 MB rule, to leave room for multipart overhead

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var command = new UploadProfileImageCommand(CurrentUserId, content, file.Length);

        var result = await uploadHandler.HandleAsync(command, cancellationToken);
        return Ok(result);
    }
}