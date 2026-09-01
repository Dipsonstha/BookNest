using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ModelEntities.SystemManageModel
{
    [Table("AppControllerUrl")]
    public class AppControllerUrl
    {
        [Key]
        public int Id { get; set; }
        public int ControllerId { get; set; }
        public string ActionUrl { get; set; }
        public string RouteUrl { get; set; }
        public string FriendlyUrl { get; set; }
    }
}
