namespace BudgetApp.Common.Exceptions;

/// <summary>
/// Represents an application exception with an HTTP status code.
/// </summary>
public class AppException : Exception
{
    /// <summary>
    /// Gets the HTTP status code associated with the exception.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AppException"/> class.
    /// </summary>
    /// <param name="message">The exception message.</param>
    /// <param name="statusCode">The HTTP status code.</param>
    public AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}
