

using DapperCrud.Attribute;
using DapperCrud.ENUM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class CrudCommonInfo
    {
        //public bool IsActive { get; set; } = true;
        public bool IsActive { get; set; }

        [IgnoreAll]
        public int RowTotal { get; set; }

        [IgnoreAll]
        public bool IsDeleted { get; set; }
        [IgnoreUpdate]
        [AutoFill(AutoFillProperty.CurrentDate)]
        public DateTime AddedOn { get; set; } = DateTime.Now;
        [IgnoreUpdate]
        [AutoFill(AutoFillProperty.CurrentGuidUserId)]
        public Guid AddedBy { get; set; }
        [IgnoreAll]
        [AutoFill(AutoFillProperty.CurrentGuidUserId)]
        public Guid DeletedBy { get; set; }
        [IgnoreUpdate]
        [IgnoreInsert]
        public DateTime DeletedOn { get; set; } = DateTime.Now;
        [IgnoreInsert]
        [AutoFill(AutoFillProperty.CurrentDate)]
        public DateTime UpdatedOn { get; set; } = DateTime.Now;
        [IgnoreInsert]
        [AutoFill(AutoFillProperty.CurrentGuidUserId)]
        public Guid UpdatedBy { get; set; }
        [IgnoreAll]
        [AutoFill(AutoFillProperty.CurrentUser)]
        public string LoginUserName { get; set; }
    }



    public class CommonPropertyInfo
    {
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? AddedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }
        public DateTime? DeletedOn { get; set; }
        public Guid? AddedBy { get; set; }
        public Guid? UpdatedBy { get; set; }
        public Guid? DeletedBy { get; set; }
    }
}
