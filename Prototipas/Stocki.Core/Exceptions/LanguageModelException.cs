namespace Stocki.Core.Exceptions;

public sealed class LanguageModelException(string message, Exception? innerException = null)
    : Exception(message, innerException);
