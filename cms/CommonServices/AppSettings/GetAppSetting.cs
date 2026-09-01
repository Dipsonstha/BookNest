using CommonServices.DataHandling;
using Microsoft.Extensions.Configuration;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CommonServices.AppSettings
{
    /// <summary>
    /// Reads application configuration for the parts of the stack that are constructed with
    /// <c>new</c> rather than resolved from the container.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This type previously built its own <see cref="ConfigurationBuilder"/> from
    /// <see cref="Directory.GetCurrentDirectory"/> on every instantiation. That had three
    /// consequences, and every database call in the application goes through it via
    /// <c>ConnectionDataProvider</c>:
    /// </para>
    /// <list type="number">
    /// <item>The working directory is not the content root when the app is hosted under IIS,
    /// run as a Windows service, or started from another folder, so configuration silently
    /// failed to load and the process could not reach the database.</item>
    /// <item>It bypassed the host's configuration entirely - environment variables,
    /// user-secrets and appsettings.{Environment}.json overrides were all invisible here,
    /// so secrets had nowhere to live except the JSON file itself.</item>
    /// <item>It read and parsed the same file twice per instantiation.</item>
    /// </list>
    /// <para>
    /// The host now calls <see cref="UseConfiguration"/> once at start-up and this type uses
    /// the real, fully composed configuration. The file-probing path is retained only as a
    /// fallback for code paths that run outside the host (notably the test fixtures), and it
    /// now prefers <see cref="AppContext.BaseDirectory"/> - where the application's own
    /// appsettings.json actually sits - before falling back to the working directory.
    /// </para>
    /// </remarks>
    public class GetAppSetting
    {
        private static IConfiguration sharedConfiguration;
        private static readonly object FallbackLock = new object();
        private static IConfiguration cachedFallback;

        public readonly string _connectionString = string.Empty;
        public readonly string appsettinguse = string.Empty;

        private readonly IConfiguration AllData;

        /// <summary>
        /// Supplies the host's composed configuration. Called once during start-up, before
        /// any data provider is constructed.
        /// </summary>
        public static void UseConfiguration(IConfiguration configuration)
        {
            sharedConfiguration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        /// <summary>Clears the shared configuration. Intended for tests.</summary>
        public static void ResetConfiguration()
        {
            sharedConfiguration = null;
        }

        public GetAppSetting()
        {
            AllData = sharedConfiguration ?? BuildFallbackConfiguration();
            appsettinguse = AllData.GetSection("Appsetting").Value ?? string.Empty;
        }

        /// <summary>Explicit configuration, for tests and for callers that already have one.</summary>
        public GetAppSetting(IConfiguration configuration)
        {
            AllData = configuration ?? throw new ArgumentNullException(nameof(configuration));
            appsettinguse = AllData.GetSection("Appsetting").Value ?? string.Empty;
        }

        public IConfiguration Configuration => AllData;

        private static IConfiguration BuildFallbackConfiguration()
        {
            if (cachedFallback != null)
            {
                return cachedFallback;
            }

            lock (FallbackLock)
            {
                if (cachedFallback != null)
                {
                    return cachedFallback;
                }

                // AppContext.BaseDirectory is where the built application and its
                // appsettings.json live, and is correct regardless of working directory.
                // The working directory is tried second so that existing callers which
                // deliberately set it (the test fixtures) keep working unchanged.
                foreach (var root in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                {
                    if (string.IsNullOrEmpty(root))
                    {
                        continue;
                    }

                    var candidate = Path.Combine(root, "appsettings.json");
                    if (!File.Exists(candidate))
                    {
                        continue;
                    }

                    cachedFallback = new ConfigurationBuilder()
                        .SetBasePath(root)
                        .AddJsonFile("appsettings.json", optional: false)
                        .AddEnvironmentVariables()
                        .Build();
                    return cachedFallback;
                }

                throw new InvalidOperationException(
                    "Application configuration has not been initialised and no appsettings.json " +
                    $"was found in '{AppContext.BaseDirectory}' or '{Directory.GetCurrentDirectory()}'. " +
                    "Call GetAppSetting.UseConfiguration(configuration) during start-up.");
            }
        }

        public string ConnectionString
        {
            get => AllData.GetSection("ConnectionStrings").GetSection("DatabaseConnection").Value;
        }

        public EncryptionConfig GetEncryption()
        {
            IConfiguration cIC = AllData.GetSection("EncryptionConfig");
            EncryptionConfig encryptionConfig = new EncryptionConfig()
            {
                PassPhrase = cIC.GetSection("PassPhrase").Value,
                SaltValue = cIC.GetSection("SaltValue").Value,
                HashAlgorithm = cIC.GetSection("HashAlgorithm").Value,
                PasswordIterations = cIC.GetSection("PasswordIterations").Value,
                InitVector = cIC.GetSection("InitVector").Value,
                KeySize = cIC.GetSection("KeySize").Value,
                SecretKey = cIC.GetSection("SecretKey").Value,
            };
            return encryptionConfig;
        }

        public Captach GetCaptach()
        {
            IConfiguration cIC = AllData.GetSection("captach");
            Captach encryptionConfig = new Captach()
            {
                SiteKey = cIC.GetSection("sitekey").Value,
                Secrect = cIC.GetSection("secert").Value,
            };
            return encryptionConfig;
        }
    }
}
