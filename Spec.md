# CrudFramework – Unified CRUD & WPF UI Binding Framework

## 1. GOAL

Eliminate CRUD boilerplate and WPF ViewModel code.

Framework provides:

- Manual entity registration via fluent API
- ADO.NET backend (SQL Server / SQLite)
- Unified SQL generation with parameterization
- Query / Filter / Sort / Paging with QuerySpec DSL
- Aggregations (Count, Min, Max, Sum, Avg)
- Relationship metadata (1:1 / 1:N / N:M)
- WPF UI binding hub with async commands
- Foreign key (FK) lookups
- Validation rules (Required, MinLen, MaxLen, Min, Max, Regex, In, etc.)
- Unified error & result system

## 2. PACKAGES

| Package | Content |
|---------|---------|
| CrudFramework.Core | Metadata, DSL, validations, query system, result types |
| CrudFramework.Ado | SQL builder abstraction, AdoEntityStore, dialect interface |
| CrudFramework.Ado.SqlServer | SqlServerDialect implementation, Microsoft.Data.SqlClient provider |
| CrudFramework.Ado.Sqlite | SqliteDialect implementation, Microsoft.Data.Sqlite provider |
| CrudFramework.Wpf | CrudHub, CrudController<T>, AsyncRelayCommand for MVVM |

## 3. BOOTSTRAP

```csharp
var fw = new CrudFrameworkBuilder()
    .UseSqlite("Data Source=data.db")
    .AddWpf()
    .Build();
```

## 4. ENTITY REGISTRATION

```csharp
fw.Register<Customer>(c =>
{
    c.Table("Customers");
    c.Key(x => x.Id).Column("Id").AutoIncrement();

    c.Attr(x => x.Name).Column("Name").Required().MinLen(2).MaxLen(25).Display("Customer Name");
    c.Attr(x => x.Age).Min(0).Max(120);
});
```

## 5. CRUD API

### Core Operations

```csharp
Task<T?> GetById<T>(object id);
Task<IReadOnlyList<T>> List<T>(QuerySpec? spec = null);
Task<SaveResult<T>> Save<T>(T entity);
Task<CrudResult> Delete<T>(object id);
```

### Aggregations

```csharp
Task<long> Count<T>(QuerySpec? spec = null);
Task<TAgg> Min<T, TAgg>(Expression<Func<T, TAgg>> column, QuerySpec? spec = null);
Task<TAgg> Max<T, TAgg>(Expression<Func<T, TAgg>> column, QuerySpec? spec = null);
Task<decimal> Sum<T>(Expression<Func<T, decimal>> column, QuerySpec? spec = null);
Task<decimal> Avg<T>(Expression<Func<T, decimal>> column, QuerySpec? spec = null);
```

### Validation-Aware API

```csharp
Task<bool> TrySave<T>(T entity);  // Returns false if validation fails; check SaveResult for errors
Task<bool> TryDelete<T>(object id);
```

**Behavior**: If validation fails, SaveResult.Ok = false, SaveResult.Code = "VALIDATION", and SaveResult.Errors contains details.

## 6. QUERY SYSTEM

### QuerySpec DSL

```csharp
public sealed class QuerySpec
{
    public int? Take;
    public int? Skip;
    public List<Filter> Filters = new();
    public List<Sort> Sorts = new();
}

public sealed class Filter
{
    public string Column { get; set; }
    public FilterOp Op { get; set; }
    public object? Value { get; set; }
}

public sealed class Sort
{
    public string Column { get; set; }
    public bool Desc { get; set; }
}
```

### Filter Operators

```csharp
public enum FilterOp
{
    Eq,           // Equals
    Ne,           // Not equals
    Gt,           // Greater than
    Ge,           // Greater than or equal
    Lt,           // Less than
    Le,           // Less than or equal
    Contains,     // String contains (case-insensitive, uses LIKE)
    StartsWith,   // String starts with
    EndsWith,     // String ends with
    In,           // IN (list); empty list returns NOT_SUPPORTED
    IsNull,       // IS NULL
    IsNotNull     // IS NOT NULL
}
```

### Paging Rule

**If Take or Skip is specified, at least one Sort must be provided.** This ensures consistent result ordering when paginating.

## 7. VALIDATIONS

Validation rules are configured via the fluent builder:

| Rule | Example | Behavior |
|------|---------|----------|
| Required | `.Required()` | Value cannot be null |
| Min / Max | `.Min(0).Max(120)` | Numeric range validation |
| MinLen / MaxLen | `.MinLen(2).MaxLen(50)` | String length validation |
| Regex | `.Regex(@"^\d{3}-\d{4}$")` | Pattern matching |
| In | `.In("Active", "Inactive")` | Enumeration validation |
| MinCount / MaxCount | `.MinCount(1).MaxCount(10)` | Collection size validation |

