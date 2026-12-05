namespace OpenDirectory.Domain.Exceptions;

/// <summary>Base type for expected, business-level failures. <see cref="Code"/> is a stable machine-readable value.</summary>
public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class NotFoundException(string code, string message) : AppException(code, message);

public sealed class ConflictException(string code, string message) : AppException(code, message);

public sealed class UnauthorizedAppException(string code, string message) : AppException(code, message);

public sealed class ForbiddenException(string code, string message) : AppException(code, message);

public sealed class BusinessRuleException(string code, string message) : AppException(code, message);

public sealed class ConcurrencyConflictException(string message = "The record was modified by someone else. Reload and try again.")
    : AppException(ErrorCodes.ConcurrencyConflict, message);
