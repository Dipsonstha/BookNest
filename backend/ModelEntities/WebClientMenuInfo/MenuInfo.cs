using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    public class MenuInfo: CommonInfo
    {
        public Guid MenuID { get; set; }
        public Guid MenuGUID { get; set; }
        [Display(Name = "Menu Name")]
        public string MenuName { get; set; }
        public bool IsMenu { get; set; }
        public decimal PageType { get; set; }
        public bool IsActive { get; set; }
        public bool IsStartup { get; set; }
        public string MenuUrl { get; set; }
        public bool IsParent { get; set; }
        public bool IsSingle { get; set; }
        public Guid ParentID { get; set; }
        public int PageOrder { get; set; }
        public int HasAlready { get; set; }
    }
}
