using CommonServices.AppSettings;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    public class ConnectionDataProvider
    {
        public ConnectionDataProvider()
        {
            SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        }
    }
}
