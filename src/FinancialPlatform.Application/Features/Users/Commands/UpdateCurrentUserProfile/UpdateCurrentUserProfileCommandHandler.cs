using FinancialPlatform.Application.Features.Users.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Users.Commands.UpdateCurrentUserProfile;

public sealed class UpdateCurrentUserProfileCommandHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;

    public UpdateCurrentUserProfileCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
    }

    public async Task<UserProfileResponse> Handle(
        UpdateCurrentUserProfileCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.FirstName is not null && command.FirstName.Length > 128)
            throw new DomainException("First name must not exceed 128 characters.");

        if (command.LastName is not null && command.LastName.Length > 128)
            throw new DomainException("Last name must not exceed 128 characters.");

        if (command.DisplayName is not null && command.DisplayName.Length > 256)
            throw new DomainException("Display name must not exceed 256 characters.");

        if (command.PhoneNumber is not null && command.PhoneNumber.Length > 32)
            throw new DomainException("Phone number must not exceed 32 characters.");

        var user = await _userRepository.GetByIdAsync(command.UserId, cancellationToken)
            ?? throw new DomainException("User not found.");

        user.UpdateProfile(
            command.FirstName?.Trim(),
            command.LastName?.Trim(),
            command.DisplayName?.Trim(),
            command.PhoneNumber?.Trim());

        await _userRepository.UpdateAsync(user, cancellationToken);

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
