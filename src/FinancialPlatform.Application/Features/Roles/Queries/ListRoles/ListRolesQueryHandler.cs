using FinancialPlatform.Application.Features.Roles.DTOs;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Roles.Queries.ListRoles;

public sealed class ListRolesQueryHandler
{
    private readonly IRoleRepository _roleRepository;

    public ListRolesQueryHandler(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<IReadOnlyList<RoleResponse>> Handle(
        ListRolesQuery query,
        CancellationToken cancellationToken = default)
    {
        var roles = await _roleRepository.ListAsync(cancellationToken);

        return roles
            .Select(r => new RoleResponse(r.Id, r.Name, r.CreatedAt))
            .ToList();
    }
}
