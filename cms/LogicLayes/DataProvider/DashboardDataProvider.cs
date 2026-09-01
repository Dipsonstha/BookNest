using ModelEntities.SystemManageModel;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class DashboardDataProvider : ConnectionDataProvider
    {
        public async Task<DataSet> GetDashboardDetails()
        {
            return await new SQLGetListAsync().ExecuteAsDataSetAsync("[dbo].[usp_DashboardDetails]");
            //
        }
        public async Task<DataSet> RefreshDashboard()
        {
            return await new SQLGetListAsync().ExecuteAsDataSetAsync("[dbo].[usp_DashboardDetails_Update]");
            //
        }
    }
}
