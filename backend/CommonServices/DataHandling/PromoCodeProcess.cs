using ModelEntities.CommonEntities;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CommonServices.DataHandling
{
    //public class PromoCodeProcess
    //{
    //    private string CheckPromoCodeOnlyProduct(SummaryOrderItem objSummaryOrderItem, PromoCodeDetailsInfo objPromoCodeDetailsInfo)
    //    {
    //        string productname = string.Empty;
    //        foreach (var item in objSummaryOrderItem.AppProducts)
    //        {
    //            if (item.ProductGUID == objPromoCodeDetailsInfo.ProductGUID)
    //            {
    //                productname = item.ProductName;
    //            }
    //        }
    //        return productname;
    //    }
    //    public OutPutModel IsValidPromoCode(PromoCodeDetailsInfo objPromoCodeDetailsInfo, SummaryOrderItem objSummaryOrderItem)
    //    {
    //        OutPutModel outPutModel = new OutPutModel();
    //        outPutModel.Message = "Promocode is not activate.";
    //        if (objPromoCodeDetailsInfo == null)
    //        {
    //            outPutModel.Message = "Invalid Promocode";
    //            return outPutModel;
    //        }
    //        else if (!objPromoCodeDetailsInfo.IsActive)
    //        {
    //            outPutModel.Message = "Promocode is not accepted. It May be expire";
    //        }
            
    //        DateTime dt = DateTime.UtcNow.AddHours(5);
    //        dt = dt.AddMinutes(45);

    //        string productname = string.Empty;
    //        objPromoCodeDetailsInfo.StartDate = objPromoCodeDetailsInfo.StartDate.Add(objPromoCodeDetailsInfo.StartTime);
    //        objPromoCodeDetailsInfo.ExpiryDate = objPromoCodeDetailsInfo.ExpiryDate.Add(objPromoCodeDetailsInfo.EndTime);
    //        if (objPromoCodeDetailsInfo.StartDate < dt && objPromoCodeDetailsInfo.ExpiryDate > dt)
    //        {
    //            productname = CheckPromoCodeOnlyProduct(objSummaryOrderItem, objPromoCodeDetailsInfo);
    //            outPutModel.Message = "Promo Code is Valid";
    //            if (!string.IsNullOrEmpty(productname))
    //            {
    //                outPutModel.Message = $"This {objPromoCodeDetailsInfo.PromoCode} PromoCode is only applied on this {productname}";
    //            }
    //            outPutModel.isPercentage = objPromoCodeDetailsInfo.IsPercentage;
    //            outPutModel.Amount = objPromoCodeDetailsInfo.CashValue;
    //            outPutModel.Success = true;
    //        }

    //        return outPutModel;
    //    }
    //}
}
