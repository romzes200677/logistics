// ============================================================================
// БАЗОВЫЕ БЛОКИ ДЛЯ МИКРОСЕРВИСА
// Скопируйте этот файл в Domain/ вашего микросервиса
// Содержит основные паттерны: Result, Handlers, Events, Audit
// ============================================================================

using System.Reflection;

namespace YourMicroservice.Domain;

// ============================================================================
// 1. RESULT PATTERN (Обработка ошибок)
// ============================================================================

/// <summary>
/// Represents the success result of an operation
/// </summary>
public readonly record struct Success;

/// <summary>
/// Utility class for creating results
/// </summary>
public static class Result
{
    /// <summary>
    /// Represents a successful operation result
    /// </summary>
    public static Success Success => default;
}

/// <summary>
/// Represents the result of an operation with success/failure states
/// </summary>
/// <typeparam name="TValue">The type of the value on success</typeparam>
public readonly record struct Result<TValue> : IResult<TValue>
{
    private readonly TValue? _value = default;

    private Result(TValue value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }
        _value = value;
    }

    private Result(Error error)
    {
        Errors = [error];
    }

    private Result(List<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
        {
            throw new ArgumentException("Cannot create Result<TValue> from empty errors collection", nameof(errors));
        }
        Errors = errors;
    }

    /// <summary>
    /// Gets whether the result is successful
    /// </summary>
    public bool IsSuccess => Errors is null or [];

    /// <summary>
    /// Gets whether the result is an error
    /// </summary>
    public bool IsError => Errors.Count > 0;

    /// <summary>
    /// Gets the collection of errors
    /// </summary>
    public List<Error> Errors { get; } = [];

    /// <summary>
    /// Gets the value on success
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when accessing value on error result</exception>
    public TValue? Value
    {
        get
        {
            if (IsError)
            {
                throw new InvalidOperationException("Cannot access Value when Errors is not empty. Check IsSuccess first.");
            }
            return _value;
        }
    }

    /// <summary>
    /// Gets the first error
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when accessing errors on success result</exception>
    public Error FirstError
    {
        get
        {
            if (!IsError)
            {
                throw new InvalidOperationException("Cannot access FirstError when result is successful. Check IsError first.");
            }
            return Errors[0];
        }
    }

    // Implicit conversions for convenience
    public static implicit operator Result<TValue>(TValue value) => new(value);
    public static implicit operator Result<TValue>(Error error) => new(error);
    public static implicit operator Result<TValue>(List<Error> errors) => new(errors);
    public static implicit operator Result<TValue>(Error[] errors) => new([.. errors]);
}

/// <summary>
/// Base interface for results
/// </summary>
public interface IResult
{
    List<Error>? Errors { get; }
    bool IsSuccess { get; }
    bool IsError { get; }
}

/// <summary>
/// Interface for results with values
/// </summary>
/// <typeparam name="TValue">The type of the value</typeparam>
public interface IResult<out TValue> : IResult
{
    TValue? Value { get; }
}

/// <summary>
/// Represents an error with code, description and type
/// </summary>
public readonly record struct Error
{
    private Error(string code, string description, ErrorType type)
    {
        Code = code;
        Description = description;
        Type = type;
    }

    private Error(string code, string description, int numericType)
    {
        Code = code;
        Description = description;
        NumericType = numericType;
        Type = ErrorType.Custom;
    }

    /// <summary>
    /// Unique error code
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Human-readable error description
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Type of the error
    /// </summary>
    public ErrorType Type { get; }

    /// <summary>
    /// Numeric representation of error type
    /// </summary>
    public int NumericType { get; }

    // Factory methods for different error types
    public static Error Failure(string code, string description) => new(code, description, ErrorType.Failure);
    public static Error Unexpected(string code, string description) => new(code, description, ErrorType.Unexpected);
    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);
    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);
    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);
    public static Error Unauthorized(string code, string description) => new(code, description, ErrorType.Unauthorized);
    public static Error Forbidden(string code, string description) => new(code, description, ErrorType.Forbidden);
    public static Error Custom(int type, string code, string description) => new(code, description, type);

    public bool Equals(Error other)
    {
        return Type == other.Type &&
               NumericType == other.NumericType &&
               Code == other.Code &&
               Description == other.Description;
    }

    public override int GetHashCode() => HashCode.Combine(Code, Description, Type, NumericType);
}

/// <summary>
/// Enumeration of error types
/// </summary>
public enum ErrorType
{
    Failure = 0,
    Unexpected = 1,
    Validation = 2,
    Conflict = 3,
    NotFound = 4,
    Unauthorized = 5,
    Forbidden = 6,
    Custom = 7
}

// ============================================================================
// 2. HANDLERS PATTERN (CQRS/Command handlers)
// ============================================================================

/// <summary>
/// Marker interface for all handlers in the application
/// </summary>
public interface IHandler;

// ============================================================================
// 3. EVENTS PATTERN (Domain Events)
// ============================================================================

/// <summary>
/// Marker interface for all events in the application
/// </summary>
public interface IEvent;

