using FinancialPlatform.Application.Features.Permissions.DTOs;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Permissions.Queries.GetCurrentUserPermissions;

public sealed class GetCurrentUserPermissionsQueryHandler
{
    private readonly IRoleRepository _roleRepository;

    public GetCurrentUserPermissionsQueryHandler(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<UserPermissionsResponse> Handle(
        GetCurrentUserPermissionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var roles = await _roleRepository.GetRolesForUserAsync(query.UserId, cancellationToken);
        var roleNames = roles.Select(r => r.Name).ToList();
        var permissions = PermissionCatalog.GetEffectivePermissions(roleNames);

        return new UserPermissionsResponse(query.UserId, roleNames, permissions);
    }
}
