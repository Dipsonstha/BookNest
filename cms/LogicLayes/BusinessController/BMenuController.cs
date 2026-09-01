using LogicLayes.DataProvider;
using ModelEntities.CommonEntities;
using ModelEntities.MenuEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class BMenuController
    {
        public async Task AddNewMenu(ParentMenuManagement objMenuDetails,Guid AddedBy)
        {
            objMenuDetails.AddedBy = AddedBy;
            await new AppMenuDataProvider().AddNewMenuAsync(objMenuDetails);
        }
        /*   public void AddNewSubMenu(ParentMenuManagement objMenuDetails)
           {
               new AppMenuDataProvider().AddNewChildMenu(objMenuDetails);
           }*/

        public void RemoveParentMenu(DeleteModelInfo objMenuDetails)
        {
            new AppMenuDataProvider().DeleteMainMenu(objMenuDetails);
        }

        public void RemoveChildMenu(DeleteModelInfo objMenuDetails)
        {
            new AppMenuDataProvider().DeleteSubMenu(objMenuDetails);
        }

        public async Task<IList<ParentMenuManagement>> GetAllMenu()
        {
            IList<ParentMenuManagement> data = await new AppMenuDataProvider().AllMenu();
            return data;
        }
        public async Task<IList<ParentMenuManagement>> GetAllParentMenu()
        {
            IList<ParentMenuManagement> data = await new AppMenuDataProvider().AllParentMenu();
            return data;
        }

        public async Task UpdateOrder(NewMenuOrderModel objMenuDetails)
        {
            await new AppMenuDataProvider().UpdateOrderOfMenu(objMenuDetails);
        }
        public async Task UpdateChildOrder(NewMenuOrderModel objMenuDetails)
        {
            await new AppMenuDataProvider().UpdateOrderOfChildMenu(objMenuDetails);
        }
        public async Task<ParentMenuManagement> GetMenuByID(Guid MenuID)
        {
            return await new AppMenuDataProvider().GetMenuByID(MenuID);
        }
    }
}
