using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace CMSEngineV2.Tests.TestSupport
{
    // Drives the running application over HTTP. This is the only way to exercise the
    // Razor layer (Views/Page/Index.cshtml, _CmsNode.cshtml, _BrandingStyleVars.cshtml)
    // and the [Authorize] pipeline, neither of which is reachable from a unit test.
    //
    // Requires the site to be running. Start it with:
    //   dotnet run --project CMSEngineV2 --launch-profile https
    // and override the address with CMS_TEST_BASEURL if it is not on the default port.
    public sealed class LiveSiteFixture : IDisposable
    {
        public const string DefaultBaseUrl = "https://localhost:7222";

        private readonly HttpClientHandler handler;

        public string BaseUrl { get; }
        public HttpClient Anonymous { get; }
        public HttpClient NoRedirect { get; }
        public bool IsUp { get; }
        public string StartupError { get; }

        public LiveSiteFixture()
        {
            BaseUrl = (Environment.GetEnvironmentVariable("CMS_TEST_BASEURL") ?? DefaultBaseUrl).TrimEnd('/');

            handler = NewHandler(followRedirects: true);
            Anonymous = new HttpClient(handler) { BaseAddress = new Uri(BaseUrl + "/"), Timeout = TimeSpan.FromSeconds(30) };
            NoRedirect = new HttpClient(NewHandler(followRedirects: false))
            {
                BaseAddress = new Uri(BaseUrl + "/"), Timeout = TimeSpan.FromSeconds(30)
            };

            try
            {
                using var ping = Anonymous.GetAsync("").GetAwaiter().GetResult();
                IsUp = true;
            }
            catch (Exception ex)
            {
                IsUp = false;
                StartupError = ex.GetBaseException().Message;
            }
        }

        // The dev certificate is self-signed; this handler only ever talks to the local
        // instance named by BaseUrl.
        private static HttpClientHandler NewHandler(bool followRedirects) => new HttpClientHandler
        {
            AllowAutoRedirect = followRedirects,
            UseCookies = true,
            CookieContainer = new CookieContainer(),
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
        };

        public void RequireSite()
        {
            Assert.True(IsUp,
                $"The application must be running at {BaseUrl} for the end-to-end tests. " +
                $"Start it with: dotnet run --project CMSEngineV2 --launch-profile https  ({StartupError})");
        }

        // Signs in with the credentials in CMS_TEST_USER / CMS_TEST_PASSWORD and returns a
        // client carrying the auth cookie.
        public async Task<HttpClient> SignedInAsync()
        {
            var email = Environment.GetEnvironmentVariable("CMS_TEST_USER");
            var password = Environment.GetEnvironmentVariable("CMS_TEST_PASSWORD");
            Assert.False(string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password),
                "Set CMS_TEST_USER and CMS_TEST_PASSWORD to run the authenticated end-to-end tests.");

            var client = new HttpClient(NewHandler(followRedirects: true))
            {
                BaseAddress = new Uri(BaseUrl + "/"), Timeout = TimeSpan.FromSeconds(30)
            };

            using var response = await client.PostAsync("account/login", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["EmailID"] = email,
                    ["Password"] = password,
                    ["ReturnUrl"] = "/",
                }));

            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"login returned {(int)response.StatusCode}");
            Assert.DoesNotContain("Email or Password doesnot Match", body);
            return client;
        }

        public void Dispose()
        {
            Anonymous.Dispose();
            NoRedirect.Dispose();
        }
    }

    [CollectionDefinition("live site")]
    public sealed class LiveSiteCollection : ICollectionFixture<LiveSiteFixture> { }
}
