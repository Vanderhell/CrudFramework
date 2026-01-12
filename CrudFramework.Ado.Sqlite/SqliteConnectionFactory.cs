using System.Data;
using Microsoft.Data.Sqlite;
using CrudFramework.Ado;

namespace CrudFramework.Ado.Sqlite
{
    public class SqliteConnectionFactory : IDbConnectionFactory
    {
        private readonly string _connectionString;

        public SqliteConnectionFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public IDbConnection CreateConnection()
        {
            return new SqliteConnection(_connectionString);
        }
    }
}
