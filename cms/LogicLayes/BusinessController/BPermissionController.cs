using CommonServices.DataHandling;
using LogicLayes.DataProvider;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class BPermissionController
    {
        public async Task ActionNameSave(List<ControllerActionInfo> lstControllerActions, Guid UserID)
        {
            RoleManageModel objRoleManageModel = new RoleManageModel();
            List<string> list = new List<string>();
            string con = string.Empty;
            foreach (var item in lstControllerActions)
            {
                if (item.Controller == "Base" || item.Controller == "FileUpload")
                {
                    list.Add(item.Action);
                }
            }
            AppPermissionProvider objAppPermissionProvider = new AppPermissionProvider();
            foreach (var item in lstControllerActions)
            {
                if (item.Controller != "Base" && item.Controller != "Account")
                {
                    if (!list.Contains(item.Action))
                    {
                        if (item.Controller != con)
                        {
                            con = item.Controller;
                            objRoleManageModel.ControllerName = item.Controller;
                            objRoleManageModel.ControllerID = 0;
                            objRoleManageModel.UserID = UserID;
                            var data = await objAppPermissionProvider.ActionNameSave(objRoleManageModel);
                            objRoleManageModel.ControllerID = data.ControllerID;
                        }
                        objRoleManageModel.DisplayName = item.Action;
                        objRoleManageModel.URl = "/" + item.Controller + "/" + item.Action;
                        objRoleManageModel.UserID = UserID;
                        await objAppPermissionProvider.SavePath(objRoleManageModel);
                    }
                }
            }
        }
        public async Task SavePermission(RoleManageModel[] RoleManageArray, Guid UserID)
        {
            List<RoleManageModel> lst = new List<RoleManageModel>();
            foreach (var item in RoleManageArray)
            {
                if (!lst.Where(x => x.ACLKeyID == item.ACLKeyID).Any())
                {
                    lst.Add(item);
                }
                else
                {
                    var objrolemanger = lst.Where(x => x.ACLKeyID == item.ACLKeyID).FirstOrDefault();
                    if (lst.Where(x => x.ACLKeyID == item.ACLKeyID).Any())
                    {
                        if (!objrolemanger.Type && item.Type)
                        {
                            objrolemanger.Type = item.Type;
                        }
                    }
                }
            }
            RoleManageArray = lst.ToArray();
            await new AppPermissionProvider().SavePermission(RoleManageArray, UserID, DateTime.UtcNow);
            ///await GetListPermission();
        }
        public async Task<List<RoleManageModel>> ShowPermission(int roleID)
        {
            IList<RoleManageModel> roleManageModels = await new AppPermissionProvider().ShowPermission(roleID);
            if (roleManageModels == null || roleManageModels.Count==0)
            {
                return new List<RoleManageModel>();
            }
            return roleManageModels.ToList();
        }
        public async Task<bool> SavePath(RoleManageModel objRoleManageModel, Guid UserID)
        {
            objRoleManageModel.AddedBy = UserID;
            return await new AppPermissionProvider().SavePath(objRoleManageModel);
        }
        public async Task<RoleManageModel> ActionNameSave(RoleManageModel objRoleManageModel, Guid UserID)
        {
            objRoleManageModel.AddedBy = UserID;
            return await new AppPermissionProvider().ActionNameSave(objRoleManageModel);
        }
        public async Task PermissionGroupDelete(DeleteModelInfo objDeleteModelInfo, Guid DeletedBy)
        {
            objDeleteModelInfo.DeletedBy = DeletedBy;
            await new AppPermissionProvider().PermissionGroupDelete(objDeleteModelInfo);
        }
        public async Task<PermissionGroupInfo> GetPermissionInfoByID(int PermissionID)
        {
            var lstpath = await new BPermissionController().ShowPermission(0);
            PermissionGroupInfo objPermissionGroupInfo = await new AppPermissionProvider().GetPermissionInfoByID(PermissionID);
            if (objPermissionGroupInfo != null && !string.IsNullOrEmpty(objPermissionGroupInfo.UrlID))
            {
                objPermissionGroupInfo.UrlIDs = StringManuplation.StringToArrayInt(objPermissionGroupInfo.UrlID);
            }
            if (objPermissionGroupInfo == null)
            {
                objPermissionGroupInfo=new PermissionGroupInfo();
                objPermissionGroupInfo.ListRoleManageModel = lstpath;
            }
            return objPermissionGroupInfo;
        }
        public async Task PermissionGroupUpdate(PermissionGroupInfo objPermissionGroupInfo, Guid AddedBy)
        {
            objPermissionGroupInfo.AddedBy = AddedBy;
            objPermissionGroupInfo.UrlID = StringManuplation.ArrayToString(objPermissionGroupInfo.UrlIDs);
            await new AppPermissionProvider().PermissionGroupUpdate(objPermissionGroupInfo);
        }
        public async Task<SummaryPermissionGroup> PermissionGroupList(FilterInfo objFilter)
        {
            SummaryPermissionGroup objSummaryPermissionGroup = new SummaryPermissionGroup();
            if (objFilter == null)
            {
                objFilter = new FilterInfo();
            }
            objSummaryPermissionGroup.Filter = objFilter;
            var lstPermissionGroup = await new AppPermissionProvider().PermissionGroupList(objFilter);
            objSummaryPermissionGroup.Page = new PageListed<PermissionGroupInfo>
                (lstPermissionGroup, objFilter.Row, objFilter.Fetch).CreateListForView();

            objSummaryPermissionGroup.Paging.HasNextPage = objSummaryPermissionGroup.Page.HasNextPage;
            objSummaryPermissionGroup.Paging.HasPreviousPage = objSummaryPermissionGroup.Page.HasPreviousPage;
            objSummaryPermissionGroup.Paging.Next = objSummaryPermissionGroup.Page.Next;
            objSummaryPermissionGroup.Paging.Prev = objSummaryPermissionGroup.Page.Prev;

            return objSummaryPermissionGroup;
        }
        public async Task<SummaryPermission> RolePermissionGroupList(int RoleID)
        {
            FilterInfo objFilter = new FilterInfo();
            objFilter.Fetch = 1000;
            SummaryPermission objSummaryPermission = new SummaryPermission();
            objSummaryPermission.LstPermissionGroup = await new AppPermissionProvider().PermissionGroupList(objFilter);
            objSummaryPermission.RolePermission = await new AppPermissionProvider().ShowPermission(RoleID);
            objSummaryPermission.RoleID = RoleID;
            return objSummaryPermission;
        }
    }
}
