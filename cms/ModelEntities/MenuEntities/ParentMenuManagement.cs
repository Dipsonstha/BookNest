using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.MenuEntities
{
    public class ParentMenuManagement: CommonInfo
    {
        public Guid MenuID { get; set; }
        public Guid ParentID { get; set; }
        [Required]
        public string MenuName { get; set; }
        [Required]
        public string MenuUrl { get; set; }

        public string MenuIcon { get; set; }
        public int MenuType { get; set; }

        public string LanguageCode { get; set; }
        public int OrderID { get; set; }
        public string Language { get; set; }
        public int LanguageID { get; set; }
    }
}
