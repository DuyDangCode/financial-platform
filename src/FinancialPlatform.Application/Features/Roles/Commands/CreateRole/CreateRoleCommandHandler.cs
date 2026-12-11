using FinancialPlatform.Application.Features.Roles.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Roles.Commands.CreateRole;

public sealed class CreateRoleCommandHandler
{
    private readonly IRoleRepository _roleRepository;

    public CreateRoleCommandHandler(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<RoleResponse> Handle(
        CreateRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
            throw new DomainException("Role name is required.");

        var existing = await _roleRepository.GetByNameAsync(command.Name, cancellationToken);
        if (existing is not null)
            throw new ConflictException($"Role '{command.Name.Trim()}' already exists.");

        var role = Role.Create(command.Name);
        await _roleRepository.AddAsync(role, cancellationToken);

        return new RoleResponse(role.Id, role.Name, role.CreatedAt);
    }
}
