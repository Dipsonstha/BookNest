using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ModelEntities.SystemManageModel
{
    [Table("AppController")]
    public class AppController
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
