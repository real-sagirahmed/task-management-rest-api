using System.Security.Claims;
using TaskManagement.API.Exceptions;

namespace TaskManagement.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? principal.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedException("User identity claim is missing from the authentication token.");
        }

        return userId;
    }
}
