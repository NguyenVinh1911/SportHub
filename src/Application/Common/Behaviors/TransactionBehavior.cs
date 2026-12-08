using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Domain.Common;

namespace SportHub.Application.Common.Behaviors;

/// <summary>
/// Wraps state-changing commands in an explicit database transaction.
/// </summary>
public sealed class TransactionBehavior<TRequest, TResponse>(
    IApplicationDbContext dbContext)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ITransactionalRequest)
        {
            return await next();
        }

        await using IAppTransaction transaction = await dbContext.BeginTransactionAsync(cancellationToken);
        try
        {
            TResponse response = await next();

            if (response is Result { IsFailure: true })
            {
                await transaction.RollbackAsync(cancellationToken);
                return response;
            }

            await transaction.CommitAsync(cancellationToken);
            return response;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
