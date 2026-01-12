using System.Data;

namespace CrudFramework.Ado
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }

    public class DbConnectionFactory : IDbConnectionFactory
    {
        private readonly string _connectionString;
        private readonly System.Func<string, IDbConnection> _connectionFactory;

        public DbConnectionFactory(string connectionString, System.Func<string, IDbConnection> connectionFactory)
        {
            _connectionString = connectionString;
            _connectionFactory = connectionFactory;
        }

        public IDbConnection CreateConnection()
        {
            return _connectionFactory(_connectionString);
        }
    }
}
