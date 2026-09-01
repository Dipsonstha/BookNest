using DapperCrud.Attribute;
using ModelEntities.CommonEntities;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.WebClientMenuInfo
{
    [Table("AppReview")]

    public class AppReviewInfo : CrudCommonInfo
    {
        [Key]
        public Guid Id { get; set; }
        public string Title { get; set; }
        public int OrderNo { get; set; }
        public string Image { get; set; }

        public string Description { get; set; }
        public string Link { get; set; }


    }
    public sealed class SummaryAppReview
    {
        public IEnumerable<AppReviewInfo> ListAppReviews { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
    }

  
}
