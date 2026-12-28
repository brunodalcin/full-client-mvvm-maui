# ClientHub

[![CI](https://github.com/brunodalcin/full-client-mvvm-maui/actions/workflows/ci.yml/badge.svg)](https://github.com/brunodalcin/full-client-mvvm-maui/actions/workflows/ci.yml)

*[Leia em português](README.pt-BR.md)*

A small CRM for a sales team: a **.NET MAUI** app for Windows and Android, an **ASP.NET Core** API and
**PostgreSQL**, on .NET 10.

- Clients that move from lead to active to inactive, with search, filter and paging
- A timeline of calls, emails, meetings and notes
- Follow-ups with a due date and a person responsible, and a dashboard of what is late
- CSV import that shows every problem before saving anything
- Two roles: agents do the daily work, admins also archive and import

| Dashboard | Clients | Client | Dark theme |
|---|---|---|---|
| <img src="docs/images/dashboard.png" alt="Dashboard with totals and overdue follow-ups" width="200"> | <img src="docs/images/clients.png" alt="Client list with search, filter and status" width="200"> | <img src="docs/images/client.png" alt="Client details, follow-ups and timeline" width="200"> | <img src="docs/images/dashboard-dark.png" alt="Dashboard in the dark theme" width="200"> |

## Run it

You need Docker, and the .NET 10 SDK with the MAUI workload for the app.

```bash
docker compose up --build
```

The API is now on <http://localhost:8080> with 40 fictional clients, and its reference is at
<http://localhost:8080/scalar>.

Start the app from Visual Studio (project `ClientHub.App`), or on Windows:

```bash
dotnet run --project src/ClientHub.App -f net10.0-windows10.0.19041.0
```

| Demo user | Password | Role |
|---|---|---|
| `admin@clienthub.dev` | `ClientHub#2026` | Admin |
| `agent@clienthub.dev` | `ClientHub#2026` | Agent |

To try the import, sign in as admin and use the files in [`samples/`](samples).

The Android emulator reaches the API on your computer by itself. For a physical phone or another server, build
with `-p:ApiAddress=https://your-server/`. Outside the emulator, Android requires HTTPS.

## How it is built

```mermaid
flowchart LR
  subgraph device [Windows / Android]
    App["ClientHub.App<br/>pages, device services"] --> Core["ClientHub.App.Core<br/>view models, API client"]
  end
  subgraph server [Server]
    Api["ClientHub.Api<br/>endpoints, EF Core, Dapper"] --> Domain["ClientHub.Domain<br/>rules"]
    Api --> Db[(PostgreSQL)]
  end
  Core -- "HTTPS + JSON" --> Api
  Core --> Contracts["ClientHub.Contracts"]
  Api --> Contracts
```

Places worth a look:

| Topic | Where |
|---|---|
| Business rules, free of frameworks | [`Client.cs`](src/ClientHub.Domain/Client.cs), [`ClientDetails.cs`](src/ClientHub.Domain/ClientDetails.cs) |
| Refresh tokens that rotate, with replay detection | [`SessionIssuer.cs`](src/ClientHub.Api/Auth/SessionIssuer.cs) |
| Two people editing the same client | [`ClientEndpoints.cs`](src/ClientHub.Api/Features/Clients/ClientEndpoints.cs), [`ClientFormViewModel.cs`](src/ClientHub.App.Core/ViewModels/ClientFormViewModel.cs) |
| Dashboard in one round trip of SQL | [`DashboardEndpoints.cs`](src/ClientHub.Api/Features/Dashboard/DashboardEndpoints.cs) |
| Import with quotes, encodings and duplicates handled | [`ImportFile.cs`](src/ClientHub.Api/Features/Import/ImportFile.cs) |
| Session renewal, retries and errors hidden from the screens | [`HttpClientHubApi.cs`](src/ClientHub.App.Core/Api/HttpClientHubApi.cs) |
| Search as you type without races | [`ClientListViewModel.cs`](src/ClientHub.App.Core/ViewModels/ClientListViewModel.cs) |

The reasons are in short decision records, and the vocabulary is in the [glossary](GLOSSARY.md):

1. [An API between the app and the database](docs/adr/0001-api-between-app-and-database.md)
2. [EF Core for the domain, Dapper for the dashboard](docs/adr/0002-ef-core-for-writes-dapper-for-dashboard.md)
3. [No mediator and no repositories](docs/adr/0003-no-mediator-no-repositories.md)
4. [The app needs a connection](docs/adr/0004-online-only.md)
5. [Archiving instead of deleting](docs/adr/0005-archive-instead-of-delete.md)

## Tests

```bash
dotnet test tests/ClientHub.Domain.Tests
```

```bash
dotnet test tests/ClientHub.App.Core.Tests
```

```bash
dotnet test tests/ClientHub.Api.Tests
```

The API tests call the real API over a real PostgreSQL, which they start with Testcontainers. Without Docker,
set `CLIENTHUB_TEST_DB` to the connection string of a server where they may create databases. They also run
the app's own API client against the API, so the two cannot drift apart.

On every push, CI also uses the Android app in an emulator, tapping and typing through the main screens
([`android_smoke.py`](tests/ui/android_smoke.py)). The Windows app is built but its screens are not tested.

## Running the API elsewhere

Outside development the API refuses to start without its own signing key, creates no demo data and does not
migrate the database unless told to.

| Setting | Purpose |
|---|---|
| `ConnectionStrings__ClientHub` | PostgreSQL connection |
| `Jwt__SigningKey` | At least 32 bytes, kept secret |
| `Database__MigrateOnStartup` | `true` to apply migrations when starting |
| `Auth__LoginAttemptsPerMinute` | Login attempts allowed per address. Default: `20` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` behind a reverse proxy, or everyone shares the proxy's login limit. Only when the API cannot be reached around the proxy |
| `Business__TimeZone` | Decides when a follow-up becomes overdue. Default: `America/Sao_Paulo` |

The API itself speaks plain HTTP, so put it behind a proxy that provides HTTPS.

## Not included

User management, password recovery, offline use and hosting. Users only come from the demo data, so a real
deployment would need a way to create the first one. iOS and macOS projects exist but have never been tested.
