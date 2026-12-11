using FinancialPlatform.Application.Features.Permissions.DTOs;

namespace FinancialPlatform.Application.Features.Permissions.Queries.GetPermissionMatrix;

public sealed class GetPermissionMatrixQueryHandler
{
    public Task<IReadOnlyList<RolePermissionGroupDto>> Handle(
        GetPermissionMatrixQuery query,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<RolePermissionGroupDto> groups = PermissionCatalog.Matrix
            .Select(kvp => new RolePermissionGroupDto(kvp.Key, kvp.Value))
            .ToList();

        return Task.FromResult(groups);
    }
}
