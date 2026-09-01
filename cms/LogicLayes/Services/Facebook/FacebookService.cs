using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ModelEntities.SystemManageModel;
using Newtonsoft.Json;

namespace LogicLayes.Services.Facebook
{
    public class FacebookService : IFacebookService
    {
        private readonly IDbConnection _dbConnection;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FacebookService> _logger;

        public FacebookService(IDbConnection dbConnection, IConfiguration configuration, ILogger<FacebookService> logger)
        {
            _dbConnection = dbConnection;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> GetAccessTokenAsync(string code)
        {
            var tokenRequestUrl = $"https://graph.facebook.com/v20.0/oauth/access_token?client_id={_configuration["Facebook:AppId"]}&redirect_uri={_configuration["Facebook:RedirectUri"]}&client_secret={_configuration["Facebook:AppSecret"]}&code={code}";

            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(tokenRequestUrl);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Error retrieving access token: {errorContent}");
                }

                var content = await response.Content.ReadAsStringAsync();
                var tokenData = JsonConvert.DeserializeObject<FacebookTokenResponse>(content);
                return tokenData.AccessToken;
            }
        }

        public async Task<string> GetLongLivedTokenAsync(string shortLivedToken)
        {
            var longLivedTokenUrl = $"https://graph.facebook.com/v20.0/oauth/access_token?grant_type=fb_exchange_token&client_id={_configuration["Facebook:AppId"]}&client_secret={_configuration["Facebook:AppSecret"]}&fb_exchange_token={shortLivedToken}";

            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(longLivedTokenUrl);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Error retrieving long-lived access token: {errorContent}");
                }

                var content = await response.Content.ReadAsStringAsync();
                var tokenData = JsonConvert.DeserializeObject<FacebookTokenResponse>(content);
                return tokenData.AccessToken;
            }
        }

        public async Task<string> GetFacebookUserIdAsync(string accessToken)
        {
            var userInfoUrl = $"https://graph.facebook.com/me?access_token={accessToken}";

            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(userInfoUrl);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Error retrieving Facebook user ID: {errorContent}");
                }

                var content = await response.Content.ReadAsStringAsync();
                var userData = JsonConvert.DeserializeObject<FacebookUserResponse>(content);
                return userData.Id;
            }
        }

        public async Task<List<UserPage>> GetUserPagesAsync(string accessToken)
        {
            var pagesRequestUrl = $"https://graph.facebook.com/v20.0/me/accounts?access_token={accessToken}";

            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(pagesRequestUrl);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Error retrieving Facebook pages: {errorContent}");
                }

                var content = await response.Content.ReadAsStringAsync();
                var pagesData = JsonConvert.DeserializeObject<FacebookPagesResponse>(content);

                return pagesData.Data.Select(p => new UserPage
                {
                    PageId = p.Id,
                    PageName = p.Name,
                    PageAccessToken = p.AccessToken
                }).ToList();
            }
        }

        public async Task<List<FacebookPost>> GetPageFeedAsync(string pageAccessToken, string pageId)
        {
            var pageFeedUrl = $"https://graph.facebook.com/v20.0/{pageId}/feed?fields=id,message,created_time,attachments{{media}}&access_token={pageAccessToken}";

            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(pageFeedUrl);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Error retrieving page feed: {errorContent}");
                }

                var content = await response.Content.ReadAsStringAsync();
                var feedData = JsonConvert.DeserializeObject<FacebookResponse>(content);
                return feedData.Data;
            }
        }


        public async Task<bool> PostExistsAsync(string postId)
        {
            var query = "SELECT COUNT(1) FROM UserPosts WHERE PostId = @PostId";

            using (var command = new SqlCommand(query, (SqlConnection)_dbConnection))
            {
                command.Parameters.AddWithValue("@PostId", postId);

                _dbConnection.Open();
                var count = (int)await command.ExecuteScalarAsync();
                _dbConnection.Close();

                return count > 0;
            }
        }

        public async Task SaveUserAsync(User user)
        {
            var query = "INSERT INTO Users (FacebookUserId, AccessToken, LongLivedToken, TokenExpiryDate) " +
                        "VALUES (@FacebookUserId, @AccessToken, @LongLivedToken, @TokenExpiryDate)";

            using (var command = new SqlCommand(query, (SqlConnection)_dbConnection))
            {
                command.Parameters.AddWithValue("@FacebookUserId", user.FacebookUserId);
                command.Parameters.AddWithValue("@AccessToken", user.AccessToken);
                command.Parameters.AddWithValue("@LongLivedToken", user.LongLivedToken);
                command.Parameters.AddWithValue("@TokenExpiryDate", (object)user.TokenExpiryDate ?? DBNull.Value);

                _dbConnection.Open();
                await command.ExecuteNonQueryAsync();
                _dbConnection.Close();
            }
        }

        public async Task<User> GetUserAsync(string facebookUserId)
        {
            var query = "SELECT * FROM Users WHERE FacebookUserId = @FacebookUserId";
            using (var command = new SqlCommand(query, (SqlConnection)_dbConnection))
            {
                command.Parameters.AddWithValue("@FacebookUserId", facebookUserId);
                _dbConnection.Open();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (reader.Read())
                    {
                        var user = new User
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            FacebookUserId = reader.GetString(reader.GetOrdinal("FacebookUserId")),
                            AccessToken = reader.GetString(reader.GetOrdinal("AccessToken")),
                            LongLivedToken = reader.GetString(reader.GetOrdinal("LongLivedToken")),
                            TokenExpiryDate = reader.IsDBNull(reader.GetOrdinal("TokenExpiryDate"))
                                ? (DateTime?)null
                                : reader.GetDateTime(reader.GetOrdinal("TokenExpiryDate")),
                            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                        };
                        _dbConnection.Close();
                        return user;
                    }
                }

                _dbConnection.Close();
                return null;
            }
        }

        public async Task SaveUserPagesAsync(int userId, List<UserPage> pages)
        {
            foreach (var page in pages)
            {
                var query = "INSERT INTO UserPages (UserId, PageId, PageName, PageAccessToken) " +
                            "VALUES (@UserId, @PageId, @PageName, @PageAccessToken)";

                using (var command = new SqlCommand(query, (SqlConnection)_dbConnection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);
                    command.Parameters.AddWithValue("@PageId", page.PageId);
                    command.Parameters.AddWithValue("@PageName", page.PageName);
                    command.Parameters.AddWithValue("@PageAccessToken", page.PageAccessToken);

                    _dbConnection.Open();
                    await command.ExecuteNonQueryAsync();
                    _dbConnection.Close();
                }
            }
        }

        public class FacebookTokenResponse
        {
            [JsonProperty("access_token")]
            public string AccessToken { get; set; }

            [JsonProperty("expires_in")]
            public int ExpiresIn { get; set; }
        }

        public class FacebookPagesResponse
        {
            [JsonProperty("data")]
            public List<FacebookPageData> Data { get; set; }
        }

        public class FacebookPageData
        {
            [JsonProperty("id")]
            public string Id { get; set; }

            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("access_token")]
            public string AccessToken { get; set; }
        }

        public class FacebookResponse
        {
            [JsonProperty("data")]
            public List<FacebookPost> Data { get; set; }
        }

        public class FacebookUserResponse
        {
            [JsonProperty("id")]
            public string Id { get; set; }

            [JsonProperty("name")]
            public string Name { get; set; }
        }
    }
}
