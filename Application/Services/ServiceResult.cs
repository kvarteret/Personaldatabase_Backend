namespace KvarteretBackend.Application.Services
{
    public enum ServiceResultType
    {
        Ok,
        NotFound,
        Conflict,
        BadRequest,
        Forbidden
    }

    public readonly record struct ServiceResult(ServiceResultType Result, string? Error = null)
    {
        public bool IsSuccess => Result == ServiceResultType.Ok;

        public static ServiceResult Ok() => new(ServiceResultType.Ok);
        public static ServiceResult NotFound(string error) => new(ServiceResultType.NotFound, error);
        public static ServiceResult Conflict(string error) => new(ServiceResultType.Conflict, error);
        public static ServiceResult BadRequest(string? error = null) => new(ServiceResultType.BadRequest, error);
        public static ServiceResult Forbidden(string? error = null) => new(ServiceResultType.Forbidden, error);
    }

    public readonly record struct ServiceResult<T>(ServiceResultType Result, T? Value = default, string? Error = null)
    {
        public bool IsSuccess => Result == ServiceResultType.Ok;

        public static ServiceResult<T> Ok(T value) => new(ServiceResultType.Ok, value);
        public static ServiceResult<T> NotFound(string error) => new(ServiceResultType.NotFound, default, error);
        public static ServiceResult<T> Conflict(string error) => new(ServiceResultType.Conflict, default, error);
        public static ServiceResult<T> BadRequest(string? error = null) => new(ServiceResultType.BadRequest, default, error);
        public static ServiceResult<T> Forbidden(string? error = null) => new(ServiceResultType.Forbidden, default, error);
    }
}
