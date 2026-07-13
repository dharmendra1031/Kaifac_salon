using System.Security.Claims;
using KaifacSalon.Application.Abstractions;

namespace KaifacSalon.Api.Authentication;

public sealed class HttpCurrentUserContext(IHttpContextAccessor httpContextAccessor)
    : ICurrentUserContext
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? UserId => ParseGuidClaim("sub") ?? ParseGuidClaim(ClaimTypes.NameIdentifier);
    public Guid? SalonId => ParseGuidClaim("salon_id");
    public Guid? BranchId => ParseGuidClaim("branch_id");
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    private Guid? ParseGuidClaim(string claimType)
    {
        var value = User?.FindFirstValue(claimType);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
