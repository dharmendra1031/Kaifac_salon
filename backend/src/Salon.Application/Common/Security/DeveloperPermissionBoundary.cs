namespace Salon.Application.Common.Security;

// Technical permissions are reserved for a separate developer identity boundary.
// Salon roles and existing business tokens must never grant them.
public static class DeveloperPermissionBoundary
{
    public static bool IsReserved(string code) =>
        code.StartsWith("developer.", StringComparison.OrdinalIgnoreCase);
}
