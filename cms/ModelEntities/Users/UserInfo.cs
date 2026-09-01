using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.Users
{
   public  class UserInfo:CommonInfo
    {
        public string RoleName { get; set; }
        public string MobileNumber { get; set; }
        public string EmailID { get; set; }
        public DateTime? DOB { get; set; } 
        
    }

}
