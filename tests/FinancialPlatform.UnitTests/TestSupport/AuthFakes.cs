namespace FinancialPlatform.UnitTests.TestSupport;

using FinancialPlatform.Application.Abstractions.Identity;
using FinancialPlatform.Application.Features.Authentication.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

public sealed class StubPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed::{password}";

    public bool Verify(string password, string hash) => hash == Hash(password);
}

public sealed class FakeAuthSessionIssuer : IAuthSessionIssuer
{
    public const string AccessToken = "test-access-token";
    public const string RefreshTokenValue = "test-refresh-token";
    public static readonly DateTime ExpiresAtUtc = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public List<User> IssuedFor { get; } = new();

    public Task<LoginResponse> IssueAsync(User user, CancellationToken cancellationToken = default)
    {
        IssuedFor.Add(user);

        return Task.FromResult(new LoginResponse(
            AccessToken,
            ExpiresAtUtc,
            user.Id,
            user.UserName,
            user.Email,
            user.DisplayName ?? string.Empty,
            RefreshTokenValue));
    }
}

public sealed class FakeUserRepository : IUserRepository
{
    private readonly Dictionary<Guid, User> _usersById = new();

    public void Seed(User user) => _usersById[user.Id] = user;

    public IReadOnlyCollection<User> Users => _usersById.Values;

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => Task.FromResult(_usersById.Values.FirstOrDefault(u => u.Email == email.ToLowerInvariant()));

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_usersById.GetValueOrDefault(id));

    public Task<IReadOnlyList<User>> ListAsync(
        bool? isActive = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<User> query = _usersById.Values;
        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.UserName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (u.DisplayName is not null && u.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        IReadOnlyList<User> result = query.OrderByDescending(u => u.CreatedAt).ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        _usersById.Add(user.Id, user);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _usersById[user.Id] = user;
        return Task.CompletedTask;
    }
}

public sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    private readonly List<RefreshToken> _tokens = new();

    public void Seed(RefreshToken token) => _tokens.Add(token);

    public Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
        => Task.FromResult(_tokens.FirstOrDefault(t => t.Token == token));

    public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        _tokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        foreach (var token in _tokens.Where(t => t.UserId == userId))
        {
            token.Revoke();
        }

        return Task.CompletedTask;
    }
}

public sealed class FakePasswordResetTokenRepository : IPasswordResetTokenRepository
{
    private readonly List<PasswordResetToken> _tokens = new();

    public IReadOnlyCollection<PasswordResetToken> Tokens => _tokens;

    public Task<PasswordResetToken?> GetActiveByCodeAsync(string code, CancellationToken cancellationToken = default)
        => Task.FromResult(_tokens.FirstOrDefault(t => t.Code == code && t.IsActive));

    public Task AddAsync(PasswordResetToken passwordResetToken, CancellationToken cancellationToken = default)
    {
        _tokens.Add(passwordResetToken);
        return Task.CompletedTask;
    }

    public Task InvalidateAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        foreach (var token in _tokens.Where(t => t.UserId == userId))
        {
            token.MarkUsed();
        }

        return Task.CompletedTask;
    }
}

public sealed class FakeRoleRepository : IRoleRepository
{
    private readonly Dictionary<Guid, Role> _roles = new();
    private readonly List<UserRole> _userRoles = new();

    public void Seed(Role role) => _roles[role.Id] = role;

    public void SeedUserRole(UserRole userRole) => _userRoles.Add(userRole);

    public Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Role> list = _roles.Values.OrderBy(r => r.Name).ToList();
        return Task.FromResult(list);
    }

    public Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim();
        return Task.FromResult(_roles.Values.FirstOrDefault(r => string.Equals(r.Name, normalized, StringComparison.OrdinalIgnoreCase)));
    }

    public Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_roles.GetValueOrDefault(id));

    public Task AddAsync(Role role, CancellationToken cancellationToken = default)
    {
        _roles[role.Id] = role;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Role>> GetRolesForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Role> list = _userRoles
            .Where(ur => ur.UserId == userId)
            .Select(ur => _roles.GetValueOrDefault(ur.RoleId))
            .Where(r => r is not null)
            .Cast<Role>()
            .OrderBy(r => r.Name)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> GetRoleNamesByUserIdsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToHashSet();
        IReadOnlyDictionary<Guid, IReadOnlyList<string>> result = _userRoles
            .Where(ur => ids.Contains(ur.UserId))
            .GroupBy(ur => ur.UserId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g
                    .Select(ur => _roles.GetValueOrDefault(ur.RoleId)?.Name)
                    .Where(n => n is not null)
                    .Cast<string>()
                    .OrderBy(n => n)
                    .ToList());
        return Task.FromResult(result);
    }

    public Task<UserRole?> GetUserRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
        => Task.FromResult(_userRoles.FirstOrDefault(ur => ur.UserId == userId && ur.RoleId == roleId));

    public Task AssignRoleAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        _userRoles.Add(userRole);
        return Task.CompletedTask;
    }

    public Task RevokeRoleAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        _userRoles.Remove(userRole);
        return Task.CompletedTask;
    }
}

public sealed class FakeWebHostEnvironment : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "FinancialPlatform.Api";

    public string EnvironmentName { get; set; } = Environments.Production;

    public string ContentRootPath { get; set; } = "/";

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

    public string WebRootPath { get; set; } = "/";

    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
