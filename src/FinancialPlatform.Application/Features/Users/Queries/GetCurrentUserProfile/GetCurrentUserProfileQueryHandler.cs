using FinancialPlatform.Application.Features.Users.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Users.Queries.GetCurrentUserProfile;

public sealed class GetCurrentUserProfileQueryHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;

    public GetCurrentUserProfileQueryHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
    }

    public async Task<UserProfileResponse> Handle(
        GetCurrentUserProfileQuery query,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(query.UserId, cancellationToken)
            ?? throw new DomainException("User not found.");

        var roles = await _roleRepository.GetRolesForUserAsync(user.Id, cancellationToken);

        return new UserProfileResponse(
            user.Id,
            user.UserName,
            user.Email,
            user.FirstName,
            user.LastName,
            user.DisplayName,
            user.PhoneNumber,
            user.IsActive,
            roles.Select(r => r.Name).ToList(),
            user.CreatedAt);
    }
}
