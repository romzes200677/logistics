using Microsoft.AspNetCore.Mvc;
using Modules.Common.Domain.Results;
using Shared.Contracts.Messages;
using System.Diagnostics;

namespace Examples;

/// <summary>
/// Пример API контроллера, использующего Message Pattern
/// Result остается внутри сервиса, Messages - для внешнего API
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class StockController : ControllerBase
{
    private readonly ICheckStockHandler _checkStockHandler;
    private readonly IDecreaseStockHandler _decreaseStockHandler;
    private readonly ILogger<StockController> _logger;

    public StockController(
        ICheckStockHandler checkStockHandler,
        IDecreaseStockHandler decreaseStockHandler,
        ILogger<StockController> logger)
    {
        _checkStockHandler = checkStockHandler;
        _decreaseStockHandler = decreaseStockHandler;
        _logger = logger;
    }

    /// <summary>
    /// Проверяет наличие товаров на складе
    /// Принимает CheckStockCommand, возвращает CheckStockResponse
    /// </summary>
    [HttpPost("check")]
    public async Task<CheckStockResponse> CheckStock([FromBody] CheckStockCommand command)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Processing CheckStockCommand {CommandId} for {ItemCount} items", 
                command.Id, command.Items.Count);

            // Конвертируем Command во внутренний Request
            var request = command.ToRequest();

            // Используем существующий хэндлер с Result<T>
            var result = await _checkStockHandler.HandleAsync(request, HttpContext.RequestAborted);

            // Конвертируем Result<T> в Response
            var response = result.ToResponse(command.Id, command.CorrelationId);

            _logger.LogInformation("Completed CheckStockCommand {CommandId} in {ElapsedMs}ms with Success: {Success}", 
                command.Id, stopwatch.ElapsedMilliseconds, response.Success);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing CheckStockCommand {CommandId}", command.Id);
            
            return new CheckStockResponse(
                CommandId: command.Id,
                Success: false,
                Errors: new[]
                {
                    new ErrorDto(
                        "INTERNAL_ERROR",
                        "An internal error occurred while processing the request",
                        ErrorType.Unexpected,
                        ex.Message
                    )
                },
                CorrelationId: command.CorrelationId
            );
        }
    }

    /// <summary>
    /// Уменьшает количество товаров на складе
    /// Принимает DecreaseStockCommand, возвращает DecreaseStockResponse
    /// </summary>
    [HttpPost("decrease")]
    public async Task<DecreaseStockResponse> DecreaseStock([FromBody] DecreaseStockCommand command)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Processing DecreaseStockCommand {CommandId} for {ItemCount} items", 
                command.Id, command.Items.Count);

            // Конвертируем Command во внутренний Request
            var request = command.ToRequest();

            // Используем существующий хэндлер с Result<T>
            var result = await _decreaseStockHandler.HandleAsync(request, HttpContext.RequestAborted);

            // Конвертируем Result<T> в Response
            var response = result.ToResponse(command.Id, command.CorrelationId);

            _logger.LogInformation("Completed DecreaseStockCommand {CommandId} in {ElapsedMs}ms with Success: {Success}", 
                command.Id, stopwatch.ElapsedMilliseconds, response.Success);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing DecreaseStockCommand {CommandId}", command.Id);
            
            return new DecreaseStockResponse(
                CommandId: command.Id,
                Success: false,
                Errors: new[]
                {
                    new ErrorDto(
                        "INTERNAL_ERROR",
                        "An internal error occurred while processing the request",
                        ErrorType.Unexpected,
                        ex.Message
                    )
                },
                CorrelationId: command.CorrelationId
            );
        }
    }
}

