# Changelog

All notable changes to CrudFramework are documented in this file.

## [0.1.0] – 2026-01-12

Initial public release.

### Added
- CRUD core (EF Core + SQLite + SQL Server)
- Typed filtering with BETWEEN
- Aggregations: COUNT, SUM, MIN, MAX, AVG
- GROUP BY and HAVING support
- Safe Includes (second-query pattern)

## [Unreleased]

### Fixed
- `GetById` now selects by the configured key instead of returning the first row.
- Query filters now bind their values in list, count, and min/max operations; count and min/max also honor filter operators.
- Inserts now read the provider's generated identity and assign it to the entity key.
- Added SQLite integration coverage for key lookup, filtered queries, and generated identities.

### Added

#### Filtering Improvements
- New Filter Operation: Added `Between` operation for range queries
  - Supports BETWEEN ... AND SQL syntax
  - Accepts tuple of (min, max) values
  - Example: `new Filter("Age", FilterOp.Between, new Tuple<object, object>(18, 65))`

#### Aggregation Support
- New Types:
  - `AggregateOp` enum: Count, Sum, Min, Max, Avg
  - `AggregateRequest` class: Specification for aggregation queries
  - `AggregateResult` class: Results for both scalar and grouped aggregations

- New Methods:
  - `ICrudService.ExecuteAggregate<T>(AggregateRequest)`: Execute aggregation queries
  - `IEntityStore<T>.ExecuteAggregate(AggregateRequest)`: Implementation in stores
  - `ISqlDialect.AggregateStatement()`: SQL generation for aggregations

- Features:
  - Scalar aggregations (single result)
  - Grouped aggregations with GROUP BY
  - HAVING clause support for filtered groups
  - WHERE clause support for pre-aggregation filtering

#### Includes/Joins Support
- New Types:
  - `IncludeRequest` class: Specification for including related entities
  - `CompositeResult<T>` class: Results containing parent and included children

- New Methods:
  - `ICrudService.GetWithIncludes<T>()`: Load parent with related entities
  - `IEntityStore<T>.GetWithIncludes()`: Implementation in stores

- Features:
  - Load parent entity with multiple related entity types
  - Optional filtering on child entities
  - Optional sorting on child entities

### Changed

- SqlBuilder: Made `Dialect` property public for advanced use cases
- Enhanced SQL generation for GROUP BY and HAVING support
- Improved filter condition building with BETWEEN support

### Tests

- Added 12+ unit tests for new features
- All 40+ tests passing
- Coverage includes:
  - BETWEEN filter operation
  - Scalar aggregations (COUNT, SUM, MIN, MAX, AVG)
  - Grouped aggregations with GROUP BY
  - HAVING clause generation
  - Parameter mapping for complex queries

### Notes

- Backward compatible with existing code
- No breaking changes to existing APIs
- All features work with both SQLite and SQL Server
- All SQL is parameterized to prevent injection


## [0.1.0] – 2026-01-12
Initial public release.

### Added
- CRUD core (EF Core + SQLite + SQL Server)
- Typed filtering with BETWEEN
- Aggregations: COUNT, SUM, MIN, MAX, AVG
- GROUP BY and HAVING support
- Safe Includes (second-query pattern)
