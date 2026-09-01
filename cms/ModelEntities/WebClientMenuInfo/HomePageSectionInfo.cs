using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    public class HomePageSectionInfo: CrudCommonInfo
    {
        public Guid SectionGUID { get; set; } = Guid.Empty;
        public Guid MenuID { get; set; }
        public decimal CategoryID { get; set; }
        public decimal Id { get; set; }
        public string CategoryName { get; set; }
        public decimal Category { get; set; }
        [Required(ErrorMessage = "Section Name Is Requred.")]
        public string SectionName { get; set; }
        [Required]
        public string Description { get; set; }
    }
}
