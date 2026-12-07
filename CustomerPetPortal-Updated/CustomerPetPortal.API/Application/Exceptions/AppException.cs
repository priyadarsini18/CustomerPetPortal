namespace CustomerPetPortal.API.Application.Exceptions;

public abstract class AppException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public class NotFoundException(string message) : AppException(message, StatusCodes.Status404NotFound);

public class ValidationException(string message) : AppException(message, StatusCodes.Status400BadRequest);

public class ConflictException(string message) : AppException(message, StatusCodes.Status409Conflict);

public class BusinessRuleException(string message) : AppException(message, StatusCodes.Status400BadRequest);
