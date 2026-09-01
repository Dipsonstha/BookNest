using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    [Table("Publication")]
    public sealed class PublicationInfo : CrudCommonInfo
    {
        [Key]
        public Guid Id { get; set; }
        [Required]
        [StringLength(255)]
        public string Title { get; set; }
        [Required]
        [StringLength(500)]
        public string ShortDescription { get; set; }
        [Required]
        public string Author { get; set; }
        [Required]
        public string PublishYear { get; set; }
        [StringLength(200)]
        public string Details { get; set; }
        public string Link { get; set; }
    }
    public sealed class SummaryPublication
    {
        public IEnumerable<PublicationInfo> List { get; set; }
        public FilterInfo Filter { get; set; } = new(); 

    }



}
