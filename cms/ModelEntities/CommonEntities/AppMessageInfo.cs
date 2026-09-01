using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    [Table("AppMessage")]
    public class AppMessageInfo : CrudCommonInfo
    {
        public Guid MessageID { get; set; }
        [Required]
        public string MessageTitle { get; set; }
        [Required]
        public string ShortMessage { get; set; }
        [Required]
        public string FullName { get; set; }
        public string CategoryID { get; set; }
        [Required]
        public string Position { get; set; }
        [Required]
        public int Rating { get; set; }
        public string PersonImage { get; set; }
        public string VideoUrl { get; set; }
    }
}
