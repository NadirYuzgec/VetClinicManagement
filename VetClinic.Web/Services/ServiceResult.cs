namespace VetClinic.Web.Services;

public class ServiceResult
{
    public bool Success { get; protected set; }
    public bool IsForbidden { get; protected set; }
    public string? ErrorMessage { get; protected set; }

    public static ServiceResult Ok() => new() { Success = true };
    public static ServiceResult Fail(string errorMessage) => new() { Success = false, ErrorMessage = errorMessage };
    public static ServiceResult Forbidden(string errorMessage = "Bu kaynak üzerinde işlem yapma yetkiniz yok.")
        => new() { Success = false, IsForbidden = true, ErrorMessage = errorMessage };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private set; }

    public static ServiceResult<T> Ok(T data) => new() { Success = true, Data = data };
    public new static ServiceResult<T> Fail(string errorMessage) => new() { Success = false, ErrorMessage = errorMessage };
    public new static ServiceResult<T> Forbidden(string errorMessage = "Bu kaynak üzerinde işlem yapma yetkiniz yok.")
        => new() { Success = false, IsForbidden = true, ErrorMessage = errorMessage };
}