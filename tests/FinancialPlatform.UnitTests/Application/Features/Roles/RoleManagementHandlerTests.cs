using FinancialPlatform.Application.Features.Roles.Commands.AssignRole;
using FinancialPlatform.Application.Features.Roles.Commands.CreateRole;
using FinancialPlatform.Application.Features.Roles.Commands.RevokeRole;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.UnitTests.TestSupport;

namespace FinancialPlatform.UnitTests.Application.Features.Roles;

public class RoleManagementHandlerTests
{
    [Fact]
    public async Task CreateRole_WhenDuplicate_ThrowsConflictException()
    {
        var roleRepo = new FakeRoleRepository();
        roleRepo.Seed(Role.Create("Auditor"));
        var handler = new CreateRoleCommandHandler(roleRepo);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new CreateRoleCommand("auditor")));
    }

    [Fact]
    public async Task AssignRole_IsIdempotent_AndRecordsAuditOnFirstAssignment()
    {
        var userRepo = new FakeUserRepository();
        var roleRepo = new FakeRoleRepository();
        var auditRepo = new FakeAuditLogRepository();
        var adminId = Guid.NewGuid();
        var user = User.Create("u1", "u1@example.com", "hash");
        var role = Role.Create("Administrator");
        userRepo.Seed(user);
        roleRepo.Seed(role);

        var handler = new AssignRoleCommandHandler(userRepo, roleRepo, auditRepo);

        var first = await handler.Handle(new AssignRoleCommand(adminId, user.Id, "Administrator"));
        var second = await handler.Handle(new AssignRoleCommand(adminId, user.Id, "Administrator"));

        Assert.Equal("Administrator", first.RoleName);
        Assert.Equal(first.AssignedAt, second.AssignedAt);
        var logs = await auditRepo.GetRecentAsync();
        Assert.Single(logs, l => l.Action == "USER_ROLE_ASSIGNED");
    }

    [Fact]
    public async Task RevokeRole_LastRole_ThrowsDomainException()
    {
        var userRepo = new FakeUserRepository();
        var roleRepo = new FakeRoleRepository();
        var auditRepo = new FakeAuditLogRepository();
        var user = User.Create("u1", "u1@example.com", "hash");
        var role = Role.Create("Investor");
        userRepo.Seed(user);
        roleRepo.Seed(role);
        roleRepo.SeedUserRole(UserRole.Create(user.Id, role.Id));

        var handler = new RevokeRoleCommandHandler(userRepo, roleRepo, auditRepo);

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new RevokeRoleCommand(Guid.NewGuid(), user.Id, "Investor")));
    }
}
