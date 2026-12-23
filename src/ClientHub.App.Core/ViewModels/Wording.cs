namespace ClientHub.App.Core.ViewModels;

internal static class Wording
{
    /// <summary>"1 client", "2 clients".</summary>
    public static string Count(int count, string noun) => $"{count} {noun}{(count == 1 ? "" : "s")}";
}
