using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class AppProductImageInfo:CommonInfo
    {
        public int ProductImageid { get; set; }
        public string ProductName { get; set; }
        public Guid ProductImageGUID { get; set; }
        public Guid LinkGUID { get; set; }
        public string CoverImage { get; set; }
        public ImageAttribute ImageAttribute { get; set; }
        public List<ImageswithOrder> ImageswithOrders { get; set; }
        public string Images { get; set; }
    }
    public class ImageswithOrder
    {
        public Guid ImageGuid { get; set; } = Guid.NewGuid();
        public string Image { get; set; }
        public int Order { get; set; }
        public ImageAttribute ImageAttribute { get; set; }
    }
    public class ImageAttribute
    {
        public Guid ImageGuid { get; set; }
        public string Color { get; set; }
        public bool HasAttribute { get; set; }
        public string Link { get; set; }
        public string LinkName { get; set; }
        public string Image { get; set; }
    }
}
