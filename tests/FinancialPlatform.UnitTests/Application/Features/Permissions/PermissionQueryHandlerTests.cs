using FinancialPlatform.Application.Features.Permissions.Queries.GetCurrentUserPermissions;
using FinancialPlatform.Application.Features.Permissions.Queries.GetPermissionMatrix;
using FinancialPlatform.Domain.Constants;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.UnitTests.TestSupport;

namespace FinancialPlatform.UnitTests.Application.Features.Permissions;

public class PermissionQueryHandlerTests
{
    [Fact]
    public async Task GetCurrentUserPermissions_ReturnsMappedPermissionsForInvestor()
    {
        var roleRepo = new FakeRoleRepository();
        var userId = Guid.NewGuid();
        var investor = Role.Create(RoleNames.Investor);
        roleRepo.Seed(investor);
        roleRepo.SeedUserRole(UserRole.Create(userId, investor.Id));

        var handler = new GetCurrentUserPermissionsQueryHandler(roleRepo);
        var result = await handler.Handle(new GetCurrentUserPermissionsQuery(userId));

        Assert.Equal(new[] { RoleNames.Investor }, result.Roles);
        Assert.Contains("portfolios:read", result.Permissions);
        Assert.DoesNotContain("users:manage", result.Permissions);
    }

    [Fact]
    public async Task GetPermissionMatrix_ReturnsInvestorAndAdministratorGroups()
    {
        var handler = new GetPermissionMatrixQueryHandler();
        var matrix = await handler.Handle(new GetPermissionMatrixQuery());

        Assert.Contains(matrix, g => g.RoleName == RoleNames.Investor);
        Assert.Contains(matrix, g => g.RoleName == RoleNames.Administrator && g.Permissions.Contains("users:manage"));
    }
}
