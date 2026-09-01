
//using ModelEntities.SystemManageModel;
//using QuestPDF.Helpers;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Reflection;
//using System.Text;
//using System.Threading.Tasks;

//namespace CommonServices.GeneratePdf
//{
//    public class InvoiceDocumentDataSource
//    {
//        private static Random Random = new Random();

//        //public static InvoiceModel GetOrderReceipt(SummaryOrderProductItmes objSummaryOrderProductItmes, SiteInfo objSiteInfo)
//        //{
//        //    List<OrderItem> lstOrderItems = new List<OrderItem>();
//        //    foreach (var item in objSummaryOrderProductItmes.ProductOrderItems)
//        //    {
//        //        var details = new OrderItem();

//        //        details.Price = item.Price;
//        //        details.Name = item.ProductName;
//        //        details.Quantity = item.OrderQuantity;

//        //        if (objSummaryOrderProductItmes.PrescriptionDetails != null)
//        //        {
//        //            foreach (var lens in objSummaryOrderProductItmes.PrescriptionDetails.Where(x => x.ProductOrderItemID == item.ProductOrderItemID))
//        //            {
//        //                details.lensPrice = lens.Price;
//        //                if (!string.IsNullOrEmpty(lens.LensType) && !string.IsNullOrEmpty(lens.CompanyName) && !string.IsNullOrEmpty(lens.TypeName))
//        //                {
//        //                    details.Name = details.Name + "\n LensType: " + lens.LensType + " \n Company: " + lens.CompanyName + " \n Type: " + lens.TypeName;
//        //                }
//        //            }
//        //            if (objSummaryOrderProductItmes.ContactLensesDetails != null)
//        //            {
//        //                foreach (var lens in objSummaryOrderProductItmes.ContactLensesDetails.Where(x => x.ProductOrderItemId == item.ProductOrderItemID))
//        //                {
//        //                    details.lensPrice = lens.Price;
//        //                    if (lens.REBox > 0 && lens.LEBox > 0)
//        //                    {
//        //                        details.Name = details.Name + "\n Right Eye " + lens.REBox + " Boxes" + ",  Left Eye " + lens.LEBox + " Boxes";
//        //                    }

//        //                    decimal price = 0;
//        //                    price = item.Price * lens.REBox;
//        //                    price += item.Price * lens.LEBox;
//        //                    details.Price = price;
//        //                }
//        //            }
                    

//        //        }
//        //        lstOrderItems.Add(details);

//        //    }

//        //    var invoice = new InvoiceModel
//        //    {
//        //        InvoiceNumber = objSummaryOrderProductItmes.AdminSideOrderDetails.OrderID,
//        //        IssueDate = objSummaryOrderProductItmes.AdminSideOrderDetails.AddedOn,
//        //        DeliveryDate = objSummaryOrderProductItmes.AdminSideOrderDetails.DeliveredOn,
//        //        DeliverCharge = Convert.ToDecimal(objSummaryOrderProductItmes.AdminSideOrderDetails.DeliveryCharge),
//        //        SellerAddress = GenerateAddress(),
//        //        CustomerAddress = CustomerAddress(objSummaryOrderProductItmes.BillingAddressInfo),

//        //        Items = lstOrderItems,
//        //        Comments = "Note: Promo code only applied in Frame only. \n Have a great day, Thank you for shopping on emerochasma.com"
//        //        //  Comments = Placeholders.Paragraph()
//        //    };
//        //    invoice.Logo = objSiteInfo.Logo;

//        //    if (objSummaryOrderProductItmes.PromoCode != null)
//        //    {
//        //        invoice.Discount = objSummaryOrderProductItmes.PromoCode.TotalAmount;
//        //    }

//        //    return invoice;
//        //}


//        //public static InvoiceModel GetInvoiceDetailsExample()
//        //{
//        //    var items = Enumerable
//        //        .Range(1, 25)
//        //        .Select(i => GenerateRandomOrderItem())
//        //        .ToList();

//        //    return new InvoiceModel
//        //    {
//        //        InvoiceNumber = "1",
//        //        IssueDate = DateTime.Now.ToString(),
//        //        DeliveryDate = DateTime.Now + TimeSpan.FromDays(14).ToString(),

//        //        SellerAddress = GenerateRandomAddress(),
//        //        CustomerAddress = GenerateRandomAddress(),

//        //        Items = items,
//        //        Comments = Placeholders.Paragraph()
//        //    };
//        //}

//        //private static OrderItem GenerateRandomOrderItem()
//        //{
//        //    return new OrderItem
//        //    {
//        //        Name = Placeholders.Label(),
//        //        Price = (decimal)Math.Round(Random.NextDouble() * 100, 2),
//        //        Quantity = Random.Next(1, 10)
//        //    };
//        //}
//        //private static Address GenerateAddress()
//        //{
//        //    return new Address
//        //    {
//        //        CompanyName = "Sharaj Group Pvt Ltd",
//        //        Street = "Batti Pokhari, Sorakhute 16",
//        //        City = "Kathmandu",
//        //        State = "Bagmati",
//        //        Email = "info@emerochasma.com",
//        //        Phone = "9843742048"
//        //    };
//        //}
//        //private static Address CustomerAddress(BillingAddressInfo billingAddressInfo)
//        //{
//        //    return new Address
//        //    {
//        //        CompanyName = billingAddressInfo.FirstName + " " + billingAddressInfo.SecondName,
//        //        Street = billingAddressInfo.StreetAddress1 + " " + billingAddressInfo.StreetAddress2,
//        //        City = billingAddressInfo.TownCityName,
//        //        State = billingAddressInfo.StateprovinceName,
//        //        Email = billingAddressInfo.EmailID,
//        //        Phone = billingAddressInfo.Phone
//        //    };
//        //}

//        //private static Address GenerateRandomAddress()
//        //{
//        //    return new Address
//        //    {
//        //        CompanyName = Placeholders.Name(),
//        //        Street = Placeholders.Label(),
//        //        City = Placeholders.Label(),
//        //        State = Placeholders.Label(),
//        //        Email = Placeholders.Email(),
//        //        Phone = Placeholders.PhoneNumber()
//        //    };
//        //}
//    }
//}
