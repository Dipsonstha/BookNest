using DapperCrud.Data;
using DapperCrud.ENUM;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using Xunit;

namespace CMSEngineV2.Tests.TestSupport
{
    // Stands DapperCrud's static factory up outside the web host so services that do
    // `new CrudService<T>()` internally can be exercised against the same database the
    // application uses. The connection string is read from the app's own
    // appsettings.json, so these tests can never silently point somewhere else.
    public sealed class DatabaseFixture : IDisposable
    {
        public string ConnectionString { get; }

        public DatabaseFixture()
        {
            var appSettings = FindAppSettings();
            var configuration = new ConfigurationBuilder()
                .AddJsonFile(appSettings, optional: false)
                .Build();

            ConnectionString = configuration.GetConnectionString("DatabaseConnection");
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                throw new InvalidOperationException($"No DatabaseConnection in {appSettings}");
            }

            // The SQLHelper stack (used by AppSettings/branding) does not go through DI:
            // GetAppSetting builds its own ConfigurationBuilder from
            // Directory.GetCurrentDirectory(). Point the process at the web project so it
            // resolves the same file, exactly as it does when the app is running.
            Directory.SetCurrentDirectory(Path.GetDirectoryName(appSettings));

            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<IWebHostEnvironment>(new TestHostEnvironment());
            DatabaseFactories.SetFactory(Dialect.SQLServer, services.BuildServiceProvider());
        }

        private static string FindAppSettings()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "CMSEngineV2", "appsettings.json");
                if (File.Exists(candidate)) { return candidate; }
                dir = dir.Parent;
            }
            throw new FileNotFoundException("Could not locate CMSEngineV2/appsettings.json above " + AppContext.BaseDirectory);
        }

        // Raw escape hatch for setup/teardown that has no CrudService equivalent
        // (hard deletes of rows a test created, reading a column as-stored).
        public T Scalar<T>(string sql, Action<SqlCommand> bind = null)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            bind?.Invoke(cmd);
            var value = cmd.ExecuteScalar();
            return value == null || value == DBNull.Value ? default : (T)Convert.ChangeType(value, typeof(T));
        }

        public int Execute(string sql, Action<SqlCommand> bind = null)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            bind?.Invoke(cmd);
            return cmd.ExecuteNonQuery();
        }

        public List<Dictionary<string, object>> Rows(string sql, Action<SqlCommand> bind = null)
        {
            var result = new List<Dictionary<string, object>>();
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            bind?.Invoke(cmd);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var row = new Dictionary<string, object>();
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }
                result.Add(row);
            }
            return result;
        }

        public void Dispose() { }

        private sealed class TestHostEnvironment : IWebHostEnvironment
        {
            public TestHostEnvironment()
            {
                ContentRootPath = Path.Combine(Path.GetTempPath(), "CMSEngineV2.Tests");
                Directory.CreateDirectory(ContentRootPath);
                WebRootPath = ContentRootPath;
                ContentRootFileProvider = new PhysicalFileProvider(ContentRootPath);
                WebRootFileProvider = ContentRootFileProvider;
                ApplicationName = "CMSEngineV2.Tests";
                EnvironmentName = "Test";
            }

            public string WebRootPath { get; set; }
            public IFileProvider WebRootFileProvider { get; set; }
            public string ApplicationName { get; set; }
            public IFileProvider ContentRootFileProvider { get; set; }
            public string ContentRootPath { get; set; }
            public string EnvironmentName { get; set; }
        }
    }

    [CollectionDefinition("database")]
    public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture> { }
}
