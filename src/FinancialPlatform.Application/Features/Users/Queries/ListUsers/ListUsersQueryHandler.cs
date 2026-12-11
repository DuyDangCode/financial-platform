using FinancialPlatform.Application.Features.Users.DTOs;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Users.Queries.ListUsers;

public sealed class ListUsersQueryHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;

    public ListUsersQueryHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
    }

    public async Task<IReadOnlyList<UserProfileResponse>> Handle(
        ListUsersQuery query,
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.ListAsync(query.IsActive, query.Search, cancellationToken);
        var rolesByUser = await _roleRepository.GetRoleNamesByUserIdsAsync(
            users.Select(u => u.Id),
            cancellationToken);

        return users
            .Select(u => new UserProfileResponse(
                u.Id,
                u.UserName,
                u.Email,
                u.FirstName,
                u.LastName,
                u.DisplayName,
                u.PhoneNumber,
                u.IsActive,
                rolesByUser.TryGetValue(u.Id, out var roles) ? roles : Array.Empty<string>(),
                u.CreatedAt))
            .ToList();
    }
}
