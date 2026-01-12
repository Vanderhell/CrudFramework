# CrudFramework Demo (WPF, net462)

This demo proves:
- CRUD (Customers/Orders/Tags tabs)
- Validation (Required, MinLen/MaxLen, Min/Max)
- QuerySpec filtering/sorting/paging (Customers tab query panel)
- Aggregations (Reports tab: Count/Min/Max/Sum/Avg)
- FK lookup (Orders.CustomerId -> Customers ComboBox)
- N:M tags (Customers tab, join table CustomerTags via raw SQLite ops)

DB:
- SQLite file: demo.db (created + seeded on startup)
- DateTime stored as ISO8601 UTC TEXT

Features demonstrated:
- Customers: Create, Read, Update, Delete with validation
- Orders: FK lookup to Customers
- Tags: Simple CRUD
- Reports: Count, Min, Max, Sum, Avg aggregations
- Filtering: Name contains, Age range, Active status
- Sorting: Name, Age, CreatedAt
- Paging: Take/Skip controls
- N:M Relationships: Tag assignment via join table
