namespace EduLedger.Application.Exceptions;

public sealed class CacheUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
