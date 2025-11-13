// ============================================================================
// РЕЗУЛЬТАТ ДЛЯ МИКРОСЕРВИСА
// Скопируйте этот файл в новый микросервис
// Это базовый строительный блок для обработки ошибок
// ============================================================================

namespace YourMicroservice.Domain.Results;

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
// ИНСТРУКЦИИ ПО ИСПОЛЬЗОВАНИЮ:
// 
// 1. Скопируйте этот файл в Domain/Results/ вашего микросервиса
// 2. Замените "YourMicroservice" на название вашего сервиса
// 3. Используйте в хэндлерах:
// 
//    public async Task<Result<Product>> GetProductAsync(Guid id)
//    {
//        var product = await _repository.GetByIdAsync(id);
//        return product ?? Error.NotFound("PRODUCT_NOT_FOUND", $"Product {id} not found");
//    }
// 
// 4. В API контроллерах:
// 
//    [HttpGet("{id}")]
//    public async Task<IActionResult> GetProduct(Guid id)
//    {
//        var result = await _handler.GetProductAsync(id);
//        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Errors);
//    }
// ============================================================================