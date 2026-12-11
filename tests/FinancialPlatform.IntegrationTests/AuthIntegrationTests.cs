using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Authentication.DTOs;
using FinancialPlatform.IntegrationTests.Fixtures;

namespace FinancialPlatform.IntegrationTests;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class AuthIntegrationTests
{
    private readonly PostgresApiFixture _fixture;

    public AuthIntegrationTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AuthFlow_RegisterLoginRefreshRotationAndLogout_WorksAgainstPostgres()
    {
        using var client = _fixture.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..12];
        var email = $"auth-{suffix}@example.com";
        var userName = $"auth_{suffix}";
        const string password = "Password@123";

        // 1. Register
        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName,
            email,
            password,
            displayName = "Auth Tester",
        });
        Assert.Equal(HttpStatusCode.OK, registerRes.StatusCode);

        var registerEnvelope = await registerRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        Assert.NotNull(registerEnvelope);
        Assert.True(registerEnvelope.Success);
        Assert.NotNull(registerEnvelope.Data);
        Assert.False(string.IsNullOrWhiteSpace(registerEnvelope.Data.Token));
        Assert.False(string.IsNullOrWhiteSpace(registerEnvelope.Data.RefreshToken));

        // 2. Unauthorized access to protected endpoint
        var unauthRes = await client.GetAsync("/api/account/list");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        // 3. Login
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var loginEnvelope = await loginRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        Assert.NotNull(loginEnvelope?.Data?.RefreshToken);

        var firstRefreshToken = loginEnvelope.Data.RefreshToken!;

        // 4. Refresh (rotates token)
        var refreshRes = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = firstRefreshToken,
        });
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);
        var refreshEnvelope = await refreshRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        Assert.NotNull(refreshEnvelope?.Data);
        Assert.NotEqual(firstRefreshToken, refreshEnvelope.Data.RefreshToken);

        // 5. Reusing rotated refresh token must fail with 400
        var reuseRes = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = firstRefreshToken,
        });
        Assert.Equal(HttpStatusCode.BadRequest, reuseRes.StatusCode);

        // 6. Authorized access with new access token succeeds
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", refreshEnvelope.Data.Token);
        var authListRes = await client.GetAsync("/api/account/list");
        Assert.Equal(HttpStatusCode.OK, authListRes.StatusCode);

        // 7. Logout revokes the latest refresh token
        var logoutRes = await client.PostAsJsonAsync("/api/auth/logout", new
        {
            refreshToken = refreshEnvelope.Data.RefreshToken,
        });
        Assert.Equal(HttpStatusCode.OK, logoutRes.StatusCode);

        var afterLogoutRefresh = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = refreshEnvelope.Data.RefreshToken,
        });
        Assert.Equal(HttpStatusCode.BadRequest, afterLogoutRefresh.StatusCode);
    }
}
