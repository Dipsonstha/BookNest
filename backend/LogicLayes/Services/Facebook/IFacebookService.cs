using System.Collections.Generic;
using System.Threading.Tasks;
using ModelEntities.SystemManageModel;

namespace LogicLayes.Services.Facebook
{
    public interface IFacebookService
    {
        Task<string> GetAccessTokenAsync(string code);
        Task<string> GetLongLivedTokenAsync(string shortLivedToken);
        Task<string> GetFacebookUserIdAsync(string accessToken);
        Task<List<UserPage>> GetUserPagesAsync(string accessToken);
        Task<List<FacebookPost>> GetPageFeedAsync(string pageAccessToken, string pageId);
        Task SaveUserAsync(User user);
        Task<User> GetUserAsync(string facebookUserId);
        Task SaveUserPagesAsync(int userId, List<UserPage> pages);

 
        Task<bool> PostExistsAsync(string postId);
        
    }


}
