using System.Globalization;
using System.Security.Claims;
using Salon.Application.Abstractions;

namespace Salon.Api.Authentication;

public sealed class HttpCurrentUserContext(IHttpContextAccessor httpContextAccessor)
    : ICurrentUserContext
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public long? UserId => ParseLongClaim("sub") ?? ParseLongClaim(ClaimTypes.NameIdentifier);
    public long? SalonId => ParseLongClaim("salon_id");
    public long? BranchId => ParseLongClaim("branch_id");
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    private long? ParseLongClaim(string claimType)
    {
        var value = User?.FindFirstValue(claimType);
        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : null;
    }
}
