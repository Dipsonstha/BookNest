using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class CommonInfo : CrudCommonInfo
    {
        public string FullName { get; set; }
        public Guid UserID { get; set; }
        public Guid CommonGUID { get; set; } // api call for getting data 
        public int CommonID { get; set; }// api call for getting data 
        public Guid BranchGUID { get; set; }
        public string BranchName { get; set; }
        public string StringValue { get; set; }
        public string Domain { get; set; }
        public int BranchID { get; set; }
        public int CompanyID { get; set; }
        public Guid CompanyGUID { get; set; }
        public int RoleID { get; set; }
        public int AccessLevel { get; set; }
        public int PermissionID { get; set; }
        public string ReturnUrl { get; set; }
        public string CoverImage { get; set; }
        public int TotalItem { get; set; } = 1;
        public string Images { get; set; }
        public IList<ImageswithOrder> ProductImage { get; set; }
    }
    public class IntArray
    {
        public int IntValue { get; set; }
    }
}
