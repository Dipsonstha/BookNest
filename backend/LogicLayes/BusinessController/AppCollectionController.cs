using CommonServices.DataHandling;
using LogicLayes.DataProvider;
using ModelEntities.AppCollection;
using ModelEntities.CommonEntities;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class AppCollectionController
    {
        #region Collection
        public async Task<OutPutModel> CollectionAddUpdate(CollectionInfo objCollectionInfo, AfterUserLogin objAfterUserLogin)
        {
            objCollectionInfo.AddedBy = objAfterUserLogin.UserID;
            OutPutModel objOutPutModel = await new AppCollectionDataProvider().CollectionAddUpdate(objCollectionInfo);
            return objOutPutModel;
        }
        public async Task<CollectionInfo> CollectionByID(int CollectionID, int ParentID)
        {
            return await new AppCollectionDataProvider().CollectionByID(CollectionID, ParentID);
        }

        public async Task<SummaryCollection> GetCollectionList(SummaryCollection objSummaryCollection)
        {
            if (objSummaryCollection.Filter == null)
            {
                objSummaryCollection.Filter = new FilterInfo();
            }
            objSummaryCollection = await new AppCollectionDataProvider().CollectionList(objSummaryCollection);
            return objSummaryCollection;
        }
        public async Task<SummaryCollection> GetCollectionListDrop()
        {
            SummaryCollection objSummaryCollection = new SummaryCollection();
            if (objSummaryCollection.Filter == null)
            {
                objSummaryCollection.Filter = new FilterInfo();
            }
            objSummaryCollection = await new AppCollectionDataProvider().CollectionList(objSummaryCollection);
            return objSummaryCollection;
        }
        public async Task DeleteCollection(DeleteModelInfo objDeleteModel)
        {
            await new AppCollectionDataProvider().DeleteCollection(objDeleteModel);
        }
        #endregion
        #region Country
        public async Task<OutPutModel> CountryAddUpdate(CountryInfo objCountryInfo, AfterUserLogin objAfterUserLogin)
        {
            objCountryInfo.AddedBy = objAfterUserLogin.UserID;
            OutPutModel objOutPutModel = await new AppCollectionDataProvider().CountryAddUpdate(objCountryInfo);

            return objOutPutModel;
        }
        public async Task<CountryInfo> CountryByID(int CountryID, int ParentID)
        {
            return await new AppCollectionDataProvider().CountryByID(CountryID, ParentID);
        }
        public async Task<List<CountryInfo>> CountryByParentID(int ParentID)
        {
            return await new AppCollectionDataProvider().CountryByParentID(ParentID);
        }
        public async Task<SummaryCountry> GetCountryList(SummaryCountry objSummaryCountry)
        {
            if (objSummaryCountry.Filter == null)
            {
                objSummaryCountry.Filter = new FilterInfo();
            }
            objSummaryCountry = await new AppCollectionDataProvider().CountryList(objSummaryCountry);
            return objSummaryCountry;
        }
        public async Task<SummaryCountry> GetCountryListDrop()
        {
            SummaryCountry objSummaryCountry = new SummaryCountry();

            objSummaryCountry = await new AppCollectionDataProvider().CountryList(objSummaryCountry);
            return objSummaryCountry;
        }
        public async Task DeleteCountry(DeleteModelInfo objDeleteModel, Guid deletedBy)
        {
            objDeleteModel.DeletedBy = deletedBy;
            await new AppCollectionDataProvider().DeleteCountry(objDeleteModel);
        }
        #endregion

    }
}
