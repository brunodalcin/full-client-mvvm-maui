# Customer Management App - .NET MAUI

A simple customer management application built with **.NET MAUI 9**, using **MVVM**, **Dependency Injection**, and local persistence with **SQLite**.

The goal of this project is to demonstrate a clean and testable structure for creating, editing, deleting, listing, and importing customers.

## Features

- List registered customers.
- Create a new customer.
- Edit an existing customer.
- Delete a customer with confirmation.
- Import customers from `.csv` or `.txt` files.
- Validate all data before saving.
- Store data locally with SQLite.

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
developer-evaluation-mvvm-di/import-samples/
```

## Validation Rules

The main validation rules are:

- `Name` is required.
- `LastName` is required.
- `Age` must be between `1` and `100`.
- `Address` is required.
- `Name` and `LastName` cannot contain numbers or special characters.

## Architecture

The project follows the **MVVM** pattern:

```text
Model/
  Entities and shared validation rules.

View/
  XAML application screens.

ViewModel/
  Screen state and commands.

Services/
  Persistence, navigation, dialogs, file picking, and import services.

Data/
  SQLite connection configuration.
```

The application uses **Dependency Injection** to decouple ViewModels from concrete implementations.

Examples of abstractions used:

- `IClientService`
- `IClientImportService`
- `IDialogService`
- `INavigationService`
- `IFilePickerService`

## Persistence

Customers are stored locally using SQLite through `sqlite-net-pcl`.

The database is created automatically in the application data directory.

## Tests

The project includes automated tests with **xUnit**, covering:

- Customer validation.
- Basic CRUD lifecycle.
- Valid customer import.
- Import validation errors.
- Ensuring no customers are saved when imported data contains invalid lines.

To run the tests using the base target:

```bash
dotnet test "developer-evaluation-mvvm-di.Tests/developer-evaluation-mvvm-di.Tests.csproj" -p:TargetFramework=net9.0
```

Note: the solution also contains MAUI mobile targets. If Android or iOS SDKs are not installed, run the tests using the command above with `TargetFramework=net9.0`.

## Technologies

- .NET 9
- .NET MAUI
- CommunityToolkit.Mvvm
- SQLite
- xUnit
- Dependency Injection
