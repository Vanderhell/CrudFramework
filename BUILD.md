# CrudFramework - Build Guide

## Overview

CrudFramework is a C# ORM/CRUD library with fluent API, supporting both SQLite and SQL Server databases. This solution includes core framework, ADO.NET providers, WPF UI bindings, and a demo WPF application.

## Prerequisites

- **.NET SDK 8.0+** (tested with .NET 8; any modern SDK should work)
- **For WPF projects**: .NET Framework 4.8 runtime (net48 target framework)
- **For Core/Ado libraries**: .NET Standard 2.0 compatible runtime (netstandard2.0 target frameworks)
- Visual Studio 2019+ or command-line dotnet CLI

## Build Instructions

### 1. Restore NuGet Packages

```bash
dotnet restore CrudFramework.sln
```

### 2. Build Debug Configuration

```bash
dotnet build CrudFramework.sln -c Debug
```

### 3. Build Release Configuration

```bash
dotnet build CrudFramework.sln -c Release
```

## Project Structure

- **CrudFramework.Core**: Core framework (netstandard2.0)
  - Metadata modeling (EntityMeta, AttrMeta, RelationMeta)
  - Fluent builders (EntityBuilder, AttrBuilder, KeyBuilder)
  - Query specification (QuerySpec, Filter, Sort)
  - CRUD result types (CrudResult, SaveResult, ValidationIssue)
  - Service interfaces (ICrudService, IEntityStore)

- **CrudFramework.Ado**: ADO.NET base classes (netstandard2.0)
  - Connection factory abstraction
  - SQL builder abstraction
  - Generic entity store implementation

- **CrudFramework.Ado.SqlServer**: SQL Server provider (net48 + netstandard2.0)
  - T-SQL dialect
  - SQL Server connection factory
  - Package dependency: `Microsoft.Data.SqlClient` 5.1.0

- **CrudFramework.Ado.Sqlite**: SQLite provider (net48 + netstandard2.0)
  - SQLite SQL dialect
  - SQLite connection factory
  - Package dependency: `Microsoft.Data.Sqlite` 8.0.0

- **CrudFramework.Wpf**: WPF UI framework (net48)
  - CrudController<T> for MVVM bindings
  - AsyncRelayCommand for async operations
  - CrudHub for managing multiple entity controllers
  - LookupRegistry for foreign key lists

- **CrudFramework.DemoWpf**: Demo WPF application (net48)
  - Demonstrates CRUD operations with Customers, Orders, Tags
  - SQLite database seeding and initialization
  - Filtering, sorting, paging, and aggregation examples
  - N:M relationship demo using join table

## Running the Demo

### From Command Line

```bash
dotnet run --project CrudFramework.DemoWpf/CrudFramework.DemoWpf.csproj -c Debug
```

### From Visual Studio

1. Open `CrudFramework.sln`
2. Set `CrudFramework.DemoWpf` as the startup project
3. Press `F5` (Debug) or `Ctrl+F5` (Release without debugging)

## Features Demonstrated

### 1. CRUD Operations
- **Customers Tab**: Full CRUD with validation
- **Orders Tab**: Foreign key relationships
- **Tags Tab**: Simple CRUD operations

### 2. Querying
- **Filtering**: Name contains, age range, active status
- **Sorting**: Multiple sort fields (Name, Age, CreatedAt)
- **Paging**: Take/Skip controls for pagination

### 3. Aggregations (Reports Tab)
- **Count**: Total/active customers
- **Min/Max**: Age ranges
- **Sum/Avg**: Order totals

### 4. Relationships
- **Foreign Key**: Orders.CustomerId -> Customers lookup
- **N:M Junction**: Customer-Tags via CustomerTags join table

### 5. Database
- **Provider**: SQLite (file-based, no setup required)
- **Location**: `demo.db` in application directory
- **Seeding**: 25 customers, 120 orders, 12 tags, random assignments

## Troubleshooting

### Build Fails with "Type 'X' not found"
- Run `dotnet restore CrudFramework.sln`
- Verify .NET SDK version: `dotnet --version`

### Demo Won't Start
- Ensure `Microsoft.Data.Sqlite` is installed
- Check working directory has write permissions for `demo.db`

### "Entity Type Not Registered" Message in Demo
- If you see this message, it indicates that the demo's entity models (Customer, Order, Tag) have not been registered with the CrudFramework instance
- To use the demo, ensure the DemoWpf project registers its entities via `builder.Register<Customer>()`, etc.
- The demo intentionally handles this gracefully by displaying a notice instead of crashing

## NuGet Packages Used

| Package | Version | Used By |
|---------|---------|---------|
| Microsoft.Data.Sqlite | 8.0.0 | CrudFramework.Ado.Sqlite, CrudFramework.DemoWpf |
| Microsoft.Data.SqlClient | 5.1.0 | CrudFramework.Ado.SqlServer |

## Security

- **Parameterized SQL**: All database queries use parameterized statements (e.g., `@p0`, `@CustomerId`) to prevent SQL injection attacks. User-supplied filter values are never directly concatenated into SQL.
- **Column/Property Access**: Filters and sorts are restricted to properties explicitly registered via `EntityBuilder<T>.Attr(x => x.PropertyName)`. Arbitrary column names cannot be injected.
- **Filter Operators**: Only whitelisted operators (Eq, Ne, Gt, Ge, Lt, Le, Contains, StartsWith, EndsWith, In, IsNull, IsNotNull) are supported.

## Architecture Notes

- **Fluent API**: `EntityBuilder<T>` configures entity metadata
- **Expression Trees**: Used for property access (e.g., `x => x.Name`)
- **Async/Await**: All data operations are async
- **MVVM**: CrudController<T> binds to WPF DataGrid/TextBox controls
- **SQL Generation**: ISqlDialect abstraction supports multiple databases

## Development Workflow

1. Make changes to source files
2. Build: `dotnet build CrudFramework.sln`
3. Test: `dotnet test` (if test projects added)
4. Run demo: `dotnet run --project CrudFramework.DemoWpf`

---

**Last Updated**: 2026-01-09 (Phase 5: Enhanced prerequisites and security documentation)
**Status**: Build Success ✓
