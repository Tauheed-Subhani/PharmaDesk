namespace PharmaDesk.Services;

// What a service method returns when it can fail with a message for the user
public class ServiceResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }

    // Which form field the error belongs to (for example "ImageFile"), or empty for the whole form
    public string Field { get; private set; } = string.Empty;

    public static ServiceResult Ok() => new ServiceResult { Success = true };

    public static ServiceResult Fail(string error, string field = "") =>
        new ServiceResult { Success = false, Error = error, Field = field };
}
