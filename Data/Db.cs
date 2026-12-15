using System.Configuration;
using System.Data.EntityClient;
using System.Data.SqlClient;

namespace ShoeStore.Data
{
    public static class Db
    {
        public static string ConnectionString
        {
            get
            {
                var settings = ConfigurationManager.ConnectionStrings["ShoeStoreEntities"];
                var entityConnection = new EntityConnectionStringBuilder(settings.ConnectionString);
                return entityConnection.ProviderConnectionString;
            }
        }

        public static SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }
    }
}
