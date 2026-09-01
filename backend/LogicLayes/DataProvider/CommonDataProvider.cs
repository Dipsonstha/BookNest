using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class CommonDataProvider: ConnectionDataProvider
    {
        //internal async Task AppDeleteByIDAsync(DeleteModelInfo deleteModelInfo)
        //{
        //    List<SQLParam> param = new()
        //    {
        //        new SQLParam("@DeletedGuidID", deleteModelInfo.DeletedGuidID),
        //        new SQLParam("@DeletedOn", deleteModelInfo.DeletedOn),
        //        new SQLParam("@DeletedBy", deleteModelInfo.DeletedBy),
        //    };
        //    await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppCategory_delete]", param);
        //    //Your implementation logic
        //}
    }
}
