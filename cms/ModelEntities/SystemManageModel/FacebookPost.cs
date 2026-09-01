using System;
using System.Collections.Generic;

namespace ModelEntities.SystemManageModel
{
    public class FacebookPost
    {
        public string Id { get; set; }
        public string Message { get; set; }
        public AttachmentData Attachments { get; set; }
        public DateTime CreatedTime { get; set; }
    }

    public class AttachmentData
    {
        public List<Attachment> Data { get; set; }
    }

    public class Attachment
    {
        public Media Media { get; set; }
        public string MediaType { get; set; }  // Used for media type like image, video, etc.
    }

    public class Media
    {
        public ImageData Image { get; set; }  // For image source URL
        public string Source { get; set; }    // For video source URL
    }

    public class ImageData
    {
        public string Src { get; set; }  // Image URL source
    }

    public class FacebookResponse
    {
        public List<FacebookPost> Data { get; set; }
    }

    public class User
    {
        public int Id { get; set; }
        public string FacebookUserId { get; set; }
        public string AccessToken { get; set; }
        public string LongLivedToken { get; set; }
        public DateTime? TokenExpiryDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public List<UserPage> UserPages { get; set; }
    }

    public class UserPost
    {
        public int Id { get; set; }
        public int PageId { get; set; }
        public string PostId { get; set; }
        public string Message { get; set; }
    }

    public class UserPage
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; }
        public string PageId { get; set; }
        public string PageName { get; set; }
        public string PageAccessToken { get; set; } 
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public List<UserPost> UserPosts { get; set; }
    }
}
