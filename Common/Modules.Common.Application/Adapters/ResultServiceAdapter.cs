using Modules.Common.Domain.Results;
using Shared.Contracts;

namespace Modules.Common.Application.Adapters;

/// <summary>
/// Адаптер для конвертации между внутренним Result<T> и внешним ServiceResponse<T>
/// Используется для миграции на микросервисную архитектуру
/// </summary>
public static class ResultServiceAdapter
{
    /// <summary>
    /// Конвертирует внутренний Result<T> во внешний ServiceResponse<T>
    /// </summary>
    /// <typeparam name="T">Тип значения</typeparam>
    /// <param name="result">Внутренний результат</param>
    /// <param name="correlationId">Идентификатор корреляции для трассировки</param>
    /// <returns>Внешний сервисный ответ</returns>
    public static ServiceResponse<T> ToServiceResponse<T>(this Result<T> result, string? correlationId = null)
    {
        if (result.IsSuccess)
        {
            return new ServiceResponse<T>(result.Value, true, null, correlationId);
        }

        var serviceErrors = result.Errors.Select(error => error.ToServiceError()).ToArray();
        return new ServiceResponse<T>(default, false, serviceErrors, correlationId);
    }

    /// <summary>
    /// Конвертирует внутренний Result<Success> во внешний ServiceResponse<Success>
    /// </summary>
    /// <param name="result">Внутренний результат</param>
    /// <param name="correlationId">Идентификатор корреляции для трассировки</param>
    /// <returns>Внешний сервисный ответ</returns>
    public static ServiceResponse<Success> ToServiceResponse(this Result<Success> result, string? correlationId = null)
    {
        if (result.IsSuccess)
        {
            return new ServiceResponse<Success>(result.Value, true, null, correlationId);
        }

        var serviceErrors = result.Errors.Select(error => error.ToServiceError()).ToArray();
        return new ServiceResponse<Success>(default, false, serviceErrors, correlationId);
    }

    /// <summary>
    /// Конвертирует внешний ServiceResponse<T> во внутренний Result<T>
    /// </summary>
    /// <typeparam name="T">Тип значения</typeparam>
    /// <param name="response">Внешний сервисный ответ</param>
    /// <returns>Внутренний результат</returns>
    public static Result<T> ToResult<T>(this ServiceResponse<T> response)
    {
        if (response.Success && response.Data is not null)
        {
            return response.Data;
        }

        if (!response.Success && response.Errors is not null)
        {
            var errors = response.Errors.Select(error => error.ToDomainError()).ToArray();
            return errors;
        }

        // Если Success=true но Data=null - это ошибка
        return Error.Unexpected("DATA_NULL", "Response indicates success but contains no data");
    }

    /// <summary>
    /// Конвертирует внешний ServiceResponse<Success> во внутренний Result<Success>
    /// </summary>
    /// <param name="response">Внешний сервисный ответ</param>
    /// <returns>Внутренний результат</returns>
    public static Result<Success> ToResult(this ServiceResponse<Success> response)
    {
        if (response.Success)
        {
            return Result.Success;
        }

        if (response.Errors is not null)
        {
            var errors = response.Errors.Select(error => error.ToDomainError()).ToArray();
            return errors;
        }

        return Error.Unexpected("INVALID_RESPONSE", "Invalid service response format");
    }
}

/// <summary>
/// Расширения для конвертации между Error и ServiceError
/// </summary>
public static class ErrorAdapterExtensions
{
    /// <summary>
    /// Конвертирует внутренний Error во внешний ServiceError
    /// </summary>
    /// <param name="error">Внутренняя ошибка</param>
    /// <returns>Внешняя ошибка сервиса</returns>
    public static ServiceError ToServiceError(this Error error)
    {
        return new ServiceError(
            error.Code,
            error.Description,
            ConvertErrorType(error.Type),
            null // Details можно добавить в будущем
        );
    }

    /// <summary>
    /// Конвертирует внешний ServiceError во внутренний Error
    /// </summary>
    /// <param name="serviceError">Внешняя ошибка сервиса</param>
    /// <returns>Внутренняя ошибка</returns>
    public static Error ToDomainError(this ServiceError serviceError)
    {
        return serviceError.Type switch
        {
            ErrorType.Validation => Error.Validation(serviceError.Code, serviceError.Message),
            ErrorType.NotFound => Error.NotFound(serviceError.Code, serviceError.Message),
            ErrorType.Conflict => Error.Conflict(serviceError.Code, serviceError.Message),
            ErrorType.Unauthorized => Error.Unauthorized(serviceError.Code, serviceError.Message),
            ErrorType.Forbidden => Error.Forbidden(serviceError.Code, serviceError.Message),
            ErrorType.Failure => Error.Failure(serviceError.Code, serviceError.Message),
            ErrorType.Unexpected => Error.Unexpected(serviceError.Code, serviceError.Message),
            _ => Error.Custom((int)serviceError.Type, serviceError.Code, serviceError.Message)
        };
    }

    /// <summary>
    /// Конвертирует ErrorType во внутренний ErrorType
    /// </summary>
    /// <param name="errorType">Внутренний тип ошибки</param>
    /// <returns>Внешний тип ошибки</returns>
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
            Modules.Common.Domain.Results.ErrorType.Custom => ErrorType.Failure, // Custom конвертируем в Failure
            _ => ErrorType.Unexpected
        };
    }
}