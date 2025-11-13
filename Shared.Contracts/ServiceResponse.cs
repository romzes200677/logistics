namespace Shared.Contracts;

/// <summary>
/// Represents a standardized service response for microservices communication
/// </summary>
/// <typeparam name="T">The type of the data returned on success</typeparam>
public record ServiceResponse<T>(
    T? Data,
    bool Success,
    ServiceError[]? Errors = null,
    string? CorrelationId = null
);

/// <summary>
/// Represents a standardized error for microservices communication
/// </summary>
public record ServiceError(
    string Code,
    string Message,
    ErrorType Type,
    string? Details = null
);

/// <summary>
/// Enumeration of error types for microservices communication
/// </summary>
public enum ErrorType
{
    /// <summary>
    /// Validation error (400 Bad Request)
    /// </summary>
    Validation,
    
    /// <summary>
    /// Resource not found (404 Not Found)
    /// </summary>
    NotFound,
    
    /// <summary>
    /// Conflict error (409 Conflict)
    /// </summary>
    Conflict,
    
    /// <summary>
    /// Unauthorized error (401 Unauthorized)
    /// </summary>
    Unauthorized,
    
    /// <summary>
    /// Forbidden error (403 Forbidden)
    /// </summary>
    Forbidden,
    
    /// <summary>
    /// General failure (400 Bad Request)
    /// </summary>
    Failure,
    
    /// <summary>
    /// Unexpected error (500 Internal Server Error)
    /// </summary>
    Unexpected
}

/// <summary>
/// Represents a successful operation without specific data
/// </summary>
public record Success;