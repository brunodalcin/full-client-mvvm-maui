namespace ClientHub.Contracts;

/// <summary>
/// The outcome of reading an import file. An import is all or nothing: <see cref="Imported"/> is only true
/// when no row had an error. <see cref="Errors"/> lists the first problems; <see cref="ErrorCount"/> counts all.
/// </summary>
public sealed record ImportReport(
    int TotalRows,
    int ValidRows,
    int ErrorCount,
    IReadOnlyList<ImportError> Errors,
    IReadOnlyList<ImportRow> Sample,
    bool Imported);

/// <param name="Line">Line in the file, or 0 when the problem is the file itself.</param>
public sealed record ImportError(int Line, string? Field, string Message);

public sealed record ImportRow(int Line, string FullName, string Email, DateOnly BirthDate);
