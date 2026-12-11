using FinancialPlatform.Domain.Constants;

namespace FinancialPlatform.Application.Features.Permissions;

public static class PermissionCatalog
{
    private static readonly IReadOnlyList<string> InvestorPermissions =
    [
        "portfolios:read",
        "portfolios:write",
        "assets:read",
        "orders:read",
        "orders:write",
        "transactions:read",
    ];

    private static readonly IReadOnlyList<string> AdministratorPermissions =
    [
        "portfolios:read",
        "portfolios:write",
        "assets:read",
        "assets:write",
        "orders:read",
        "orders:write",
        "transactions:read",
        "users:manage",
        "roles:manage",
        "audit:read",
    ];

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Matrix { get; } =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [RoleNames.Investor] = InvestorPermissions,
            [RoleNames.Administrator] = AdministratorPermissions,
        };

    public static IReadOnlyList<string> GetEffectivePermissions(IEnumerable<string> roleNames)
    {
        var set = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var role in roleNames)
        {
            if (Matrix.TryGetValue(role, out var perms))
            {
                foreach (var perm in perms)
                {
                    set.Add(perm);
                }
            }
        }

        return set.ToList();
    }
}
