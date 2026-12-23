namespace ClientHub.App.Core.Platform;

/// <summary>What the view models need from the device. The MAUI project implements these; tests fake them.</summary>
public interface INavigator
{
    Task GoToLoginAsync();
    Task GoToHomeAsync();
    Task OpenClientAsync(Guid clientId);

    /// <summary>Opens the form to edit a client, or to create one when no id is given.</summary>
    Task OpenClientFormAsync(Guid? clientId = null);

    Task OpenImportAsync();
    Task GoBackAsync();
}

public interface IDialogs
{
    Task<bool> ConfirmAsync(string title, string message, string accept);
}

public interface IFilePicker
{
    /// <summary>Returns the chosen file, or null when the user cancels.</summary>
    Task<PickedFile?> PickCsvAsync();
}

public sealed record PickedFile(string Name, byte[] Content);

/// <summary>Keeps the refresh token between launches, in the operating system's protected storage.</summary>
public interface ITokenStore
{
    Task<string?> ReadAsync();
    Task WriteAsync(string? refreshToken);
}
