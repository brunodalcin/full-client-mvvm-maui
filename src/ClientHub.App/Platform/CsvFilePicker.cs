using ClientHub.App.Core.Platform;
using IFilePicker = ClientHub.App.Core.Platform.IFilePicker;

namespace ClientHub.App.Platform;

public sealed class CsvFilePicker : IFilePicker
{
    private static readonly PickOptions Csv = new()
    {
        PickerTitle = "Choose a CSV file",
        FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            // Android providers disagree on the type of a .csv file, so accept the ones they use.
            [DevicePlatform.Android] = ["text/csv", "text/comma-separated-values", "text/plain", "application/vnd.ms-excel"],
            [DevicePlatform.WinUI] = [".csv", ".txt"],
            [DevicePlatform.iOS] = ["public.comma-separated-values-text", "public.plain-text"],
            [DevicePlatform.MacCatalyst] = ["public.comma-separated-values-text", "public.plain-text"],
        }),
    };

    public async Task<PickedFile?> PickCsvAsync()
    {
        var chosen = await FilePicker.Default.PickAsync(Csv);
        if (chosen is null)
            return null;

        await using var stream = await chosen.OpenReadAsync();
        using var content = new MemoryStream();
        await stream.CopyToAsync(content);
        return new PickedFile(chosen.FileName, content.ToArray());
    }
}
