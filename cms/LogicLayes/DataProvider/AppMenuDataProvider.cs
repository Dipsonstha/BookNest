using CommonServices.AppSettings;
using ModelEntities.CommonEntities;
using ModelEntities.MenuEntities;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class AppMenuDataProvider: ConnectionDataProvider
    {
        //public AppMenuDataProvider()
        //{
        //    SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        //}
        public async Task AddNewMenuAsync(ParentMenuManagement objMenuData)
        {

            if (objMenuData.MenuID == Guid.Empty)
            {
                objMenuData.OrderID = 0;
            }
            SQLExecuteNonQueryAsync sQLGetAsync = new SQLExecuteNonQueryAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuID", objMenuData.MenuID),
                new SQLParam("@MenuName", objMenuData.MenuName),
                new SQLParam("@MenuIcon", objMenuData.MenuIcon),
                new SQLParam("@MenuUrl", objMenuData.MenuUrl),
                new SQLParam("@ParentID", objMenuData.ParentID),
                new SQLParam("@MenuType", objMenuData.MenuType),
                new SQLParam("@OrderID", objMenuData.OrderID),
                new SQLParam("@LanguageID", objMenuData.LanguageID),
                new SQLParam("@AddedOn", objMenuData.AddedOn),
                new SQLParam("@AddedBy", objMenuData.AddedBy)
            };
            await sQLGetAsync.ExecuteNonQueryAsync("[dbo].[usp_AppMenu_AddNewMenu]", param);
        }



        public async Task UpdateOrderOfMenu(NewMenuOrderModel objMenuData)
        {
            SQLExecuteNonQueryAsync sQLGetAsync = new SQLExecuteNonQueryAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuID",objMenuData.MenuID),
                new SQLParam("@OrderID",objMenuData.NewOrderID),
                new SQLParam("@UpdatedOn", objMenuData.UpdatedOn),
                new SQLParam("@UpdatedBy", objMenuData.UpdatedBy)
            };
            await sQLGetAsync.ExecuteNonQueryAsync("[dbo].[usp_AppMenuOrder_Update]", param);
        }


        public async Task UpdateOrderOfChildMenu(NewMenuOrderModel objMenuData)
        {
            SQLExecuteNonQueryAsync sQLGetAsync = new SQLExecuteNonQueryAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuID",objMenuData.MenuID),
                new SQLParam("@OrderID",objMenuData.NewOrderID),
                new SQLParam("@UpdatedOn", objMenuData.UpdatedOn),
                new SQLParam("@UpdatedBy", objMenuData.UpdatedBy)
            };
            // after changing the table, nabin delete all the childmenu table and sp
            //  await sQLGetAsync.ExecuteNonQueryAsync("[dbo].[usp_AppChildMenuOrder_Update]", param);
            await sQLGetAsync.ExecuteNonQueryAsync("[dbo].[usp_AppMenuOrder_Update]", param);
        }


        public async Task<IList<ParentMenuManagement>> AllMenu()
        {
            SQLGetListAsync Sqlh = new SQLGetListAsync();
            return await Sqlh.ExecuteAsListAsync<ParentMenuManagement>("[dbo].[usp_AppMenu_GetAllMenu]");
        }

        public async Task<IList<ParentMenuManagement>> AllParentMenu()
        {
            SQLGetListAsync Sqlh = new SQLGetListAsync();
            return await Sqlh.ExecuteAsListAsync<ParentMenuManagement>("[dbo].[usp_AppMenu_GetAllParentMenu]");
        }


        public async void DeleteMainMenu(DeleteModelInfo objMenuDetails)
        {
            SQLExecuteNonQueryAsync sQLGetAsync = new SQLExecuteNonQueryAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuID",objMenuDetails.DeletedGuidID)

            };
            await sQLGetAsync.ExecuteNonQueryAsync("[dbo].[usp_AppMenu_Delete]", param);
        }
        public async Task<ParentMenuManagement> GetMenuByID(Guid MenuID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@MenuID",MenuID)
            };
            return await new SQLGetAsync().ExecuteAsObjectAsync<ParentMenuManagement>("[dbo].[usp_AppMenu_GetMenuByID]", param);
        }
        public async void DeleteSubMenu(DeleteModelInfo objMenuDetails)
        {
            SQLExecuteNonQueryAsync sQLGetAsync = new SQLExecuteNonQueryAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@ChildMenuID",objMenuDetails.DeletedGuidID)

            };
            await sQLGetAsync.ExecuteNonQueryAsync("[dbo].[usp_AppChildMenu_Delete]", param);
        }
    }
}
