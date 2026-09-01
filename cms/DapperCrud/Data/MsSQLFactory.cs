using DapperCrud.ENUM;
using DapperCrud.InterfaceCRUD;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text;

namespace DapperCrud.Data
{
    public class MsSQLFactory : IDatabaseFactory
    {
        public IDbConnection Db { get; set; }
        public Dialect Dialect => Dialect.SQLServer;

        public QueryBuilder QueryBuilder { get; }

        private readonly string _connectionString;

        public IDbConnection GetConnection()
        {
            var Db = new SqlConnection(_connectionString);
            return Db;
        }
        //in appsetting file
        //      "DBInfo": {
        //  "Name": "coresample",
        //  "ConnectionString": "User ID=postgres;Password=xxxxxx;Host=localhost;Port=5432;Database=coresample;Pooling=true;"
        //}
        public MsSQLFactory(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            //IConfiguration configuration
            // connectionString = configuration.GetValue<string>("DBInfo:ConnectionString");
            _connectionString = configuration.GetConnectionString("DatabaseConnection");// ConfigurationManager.ConnectionStrings[connectionStringName].ToString();
            var Db = new SqlConnection(_connectionString);
            QueryBuilder = new MsSqlQueryBuilder(new MsSQLTemplate());
            var hostingenv = serviceProvider.GetService<IWebHostEnvironment>();
            DbLogger = new DbLogger(hostingenv, new DefaultDbLoggerSetting());
        }

        public void Dispose()
        {
            if (Db.State == ConnectionState.Open)
                Db.Close();
            Db.Dispose();
        }

        public ILogger DbLogger { get; set; }
    }
}
