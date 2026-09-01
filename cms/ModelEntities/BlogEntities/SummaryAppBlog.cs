using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.BlogEntities
{
    public class SummaryAppBlog
    {
        public IList<AppBlogInfo> LstBlog { get; set; }
        public PageListed<AppBlogInfo> Page { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PagingInfo Paging { get; set; } = new PagingInfo();
        public IEnumerable<Blog> News { get; set; }
    }

    public class SummaryBlogForHome
    {
        public IEnumerable<Blog> LstBlogNews { get; set; }
        public IEnumerable<Blog> LstBlogNotice { get; set; }
        public IEnumerable<Blog> LstBlogEvent { get; set; }
    }

    public class NewsEventNoticeSummary
    {
        public IEnumerable<Blog> News { get; set; }
        public IEnumerable<Blog> Events { get; set; }
        public IEnumerable<Blog> Notice { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
    }
}
