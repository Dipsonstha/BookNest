using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.AppCollection
{
    public class CollectionInfo:CommonInfo
    {
        public int CollectionID { get; set; }
        public int ParentID { get; set; }
        public string ParentName { get; set; }
        [Required]
        public string CollectionName { get; set; }
        public string Code { get; set; }
        public bool IsActive { get; set; }
        public string Image { get; set; }
    }
    public class SummaryCollection
    {
        public IList<CollectionInfo> CollectionInfos { get; set; }
        public IList<CollectionInfo> CollectionInfo { get; set; }
        public PageListed<CollectionInfo> PageCollectionInfos { get; set; }
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public FilterInfo Filter { get; set; } = new FilterInfo();   

    }

    public static class SummaryStaticCollection
    {
        public static SummaryCollection staticSummaryCollection;
    }
}
