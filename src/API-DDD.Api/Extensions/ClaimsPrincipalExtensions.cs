using System.Security.Claims;
using API_DDD.Domain.Exceptions;
using API_DDD.Infrastructure.Images;

namespace API_DDD.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new UnauthorizedException("Invalid session.");
    }
}