/// <summary>
/// Пример клиента для взаимодействия с микросервисом через Message Pattern
/// </summary>
public class StockServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<StockServiceClient> _logger;

    public StockServiceClient(HttpClient httpClient, ILogger<StockServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Проверяет наличие товаров через HTTP API
    /// </summary>
    public async Task<CheckStockResponse> CheckStockAsync(List<ProductItem> items, CancellationToken cancellationToken = default)
    {
        var command = new CheckStockCommand(
            Id: Guid.NewGuid(),
            Items: items,
            CorrelationId: Guid.NewGuid().ToString()
        );

        _logger.LogInformation("Sending CheckStockCommand {CommandId} to stock service", command.Id);

        var response = await _httpClient.PostAsJsonAsync("/api/stock/check", command, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Stock service returned {StatusCode} for command {CommandId}", 
                response.StatusCode, command.Id);
                
            return new CheckStockResponse(
                CommandId: command.Id,
                Success: false,
                Errors: new[]
                {
                    new ErrorDto(
                        "HTTP_ERROR",
                        $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}",
                        ErrorType.Unexpected
                    )
                },
                CorrelationId: command.CorrelationId
            );
        }

        var result = await response.Content.ReadFromJsonAsync<CheckStockResponse>(cancellationToken: cancellationToken);
        
        _logger.LogInformation("Received CheckStockResponse for command {CommandId} with Success: {Success}", 
            command.Id, result?.Success ?? false);

        return result ?? new CheckStockResponse(
            CommandId: command.Id,
            Success: false,
            Errors: new[]
            {
                new ErrorDto(
                    "DESERIALIZATION_ERROR",
                    "Failed to deserialize response from stock service",
                    ErrorType.Unexpected
                )
            },
            CorrelationId: command.CorrelationId
        );
    }

    /// <summary>
    /// Уменьшает количество товаров через HTTP API
    /// </summary>
    public async Task<DecreaseStockResponse> DecreaseStockAsync(List<ProductItem> items, CancellationToken cancellationToken = default)
    {
        var command = new DecreaseStockCommand(
            Id: Guid.NewGuid(),
            Items: items,
            CorrelationId: Guid.NewGuid().ToString()
        );

        _logger.LogInformation("Sending DecreaseStockCommand {CommandId} to stock service", command.Id);

        var response = await _httpClient.PostAsJsonAsync("/api/stock/decrease", command, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Stock service returned {StatusCode} for command {CommandId}", 
                response.StatusCode, command.Id);
                
            return new DecreaseStockResponse(
                CommandId: command.Id,
                Success: false,
                Errors: new[]
                {
                    new ErrorDto(
                        "HTTP_ERROR",
                        $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}",
                        ErrorType.Unexpected
                    )
                },
                CorrelationId: command.CorrelationId
            );
        }

        var result = await response.Content.ReadFromJsonAsync<DecreaseStockResponse>(cancellationToken: cancellationToken);
        
        _logger.LogInformation("Received DecreaseStockResponse for command {CommandId} with Success: {Success}", 
            command.Id, result?.Success ?? false);

        return result ?? new DecreaseStockResponse(
            CommandId: command.Id,
            Success: false,
            Errors: new[]
            {
                new ErrorDto(
                    "DESERIALIZATION_ERROR",
                    "Failed to deserialize response from stock service",
                    ErrorType.Unexpected
                )
            },
            CorrelationId: command.CorrelationId
        );
    }
}

/// <summary>
/// Пример использования в бизнес-логике
/// </summary>
public class ShipmentService
{
    private readonly StockServiceClient _stockClient;
    private readonly ILogger<ShipmentService> _logger;

    public ShipmentService(StockServiceClient stockClient, ILogger<ShipmentService> logger)
    {
        _stockClient = stockClient;
        _logger = logger;
    }

    /// <summary>
    /// Создает отгрузку после проверки наличия товаров
    /// </summary>
    public async Task<Result<ShipmentDto>> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default)
    {
        // Проверяем наличие через микросервис
        var stockResponse = await _stockClient.CheckStockAsync(request.Items, cancellationToken);
        
        if (!stockResponse.Success)
        {
            _logger.LogWarning("Stock check failed for shipment: {@Errors}", stockResponse.Errors);
            
            // Конвертируем внешние ошибки во внутренний Result
            var errors = stockResponse.Errors?.Select(e => e.ToError()).ToArray() ?? 
                new[] { Error.Unexpected("STOCK_CHECK_FAILED", "Stock check failed with unknown error") };
            
            return errors;
        }

        // Создаем отгрузку
        var shipment = new ShipmentDto
        {
            Id = Guid.NewGuid(),
            Items = request.Items,
            Status = "Created",
            CreatedAt = DateTime.UtcNow
        };

        _logger.LogInformation("Created shipment {ShipmentId} after successful stock check", shipment.Id);
        
        return shipment;
    }
}

// Вспомогательные классы для примера
public interface ICheckStockHandler
{
    Task<Result<Success>> HandleAsync(CheckStockRequest request, CancellationToken cancellationToken);
}

public interface IDecreaseStockHandler
{
    Task<Result<Success>> HandleAsync(DecreaseStockRequest request, CancellationToken cancellationToken);
}

public record CheckStockRequest(List<ProductStock> Products);
public record DecreaseStockRequest(List<ProductStock> Products);
public record ProductStock(string ProductName, int Quantity);
public record CreateShipmentRequest(List<ProductItem> Items);
public record ShipmentDto(Guid Id, List<ProductItem> Items, string Status, DateTime CreatedAt);