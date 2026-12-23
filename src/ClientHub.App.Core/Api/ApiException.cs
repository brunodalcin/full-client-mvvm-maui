namespace ClientHub.App.Core.Api;

public enum ApiFailure
{
    /// <summary>No answer: the device is offline, the API is down or the request timed out.</summary>
    Unreachable,
    SessionEnded,
    Forbidden,
    NotFound,
    /// <summary>Some fields need to be corrected. See <see cref="ApiException.FieldErrors"/>.</summary>
    Validation,
    /// <summary>A business rule refused the operation. See <see cref="ApiException.Code"/>.</summary>
    Conflict,
    Unexpected,
}

/// <summary>The only exception that leaves <see cref="IClientHubApi"/>. The message can be shown as is.</summary>
public sealed class ApiException(
    ApiFailure failure,
    string message,
    string? code = null,
    IReadOnlyDictionary<string, string>? fieldErrors = null) : Exception(message)
{
    public ApiFailure Failure { get; } = failure;
    public string? Code { get; } = code;

    /// <summary>First error of each field. Keys ignore case, so they match property names.</summary>
    public IReadOnlyDictionary<string, string> FieldErrors { get; } = fieldErrors ?? new Dictionary<string, string>();
}
