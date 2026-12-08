namespace SportHub.Application.Common.Interfaces;

/// <summary>
/// Abstraction for a database transaction scope controlled by the Application pipeline.
/// </summary>
public interface IAppTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);

    Task RollbackAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Persistence boundary exposed to Application handlers without leaking EF Core specifics.
/// </summary>
public interface IApplicationDbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<IAppTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
