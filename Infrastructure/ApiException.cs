namespace ECommerceTrainingApi.Infrastructure;

public sealed class ApiException : Exception
{
    public int StatusCode { get; }
    public string Title { get; }

    public ApiException(int statusCode, string title, string detail)
        : base(detail)
    {
        StatusCode = statusCode;
        Title = title;
    }

    public static ApiException NotFound(string detail) =>
        new(StatusCodes.Status404NotFound, "Resource not found", detail);

    public static ApiException Conflict(string detail) =>
        new(StatusCodes.Status409Conflict, "Conflict", detail);

    public static ApiException BadRequest(string detail) =>
        new(StatusCodes.Status400BadRequest, "Invalid request", detail);
}
