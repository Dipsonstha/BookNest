using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.EmailTemplateEntities
{
    [Table("Emailtemplate")]
    public sealed class EmailTemplateInfo : CrudCommonInfo
    {
        [Key]
        public int TemplateID { get; set; }
        public string TemplateName { get; set; }
        public string TemplateType { get; set; }
        public string Template { get; set; }
        public string EmailSubject { get; set; }

    }
}
