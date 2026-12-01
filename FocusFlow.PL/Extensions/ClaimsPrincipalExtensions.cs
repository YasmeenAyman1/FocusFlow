using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FocusFlow.BLL.Exceptions;

namespace FocusFlow.PL.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(value, out var userId))
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        return userId;
    }
}
