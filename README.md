# CrudFramework

Unified CRUD + query DSL + optional WPF bindings, built on plain ADO.NET.

- Manual entity registration (fluent API) → no runtime magic
- SQL Server + SQLite backends (dialect-based SQL generation)
- Filter / sort / paging via `QuerySpec`
- Aggregations: Count/Min/Max/Sum/Avg
- Validation rules (Required, ranges, regex, etc.)
- Optional WPF MVVM helpers (`CrudHub`, `CrudController<T>`, async commands)

## Packages

| Package | Target frameworks | Purpose |
|---|---:|---|
| `CrudFramework.Core` | `netstandard2.0` | Metadata, builder API, QuerySpec, validation, result types |
| `CrudFramework.Ado` | `netstandard2.0` | ADO-based store + SQL builder abstraction |
| `CrudFramework.Ado.Sqlite` | `netstandard2.0`, `net48` | SQLite dialect + provider |
| `CrudFramework.Ado.SqlServer` | `netstandard2.0`, `net48` | SQL Server dialect + provider |
| `CrudFramework.Wpf` | `net48` | WPF bindings + MVVM helpers |

## Quick start (SQLite)

```csharp
using CrudFramework.Core;

var fw = new CrudFrameworkBuilder()
    .UseSqlite("Data Source=data.db")
    .Build();

fw.Register<Customer>(c =>
{
    c.Table("Customers");
    c.Key(x => x.Id).Column("Id").AutoIncrement();

    c.Attr(x => x.Name).Column("Name").Required().MinLen(2).MaxLen(50);
    c.Attr(x => x.Age).Min(0).Max(120);
});

await fw.Save(new Customer { Name = "Peter", Age = 30 });
var list = await fw.List<Customer>();
```

`GetById` filters by the configured key. `List`, `Count`, `Min`, and `Max` bind filter values and honor the selected filter operator, including `Between` and null checks. After an insert, `Save` assigns the generated key back to the entity (SQLite `last_insert_rowid()` / SQL Server `SCOPE_IDENTITY()`).

## WPF usage

```csharp
var fw = new CrudFrameworkBuilder()
    .UseSqlite("Data Source=data.db")
    .AddWpf()
    .Build();

var hub = new CrudHub(fw);
var customers = hub.For<Customer>();

// Bind:
// DataGrid.ItemsSource = customers.List
// TextBox.Text = customers.Current.Name
// Button.Command = customers.SaveCommand
```

## Docs

- Spec: `Spec.md`
- Build: `BUILD.md`
- Demo app: `CrudFramework.DemoWpf/`
- API Extensions: `API_EXTENSIONS.md` (aggregations, filtering, includes)

## Versioning

Current version: **0.1.0**
First public release.

## Development status

This repo is a working baseline for a CRUD framework. API surface may change until `1.0.0`.

## License

MIT (see `LICENSE`).
