<p align="center">
  <img src="docs/banner.png" alt="FridgeFlow — food inventory and recipe assistant, with a real application screenshot" width="100%" />
</p>

# FridgeFlow

![C#](https://img.shields.io/badge/C%23-192633?style=for-the-badge&logoColor=7EE0D2)
![.NET 10](https://img.shields.io/badge/.NET_10-192633?style=for-the-badge&logo=dotnet&logoColor=7EE0D2)
![WPF](https://img.shields.io/badge/WPF-192633?style=for-the-badge)
![JSON](https://img.shields.io/badge/JSON-192633?style=for-the-badge&logo=json&logoColor=7EE0D2)
[![Build and tests](https://github.com/Subbotina-Valeria/FridgeFlow/actions/workflows/tests.yml/badge.svg)](https://github.com/Subbotina-Valeria/FridgeFlow/actions/workflows/tests.yml)

FridgeFlow is a Windows desktop application for managing household food inventory, tracking expiration dates and finding recipes based on available ingredients. It was originally developed as a university project and subsequently refactored for a developer portfolio. The interface is in Russian; the application runs locally without a server or an account.

## 01 // Features

- Add, edit and remove food inventory batches; merge compatible batches with the same expiration date and storage location.
- View expiration warnings and configure the warning threshold.
- Browse the built-in recipe catalogue and create custom recipes.
- Match recipes by ingredient quantities and compatible units, excluding expired batches.
- Record cooking and deduct ingredients using FEFO (first expiry, first out: earliest valid expiration date first).
- Create and edit shopping notes, and review the application operation history.
- Store local data as JSON and attach optional product or recipe images.

## 02 // Application preview

The screenshots below are real captures of the original WPF application before the portfolio refactor. The visual design has been retained. The demo records, dates and locally attached food photos may differ on a fresh installation. The updated build still needs a Windows verification run.

### Dashboard

![Dashboard](docs/screenshots/dashboard.png)

### Inventory and expiration tracking

| Food inventory | Expiration status |
| --- | --- |
| ![Inventory](docs/screenshots/inventory.png) | ![Expiration](docs/screenshots/expiration.png) |

### Recipe catalogue and preparation

| Recipe catalogue | Recipe details |
| --- | --- |
| ![Recipes](docs/screenshots/recipes.png) | ![Recipe details](docs/screenshots/recipe-details.png) |

<details>
<summary>More screenshots — shopping lists, history and settings</summary>

![Shopping lists](docs/screenshots/shopping-lists.png)
![Shopping list editor](docs/screenshots/shopping-list-editor.png)
![Operation history](docs/screenshots/history.png)
![Settings](docs/screenshots/settings.png)

</details>

## 03 // Architecture

```mermaid
flowchart TD
  UI[WPF UI: views and code-behind] --> State[AppState]
  State --> Services[Domain services]
  State --> Repository[JSON repositories]
  Services --> Repository
  Services --> Models[Domain models]
  Repository --> Models
  Repository --> Files[(Local JSON files)]
  Tests[Core regression test runner] --> Services
  Tests --> Repository
```

The desktop project references a platform-independent core library. The UI uses WPF code-behind; this is not a full MVVM implementation. The domain models, services and repository abstraction can be exercised without opening a desktop window.

| Project / folder | Responsibility |
| --- | --- |
| `FridgeFlow.Desktop` | WPF views, dialogs, image handling and UI events |
| `FridgeFlow.Core/Models` | Domain entities, settings and value data |
| `FridgeFlow.Core/Services` | Inventory, expiration, matching, cooking and supporting services |
| `FridgeFlow.Core/Data` | Generic JSON repository and built-in demo records |
| `FridgeFlow.Tests` | Dependency-free automated regression checks |
| `.github/workflows` | Core checks and Windows WPF build on CI |

## 04 // Object-oriented design

- **Abstraction:** `Entity` defines a common identifier and abstract `GetTitle()` method. `IRepository<T>` and `IRecipeMatcher` define contracts for persistence and matching.
- **Inheritance:** `Product`, `Recipe`, `ShoppingItem` and other entities inherit from `Entity`.
- **Encapsulation:** `Product` protects its setters and validates data through `Update`, `Add` and `TakeOut`.
- **Polymorphism:** individual entities override `GetTitle()`, which `AppState.Log` calls through the common `Entity` type.
- **Generics and dependency injection:** `JsonRepository<T>` supports multiple domain entities, while services receive their repositories through constructors.

## 05 // Recipe matching

1. Group requirements by normalized product name and compatible unit family.
2. Convert quantities to a shared base unit (grams, millilitres or the original discrete unit).
3. Sum available non-expired inventory for each requirement and calculate shortages.
4. Calculate the match percentage as the fraction of grouped requirements with sufficient quantity. Prioritize recipes that use stock approaching its expiration date, depending on match mode.
5. Before cooking, check all requirements again; if any are missing, do not deduct any ingredients. Otherwise consume the earliest-expiring valid batches first.

The matcher is deterministic and rule-based, not a machine learning model. Expiration date checks are inventory rules, not a guarantee of food safety. Unit conversions do not assume a density or piece weight.

## 06 // Run locally

Requirements: Windows and the .NET 10 SDK. Visual Studio or VS Code is optional. Run the following in PowerShell from the repository root:

```powershell
dotnet --list-sdks
dotnet build FridgeFlow.Desktop/FridgeFlow.Desktop.csproj
dotnet run --project FridgeFlow.Desktop/FridgeFlow.Desktop.csproj
```

For an isolated demo without changing your existing inventory or recipes:

```powershell
$env:FRIDGEFLOW_DATA_DIR = Join-Path $env:TEMP ("FridgeFlow-demo-" + [guid]::NewGuid().ToString("N"))
dotnet run --project FridgeFlow.Desktop/FridgeFlow.Desktop.csproj
```

Close the app, then run `Remove-Item Env:FRIDGEFLOW_DATA_DIR` to restore the normal data location for this terminal. The variable isolates the JSON data directory; optional uploaded photos still use the standard local application image folders.

## 07 // Automated checks

```powershell
dotnet run --project FridgeFlow.Tests/FridgeFlow.Tests.csproj --configuration Release
```

The console test runner exits non-zero on failure. Its 17 checks cover unit conversion, expiration boundaries, FEFO consumption, invalid/duplicate ingredients, insufficient inventory, successful cooking, product validation, JSON round trips and corrupt-file backup, first-run seeding, shopping migration and polymorphic titles. It intentionally does not depend on third-party test packages. CI runs the core checks on Linux and builds WPF on Windows. The workflow and tests are provided but their first execution must be verified; no passing result is claimed here.

## 08 // Data and limitations

- Default data directory: `%LocalAppData%\FridgeFlow\Data`. New installations generate sample stock with relative dates and a built-in recipe catalogue; existing JSON is retained. User-supplied photos are local and not bundled.
- Individual JSON writes use a temporary file followed by replacement; malformed JSON is backed up and a warning is shown. Multiple repository writes are not a database transaction.
- Intended for one local user and one running instance. No authentication, cloud sync, SQL database or web API.
- Meal-planning and structured shopping services exist in the core but are not exposed as complete workflows in the current WPF navigation.

## 09 // Portfolio improvements

Separated the domain layer from the desktop project, corrected recipe quantity aggregation and expired-stock handling, improved recipe validation and image-loading resilience, removed build output and historical data snapshots, added regression checks, CI and documentation.

Author: [Valeria Subbotina](https://github.com/Subbotina-Valeria).
