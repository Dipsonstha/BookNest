using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
   public class UpdateUserRole:CommonInfo
    {
        public string EmailID { get; set; }
        //public Guid UserID { get; set; }
        //public int RoleID { get; set; }
        //public string FullName { get; set; }
        public string CompanyCode { get; set; }
    }
}
