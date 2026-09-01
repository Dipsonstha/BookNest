using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BlogEntities
{
    public class BlogSite
    {
        public List<BlogInfo> Recommended { get; set; }
        public List<BlogInfo> RecentPost { get; set; }
        public AppBlogInfo Blog { get; set; }
    }
}
