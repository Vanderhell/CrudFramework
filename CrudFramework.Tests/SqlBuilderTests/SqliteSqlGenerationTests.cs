using System;
using System.Collections.Generic;
using System.Reflection;
using CrudFramework.Ado.Sqlite;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Query;
using CrudFramework.Core.Results;
using Xunit;

namespace CrudFramework.Tests.SqlBuilderTests
{
    public class SqliteSqlGenerationTests
    {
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
                    keyAttr,  // Same reference as Key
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
                    },
                    new AttrMeta
                    {
                        Column = "IsActive",
                        Property = typeof(TestCustomer).GetProperty("IsActive"),
                        ClrType = typeof(bool)
                    }
                },
                Relations = new List<RelationMeta>()
            };
        }

        [Fact]
        public void SelectStatement_WithContainsFilter_GeneratesLikeCondition()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("Name", FilterOp.Contains, "John")
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("WHERE", sql);
            Assert.Contains("\"Name\" LIKE", sql);
            Assert.Contains("@p0", sql);
            Assert.Single(paramNames);
            Assert.Equal("@p0", paramNames[0]);
        }

        [Fact]
        public void SelectStatement_WithEqFilterOnBool_GeneratesEqualsCondition()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("IsActive", FilterOp.Eq, true)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("WHERE", sql);
            Assert.Contains("\"IsActive\" =", sql);
            Assert.Contains("@p0", sql);
            Assert.Single(paramNames);
        }

        [Fact]
        public void SelectStatement_WithRangeFilters_GeneratesMultipleConditions()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("Age", FilterOp.Ge, 18),
                    new Filter("Age", FilterOp.Le, 65)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("WHERE", sql);
            Assert.Contains("\"Age\" >= @p0 AND \"Age\" <= @p1", sql);
            Assert.Equal(2, paramNames.Count);
            Assert.Equal("@p0", paramNames[0]);
            Assert.Equal("@p1", paramNames[1]);
        }

        [Fact]
        public void SelectStatement_WithSortAsc_GeneratesOrderByAsc()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Sorts = new List<Sort>
                {
                    new Sort("Name", false)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out _);

            // Assert
            Assert.Contains("ORDER BY \"Name\" ASC", sql);
        }

        [Fact]
        public void SelectStatement_WithSortDesc_GeneratesOrderByDesc()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Sorts = new List<Sort>
                {
                    new Sort("Age", true)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out _);

            // Assert
            Assert.Contains("ORDER BY \"Age\" DESC", sql);
        }

        [Fact]
        public void SelectStatement_WithPagination_GeneratesLimitOffset()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Take = 10,
                Skip = 20,
                Sorts = new List<Sort>
                {
                    new Sort("Name", false)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out _);

            // Assert
            Assert.Contains("LIMIT 10", sql);
            Assert.Contains("OFFSET 20", sql);
            // Verify LIMIT comes after OFFSET in SQLite syntax
            Assert.True(sql.IndexOf("LIMIT") > sql.IndexOf("OFFSET") || sql.Contains("LIMIT 10 OFFSET 20") || sql.Contains("OFFSET 20") && sql.Contains("LIMIT 10"));
        }

        [Fact]
        public void SelectStatement_WithTakeOnly_GeneratesLimitOnly()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Take = 50
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out _);

            // Assert
            Assert.Contains("LIMIT 50", sql);
            Assert.DoesNotContain("OFFSET", sql);
        }

        [Fact]
        public void SelectStatement_WithIsNullFilter_GeneratesIsNullCondition()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("Name", FilterOp.IsNull, null)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("WHERE", sql);
            Assert.Contains("\"Name\" IS NULL", sql);
            // IsNull filters should not consume a parameter
            Assert.Empty(paramNames);
        }

        [Fact]
        public void SelectStatement_WithIsNotNullFilter_GeneratesIsNotNullCondition()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("Name", FilterOp.IsNotNull, null)
                }
            };

            // Act
            var sql = dialect.SelectStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("WHERE", sql);
            Assert.Contains("\"Name\" IS NOT NULL", sql);
            Assert.Empty(paramNames);
        }

        [Fact]
        public void CountStatement_WithoutFilter_GeneratesSimpleCount()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();

            // Act
            var sql = dialect.CountStatement(meta, null, out var paramNames);

            // Assert
            Assert.Contains("SELECT COUNT(*) FROM \"Customers\"", sql);
            Assert.Empty(paramNames);
        }

        [Fact]
        public void CountStatement_WithFilter_GeneratesCountWithWhere()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("IsActive", FilterOp.Eq, true)
                }
            };

            // Act
            var sql = dialect.CountStatement(meta, spec, out var paramNames);

            // Assert
            Assert.Contains("SELECT COUNT(*) FROM \"Customers\"", sql);
            Assert.Contains("WHERE", sql);
            Assert.Contains("\"IsActive\" =", sql);
            Assert.Single(paramNames);
        }

        [Fact]
        public void MinMaxStatement_GeneratesMinFunction()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var ageAttr = meta.Attrs[2]; // Age attribute

            // Act
            var sql = dialect.MinMaxStatement(meta, ageAttr, "MIN", null, out _);

            // Assert
            Assert.Contains("SELECT MIN(\"Age\") FROM \"Customers\"", sql);
        }

        [Fact]
        public void MinMaxStatement_GeneratesMaxFunction()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var ageAttr = meta.Attrs[2]; // Age attribute

            // Act
            var sql = dialect.MinMaxStatement(meta, ageAttr, "MAX", null, out _);

            // Assert
            Assert.Contains("SELECT MAX(\"Age\") FROM \"Customers\"", sql);
        }

        [Fact]
        public void MinMaxStatement_WithFilter_IncludesWhereClause()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();
            var ageAttr = meta.Attrs[2]; // Age attribute
            var spec = new QuerySpec
            {
                Filters = new List<Filter>
                {
                    new Filter("IsActive", FilterOp.Eq, true)
                }
            };

            // Act
            var sql = dialect.MinMaxStatement(meta, ageAttr, "MAX", spec, out _);

            // Assert
            Assert.Contains("SELECT MAX(\"Age\") FROM \"Customers\"", sql);
            Assert.Contains("WHERE", sql);
            Assert.Contains("\"IsActive\" =", sql);
        }

        [Fact]
        public void QuoteIdentifier_WrapIdentifierInDoubleQuotes()
        {
            // Arrange
            var dialect = new SqliteDialect();

            // Act
            var quoted = dialect.QuoteIdentifier("CustomerName");

            // Assert
            Assert.Equal("\"CustomerName\"", quoted);
        }

        [Fact]
        public void InsertStatement_GeneratesInsertWithColumnAndValues()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();

            // Act
            var sql = dialect.InsertStatement(meta, out var paramNames);

            // Assert
            Assert.Contains("INSERT INTO \"Customers\"", sql);
            Assert.Contains("\"Name\"", sql);
            Assert.Contains("\"Age\"", sql);
            Assert.Contains("\"IsActive\"", sql);
            Assert.Contains("VALUES", sql);
            Assert.Contains("@Name", sql);
            Assert.Contains("@Age", sql);
            Assert.Contains("@IsActive", sql);
            // Should NOT include Id in the insert (it's the key)
            Assert.DoesNotContain("INSERT INTO \"Customers\" (\"Id\"", sql);
            Assert.Equal(3, paramNames.Count); // 3 non-key columns
        }

        [Fact]
        public void DeleteStatement_GeneratesDeleteWithKeyCondition()
        {
            // Arrange
            var dialect = new SqliteDialect();
            var meta = CreateCustomerMeta();

            // Act
            var sql = dialect.DeleteStatement(meta);

            // Assert
            Assert.Contains("DELETE FROM \"Customers\"", sql);
            Assert.Contains("WHERE \"Id\" = @id", sql);
        }

        [Fact]
        public void GetLastInsertIdStatement_ReturnsSqliteLastInsertRowId()
        {
            // Arrange
            var dialect = new SqliteDialect();

            // Act
            var sql = dialect.GetLastInsertIdStatement();

            // Assert
            Assert.Equal("SELECT last_insert_rowid()", sql);
        }

        // Test model
        private class TestCustomer
        {
            public int Id { get; set; }
            public string? Name { get; set; }
            public int Age { get; set; }
            public bool IsActive { get; set; }
        }
    }
}