On validation failure, `SaveResult<T>` returns:
- `Ok = false`
- `Code = "VALIDATION"`
- `Errors = [new ValidationIssue(...), ...]`

## 8. RELATIONSHIPS (METADATA)

### One-to-Many Declaration

```csharp
c.HasMany<Order>("Orders", fk: o => o.CustomerId)
    .MinCount(0)
    .MaxCount(1000);
```

### Foreign Key with Lookup

```csharp
o.Attr(x => x.CustomerId)
    .ForeignKey<Customer>()
    .Lookup(d => d.Name);  // Display property in dropdowns
```

**Supported Types**:
- 1:1 (One-to-One)
- 1:N (One-to-Many)
- N:M (Many-to-Many via join table metadata)

## 9. WPF HUB

CrudHub provides centralized access to entity controllers in MVVM binding scenarios:

```csharp
var hub = new CrudHub(framework);

var customerController = hub.For<Customer>();
customerController.List              // ObservableCollection<Customer>
customerController.Current           // Currently selected entity (T?)
customerController.Selected          // Same as Current
customerController.SaveCommand       // AsyncRelayCommand
customerController.DeleteCommand     // AsyncRelayCommand
customerController.RefreshCommand    // AsyncRelayCommand
customerController.IsBusy            // bool, true during async operation
customerController.Errors            // ValidationIssue[] from last Save
```

**Binding**: Bind DataGrid.ItemsSource to `customerController.List`, TextBox.Text to `customerController.Current.Name`, Button.Command to `customerController.SaveCommand`.

## 10. SQL DIALECTS

| Dialect | Identifier Quoting | Paging Syntax | Last Insert ID |
|---------|-------------------|---------------|----------------|
| SqlServer | `[ColumnName]` | `OFFSET X ROWS FETCH NEXT Y ROWS ONLY` | `SCOPE_IDENTITY()` |
| Sqlite | `"ColumnName"` | `LIMIT Y OFFSET X` | `last_insert_rowid()` |

All SQL is generated with parameterized statements using `@p0`, `@p1`, etc.

## 11. RESULT & ERROR SYSTEM

### CrudResult

```csharp
public sealed class CrudResult
{
    public bool Ok { get; set; }
    public string? Code { get; set; }
    public string? Message { get; set; }
    public Exception? Exception { get; set; }
}
```

### SaveResult<T>

```csharp
public sealed class SaveResult<T> : CrudResult
{
    public T? Entity { get; set; }
    public bool WasCreated { get; set; }
    public IReadOnlyList<ValidationIssue> Errors { get; set; }
}
```

### ValidationIssue

```csharp
public sealed class ValidationIssue
{
    public string Path { get; set; }           // Property name (e.g., "Name")
    public string Code { get; set; }           // Validation rule code (e.g., "REQUIRED", "MAX_LEN")
    public string Message { get; set; }        // Human-readable error message
}
```

### Error Codes

| Code | Meaning | Scenario |
|------|---------|----------|
| VALIDATION | One or more validation rules failed | SaveResult.Errors contains details |
| NOT_FOUND | Entity or referenced record not found | GetById returns null, FK lookup fails |
| CONFLICT | Unique constraint or duplicate key violation | Database constraint violated |
| DB_ERROR | Database operation failed | SQL execution error |
| CANCELLED | Operation was cancelled | User or system cancelled async operation |
| NOT_CONFIGURED | Type or property not registered | Attempting CRUD on unregistered entity |
| NOT_SUPPORTED | Operation not supported for this configuration | E.g., IN operator with empty list, Paging without Sort |

## 12. V1 NON-GOALS

The following features are explicitly out of scope for v1:

- No SQL joins or Include() lazy loading (load related entities separately)
- No graph-based saving (save related entities in one call)
- No database migrations (use external tools like EF Core Migrations or FluentMigrator)
- No automatic entity scanning (explicit registration required)
- No lazy loading (all relationships are explicit metadata only)

These may be reconsidered in future versions based on feedback.

## 13. ACCEPTANCE CRITERIA

✓ CRUD operations work without manual SQL
✓ Switch between SQL Server and SQLite via configuration only
✓ Validation, filtering, sorting, and paging all functional
✓ Foreign key lookups available in UI dropdowns
✓ No SQL injection vectors (all SQL parameterized)
✓ TrySave / TryDelete methods provide validation feedback without exceptions
✓ Async/await throughout (no blocking calls)
✓ WPF demo application demonstrates all features (Customers, Orders, Tags, Reports, N:M relationships)
