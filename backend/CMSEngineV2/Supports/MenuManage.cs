using CMSEngineV2.Repos;
using ModelEntities.MenuEntities;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Supports
{
    public class MenuManage
    {
        private readonly ICheckPermission checkPermission;
        public MenuManage(ICheckPermission checkPermission)
        {
            this.checkPermission = checkPermission;
        }

        public AppMenuSummary GetMenuSummary(List<ParentMenuManagement> lstmenu,
            string currenturl, AfterUserLogin afterUserLogin)
        {
            if (lstmenu == null)
            {
                return null;
            }
            AppMenuSummary objAppMenuSummary = new AppMenuSummary();
            currenturl = currenturl.ToLower();
            objAppMenuSummary.lstmenu = lstmenu;
            objAppMenuSummary.CurrentUrl = currenturl;
            objAppMenuSummary.lstnavmenu = lstmenu.Where(x => x.MenuType == 3).ToList();
            objAppMenuSummary.lstSubnavmenu = lstmenu.Where(x => x.MenuType == 4).ToList();
            objAppMenuSummary.lstSubMainmenu = lstmenu.Where(x => x.MenuType == 2).ToList();
            objAppMenuSummary.lstMainmenu = lstmenu.Where(x => x.MenuType == 1).ToList();

            objAppMenuSummary.lstSelectmenu = new List<ParentMenuManagement>();
            objAppMenuSummary.lstSelectmenuhide = new List<ParentMenuManagement>();
            objAppMenuSummary.lstshowmenunav = new List<ParentMenuManagement>();
            string breadcrum = string.Empty;
            objAppMenuSummary.objmenu = null;
            objAppMenuSummary.objnavmenu = null;
            objAppMenuSummary.objSubnavmenu = null;
            objAppMenuSummary.MainNav = null;
            objAppMenuSummary.Submainnva = null;
            //get current menu object from menu list
            foreach (var item in objAppMenuSummary.lstmenu)
            {
                if (item.MenuUrl != null)
                {
                    if (item.MenuUrl.ToLower() == currenturl)
                    {
                        objAppMenuSummary.objmenu = item;
                        break;
                    }
                }

            }
            //check menu type 4 is for sub nav menu
            if (objAppMenuSummary.objmenu != null && objAppMenuSummary.objmenu.MenuType == 4)
            {
                objAppMenuSummary.objSubnavmenu = objAppMenuSummary.objmenu;
                foreach (var item in objAppMenuSummary.lstnavmenu)
                {
                    if (item.MenuID == objAppMenuSummary.objmenu.ParentID)
                    {
                        objAppMenuSummary.objnavmenu = item;
                        break;
                    }
                }
            }
            //check menu type 3 is for nav menu
            else if (objAppMenuSummary.objmenu != null && objAppMenuSummary.objmenu.MenuType == 3)
            {
                objAppMenuSummary.objnavmenu = objAppMenuSummary.objmenu;
                foreach (var item in objAppMenuSummary.lstnavmenu)
                {
                    if (item.ParentID == objAppMenuSummary.objmenu.ParentID)
                    {
                        objAppMenuSummary.lstshowmenunav.Add(item);
                    }
                }
            }
            else if (objAppMenuSummary.objmenu != null && objAppMenuSummary.objmenu.MenuType == 2)
            {
                objAppMenuSummary.Submainnva = objAppMenuSummary.objmenu;
                //foreach (var item in objAppMenuSummary.lstSubMainmenu)
                //{
                //    if (item.ParentID == objAppMenuSummary.objmenu.ParentID)
                //    {
                //        objAppMenuSummary.Submainnva = item;
                //    }
                //}

            }
            //get navmenu for bread crum
            foreach (var item in objAppMenuSummary.lstnavmenu)
            {
                if (objAppMenuSummary.objSubnavmenu != null && item.MenuID == objAppMenuSummary.objSubnavmenu.ParentID)
                {
                    objAppMenuSummary.objnavmenu = item;
                    break;
                }
            }

            if (objAppMenuSummary.lstshowmenunav == null || objAppMenuSummary.lstshowmenunav.Count == 0)
            {
                foreach (var item in objAppMenuSummary.lstnavmenu)
                {
                    if (objAppMenuSummary.objnavmenu != null && item.ParentID == objAppMenuSummary.objnavmenu.ParentID)
                    {
                        objAppMenuSummary.lstshowmenunav.Add(item);
                    }
                }
            }

            if (objAppMenuSummary.objnavmenu != null && objAppMenuSummary.lstSubMainmenu.Where(x => x.MenuID == objAppMenuSummary.objnavmenu.ParentID).Any())
            {
                objAppMenuSummary.Submainnva = objAppMenuSummary.lstSubMainmenu.Where(x => x.MenuID == objAppMenuSummary.objnavmenu.ParentID).FirstOrDefault();

            }
            if (objAppMenuSummary.Submainnva != null && objAppMenuSummary.lstMainmenu.Where(x => x.MenuID == objAppMenuSummary.Submainnva.ParentID).Any())
            {
                objAppMenuSummary.MainNav = objAppMenuSummary.lstMainmenu.Where(x => x.MenuID == objAppMenuSummary.Submainnva.ParentID).FirstOrDefault();
            }
            string[] lsturl = new string[] { "javascript:void(0)", "javascript:void(0);", "#" };
            //fliter in nav menu 
            List<ParentMenuManagement> lst = objAppMenuSummary.lstnavmenu;
            objAppMenuSummary.lstnavmenu = new List<ParentMenuManagement>();
            foreach (var item in lst)
            {
                if (lsturl.Contains(item.MenuUrl))
                {
                    if (objAppMenuSummary.lstSubnavmenu.Where(x => x.ParentID == item.MenuID).Any())
                    {
                        objAppMenuSummary.lstnavmenu.Add(item);
                    }
                }
                else
                {
                    objAppMenuSummary.lstnavmenu.Add(item);
                }
            }
            //fliter in nav menu 
            lst = objAppMenuSummary.lstSubMainmenu;
            objAppMenuSummary.lstSubMainmenu = new List<ParentMenuManagement>();
            foreach (var item in lst)
            {
                if (lsturl.Contains(item.MenuUrl))
                {
                    if (objAppMenuSummary.lstnavmenu.Where(x => x.ParentID == item.MenuID).Any())
                    {
                        objAppMenuSummary.lstSubMainmenu.Add(item);
                    }
                }
                else
                {
                    objAppMenuSummary.lstSubMainmenu.Add(item);
                }
            }
            lst = objAppMenuSummary.lstMainmenu;
            objAppMenuSummary.lstMainmenu = new List<ParentMenuManagement>();
            foreach (var item in lst)
            {
                if (lsturl.Contains(item.MenuUrl))
                {
                    if (objAppMenuSummary.lstSubMainmenu.Where(x => x.ParentID == item.MenuID).Any())
                    {
                        objAppMenuSummary.lstMainmenu.Add(item);
                    }
                }
                else
                {
                    objAppMenuSummary.lstMainmenu.Add(item);
                }
            }


            return objAppMenuSummary;

        }
    }
}
