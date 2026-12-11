using FinancialPlatform.Application.Features.Users.Commands.UpdateCurrentUserProfile;
using FinancialPlatform.Application.Features.Users.Commands.UpdateUserStatus;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.UnitTests.TestSupport;

namespace FinancialPlatform.UnitTests.Application.Features.Users;

public class UserManagementHandlerTests
{
    [Fact]
    public async Task UpdateCurrentUserProfile_WithValidInput_UpdatesUserAndReturnsRoles()
    {
        var userRepo = new FakeUserRepository();
        var roleRepo = new FakeRoleRepository();
        var user = User.Create("duy", "duy@example.com", "hash");
        var role = Role.Create("Investor");
        userRepo.Seed(user);
        roleRepo.Seed(role);
        roleRepo.SeedUserRole(UserRole.Create(user.Id, role.Id));

        var handler = new UpdateCurrentUserProfileCommandHandler(userRepo, roleRepo);

        var result = await handler.Handle(new UpdateCurrentUserProfileCommand(
            user.Id,
            "Thanh",
            "Duy",
            "Thanh Duy",
            "+84901234567"));

        Assert.Equal("Thanh", result.FirstName);
        Assert.Equal("Duy", result.LastName);
        Assert.Equal("Thanh Duy", result.DisplayName);
        Assert.Equal("+84901234567", result.PhoneNumber);
        Assert.Equal(new[] { "Investor" }, result.Roles);
    }

    [Fact]
    public async Task UpdateUserStatus_DisableUser_RevokesTokensAndWritesAuditLog()
    {
        var userRepo = new FakeUserRepository();
        var roleRepo = new FakeRoleRepository();
        var refreshRepo = new FakeRefreshTokenRepository();
        var auditRepo = new FakeAuditLogRepository();

        var admin = User.Create("admin", "admin@example.com", "hash");
        var target = User.Create("investor", "investor@example.com", "hash");
        var token = RefreshToken.Create(target.Id, "rt-1", DateTime.UtcNow.AddDays(7));
        userRepo.Seed(admin);
        userRepo.Seed(target);
        refreshRepo.Seed(token);

        var handler = new UpdateUserStatusCommandHandler(userRepo, roleRepo, refreshRepo, auditRepo);

        var result = await handler.Handle(new UpdateUserStatusCommand(admin.Id, target.Id, false));

        Assert.False(result.IsActive);
        Assert.False(token.IsActive);
        var logs = await auditRepo.GetRecentAsync();
        Assert.Single(logs, l => l.Action == "USER_STATUS_CHANGED" && l.ActorUserId == admin.Id);
    }

    [Fact]
    public async Task UpdateUserStatus_AdminDisablesSelf_ThrowsDomainException()
    {
        var handler = new UpdateUserStatusCommandHandler(
            new FakeUserRepository(),
            new FakeRoleRepository(),
            new FakeRefreshTokenRepository(),
            new FakeAuditLogRepository());

        var adminId = Guid.NewGuid();
        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new UpdateUserStatusCommand(adminId, adminId, false)));
    }
}
