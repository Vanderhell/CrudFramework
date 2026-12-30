using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CrudFramework.Ado;
using CrudFramework.Ado.Sqlite;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Query;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CrudFramework.Tests
{
    public class AdoEntityStoreTests
    {
        private sealed class Person
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public int Age { get; set; }
        }

        [Fact]
        public async Task StoreUsesIdsAndFilterValuesAndReturnsGeneratedKey()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
            try
            {
                var connectionString = "Data Source=" + path + ";Pooling=False";
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = "CREATE TABLE People (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Age INTEGER NOT NULL); INSERT INTO People(Name, Age) VALUES ('Ada', 36), ('Linus', 55); CREATE TABLE Child (ParentId INTEGER, Amount INTEGER, Label TEXT); INSERT INTO Child VALUES (2, 10, 'first'), (2, 50, 'second'), (2, 100, 'second%literal'), (1, 200, 'other');";
                        command.ExecuteNonQuery();
                    }
                }

                var id = new AttrMeta { Column = "Id", Property = typeof(Person).GetProperty(nameof(Person.Id)), ClrType = typeof(int) };
                var meta = new EntityMeta
                {
                    ClrType = typeof(Person), Table = "People", Key = id,
                    Attrs = new List<AttrMeta>
                    {
                        id,
                        new AttrMeta { Column = "Name", Property = typeof(Person).GetProperty(nameof(Person.Name)), ClrType = typeof(string) },
                        new AttrMeta { Column = "Age", Property = typeof(Person).GetProperty(nameof(Person.Age)), ClrType = typeof(int) }
                    },
                    Relations = new List<RelationMeta>()
                };
                var sqlServer = new CrudFramework.Ado.SqlServer.SqlServerDialect();
                Assert.Contains("COUNT_BIG(*)", sqlServer.CountStatement(meta, null, out _));
                var builder = new CrudFramework.Ado.Sql.SqlBuilder(sqlServer, meta);
                var insert = builder.BuildInsertWithGeneratedKey(out _);
                Assert.Contains("INSERT INTO [People]", insert);
                Assert.EndsWith("; SELECT SCOPE_IDENTITY()", insert);

                var store = new AdoEntityStore<Person>(new SqliteConnectionFactory(connectionString), meta, new SqliteDialect());

                Assert.Equal("Linus", (await store.GetById(2)).Name);
                var filtered = await store.List(new QuerySpec { Filters = new List<Filter> { new Filter("Age", FilterOp.Gt, 40) } });
                Assert.Single(filtered);
                Assert.Equal("Linus", filtered[0].Name);
                Assert.Equal(1, await store.Count(new QuerySpec { Filters = new List<Filter> { new Filter("Age", FilterOp.Gt, 40) } }));
                Assert.Equal(55, await store.Max(p => p.Age, new QuerySpec { Filters = new List<Filter> { new Filter("Age", FilterOp.Gt, 40) } }));

                var include = new IncludeRequest("Child", null, "ParentId")
                {
                    Filter = new QuerySpec { Filters = new List<Filter> { new Filter("Amount", FilterOp.Gt, 50) } }
                };
                var withChildren = await store.GetWithIncludes(2, new List<IncludeRequest> { include });
                Assert.Single(withChildren.Includes["Child"]);
                Assert.Equal(100L, Convert.ToInt64(withChildren.Includes["Child"][0]["Amount"]));
                include.Filter.Filters[0] = new Filter("Amount", FilterOp.Between, Tuple.Create<object, object>(50, 100));
                withChildren = await store.GetWithIncludes(2, new List<IncludeRequest> { include });
                Assert.Equal(2, withChildren.Includes["Child"].Count);
                include.Filter.Filters[0] = new Filter("Amount", FilterOp.In, new[] { 10, 100, 200 });
                withChildren = await store.GetWithIncludes(2, new List<IncludeRequest> { include });
                Assert.Equal(2, withChildren.Includes["Child"].Count);
                include.Filter.Filters[0] = new Filter("Label", FilterOp.Contains, "%lit");
                withChildren = await store.GetWithIncludes(2, new List<IncludeRequest> { include });
                Assert.Single(withChildren.Includes["Child"]);
                Assert.Equal(100L, Convert.ToInt64(withChildren.Includes["Child"][0]["Amount"]));

                var saved = new Person { Name = "Grace", Age = 41 };
                var saveResult = await store.Save(saved);
                Assert.True(saveResult.Ok);
                Assert.True(saved.Id > 0);
                Assert.Equal("Grace", (await store.GetById(saved.Id)).Name);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
