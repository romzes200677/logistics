namespace Shared.Contracts.Messages;

/// <summary>
/// Команда для проверки наличия товаров на складе
/// Используется для межсервисного взаимодействия
/// </summary>
public record CheckStockCommand(
    Guid Id,
    List<ProductItem> Items,
    string CorrelationId,
    DateTime Timestamp = default
)
{
    public DateTime Timestamp { get; init; } = Timestamp == default ? DateTime.UtcNow : Timestamp;
}

/// <summary>
/// Ответ на команду проверки склада
/// </summary>
public record CheckStockResponse(
    Guid CommandId,
    bool Success,
    StockData? Data = null,
    ErrorDto[]? Errors = null,
    string CorrelationId = "",
    DateTime ProcessedAt = default
)
{
    public DateTime ProcessedAt { get; init; } = ProcessedAt == default ? DateTime.UtcNow : ProcessedAt;
}

/// <summary>
/// Данные о товаре для проверки
/// </summary>
public record ProductItem(
    string ProductName,
    int Quantity
);

/// <summary>
/// Данные о наличии товаров на складе
/// </summary>
public record StockData(
    List<ProductStock> AvailableStocks,
    bool AllItemsAvailable
);

/// <summary>
/// Информация о наличии конкретного товара
/// </summary>
public record ProductStock(
    string ProductName,
    int AvailableQuantity,
    int RequestedQuantity,
    bool IsAvailable
);

/// <summary>
/// Стандартизированная ошибка для межсервисного взаимодействия
/// </summary>
public record ErrorDto(
    string Code,
    string Message,
    ErrorType Type,
    string? Details = null
);

/// <summary>
/// Типы ошибок для межсервисного взаимодействия
/// </summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Failure,
    Unexpected
}

/// <summary>
/// Команда для уменьшения количества товаров на складе
/// </summary>
public record DecreaseStockCommand(
    Guid Id,
    List<ProductItem> Items,
    string CorrelationId,
    DateTime Timestamp = default
)
{
    public DateTime Timestamp { get; init; } = Timestamp == default ? DateTime.UtcNow : Timestamp;
}

/// <summary>
/// Ответ на команду уменьшения склада
/// </summary>
public record DecreaseStockResponse(
    Guid CommandId,
    bool Success,
    StockData? UpdatedStock = null,
    ErrorDto[]? Errors = null,
    string CorrelationId = "",
    DateTime ProcessedAt = default
)
{
    public DateTime ProcessedAt { get; init; } = ProcessedAt == default ? DateTime.UtcNow : ProcessedAt;
}