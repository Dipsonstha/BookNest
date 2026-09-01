using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    [Table("Download")]
    public class DownloadInfo : CrudCommonInfo
    {
        [Key]
        public Guid Id { get; set; }

        public string FileNames { get; set; } = string.Empty;
        public string Downloadurl { get; set; } = string.Empty;

    }

    public sealed class SummaryDownload
    {
        public IEnumerable<DownloadInfo> List { get; set; }
        public FilterInfo Filter { get; set; } = new();
    }
}
