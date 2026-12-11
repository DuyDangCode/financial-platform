using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Authentication.DTOs;
using FinancialPlatform.Application.Features.Permissions.DTOs;
using FinancialPlatform.Application.Features.Roles.DTOs;
using FinancialPlatform.Application.Features.Users.DTOs;
using FinancialPlatform.IntegrationTests.Fixtures;

namespace FinancialPlatform.IntegrationTests;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class RbacAndUserIntegrationTests
{
    private readonly PostgresApiFixture _fixture;

    public RbacAndUserIntegrationTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task RbacAndUserManagement_EnforcesRolesAndActiveStatusAgainstPostgres()
    {
        using var adminClient = _fixture.CreateClient();
        using var investorClient = _fixture.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..10];

        // 1. Seeded Admin logs in and can access admin endpoints
        var adminLoginRes = await adminClient.PostAsJsonAsync("/api/auth/login", new
        {
            email = "admin@financialplatform.com",
            password = "Admin@123",
        });
        Assert.Equal(HttpStatusCode.OK, adminLoginRes.StatusCode);
        var adminAuth = (await adminLoginRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.Token);

        var matrixRes = await adminClient.GetAsync("/api/permission/matrix");
        Assert.Equal(HttpStatusCode.OK, matrixRes.StatusCode);

        // 2. New user registers -> gets Investor role, 403 on admin endpoints
        var investorEmail = $"rbac-{suffix}@example.com";
        var regRes = await investorClient.PostAsJsonAsync("/api/auth/register", new
        {
            userName = $"rbac_{suffix}",
            email = investorEmail,
            password = "Password@123",
        });
        Assert.Equal(HttpStatusCode.OK, regRes.StatusCode);
        var investorAuth = (await regRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
        investorClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", investorAuth.Token);

        var meRes = await investorClient.GetAsync("/api/user/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var me = (await meRes.Content.ReadFromJsonAsync<ApiResponse<UserProfileResponse>>())!.Data!;
        Assert.Contains("Investor", me.Roles);

        var permsRes = await investorClient.GetAsync("/api/permission/me");
        Assert.Equal(HttpStatusCode.OK, permsRes.StatusCode);
        var perms = (await permsRes.Content.ReadFromJsonAsync<ApiResponse<UserPermissionsResponse>>())!.Data!;
        Assert.Contains("portfolios:read", perms.Permissions);
        Assert.DoesNotContain("users:manage", perms.Permissions);

        var forbiddenList = await investorClient.GetAsync("/api/user/list");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenList.StatusCode);

        // 3. Admin creates role, assigns & revokes it for investor
        var roleName = $"Auditor-{suffix}";
        var createRoleRes = await adminClient.PostAsJsonAsync("/api/role/create", new { name = roleName });
        Assert.Equal(HttpStatusCode.OK, createRoleRes.StatusCode);

        var assignRes = await adminClient.PostAsJsonAsync("/api/role/assign", new
        {
            userId = investorAuth.UserId,
            roleName,
        });
        Assert.Equal(HttpStatusCode.OK, assignRes.StatusCode);

        var revokeRes = await adminClient.PostAsJsonAsync("/api/role/revoke", new
        {
            userId = investorAuth.UserId,
            roleName,
        });
        Assert.Equal(HttpStatusCode.OK, revokeRes.StatusCode);

        // 4. Admin disables investor -> previously issued JWT immediately fails with 401 (BR-002)
        var disableRes = await adminClient.PostAsJsonAsync($"/api/user/{investorAuth.UserId}/status", new
        {
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, disableRes.StatusCode);

        var meAfterDisable = await investorClient.GetAsync("/api/user/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterDisable.StatusCode);
    }
}
