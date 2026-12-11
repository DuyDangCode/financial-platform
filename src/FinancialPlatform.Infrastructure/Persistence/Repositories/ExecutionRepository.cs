using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinancialPlatform.Infrastructure.Persistence.Repositories;

public class ExecutionRepository : IExecutionRepository
{
    private readonly AppDbContext _dbContext;

    public ExecutionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Execution?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => _dbContext.Executions
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.OrderId == orderId, cancellationToken);

    public async Task<IReadOnlyList<Execution>> GetByOrderIdsAsync(
        IEnumerable<Guid> orderIds,
        CancellationToken cancellationToken = default)
    {
        var idList = orderIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return Array.Empty<Execution>();
        }

        return await _dbContext.Executions
            .AsNoTracking()
            .Where(e => idList.Contains(e.OrderId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Execution execution, CancellationToken cancellationToken = default)
    {
        await _dbContext.Executions.AddAsync(execution, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
