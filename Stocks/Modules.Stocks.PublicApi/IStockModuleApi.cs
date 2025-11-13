using Shared.Contracts;
using Modules.Stocks.PublicApi.Contracts;

namespace Modules.Stocks.PublicApi;

/// <summary>
/// Public API contract for Stocks module using ServiceResponse for microservices communication
/// </summary>
public interface IStockModuleApi
{
    /// <summary>
    /// Checks stock availability for products
    /// </summary>
    /// <param name="request">Stock check request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Service response indicating success or failure</returns>
    Task<ServiceResponse<Success>> CheckStockAsync(
        CheckStockRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Decreases stock for products
    /// </summary>
    /// <param name="request">Stock decrease request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Service response indicating success or failure</returns>
    Task<ServiceResponse<Success>> DecreaseStockAsync(
        DecreaseStockRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Legacy interface using Result<T> for backward compatibility during migration
/// </summary>
public interface ILegacyStockModuleApi
{
    /// <summary>
    /// Legacy method using Result<T> - will be deprecated
    /// </summary>
    Task<Modules.Common.Domain.Results.Result<Modules.Common.Domain.Results.Success>> CheckStockAsync(
        CheckStockRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Legacy method using Result<T> - will be deprecated
    /// </summary>
    Task<Modules.Common.Domain.Results.Result<Modules.Common.Domain.Results.Success>> DecreaseStockAsync(
        DecreaseStockRequest request,
        CancellationToken cancellationToken);
}
