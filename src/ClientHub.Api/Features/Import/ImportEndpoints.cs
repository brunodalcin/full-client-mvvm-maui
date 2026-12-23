using ClientHub.Api.Data;
using ClientHub.Api.Infrastructure;
using ClientHub.Contracts;
using ClientHub.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClientHub.Api.Features.Import;

public static class ImportEndpoints
{
    private const int MaxFileBytes = 2 * 1024 * 1024;
    private const int MaxErrorsReported = 100;
    private const int SampleSize = 10;

    public static void MapImport(this IEndpointRouteBuilder app)
    {
        var import = app.MapGroup("/clients/import")
            .WithTags("Import")
            .RequireAuthorization(Roles.Admin)
            // Authentication is a bearer header, never a cookie, so there is no cross-site request to forge.
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MaxFileBytes));

        import.MapPost("/preview", Preview).WithSummary("Checks a file without saving anything.");
        import.MapPost("/", Import).WithSummary("Imports every row, or none if any row has an error.");
    }

    private static async Task<ImportReport> Preview(
        IFormFile file, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        var read = await CheckAsync(file, db, clock, cancellationToken);
        return Report(read, imported: false);
    }

    private static async Task<Results<Ok<ImportReport>, UnprocessableEntity<ImportReport>>> Import(
        IFormFile file, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        // The file is checked again: the preview may be old, and the client cannot be trusted to have asked for one.
        var read = await CheckAsync(file, db, clock, cancellationToken);
        if (read.Errors.Count > 0)
            return TypedResults.UnprocessableEntity(Report(read, imported: false));

        db.Clients.AddRange(read.Rows.Select(row => new Client(row.Details, clock.Now)));
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(Report(read, imported: true));
    }

    private static async Task<ImportFile> CheckAsync(
        IFormFile file, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var read = await ImportFile.ReadAsync(stream, clock.Today, cancellationToken);

        var emails = read.Rows.Select(row => row.Details.Email).ToList();
        var taken = await db.Clients
            .Where(client => emails.Contains(client.Email))
            .Select(client => client.Email)
            .ToHashSetAsync(cancellationToken);

        read.Errors.AddRange(read.Rows
            .Where(row => taken.Contains(row.Details.Email))
            .Select(row => new ImportError(row.Line, nameof(ClientDetails.Email), "Another client already uses this email.")));
        read.Rows.RemoveAll(row => taken.Contains(row.Details.Email));
        return read;
    }

    private static ImportReport Report(ImportFile file, bool imported) => new(
        file.TotalRows,
        file.Rows.Count,
        file.Errors.Count,
        [.. file.Errors.OrderBy(error => error.Line).Take(MaxErrorsReported)],
        [.. file.Rows.Take(SampleSize).Select(row => new ImportRow(
            row.Line, $"{row.Details.FirstName} {row.Details.LastName}", row.Details.Email, row.Details.BirthDate))],
        imported);
}
