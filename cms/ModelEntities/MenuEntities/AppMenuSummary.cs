using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.MenuEntities
{
    public class AppMenuSummary
    {
        public string CurrentUrl { get; set; }
        public List<ParentMenuManagement> lstmenu { get; set; }
        public List<ParentMenuManagement> lstnavmenu { get; set; }
        public List<ParentMenuManagement> lstSubnavmenu { get; set; }
        public List<ParentMenuManagement> lstSubMainmenu { get; set; }
        public List<ParentMenuManagement> lstMainmenu { get; set; }
        public List<ParentMenuManagement> lstSelectmenu { get; set; }
        public List<ParentMenuManagement> lstSelectmenuhide { get; set; }
        public List<ParentMenuManagement> lstshowmenunav { get; set; }
        public ParentMenuManagement objmenu { get; set; }
        public ParentMenuManagement objnavmenu { get; set; }
        public ParentMenuManagement objSubnavmenu { get; set; }
        public ParentMenuManagement MainNav { get; set; }
        public ParentMenuManagement Submainnva { get; set; }
    }
}
