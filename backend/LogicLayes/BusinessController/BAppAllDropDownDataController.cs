using LogicLayes.DataProvider;
using ModelEntities.Category;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class BAppAllDropDownDataController
    {


        public async Task<decimal> GetDeliveryPrice(int countryid)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "AppCountry",
                DisplayName = "DisplayName",
                IDColumnName = "Price",
                ValueColumnName = "CountryID",
                ValueName = "ValueColumnName",
                Condition = "isDeleted=0 "
            };
            if (countryid != 0)
            {
                objAllDropDownInfo.Condition += "AND CountryID =" + countryid;
            }
            objAllDropDownInfo.Condition += " Order By Name ";

            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            decimal price = 0;
            foreach (var item in lst)
            {
                price = Convert.ToDecimal(item.DisplayName);
            }
            return price;
        }
        public async Task<IList<AllDropDownInfo>> GetDropDown(AllDropDownInfo objAllDropDownInfo)
        {

            if (string.IsNullOrEmpty(objAllDropDownInfo.ExtraColumName))
            {
                objAllDropDownInfo.ExtraColumName = objAllDropDownInfo.ValueColumnName;
                objAllDropDownInfo.ExtraDisplayName = objAllDropDownInfo.DisplayName + "Extra";
            }
            return await new AppAllDropDownDataProvider().GetAllDropDownAsync(objAllDropDownInfo);
        }
        public async Task<IList<AppCategoryInfo>> GetCategory()
        {
            return await new AppAllDropDownDataProvider().GetCategory();
        }
    }
}
