using FinancialPlatform.Application.Features.Account.Commands.CreatePortfolio;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.UnitTests.TestSupport;

namespace FinancialPlatform.UnitTests.Application.Features.Account;

public class CreatePortfolioCommandHandlerTests
{
    private readonly FakePortfolioRepository _portfolioRepo = new();
    private readonly FakeAuditLogRepository _auditRepo = new();
    private readonly CreatePortfolioCommandHandler _handler;

    public CreatePortfolioCommandHandlerTests()
    {
        _handler = new CreatePortfolioCommandHandler(_portfolioRepo, _auditRepo);
    }

    [Fact]
    public async Task Handle_ValidCommand_CreatesPortfolioAndLogsAudit()
    {
        var userId = Guid.NewGuid();
        var result = await _handler.Handle(new CreatePortfolioCommand(userId, "Main Growth", "usd", "Core portfolio"));

        Assert.Equal("Main Growth", result.Name);
        Assert.Equal("USD", result.BaseCurrency);
        Assert.Equal("ACTIVE", result.Status);
        Assert.Single(_portfolioRepo.Items);
        Assert.Single(_auditRepo.Items);
    }

    [Fact]
    public async Task Handle_DuplicateNameForSameUser_ThrowsConflictException()
    {
        var userId = Guid.NewGuid();
        await _handler.Handle(new CreatePortfolioCommand(userId, "Main Growth"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _handler.Handle(new CreatePortfolioCommand(userId, "main growth")));
    }

    [Fact]
    public async Task Handle_InvalidCurrency_ThrowsDomainException()
    {
        var userId = Guid.NewGuid();
        await Assert.ThrowsAsync<DomainException>(() =>
            _handler.Handle(new CreatePortfolioCommand(userId, "Main Growth", "US")));
    }
}
