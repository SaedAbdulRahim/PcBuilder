namespace PcBuilder.Business.Common;

/// <summary>
/// Represents the outcome of a business operation without a return payload.
/// User-facing error and validation messages are stored in Turkish for direct UI presentation.
/// </summary>
public class ServiceResult
{
    protected ServiceResult(bool isSuccess, string? errorMessage, IEnumerable<string>? validationErrors = null)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
        ValidationErrors = validationErrors is null
            ? Array.Empty<string>()
            : validationErrors.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray();
    }

    public bool IsSuccess { get; }

    public string? ErrorMessage { get; }

    public IReadOnlyList<string> ValidationErrors { get; }

    public static ServiceResult Ok() => new(true, null);

    public static ServiceResult Fail(string errorMessage, IEnumerable<string>? validationErrors = null)
    {
        var message = string.IsNullOrWhiteSpace(errorMessage)
            ? "İşlem sırasında beklenmeyen bir hata oluştu."
            : errorMessage.Trim();

        return new ServiceResult(false, message, validationErrors);
    }

    public static ServiceResult ValidationFail(IEnumerable<string> validationErrors, string? summaryMessage = null)
    {
        var errors = (validationErrors ?? Array.Empty<string>())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim())
            .ToArray();

        var message = !string.IsNullOrWhiteSpace(summaryMessage)
            ? summaryMessage.Trim()
            : errors.FirstOrDefault() ?? "Doğrulama hatası oluştu.";

        return new ServiceResult(false, message, errors);
    }
}

/// <summary>
/// Represents the outcome of a business operation returning a typed payload <typeparamref name="T"/>.
/// </summary>
public class ServiceResult<T> : ServiceResult
{
    private ServiceResult(bool isSuccess, T? data, string? errorMessage, IEnumerable<string>? validationErrors = null)
        : base(isSuccess, errorMessage, validationErrors)
    {
        Data = data;
    }

    public T? Data { get; }

    public static ServiceResult<T> Ok(T data) => new(true, data, null);

    public new static ServiceResult<T> Fail(string errorMessage, IEnumerable<string>? validationErrors = null)
    {
        var message = string.IsNullOrWhiteSpace(errorMessage)
            ? "İşlem sırasında beklenmeyen bir hata oluştu."
            : errorMessage.Trim();

        return new ServiceResult<T>(false, default, message, validationErrors);
    }

    public new static ServiceResult<T> ValidationFail(IEnumerable<string> validationErrors, string? summaryMessage = null)
    {
        var errors = (validationErrors ?? Array.Empty<string>())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim())
            .ToArray();

        var message = !string.IsNullOrWhiteSpace(summaryMessage)
            ? summaryMessage.Trim()
            : errors.FirstOrDefault() ?? "Doğrulama hatası oluştu.";

        return new ServiceResult<T>(false, default, message, errors);
    }
}
