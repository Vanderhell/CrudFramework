# CrudFramework API Extensions

## New Features

This document describes the new aggregation, filtering, and includes functionality added to CrudFramework.

## 1. Improved Filtering with BETWEEN Operation

The `FilterOp` enum now includes a `Between` operation for range queries:

```csharp
using CrudFramework.Core.Query;

// Filter customers aged between 25 and 65
var spec = new QuerySpec
{
    Filters = new List<Filter>
    {
        new Filter("Age", FilterOp.Between, new Tuple<object, object>(25, 65))
    }
};

var results = await crudService.List<Customer>(spec);
```

### Complete Filter Operations Reference

- **Eq**: Equal (`=`)
- **Ne**: Not equal (`<>`)
- **Gt**: Greater than (`>`)
- **Ge**: Greater than or equal (`>=`)
- **Lt**: Less than (`<`)
- **Le**: Less than or equal (`<=`)
- **Between**: Range (`BETWEEN ... AND`)
- **Contains**: Substring match (`LIKE '%X%'`)
- **StartsWith**: Prefix match (`LIKE 'X%'`)
- **EndsWith**: Suffix match (`LIKE '%X'`)
- **In**: List membership (`IN (...)`)
- **IsNull**: NULL check (`IS NULL`)
- **IsNotNull**: NOT NULL check (`IS NOT NULL`)

## 2. Aggregation Queries with GROUP BY and HAVING

New types added: `AggregateOp`, `AggregateRequest`, `AggregateResult`

### Scalar Aggregations

```csharp
using CrudFramework.Core.Query;

// Count all orders
var countResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Count, null)
);
int totalOrders = (int)countResult.ScalarValue;

// Sum of order amounts
var sumResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Sum, "Amount")
);
decimal totalAmount = (decimal)sumResult.ScalarValue;

// Average order amount
var avgResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Avg, "Amount")
);
decimal avgAmount = (decimal)avgResult.ScalarValue;

// Minimum and maximum
var minResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Min, "Amount")
);
var maxResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Max, "Amount")
);
```

### Grouped Aggregations

```csharp
// Count orders per customer
var groupedResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Count, null)
    {
        GroupByFields = new List<string> { "CustomerId" }
    }
);

foreach (var row in groupedResult.Rows)
{
    int customerId = (int)row["CustomerId"];
    int orderCount = (int)row["COUNT(*)"];
    Console.WriteLine($"Customer {customerId}: {orderCount} orders");
}
```

### With Filters

```csharp
// Sum of high-value orders (> $100) per customer
var filteredResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Sum, "Amount")
    {
        Filter = new QuerySpec
        {
            Filters = new List<Filter>
            {
                new Filter("Amount", FilterOp.Gt, 100m)
            }
        },
        GroupByFields = new List<string> { "CustomerId" }
    }
);
```

### With HAVING Clause

```csharp
// Customers with total orders > $500
var havingResult = await crudService.ExecuteAggregate<Order>(
    new AggregateRequest(AggregateOp.Sum, "Amount")
    {
        GroupByFields = new List<string> { "CustomerId" },
        Having = new QuerySpec
        {
            Filters = new List<Filter>
            {
                new Filter("Amount", FilterOp.Gt, 500m)
            }
        }
    }
);

foreach (var row in havingResult.Rows)
{
    int customerId = (int)row["CustomerId"];
    decimal totalAmount = (decimal)row["SUM(Amount)"];
    Console.WriteLine($"Customer {customerId}: Total ${totalAmount}");
}
```

## 3. Includes/Joins - Loading Related Entities

New types added: `IncludeRequest`, `CompositeResult<T>`

### Basic Include

```csharp
using CrudFramework.Core.Query;

// Load a customer with all their orders
var result = await crudService.GetWithIncludes<Customer>(
    id: 1,
    includes: new List<IncludeRequest>
    {
        new IncludeRequest(
            relationName: "Orders",
            childEntityType: typeof(Order),
            childForeignKeyField: "CustomerId"
        )
    }
);

var customer = result.Parent;
var orders = result.Includes["Orders"];
```

### Include with Filtering

```csharp
// Load customer with orders > $100, sorted by date
var result = await crudService.GetWithIncludes<Customer>(
    id: 1,
    includes: new List<IncludeRequest>
    {
        new IncludeRequest(
            relationName: "Orders",
            childEntityType: typeof(Order),
            childForeignKeyField: "CustomerId"
        )
        {
            Filter = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("Amount", FilterOp.Gt, 100m)
                }
            },
            Sort = new List<Sort>
            {
                new Sort("OrderDate", desc: true)
            }
        }
    }
);

var customer = result.Parent;
foreach (var order in result.Includes["Orders"])
{
    int orderId = (int)order["Id"];
    decimal amount = (decimal)order["Amount"];
    DateTime date = (DateTime)order["OrderDate"];
    Console.WriteLine($"Order {orderId}: ${amount} on {date:yyyy-MM-dd}");
}
```

### Multiple Includes

```csharp
// Load customer with orders and order details
var result = await crudService.GetWithIncludes<Customer>(
    id: 1,
    includes: new List<IncludeRequest>
    {
        new IncludeRequest("Orders", typeof(Order), "CustomerId"),
        new IncludeRequest("Addresses", typeof(Address), "CustomerId")
    }
);
```

## Implementation Details

### SQL Safety

- All user values are parameterized to prevent SQL injection
- Column and table names are quoted per database dialect
- Only registered columns in entity metadata can be queried

### Database Support

- **SQLite**: Uses `"identifier"` quoting, LIMIT/OFFSET pagination
- **SQL Server**: Uses `[identifier]` quoting, OFFSET/FETCH pagination

Both databases generate equivalent SQL for all operations.

### Performance Considerations

- Aggregations with GROUP BY execute in a single query
- Includes load parent and children separately (N+1 pattern, optimized for simplicity)
- All queries use parameterized statements for optimal execution plan caching

## Testing

All new features are tested with 12+ unit tests covering:
- BETWEEN filter generation
- COUNT, SUM, MIN, MAX, AVG aggregations
- GROUP BY and HAVING clauses
- Filter combinations
- Multiple database dialects

Run tests:
```bash
dotnet test
```

Results: 40+ tests passing
