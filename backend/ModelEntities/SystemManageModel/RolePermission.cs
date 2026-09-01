using DapperCrud.Attribute;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    [Table("RolePermission")]
    public class RolePermission
    {
        public int Id { get; set; }
        public int AppControllerUrlId { get; set; }
        public int RoleId { get; set; }
        public bool HavePermission { get; set; }
        [IgnoreAll]
        public string ActionUrl { get; set; }

        [IgnoreAll]
        public string RouteUrl { get; set; }
        [IgnoreAll]
        public string FriendlyUrl { get; set; }
        [IgnoreAll]
        public string ControllerName { get; set; }
        [IgnoreAll]
        public string ControllerId { get; set; }

    }
    //public class RoleManageModel : CommonInfo
    //{
    //    public string ControllerName { get; set; }
    //    public int ControllerID { get; set; }
    //    public bool IsActive { get; set; }
    //    //public bool IsDeleted { get; set; }/////
    //    /// public int RoleID { get; set; }
    //    public bool Type { get; set; }
    //    public int ACLKeyID { get; set; }
    //    public string DisplayName { get; set; }
    //    public string URl { get; set; }
    //    public bool Status { get; set; }
    //    public long RoleACLID { get; set; }
    //    public int GeneralID { get; set; }
    //    //public int RoleID { get; set; }
    //    public string GeneralRoleName { get; set; }
    //}
    public sealed class RolePermissionViewModel
    {
        public IEnumerable<RoleManageModel> ListRoleManageModel { get; set; }
        public RolePermissionViewModel()
        {
            this.ListRoleManageModel = new HashSet<RoleManageModel>();
        }
        public RolePermissionViewModel(IEnumerable<RoleManageModel> objlistRolemanagemodel)
        {
            this.ListRoleManageModel = objlistRolemanagemodel;
        }
        public RoleManageModel[] RoleManageArray
        {
            get { return ListRoleManageModel.ToArray(); }
        }
    }

}