/// <summary>
/// Interface for handling domain events
/// </summary>
/// <typeparam name="TEvent">The type of event to handle</typeparam>
public interface IEventHandler<in TEvent> where TEvent : IEvent
{
    /// <summary>
    /// Handles the specified event
    /// </summary>
    /// <param name="event">The event to handle</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
}

/// <summary>
/// Interface for publishing events
/// </summary>
public interface IEventPublisher
{
    /// <summary>
    /// Publishes an event to all registered handlers
    /// </summary>
    /// <typeparam name="TEvent">The type of event</typeparam>
    /// <param name="event">The event to publish</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken) where TEvent : IEvent;
}

// ============================================================================
// 4. AUDIT PATTERN (Аудит сущностей)
// ============================================================================

/// <summary>
/// Interface for auditable entities
/// </summary>
public interface IAuditableEntity
{
    /// <summary>
    /// Date and time when the entity was created in UTC
    /// </summary>
    DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Date and time when the entity was last updated in UTC
    /// </summary>
    DateTime? UpdatedAtUtc { get; set; }
}

// ============================================================================
// 5. SIMPLE EVENT PUBLISHER (Упрощенная реализация)
// ============================================================================

/// <summary>
/// Simple implementation of event publisher for microservices
/// </summary>
public class SimpleEventPublisher(IServiceProvider serviceProvider, ILogger<SimpleEventPublisher> logger)
    : IEventPublisher
{
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken) where TEvent : IEvent
    {
        var eventType = @event.GetType();
        logger.LogDebug("Publishing event {EventType}", eventType.Name);

        try
        {
            var handlers = serviceProvider.GetServices<IEventHandler<TEvent>>().ToArray();

            if (handlers.Length == 0)
            {
                logger.LogDebug("No handlers registered for event {EventType}", eventType.Name);
                return;
            }

            logger.LogDebug("Found {HandlerCount} handlers for event {EventType}", handlers.Length, eventType.Name);

            // Execute all handlers in parallel
            var tasks = handlers.Select(handler => ExecuteHandlerAsync(handler, @event, cancellationToken));
            await Task.WhenAll(tasks);

            logger.LogDebug("Successfully published event {EventType}", eventType.Name);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error publishing event {EventType}", eventType.Name);
            throw;
        }
    }

    private async Task ExecuteHandlerAsync<TEvent>(
        IEventHandler<TEvent> handler,
        TEvent @event,
        CancellationToken cancellationToken) where TEvent : IEvent
    {
        try
        {
            await handler.HandleAsync(@event, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling event {EventType} with handler {HandlerType}",
                @event.GetType().Name, handler.GetType().Name);
            throw;
        }
    }
}

// ============================================================================
// 6. SIMPLE HANDLER REGISTRATION (Упрощенная регистрация)
// ============================================================================

/// <summary>
/// Simple extension for registering handlers
/// </summary>
public static class HandlerRegistrationExtensions
{
    /// <summary>
    /// Registers all handlers from the calling assembly
    /// </summary>
    public static IServiceCollection RegisterHandlers(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Register command handlers (IHandler implementations)
        var handlerTypes = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                && t.IsAssignableTo(typeof(IHandler))
                && !t.IsAssignableTo(typeof(IEventHandler<>)))
            .ToList();

        foreach (var implementationType in handlerTypes)
        {
            var interfaceType = implementationType.GetInterfaces()
                .FirstOrDefault(i => i != typeof(IHandler) && i.IsAssignableTo(typeof(IHandler)));

            if (interfaceType is not null)
            {
                services.AddScoped(interfaceType, implementationType);
            }
        }

        // Register event handlers (IEventHandler<T> implementations)
        var eventHandlerTypes = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                && t.GetInterfaces().Any(i => 
                    i.IsGenericType && 
                    i.GetGenericTypeDefinition() == typeof(IEventHandler<>)))
            .ToList();

        foreach (var implementationType in eventHandlerTypes)
        {
            var handlerInterfaces = implementationType.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEventHandler<>));

            foreach (var interfaceType in handlerInterfaces)
            {
                services.AddScoped(interfaceType, implementationType);
            }
        }

        return services;
    }
}

// ============================================================================
// ИНСТРУКЦИИ ПО ИСПОЛЬЗОВАНИЮ:
// 
// 1. Скопируйте этот файл в Domain/ вашего микросервиса
// 2. Замените "YourMicroservice" на название вашего сервиса
// 3. В Program.cs добавьте:
//    builder.Services.RegisterHandlers();
//    builder.Services.AddScoped<IEventPublisher, SimpleEventPublisher>();
// 
// 4. Используйте в хэндлерах:
//    public async Task<Result<Product>> GetProductAsync(Guid id)
//    {
//        var product = await _repository.GetByIdAsync(id);
//        return product ?? Error.NotFound("PRODUCT_NOT_FOUND", $"Product {id} not found");
//    }
// 
// 5. Используйте события:
//    public record ProductCreatedEvent(Guid ProductId, string Name) : IEvent;
//    
//    public class ProductCreatedEventHandler : IEventHandler<ProductCreatedEvent>
//    {
//        public async Task HandleAsync(ProductCreatedEvent @event, CancellationToken cancellationToken)
//        {
//            // Обработка события
//        }
//    }
// ============================================================================