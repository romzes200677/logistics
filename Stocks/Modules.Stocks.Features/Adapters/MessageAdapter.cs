using Modules.Common.Domain.Results;
using Shared.Contracts.Messages;
using Modules.Stocks.PublicApi.Contracts;

namespace Modules.Stocks.Features.Adapters;

/// <summary>
/// Адаптер для конвертации между внутренними Result<T> и внешними Messages
/// Расположен на границе сервиса для межсервисного взаимодействия
/// </summary>
public static class MessageAdapter
{
    /// <summary>
    /// Конвертирует CheckStockCommand во внутренний CheckStockRequest
    /// </summary>
    public static CheckStockRequest ToRequest(this CheckStockCommand command)
    {
        return new CheckStockRequest(
            command.Items.Select(item => new ProductStock(item.ProductName, item.Quantity)).ToList()
        );
    }

    /// <summary>
    /// Конвертирует Result<Success> в CheckStockResponse
    /// </summary>
    public static CheckStockResponse ToResponse(this Result<Success> result, Guid commandId, string correlationId)
    {
        if (result.IsSuccess)
        {
            return new CheckStockResponse(
                CommandId: commandId,
                Success: true,
                CorrelationId: correlationId
            );
        }

        var errors = result.Errors.Select(ToErrorDto).ToArray();
        return new CheckStockResponse(
            CommandId: commandId,
            Success: false,
            Errors: errors,
            CorrelationId: correlationId
        );
    }

    /// <summary>
    /// Конвертирует DecreaseStockCommand во внутренний DecreaseStockRequest
    /// </summary>
    public static DecreaseStockRequest ToRequest(this DecreaseStockCommand command)
    {
        return new DecreaseStockRequest(
            command.Items.Select(item => new ProductStock(item.ProductName, item.Quantity)).ToList()
        );
    }

    /// <summary>
    /// Конвертирует Result<Success> в DecreaseStockResponse
    /// </summary>
    public static DecreaseStockResponse ToResponse(this Result<Success> result, Guid commandId, string correlationId)
    {
        if (result.IsSuccess)
        {
            return new DecreaseStockResponse(
                CommandId: commandId,
                Success: true,
                CorrelationId: correlationId
            );
        }

        var errors = result.Errors.Select(ToErrorDto).ToArray();
        return new DecreaseStockResponse(
            CommandId: commandId,
            Success: false,
            Errors: errors,
            CorrelationId: correlationId
        );
    }

    /// <summary>
    /// Конвертирует внутренний Error во внешний ErrorDto
    /// </summary>
    public static ErrorDto ToErrorDto(this Error error)
    {
        return new ErrorDto(
            Code: error.Code,
            Message: error.Description,
            Type: ConvertErrorType(error.Type),
            Details: null // Можно добавить детали в будущем
        );
    }

    /// <summary>
    /// Конвертирует ErrorType из внутреннего формата во внешний
    /// </summary>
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

    /// <summary>
    /// Конвертирует внешний ErrorDto во внутренний Error
    /// </summary>
    public static Error ToError(this ErrorDto errorDto)
    {
        return errorDto.Type switch
        {
            ErrorType.Validation => Error.Validation(errorDto.Code, errorDto.Message),
            ErrorType.NotFound => Error.NotFound(errorDto.Code, errorDto.Message),
            ErrorType.Conflict => Error.Conflict(errorDto.Code, errorDto.Message),
            ErrorType.Unauthorized => Error.Unauthorized(errorDto.Code, errorDto.Message),
            ErrorType.Forbidden => Error.Forbidden(errorDto.Code, errorDto.Message),
            ErrorType.Failure => Error.Failure(errorDto.Code, errorDto.Message),
            ErrorType.Unexpected => Error.Unexpected(errorDto.Code, errorDto.Message),
            _ => Error.Custom((int)errorDto.Type, errorDto.Code, errorDto.Message)
        };
    }

    /// <summary>
    /// Конвертирует CheckStockResponse в Result<Success>
    /// </summary>
    public static Result<Success> ToResult(this CheckStockResponse response)
    {
        if (response.Success)
        {
            return Result.Success;
        }

        if (response.Errors != null && response.Errors.Length > 0)
        {
            var errors = response.Errors.Select(ToError).ToArray();
            return errors;
        }

        return Error.Unexpected("INVALID_RESPONSE", "Response indicates failure but contains no errors");
    }

    /// <summary>
    /// Конвертирует DecreaseStockResponse в Result<Success>
    /// </summary>
    public static Result<Success> ToResult(this DecreaseStockResponse response)
    {
        if (response.Success)
        {
            return Result.Success;
        }

        if (response.Errors != null && response.Errors.Length > 0)
        {
            var errors = response.Errors.Select(ToError).ToArray();
            return errors;
        }

        return Error.Unexpected("INVALID_RESPONSE", "Response indicates failure but contains no errors");
    }
}