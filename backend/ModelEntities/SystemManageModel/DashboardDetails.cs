using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    public class DashboardDetails
    {
        public Guid DashboardDetailsID { get; set; }
        public string DashboardName { get; set; }
        public string Icon { get; set; }
        public string DasboardItemCount { get; set; }
        public string ReportUrl { get; set; }
    }
    public class BarChart
    {
        public string AddedOn { get; set; }
        public int TotalCount { get; set; }
        public string Color { get; set; } = "#"+Guid.NewGuid().ToString().Substring(0,6);
    }
    public class SummaryDashBoard
    {
        public List<DashboardDetails> DashboardDetails { get; set; }
        //public List<AdminSideOrderDetails> LstOrderDetails { get; set; }
        public List<BarChart> Weekly { get; set; }
    }
}
