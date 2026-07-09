# Customer Management App - .NET MAUI

A simple client management application built with **.NET MAUI 9**, using **MVVM**, **Dependency Injection**, **Dapper**, and **PostgreSQL**.


## Features

- List registered customers.
- Create a new customer.
- Edit an existing customer.
- Delete a customer with confirmation.
- Import customers from `.csv` or `.txt` files.
- Validate all data before saving.
- Store data in PostgreSQL.

## Customer Data

Each customer contains the following fields:

- `Name`
- `LastName`
- `Age`
- `Address`

## Customer Import

The import feature accepts `.csv` and `.txt` files without a header row.

The required field order is:

```text
Name;LastName;Age;Address
```

Comma-separated files are also supported:

```text
Name,LastName,Age,Address
```

Example using `;`:

```text
Bruno;Dalcin;24;A Street
Maria;Silva;30;B Street
```

Example using `,`:

```text
Bruno,Dalcin,24,A Street
Maria,Silva,30,B Street
```

Before saving, every line is validated. If any line is invalid, no customers are imported.

Sample import files are available at:

```text
developer-evaluation-mvvm-di/ImportSamples/
```

## Validation Rules

The main validation rules are:

- `Name` is required.
- `LastName` is required.
- `Age` must be between `1` and `100`.
- `Address` is required.
- `Name` and `LastName` cannot contain numbers or special characters.

## Architecture

```text
Model/
  Client entity and shared validation rules.

View/
  XAML application screens.

ViewModel/
  Screen state and commands.

Services/
  CRUD services, navigation, dialogs, file picking, and client import.

Data/
  PostgreSQL connection setup and database initialization.
```

## Persistence

Customers are stored in **PostgreSQL** using:

- `Npgsql` for database connectivity
- `Dapper` for SQL mapping

The application creates the `clients` table automatically before the first database operation if it does not exist.

## Docker Database For Local Testing

The application runs locally as a desktop app, while PostgreSQL runs in Docker for local testing.

Start the database:

```bash
docker compose up -d
```

Stop the database:

```bash
docker compose down
```

The container exposes PostgreSQL on:

```text
Host: localhost
Port: 5433
Database: clients
Username: postgres
Password: postgres
```

To remove the database volume as well:

```bash
docker compose down -v
```

## Tests

The project includes automated tests with **xUnit**, covering:

- Customer validation.
- Basic CRUD lifecycle.
- Valid customer import.
- Import validation errors.
- Ensuring no customers are saved when imported data contains invalid lines.
- PostgreSQL database initialization.
- PostgreSQL CRUD integration.

To run the tests using the base target:

```bash
dotnet test "developer-evaluation-mvvm-di.Tests/developer-evaluation-mvvm-di.Tests.csproj" -p:TargetFramework=net9.0
```

Note: the solution also contains MAUI mobile targets. If Android or iOS SDKs are not installed, run the tests using the command above with `TargetFramework=net9.0`.

## Technologies

- .NET 9
- .NET MAUI
- CommunityToolkit.Mvvm
- Dapper
- Npgsql
- PostgreSQL
- xUnit
- Dependency Injection
