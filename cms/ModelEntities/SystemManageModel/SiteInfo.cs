using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class SiteInfo : CommonInfo
    {
        public Guid AppId { get; set; }
        [Required]
        public string Email { get; set; }
        [Required]
        public string PhoneNumber { get; set; }
        public string Location { get; set; }
        public string City { get; set; } 
        public string PostalCode { get; set; }
        public string Country { get; set; }
        public string Logo { get; set; }
        public string SignatureImage { get; set; }
        public string UniversityLogo { get; set; }
        public string Facebook { get; set; }
        public string Linkedin { get; set; }
        public string Youtube { get; set; }
        public string Instagram { get; set; }
        //public string InstagramPageName { get; set; }
        public string Twitter { get; set; }
        public string Whatsapp { get; set; }
        public string Viber { get; set; }
        public string GoogleAnalytics { get; set; }
        public string WebsiteName { get; set; }
        public string Description { get; set; }
        public string TikTok { get; set; }
        public string HeadingColor { get; set; }
        public string NavColor { get; set; }
        public string NavTitleColor { get; set; }
        public string SecondNavColor { get; set; }
        public string ButtonColor { get; set; }
        public string ButtonFontColor { get; set; }
        public string BackgroundColor { get; set; }
        public string TitleColor { get; set; }
        public string IconColor { get; set; }
        public string GoogleMap { get; set; }
        public string GoogleApiKey { get; set; }
        public string GooglePlaceId { get; set; }
        public string PageId { get; set; }
        public string AccessToken { get; set; }
        public string HeadingFont { get; set; }
        public string BodyFont { get; set; }
    }
}
