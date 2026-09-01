using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class CountryInfo : CommonInfo
    {
        public int CountryID { get; set; }
        public string Nationality { get; set; }
        public string CountryName { get; set; }
        public int ParentID { get; set; }
        public int StateID { get; set; }
        public string StateName { get; set; }
        [Required]
        public string Name { get; set; }
        public string Code { get; set; }
        public string Flag { get; set; }
        public string Price { get; set; }
        public string CurrencySymbol { get; set; }
    }
    public class SummaryCountry
    {
        public IList<CountryInfo> CountryInfos { get; set; }
        public IList<CountryInfo> CountryInfo { get; set; }
        //public PageListed<CollectionInfo> PageCollectionInfos { get; set; }
        public FilterInfo Filter { get; set; } = new FilterInfo();
    }
}
