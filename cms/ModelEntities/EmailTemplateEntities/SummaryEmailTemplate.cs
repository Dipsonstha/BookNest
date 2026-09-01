using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.EmailTemplateEntities
{
    public sealed class SummaryEmailTemplate
    {
        public List<EmailTemplateInfo> EmailTemplates { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
        public PageListed<EmailTemplateInfo> Page { get; set; }
        public PagingInfo Paging { get; set; } = new PagingInfo();

    }
}
