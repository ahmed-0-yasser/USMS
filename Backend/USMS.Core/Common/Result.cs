namespace USMS.Core.Common
{
    /// <summary>
    /// Describes why a service operation failed. The API layer maps each kind to an HTTP status code.
    /// </summary>
    public enum ErrorKind
    {
        /// <summary>The operation succeeded.</summary>
        None,
        /// <summary>The credentials are wrong. Maps to 401.</summary>
        Unauthorized,
        /// <summary>The requested record does not exist (or is hidden from the caller). Maps to 404.</summary>
        NotFound,
        /// <summary>The input or a business rule is violated. Maps to 400.</summary>
        Validation,
        /// <summary>The operation conflicts with the current state (duplicate, full, wrong status). Maps to 409.</summary>
        Conflict,
        /// <summary>The caller is not allowed to perform the operation. Maps to 403.</summary>
        Forbidden
    }

    /// <summary>
    /// The outcome of a service operation that returns a value.
    /// </summary>
    /// <typeparam name="T">The type of the returned value.</typeparam>
    public class Result<T>
    {
        /// <summary>The returned value when the operation succeeded.</summary>
        public T? Value { get; private set; }

        /// <summary>The failure category, or <see cref="ErrorKind.None"/> on success.</summary>
        public ErrorKind Error { get; private set; }

        /// <summary>A user-friendly failure message.</summary>
        public string? Message { get; private set; }

        /// <summary>True when the operation succeeded.</summary>
        public bool IsSuccess => Error == ErrorKind.None;

        /// <summary>Creates a successful result.</summary>
        public static Result<T> Ok(T value) => new Result<T> { Value = value };

        /// <summary>Creates a failed result.</summary>
        public static Result<T> Fail(ErrorKind error, string message) =>
            new Result<T> { Error = error, Message = message };
    }

    /// <summary>
    /// The outcome of a service operation that returns no value.
    /// </summary>
    public class Result
    {
        /// <summary>The failure category, or <see cref="ErrorKind.None"/> on success.</summary>
        public ErrorKind Error { get; private set; }

        /// <summary>A user-friendly failure message.</summary>
        public string? Message { get; private set; }

        /// <summary>True when the operation succeeded.</summary>
        public bool IsSuccess => Error == ErrorKind.None;

        /// <summary>Creates a successful result.</summary>
        public static Result Ok() => new Result();

        /// <summary>Creates a failed result.</summary>
        public static Result Fail(ErrorKind error, string message) =>
            new Result { Error = error, Message = message };
    }
}
