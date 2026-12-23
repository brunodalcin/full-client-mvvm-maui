using System.Globalization;
using System.Text;
using ClientHub.Contracts;
using ClientHub.Domain;
using CsvHelper;
using CsvHelper.Configuration;

namespace ClientHub.Api.Features.Import;

/// <summary>
/// An import file after reading: the rows that are good on their own and every problem found.
/// Knows nothing about the database.
/// </summary>
internal sealed class ImportFile
{
    public const int MaxRows = 5000;

    private static readonly string[] Columns = ["FirstName", "LastName", "Email", "Phone", "BirthDate", "Address"];

    private ImportFile()
    {
    }

    public int TotalRows { get; private set; }
    public List<(int Line, ClientDetails Details)> Rows { get; } = [];
    public List<ImportError> Errors { get; } = [];

    public static async Task<ImportFile> ReadAsync(Stream stream, DateOnly today, CancellationToken cancellationToken)
    {
        var file = new ImportFile();
        string content;
        try
        {
            using var reader = new StreamReader(stream, new UTF8Encoding(false, throwOnInvalidBytes: true));
            content = await reader.ReadToEndAsync(cancellationToken);
        }
        catch (DecoderFallbackException)
        {
            // Typically an Excel export in Windows-1252, which would otherwise turn "José" into "Jos�".
            return file.Reject("The file is not UTF-8. In Excel, save it as \"CSV UTF-8\".");
        }

        file.Read(content, today, cancellationToken);
        return file;
    }

    private void Read(string content, DateOnly today, CancellationToken cancellationToken)
    {
        var badQuotes = false;
        using var csv = new CsvReader(new StringReader(content), new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = DetectDelimiter(content),
            TrimOptions = TrimOptions.Trim,
            PrepareHeaderForMatch = args => args.Header.Trim().ToLowerInvariant(),
            BadDataFound = _ => badQuotes = true,
        });

        if (!csv.Read() || !csv.ReadHeader())
        {
            Reject("The file is empty.");
            return;
        }

        var headers = csv.HeaderRecord!.Select(header => header.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = Columns.Where(column => !headers.Contains(column)).ToList();
        if (missing.Count > 0)
        {
            Reject($"The first line must name the columns. Missing: {string.Join(", ", missing)}.");
            return;
        }

        var firstLineByEmail = new Dictionary<string, int>();
        while (csv.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (++TotalRows > MaxRows)
            {
                Reject($"The file has more than {MaxRows} rows. Split it into smaller files.");
                return;
            }

            // CsvHelper reports bad quotes only when a field is accessed, so touch the whole record first.
            badQuotes = false;
            var fieldCount = csv.Parser.Record!.Length;
            var line = csv.Parser.RawRow;

            if (badQuotes)
            {
                Errors.Add(new(line, null, "The quotes on this line are out of place. Inside quoted text, write them twice."));
                continue;
            }

            if (fieldCount != csv.HeaderRecord!.Length)
            {
                Errors.Add(new(line, null,
                    $"Expected {csv.HeaderRecord!.Length} columns but found {fieldCount}. Put quotes around text that contains the separator."));
                continue;
            }

            ReadRow(csv, line, today, firstLineByEmail);
        }

        if (TotalRows == 0)
            Reject("The file has a header but no clients.");
    }

    private void ReadRow(CsvReader csv, int line, DateOnly today, Dictionary<string, int> firstLineByEmail)
    {
        var birthDateText = csv.GetField("BirthDate");
        DateOnly? birthDate = DateOnly.TryParseExact(birthDateText, "yyyy-MM-dd", out var parsed) ? parsed : null;
        var unreadableDate = birthDate is null && !string.IsNullOrWhiteSpace(birthDateText);

        var details = ClientDetails.TryCreate(
            csv.GetField("FirstName"), csv.GetField("LastName"), csv.GetField("Email"), csv.GetField("Phone"),
            birthDate, csv.GetField("Address"), today, out var errors);

        if (details is null)
        {
            Errors.AddRange(errors.Select(error => new ImportError(line, error.Field,
                unreadableDate && error.Field == nameof(ClientDetails.BirthDate)
                    ? "Birth date must be written as YYYY-MM-DD."
                    : error.Message)));
        }
        else if (!firstLineByEmail.TryAdd(details.Email, line))
        {
            Errors.Add(new(line, nameof(ClientDetails.Email), $"This email is already on line {firstLineByEmail[details.Email]}."));
        }
        else
        {
            Rows.Add((line, details));
        }
    }

    private ImportFile Reject(string message)
    {
        Rows.Clear();
        Errors.Clear();
        Errors.Add(new(0, null, message));
        return this;
    }

    private static string DetectDelimiter(string content)
    {
        var end = content.AsSpan().IndexOfAny('\r', '\n');
        var header = end < 0 ? content : content[..end];
        return header.Count(c => c == ';') > header.Count(c => c == ',') ? ";" : ",";
    }
}
