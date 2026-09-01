using CommonServices.DataHandling;
using LogicLayes.BusinessController;
using LogicLayes.Services.Message;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ModelEntities.BlogEntities;
using ModelEntities.Category;
using ModelEntities.CommonEntities;
using ModelEntities.MenuEntities;
using ModelEntities.SystemManageModel;
using ModelEntities.WebClientMenuInfo;
using ServicesLayers.AppPageServices;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Dropdown
{
    public class Dropdowns : IDropDowns
    {
        private readonly IMessageServices messageServices;
        private readonly IAppPageService appPageService;
        public Dropdowns(IMessageServices messageServices,
        IAppPageService appPageService)
        {
            this.messageServices = messageServices;
            this.appPageService = appPageService;
        }
        public async Task<IList<AllDropDownInfo>> GetCountry(int countryid)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "AppCountry",
                DisplayName = "DisplayName",
                IDColumnName = "Name",
                ValueColumnName = "CountryID",
                ValueName = "ValueColumnName",
                ExtraColumName = "ParentID",
                ExtraDisplayName = "ExtraDisplayName",
                Condition = "isDeleted=0 AND ParentID<>0 "
            };

            if (countryid != 0)
            {
                objAllDropDownInfo.Condition += "AND CountryID =" + countryid;
            }
            objAllDropDownInfo.Condition += "Order By Name ";

            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            //List<SelectListItem> listItems = new List<SelectListItem>();
            //foreach (var item in lst)
            //{
            //    listItems.Add(new SelectListItem()
            //    {
            //        Text = item.DisplayName,
            //        Value = item.ValueColumnName
            //    });
            //}
            return lst;
        }
        public async Task<List<SelectListItem>> GetCountryCodeOnly(int countryid)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "AppCountry",
                DisplayName = "DisplayName",
                IDColumnName = "Code",
                ValueColumnName = "CountryID",
                ValueName = "ValueColumnName",
                Condition = "isDeleted=0 AND ParentID<>0 "
            };

            if (countryid != 0)
            {
                objAllDropDownInfo.Condition += "AND CountryID =" + countryid;
            }
            objAllDropDownInfo.Condition += "Order By Name ";

            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }

        public async Task<decimal> GetPriceCountryID(int countryid)
        {
            decimal price = await new BAppAllDropDownDataController().GetDeliveryPrice(countryid);
            return price;
        }
        public async Task<string> GetNamebyCountryID(int countryid)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "AppCountry",
                DisplayName = "DisplayName",
                IDColumnName = "Name",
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
            string name = string.Empty;
            foreach (var item in lst)
            {
                name = item.DisplayName;
            }
            return name;
        }
        public async Task<List<SelectListItem>> GetTypeLens()
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "LensTypes",
                DisplayName = "DisplayName",
                IDColumnName = "LensType",
                ValueColumnName = "LensTypeID",
                ValueName = "ValueColumnName",
                Condition = "isDeleted=0 AND IsActive=1 "
            };
            objAllDropDownInfo.Condition += " Order By LensType";
            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }
        public async Task<List<SelectListItem>> GetNameLensCompany()
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "LensCompany",
                DisplayName = "DisplayName",
                IDColumnName = "CompanyName",
                ValueColumnName = "LensCompanyID",
                ValueName = "ValueColumnName",
                Condition = "isDeleted=0 AND IsActive=1 "
            };
            objAllDropDownInfo.Condition += " Order By CompanyName ";
            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }

        public async Task<List<SelectListItem>> GetCountryOnly(int countryid)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "AppCountry",
                DisplayName = "DisplayName",
                IDColumnName = "Name",
                ValueColumnName = "CountryID",
                ValueName = "ValueColumnName",
                Condition = "isDeleted=0 AND ParentID=0 "
            };

            if (countryid != 0)
            {
                objAllDropDownInfo.Condition += "AND CountryID =" + countryid;
            }
            objAllDropDownInfo.Condition += "Order By Name ";

            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }
        public async Task<List<SelectListItem>> GetStateCity(int countryid)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "AppCountry",
                DisplayName = "DisplayName",
                IDColumnName = "Name",
                ValueColumnName = "CountryID",
                ValueName = "ValueColumnName",
                Condition = "isDeleted=0 "
            };

            if (countryid != 0)
            {
                objAllDropDownInfo.Condition += "AND CountryID =" + countryid;
            }
            objAllDropDownInfo.Condition += "Order By Name ";

            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }

        public async Task<List<SelectListItem>> GetRoleAsync()
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo();
            objAllDropDownInfo.TableName = "AppRole";
            objAllDropDownInfo.DisplayName = "DisplayName";
            objAllDropDownInfo.IDColumnName = "RoleName";
            objAllDropDownInfo.ValueColumnName = "RoleID";
            objAllDropDownInfo.ValueName = "ValueColumnName";
            objAllDropDownInfo.Condition = "isDeleted=0";
            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }
        public async Task<List<SelectListItem>> GetRegion(int regionID)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo
            {
                TableName = "AppCountry",
                DisplayName = "DisplayName",
                IDColumnName = "Name",
                ValueColumnName = "CountryID",
                ValueName = "ValueColumnName",
                Condition = "IsDeleted=0 AND ParentID=0 "
            };

            if (regionID != 0)
            {
                objAllDropDownInfo.Condition += "AND RegionID =" + regionID;
            }
            objAllDropDownInfo.Condition += "Order By Name ";

            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }
        public async Task<List<SelectListItem>> CollectionDrop(string Name, bool iscode)
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo();
            objAllDropDownInfo.TableName = "AppCollection A Inner join AppCollection C On A.CollectionID=C.ParentID";
            objAllDropDownInfo.DisplayName = "DisplayName";
            objAllDropDownInfo.IDColumnName = "C.CollectionName";
            objAllDropDownInfo.ValueColumnName = "C.CollectionID";
            if (iscode)
            {
                objAllDropDownInfo.ValueColumnName = "C.Code";
            }
            objAllDropDownInfo.ValueName = "ValueColumnName";
            objAllDropDownInfo.Condition = $"A.isDeleted=0 AND C.IsDeleted=0 AND A.IsActive=1 AND C.IsActive=1 AND A.CollectionName='{Name}' ";
            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }

        public async Task<List<SelectListItem>> CategoryDrop()
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo();
            objAllDropDownInfo.TableName = "AppCategory A";
            objAllDropDownInfo.DisplayName = "DisplayName";
            objAllDropDownInfo.IDColumnName = "A.CategoryName";
            objAllDropDownInfo.ValueColumnName = "A.CategoryID";
            objAllDropDownInfo.ValueName = "ValueColumnName";
            objAllDropDownInfo.Condition = $"A.isDeleted=0";
            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }
        // filter category
        public async Task<IList<AppCategoryInfo>> GetCategory()
        {
            IList<AppCategoryInfo> lst = await new BAppAllDropDownDataController().GetCategory();
            return lst;
        }

        public async Task<List<SelectListItem>> GetClientParentMenuListDrop()
        {
            CommonParameter commonParameter = new CommonParameter();

            IList<ClientMenuInfo> listMenu = await new AppClientSiteMenuController().GetWebsiteMenuList();
            List<SelectListItem> listOptions = new List<SelectListItem>();
            foreach (var menu in listMenu)
            {
                if (menu.ParentID == Guid.Empty)
                {
                    listOptions.Add(new SelectListItem()
                    {
                        Text = menu.MenuName,
                        Value = menu.MenuGUID.ToString()
                    });
                }
            }
            return listOptions;
        }
        public async Task<List<SelectListItem>> GetClientMenuListDrop()
        {
            CommonParameter commonParameter = new CommonParameter();

            IList<ClientMenuInfo> listMenu = await new AppClientSiteMenuController().GetWebsiteMenuList();
            List<SelectListItem> listOptions = new List<SelectListItem>();
            foreach (var menu in listMenu)
            {
                listOptions.Add(new SelectListItem()
                {
                    Text = menu.MenuName,
                    Value = menu.MenuGUID.ToString()
                });
            }
            return listOptions;
        }

        public async Task<List<SelectListItem>> ProductDrop()
        {
            AllDropDownInfo objAllDropDownInfo = new AllDropDownInfo();
            objAllDropDownInfo.TableName = "AppProduct A";
            objAllDropDownInfo.DisplayName = "DisplayName";
            objAllDropDownInfo.IDColumnName = "A.ProductName";
            objAllDropDownInfo.ValueColumnName = "A.ProductGUID";
            objAllDropDownInfo.ValueName = "ProductName";
            objAllDropDownInfo.Condition = $"A.isDeleted=0";
            IList<AllDropDownInfo> lst = await new BAppAllDropDownDataController().GetDropDown(objAllDropDownInfo);
            List<SelectListItem> listItems = new List<SelectListItem>();
            foreach (var item in lst)
            {
                listItems.Add(new SelectListItem()
                {
                    Text = item.DisplayName,
                    Value = item.ValueColumnName
                });
            }
            return listItems;
        }
        public async Task<List<AppBlogInfo>> GetNewsBlog()
        {
            var objFilter = new FilterInfo();
            objFilter.Row = 0;
            objFilter.Fetch = 6;
            var summaryAppBlog = await new AppPageSeoController().AppBlogsGetListAsync(objFilter);
            return summaryAppBlog.LstBlog.ToList();
        }

        public async Task<List<AppEventInfo>> GetEvent()
        {
            var objFilter = new FilterInfo();
            objFilter.Row = 0;
            objFilter.Fetch = 6;
            var lst = await appPageService.AppEventInfoCrudService.GetListPagedAsync(1, 20, "Where IsActive=1 AND IsDeleted=0", "EventDate", new { });
            return lst.ToList();
        }
        public List<SelectListItem> MenuType()
        {
            List<SelectListItem> selectList = new List<SelectListItem>();
            selectList.Add(new SelectListItem()
            {
                Value = "1",
                Text = "Main Menu"
            });
            selectList.Add(new SelectListItem()
            {
                Value = "2",
                Text = "Second Menu"
            });
            selectList.Add(new SelectListItem()
            {
                Value = "3",
                Text = "On Nav Menu"
            });
            selectList.Add(new SelectListItem()
            {
                Value = "4",
                Text = "Nav Sub Menu"
            });
            return selectList;
        }
        public List<SelectListItem> GridStyle()
        {
            List<SelectListItem> selectList = new List<SelectListItem>();
            selectList.Add(new SelectListItem()
            {
                Value = "1",
                Text = "Grid"
            });
            selectList.Add(new SelectListItem()
            {
                Value = "2",
                Text = "List"
            });
            return selectList;
        }




        public async Task<IEnumerable<AppMessageInfo>> GetMessageList(string categoryId)
        {
            var listMessage = await messageServices.AppMessageCrudService
                .GetListAsync("Where categoryId=@categoryId AND IsActive=1 AND IsDeleted=0 ", new { categoryId = categoryId });
            return listMessage;
        }
        public async Task<IEnumerable<OurClientsInfo>> GetOurClientList()
        {
            var lstFacilities = await appPageService.OurClientsCrudService
                .GetListPagedAsync(1, 20, "Where IsActive=1 AND Isdeleted=0", "AddedOn", new { });
            return lstFacilities;

        }
        public async Task<IEnumerable<OurClientsInfo>> GetTestimonials()
        {
            var lstFacilities = await appPageService.OurClientsCrudService
                .GetListPagedAsync(1, 20, "Where IsActive=1 AND Isdeleted=0", "AddedOn", new { });
            return lstFacilities;

        }
        public async Task<IEnumerable<AppMembersInfo>> GetTeamMember(string membertype)
        {
            var lst = await appPageService.AppMembersCrudService
                .GetListAsync("Where IsActive=1 AND IsDeleted=0 AND Category=@membertype", new { membertype = membertype });
            lst = lst.OrderBy(x => x.OrderPeople).ToList();

            AppJson objJson = new AppJson();
            foreach (var item in lst)
            {
                item.SocialMediaList = await objJson.Deserialize<Social>(item.SocialMedia);
            }

            return lst;
        }
        public async Task<IEnumerable<AppReviewInfo>> GetReviewLinks()
        {
            var lst = await appPageService.AppReviewInfoCrudService
                .GetListAsync("Where IsActive=1 AND IsDeleted=0", new {  });
            lst = lst.OrderBy(x => x.OrderNo).ToList();

            AppJson objJson = new AppJson();
           

            return lst;
        }


        public List<SelectListItem> GetFetchDrop()
        {
            int[] listfetch = new int[] { 20, 30, 40, 50, 100, 200, 300, 400, 500, 1000 };
            List<SelectListItem> lstpage = new List<SelectListItem>();
            foreach (var item in listfetch)
            {
                lstpage.Add(new SelectListItem()
                {
                    Value = (item + 1).ToString(),
                    Text = item.ToString()
                });
            }
            return lstpage;
        }
        public List<SelectListItem> GetDropMyOrder()
        {
            List<SelectListItem> lstpage = new List<SelectListItem>();
            lstpage.Add(new SelectListItem()
            {
                Value = "Filter.Fetch=10",
                Text = "Last 10 Order"
            });

            lstpage.Add(new SelectListItem()
            {
                Value = "Filter.From=" + DateTime.Now.AddDays(-15).ToShortDateString() + "&" + "Filter.To=" + DateTime.Now.ToShortDateString(),
                Text = "Last 15 days"
            });
            lstpage.Add(new SelectListItem()
            {
                Value = "Filter.From=" + DateTime.Now.AddDays(-30).ToShortDateString() + "&" + "Filter.To=" + DateTime.Now.ToShortDateString(),
                Text = "Last 30 days"
            });
            lstpage.Add(new SelectListItem()
            {
                Value = "Filter.From=" + DateTime.Now.AddDays(-45).ToShortDateString() + "&" + "Filter.To=" + DateTime.Now.ToShortDateString(),
                Text = "Last 45 days"
            });
            lstpage.Add(new SelectListItem()
            {
                Value = "Filter.From=" + DateTime.Now.AddDays(-60).ToShortDateString() + "&" + "Filter.To=" + DateTime.Now.ToShortDateString(),
                Text = "Last 60 days"
            });
            lstpage.Add(new SelectListItem()
            {
                Value = "Filter.Fetch=1000",
                Text = "All Order"
            });
            return lstpage;

        }


        public List<SelectListItem> GetAddition()
        {
            throw new NotImplementedException();
        }
    }
}
