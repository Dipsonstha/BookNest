using CommonServices.AppSettings;
using ModelEntities.Category;
using ModelEntities.CommonEntities;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
        
    public class AppAllDropDownDataProvider: ConnectionDataProvider
    {
        //public AppAllDropDownDataProvider()
        //{
        //    SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        //}
        public async Task<IList<AllDropDownInfo>> GetAllDropDownAsync(AllDropDownInfo objAllDropDownInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@TableName", objAllDropDownInfo.TableName),
                new SQLParam("@DisplayName", objAllDropDownInfo.DisplayName),
                new SQLParam("@IDColumnName", objAllDropDownInfo.IDColumnName),
                new SQLParam("@ValueColumnName", objAllDropDownInfo.ValueColumnName),
                new SQLParam("@ExtraColumName", objAllDropDownInfo.ExtraColumName),
                new SQLParam("@ExtraDisplayName", objAllDropDownInfo.ExtraDisplayName),
                new SQLParam("@ValueName", objAllDropDownInfo.ValueName),
                new SQLParam("@Condition", objAllDropDownInfo.Condition),
            };
            return await new SQLGetListAsync().ExecuteAsListAsync<AllDropDownInfo>("[dbo].[usp_AppDropDown_List]", param);
        }
        public async Task<IList<AppCategoryInfo>> GetCategory()
        {
            return await new SQLGetListAsync().ExecuteAsListAsync<AppCategoryInfo>("[dbo].[usp_AppCategory_SelectFilter]");
        }

    }
}
