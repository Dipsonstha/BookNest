using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BlogEntities
{
    public class BlogInfo
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string SeoImage { get; set; }
        public string PageUrl { get; set; }
        public string MenuName { get; set; }
        public string MenuUrl { get; set; }
        public string Price { get; set; }
        public string PackageUrl { get; set; }
        public string ListType { get; set; }
        public DateTime PostedOn { get; set; }
        public string FullName { get; set; }
    }
}
