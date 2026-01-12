using System;
using System.Collections.Generic;
using CrudFramework.Ado.Sqlite;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Query;
using Xunit;

namespace CrudFramework.Tests.SqlBuilderTests
{
    public class AggregationAndFilterTests
    {
        private EntityMeta CreateOrderMeta()
        {
            var keyAttr = new AttrMeta
            {
                Column = "Id",
                Property = typeof(TestOrder).GetProperty("Id"),
                ClrType = typeof(int)
            };

            return new EntityMeta
            {
                ClrType = typeof(TestOrder),
                Table = "Orders",
                Key = keyAttr,
                Attrs = new List<AttrMeta>
                {
                    keyAttr,
                    new AttrMeta
                    {
                        Column = "CustomerId",
                        Property = typeof(TestOrder).GetProperty("CustomerId"),
                        ClrType = typeof(int)
                    },
                    new AttrMeta
                    {
                        Column = "Amount",
                        Property = typeof(TestOrder).GetProperty("Amount"),
                        ClrType = typeof(decimal)
                    },
                    new AttrMeta
                    {
                        Column = "OrderDate",
                        Property = typeof(TestOrder).GetProperty("OrderDate"),
                        ClrType = typeof(DateTime)
                    }
                },
                Relations = new List<RelationMeta>()
            };
        }

        private EntityMeta CreateCustomerMeta()
        {
            var keyAttr = new AttrMeta
            {
                Column = "Id",
                Property = typeof(TestCustomer).GetProperty("Id"),
                ClrType = typeof(int)
            };

            return new EntityMeta
            {
                ClrType = typeof(TestCustomer),
                Table = "Customers",
                Key = keyAttr,
                Attrs = new List<AttrMeta>
                {
                    keyAttr,
                    new AttrMeta
                    {
                        Column = "Name",
                        Property = typeof(TestCustomer).GetProperty("Name"),
                        ClrType = typeof(string)
                    },
                    new AttrMeta
                    {
                        Column = "Age",
                        Property = typeof(TestCustomer).GetProperty("Age"),
                        ClrType = typeof(int)
                    }
                },
                Relations = new List<RelationMeta>()
            };
        }

        [Fact]
        public void BetweenFilter_GeneratesBetweenCondition()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("Age", FilterOp.Between, new Tuple<object, object>(18, 65))
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("WHERE", sql);
            Assert.Contains("BETWEEN", sql);
            Assert.Contains("AND", sql);
            Assert.Equal(2, paramNames.Count);
            Assert.Equal("@p0", paramNames[0]);
            Assert.Equal("@p1", paramNames[1]);
        }

        [Fact]
        public void AggregateStatement_CountWithoutGroupBy_GeneratesSimpleCount()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Count, null);

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("SELECT COUNT(*)", sql);
            Assert.Contains("FROM \"Orders\"", sql);
            Assert.Empty(paramNames);
        }

        [Fact]
        public void AggregateStatement_SumWithoutGroupBy_GeneratesSumQuery()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Sum, "Amount");

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("SELECT SUM(\"Amount\")", sql);
            Assert.Contains("FROM \"Orders\"", sql);
            Assert.Empty(paramNames);
        }

        [Fact]
        public void AggregateStatement_CountWithGroupBy_GeneratesGroupByClause()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Count, null)
            {
                GroupByFields = new List<string> { "CustomerId" }
            };

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("COUNT(*), \"CustomerId\"", sql);
            Assert.Contains("GROUP BY \"CustomerId\"", sql);
            Assert.Empty(paramNames);
        }

        [Fact]
        public void AggregateStatement_SumWithGroupByAndFilter_GeneratesCompleteQuery()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Sum, "Amount")
            {
                Filter = new QuerySpec
                {
                    Filters = new List<Filter>
                    {
                        new Filter("CustomerId", FilterOp.Eq, 1)
                    }
                },
                GroupByFields = new List<string> { "CustomerId" }
            };

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("SELECT SUM(\"Amount\"), \"CustomerId\"", sql);
            Assert.Contains("WHERE", sql);
            Assert.Contains("CustomerId\" = @p0", sql);
            Assert.Contains("GROUP BY \"CustomerId\"", sql);
            Assert.Single(paramNames);
            Assert.Equal("@p0", paramNames[0]);
        }

        [Fact]
        public void AggregateStatement_WithHavingClause_GeneratesHavingCondition()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Sum, "Amount")
            {
                GroupByFields = new List<string> { "CustomerId" },
                Having = new QuerySpec
                {
                    Filters = new List<Filter>
                    {
                        new Filter("Amount", FilterOp.Gt, 100m)
                    }
                }
            };

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("GROUP BY", sql);
            Assert.Contains("HAVING", sql);
            Assert.Contains("Amount\" > @p0", sql);
            Assert.Single(paramNames);
        }

        [Fact]
        public void AggregateStatement_AvgAggregation_GeneratesAvgFunction()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Avg, "Amount");

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("SELECT AVG(\"Amount\")", sql);
            Assert.Contains("FROM \"Orders\"", sql);
        }

        [Fact]
        public void AggregateStatement_MinAggregation_GeneratesMinFunction()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Min, "Amount");

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("SELECT MIN(\"Amount\")", sql);
        }

        [Fact]
        public void AggregateStatement_MaxAggregation_GeneratesMaxFunction()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var request = new AggregateRequest(AggregateOp.Max, "Amount");

            // Act
            var sql = dialect.AggregateStatement(meta, request, out var paramNames);

            // Assert
            Assert.Contains("SELECT MAX(\"Amount\")", sql);
        }

        [Fact]
        public void BetweenWithTwoFilters_GeneratesBetweenAndEqualConditions()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateOrderMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("Amount", FilterOp.Between, new Tuple<object, object>(10m, 100m)),
                    new Filter("CustomerId", FilterOp.Eq, 5)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("BETWEEN", sql);
            Assert.Contains("AND", sql);
            Assert.Contains("CustomerId\" =", sql);
            Assert.Equal(3, paramNames.Count); // 2 for BETWEEN, 1 for Eq
        }
    }

    // Test model classes
    public class TestCustomer
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Age { get; set; }
    }

    public class TestOrder
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public decimal Amount { get; set; }
        public DateTime OrderDate { get; set; }
    }
}
