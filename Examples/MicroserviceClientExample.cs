using System.Net.Http.Json;
using System.Text.Json;
using Shared.Contracts;

namespace Examples;

/// <summary>
/// Пример клиента для взаимодействия с микросервисом
/// Демонстрирует использование ServiceResponse<T> вместо Result<T>
/// </summary>
public class StockServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

    public StockServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    /// <summary>
    /// Проверяет наличие товаров на складе через HTTP API
    /// </summary>
    public async Task<ServiceResponse<Success>> CheckStockAsync(CheckStockRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/api/stock/check", request, _jsonOptions, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var serviceResponse = await response.Content.ReadFromJsonAsync<ServiceResponse<Success>>(_jsonOptions, cancellationToken);
                return serviceResponse ?? new ServiceResponse<Success>(null, false, new[] 
                { 
                    new ServiceError("DESERIALIZATION_ERROR", "Failed to deserialize response", ErrorType.Unexpected) 
                });
            }
            else
            {
                // Обработка HTTP ошибок
                var errorType = response.StatusCode switch
                {
                    System.Net.HttpStatusCode.BadRequest => ErrorType.Validation,
                    System.Net.HttpStatusCode.NotFound => ErrorType.NotFound,
                    System.Net.HttpStatusCode.Conflict => ErrorType.Conflict,
                    System.Net.HttpStatusCode.Unauthorized => ErrorType.Unauthorized,
                    System.Net.HttpStatusCode.Forbidden => ErrorType.Forbidden,
                    _ => ErrorType.Unexpected
                };

                return new ServiceResponse<Success>(null, false, new[]
                {
                    new ServiceError(
                        $"HTTP_{(int)response.StatusCode}",
                        $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}",
                        errorType
                    )
                });
            }
        }
        catch (Exception ex)
        {
            return new ServiceResponse<Success>(null, false, new[]
            {
                new ServiceError(
                    "NETWORK_ERROR",
                    $"Network error: {ex.Message}",
                    ErrorType.Unexpected,
                    ex.StackTrace
                )
            });
        }
    }
}

/// <summary>
/// Пример адаптера для использования существующего хэндлера с Result<T>
/// в микросервисной архитектуре с ServiceResponse<T>
/// </summary>
public class StockServiceAdapter
{
    private readonly ICheckStockHandler _handler;

    public StockServiceAdapter(ICheckStockHandler handler)
    {
        _handler = handler;
    }

    /// <summary>
    /// Адаптирует внутренний Result<T> к внешнему ServiceResponse<T>
    /// </summary>
    public async Task<ServiceResponse<Success>> CheckStockAsync(CheckStockRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            // Используем существующий хэндлер с Result<T>
            var result = await _handler.HandleAsync(request, cancellationToken);
            
            // Конвертируем Result<T> в ServiceResponse<T>
            if (result.IsSuccess)
            {
                return new ServiceResponse<Success>(result.Value, true);
            }
            else
            {
                var serviceErrors = result.Errors.Select(error => new ServiceError(
                    error.Code,
                    error.Description,
                    ConvertErrorType(error.Type)
                )).ToArray();

                return new ServiceResponse<Success>(null, false, serviceErrors);
            }
        }
        catch (Exception ex)
        {
            return new ServiceResponse<Success>(null, false, new[]
            {
                new ServiceError(
                    "ADAPTER_ERROR",
                    $"Adapter error: {ex.Message}",
                    ErrorType.Unexpected,
                    ex.StackTrace
                )
            });
        }
    }

    private static ErrorType ConvertErrorType(Modules.Common.Domain.Results.ErrorType errorType)
    {
        return errorType switch
        {
            Modules.Common.Domain.Results.ErrorType.Validation => ErrorType.Validation,
            Modules.Common.Domain.Results.ErrorType.NotFound => ErrorType.NotFound,
            Modules.Common.Domain.Results.ErrorType.Conflict => ErrorType.Conflict,
            Modules.Common.Domain.Results.ErrorType.Unauthorized => ErrorType.Unauthorized,
            Modules.Common.Domain.Results.ErrorType.Forbidden => ErrorType.Forbidden,
            Modules.Common.Domain.Results.ErrorType.Failure => ErrorType.Failure,
            Modules.Common.Domain.Results.ErrorType.Unexpected => ErrorType.Unexpected,
            Modules.Common.Domain.Results.ErrorType.Custom => ErrorType.Failure,
            _ => ErrorType.Unexpected
        };
    }
}

/// <summary>
/// Пример использования в контроллере API
/// </summary>
public class StockController
{
    private readonly StockServiceClient _client;
    private readonly StockServiceAdapter _adapter;

    public StockController(StockServiceClient client, StockServiceAdapter adapter)
    {
        _client = client;
        _adapter = adapter;
    }

    /// <summary>
    /// Пример endpoint'а который может работать как с микросервисом, так и с локальным хэндлером
    /// </summary>
    public async Task<ServiceResponse<Success>> CheckStockEndpoint(CheckStockRequest request, bool useRemoteService = false, CancellationToken cancellationToken = default)
    {
        if (useRemoteService)
        {
            // Вызов удаленного микросервиса
            return await _client.CheckStockAsync(request, cancellationToken);
        }
        else
        {
            // Вызов локального хэндлера через адаптер
            return await _adapter.CheckStockAsync(request, cancellationToken);
        }
    }
}