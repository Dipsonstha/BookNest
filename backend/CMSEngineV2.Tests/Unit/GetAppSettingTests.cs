using CommonServices.AppSettings;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    /// <summary>
    /// Configuration resolution (audit E-15).
    ///
    /// GetAppSetting is on the path of every database call in the application, via
    /// ConnectionDataProvider. It used to build its own configuration from
    /// Directory.GetCurrentDirectory(), which is not the content root under IIS, as a
    /// Windows service, or when the process is started from another folder - and which
    /// made environment variables and user-secrets invisible, leaving secrets nowhere to
    /// live but the JSON file.
    ///
    /// These tests pin the behaviour that replaced it: the host supplies configuration
    /// once, and every value is read from that.
    /// </summary>
    [Collection("Configuration")]
    public sealed class GetAppSettingTests : IDisposable
    {
        private static IConfiguration Build(Dictionary<string, string> values) =>
            new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        public void Dispose() => GetAppSetting.ResetConfiguration();

        [Fact]
        public void Reads_the_connection_string_from_the_supplied_configuration()
        {
            GetAppSetting.UseConfiguration(Build(new Dictionary<string, string>
            {
                ["ConnectionStrings:DatabaseConnection"] = "Server=configured;Database=x;",
            }));

            Assert.Equal("Server=configured;Database=x;", new GetAppSetting().ConnectionString);
        }

        [Fact]
        public void Reads_encryption_settings_from_the_supplied_configuration()
        {
            GetAppSetting.UseConfiguration(Build(new Dictionary<string, string>
            {
                ["EncryptionConfig:PassPhrase"] = "a-configured-pass-phrase",
                ["EncryptionConfig:SaltValue"] = "a-configured-salt",
                ["EncryptionConfig:PasswordIterations"] = "150000",
            }));

            var encryption = new GetAppSetting().GetEncryption();

            Assert.Equal("a-configured-pass-phrase", encryption.PassPhrase);
            Assert.Equal("a-configured-salt", encryption.SaltValue);
            Assert.Equal("150000", encryption.PasswordIterations);
        }

        [Fact]
        public void Reads_captcha_settings_from_the_supplied_configuration()
        {
            GetAppSetting.UseConfiguration(Build(new Dictionary<string, string>
            {
                ["captach:sitekey"] = "site-key",
                ["captach:secert"] = "secret-key",
            }));

            var captcha = new GetAppSetting().GetCaptach();

            Assert.Equal("site-key", captcha.SiteKey);
            Assert.Equal("secret-key", captcha.Secrect);
        }

        [Fact]
        public void An_environment_variable_can_supply_a_secret_without_touching_appsettings_json()
        {
            // The point of routing through the host's configuration: deployed environments
            // set ConnectionStrings__DatabaseConnection and no secret needs to be written
            // to a file at all. Previously this value was unreachable.
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["ConnectionStrings:DatabaseConnection"] = "Server=from-json;",
                })
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["ConnectionStrings:DatabaseConnection"] = "Server=from-environment;",
                })
                .Build();

            GetAppSetting.UseConfiguration(configuration);

            Assert.Equal("Server=from-environment;", new GetAppSetting().ConnectionString);
        }

        [Fact]
        public void An_explicit_configuration_can_be_passed_without_any_global_state()
        {
            var settings = new GetAppSetting(Build(new Dictionary<string, string>
            {
                ["ConnectionStrings:DatabaseConnection"] = "Server=explicit;",
            }));

            Assert.Equal("Server=explicit;", settings.ConnectionString);
        }

        [Fact]
        public void Does_not_depend_on_the_current_working_directory()
        {
            GetAppSetting.UseConfiguration(Build(new Dictionary<string, string>
            {
                ["ConnectionStrings:DatabaseConnection"] = "Server=configured;",
            }));

            var original = Environment.CurrentDirectory;
            try
            {
                // Somewhere with no appsettings.json. The old implementation threw here.
                Environment.CurrentDirectory = System.IO.Path.GetTempPath();
                Assert.Equal("Server=configured;", new GetAppSetting().ConnectionString);
            }
            finally
            {
                Environment.CurrentDirectory = original;
            }
        }
    }
}
