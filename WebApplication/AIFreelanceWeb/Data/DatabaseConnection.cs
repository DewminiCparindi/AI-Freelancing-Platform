using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;

namespace AIFreelanceWeb.Data
{
    public class DatabaseConnection
    {
        private readonly string _connectionString;

        public DatabaseConnection(IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("AIFreelanceDb")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

        public SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }
    }
}