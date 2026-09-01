using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ModelEntities.CommonEntities;
using DapperCrud.Attribute;

namespace ModelEntities.SystemManageModel
{
    [Table("AppMembers")]
    public class AppMembersInfo : CrudCommonInfo
    {
        [Key]
        public Guid AppMemberID { get; set; }
        public string Category { get; set; }
        public string OrderCategory { get; set; }
        public int OrderPeople { get; set; }
        public string Photo { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Position { get; set; }
        public string Description { get; set; }
        public string SocialMedia { get; set; }
        [IgnoreAll]

        public Social SocialMediaList { get; set; }

    }
    public sealed class SummaryMember
    {
        public IEnumerable<AppMembersInfo> ListAppMembers { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
    }

    public class Social
    {
        public string Specialization { get; set; }
        public string Education { get; set; }
        public string Facebook { get; set; }
        public string Instagram { get; set; }
        public string Youtube { get; set; }
        public string Twitter { get; set; }
        public string Linkedin { get; set; }
        public string Whatsapp { get; set; }
        public string Viber { get; set; }
    }
}
