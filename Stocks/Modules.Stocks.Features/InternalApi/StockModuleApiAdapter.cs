using Modules.Common.Application.Adapters;
using Modules.Common.Domain.Results;
using Modules.Stocks.PublicApi;
using Modules.Stocks.PublicApi.Contracts;
using Shared.Contracts;

namespace Modules.Stocks.Features.InternalApi;

/// <summary>
/// Legacy interface that still uses Result<T>
/// This represents the current internal API that will be gradually migrated
/// </summary>
public interface ILegacyStockModuleApi
{
    Task<Result<Success>> CheckStockAsync(CheckStockRequest request, CancellationToken cancellationToken);
    Task<Result<Success>> DecreaseStockAsync(DecreaseStockRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Adapter implementation that converts between internal Result<T> and external ServiceResponse<T>
/// This provides a bridge between the current monolith architecture and future microservices
/// </summary>
public class StockModuleApiAdapter : IStockModuleApi
{
    private readonly ILegacyStockModuleApi _legacyApi;

    public StockModuleApiAdapter(ILegacyStockModuleApi legacyApi)
    {
        _legacyApi = legacyApi;
    }

    /// <summary>
    /// Adapts legacy Result<Success> to ServiceResponse<Success>
    /// </summary>
    public async Task<ServiceResponse<Success>> CheckStockAsync(
        CheckStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _legacyApi.CheckStockAsync(request, cancellationToken);
        return result.ToServiceResponse();
    }

    /// <summary>
    /// Adapts legacy Result<Success> to ServiceResponse<Success>
    /// </summary>
    public async Task<ServiceResponse<Success>> DecreaseStockAsync(
        DecreaseStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _legacyApi.DecreaseStockAsync(request, cancellationToken);
        return result.ToServiceResponse();
    }
}