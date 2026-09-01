using CommonServices.AppSettings;
using CommonServices.DataHandling;
using ModelEntities.AppCollection;
using ModelEntities.CommonEntities;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    internal class AppCollectionDataProvider : ConnectionDataProvider
    {
        //public AppCollectionDataProvider()
        //{
        //    SQLHandlerAsync.Connectionconfig = new GetAppSetting().ConnectionString;
        //}
        #region Collection
        public async Task<OutPutModel> CollectionAddUpdate(CollectionInfo objCollectionInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@CollectionID", objCollectionInfo.CollectionID),
                new SQLParam("@ParentID", objCollectionInfo.ParentID),
                new SQLParam("@CollectionName", objCollectionInfo.CollectionName),
                new SQLParam("@IsActive", objCollectionInfo.IsActive),
                new SQLParam("@Code", objCollectionInfo.Code),
                new SQLParam("@Image", objCollectionInfo.Image),
                new SQLParam("@AddedOn", objCollectionInfo.AddedOn),
                new SQLParam("@AddedBy", objCollectionInfo.AddedBy)

            };
            OutPutModel objOutPutModel = await new SQLGetAsync().ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_Collection_InsertUpdate]", param);
            return objOutPutModel;
        }
        public async Task<CollectionInfo> CollectionByID(int CollectionID, int ParentID)
        {
            SQLGetAsync objSQLGetAsync = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@CollectionID", CollectionID),
                new SQLParam("@ParentID", ParentID)
            };
            CollectionInfo objCollectionInfo = await objSQLGetAsync.ExecuteAsObjectAsync<CollectionInfo>("[dbo].[usp_Collection_Select]", param);

            return objCollectionInfo;
        }
        public async Task<SummaryCollection> CollectionList(SummaryCollection objSummaryCollection)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@Search", objSummaryCollection.Filter.Search)
            };
            var ds = await new SQLGetListAsync().ExecuteAsDataSetAsync("[dbo].[usp_AppCollection_ListAll]", param);
            objSummaryCollection.CollectionInfos = DataTableToListObject.DataTableToList<CollectionInfo>(ds.Tables[0]);
            objSummaryCollection.CollectionInfo = DataTableToListObject.DataTableToList<CollectionInfo>(ds.Tables[1]);

            return objSummaryCollection;
        }
        public async Task DeleteCollection(DeleteModelInfo objDeleteModel)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@CollectionID", objDeleteModel.DeletedID),
                new SQLParam("@DeletedBy", objDeleteModel.DeletedBy),
                new SQLParam("@DeletedOn", objDeleteModel.DeletedOn),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppCollection_Delete]", param);
        }
        #endregion

        #region Country
        public async Task<OutPutModel> CountryAddUpdate(CountryInfo objCountryInfo)
        {
            SQLGetAsync sQLGetAsync = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@CountryID", objCountryInfo.CountryID),
                new SQLParam("@ParentID", objCountryInfo.ParentID),
                new SQLParam("@Name", objCountryInfo.Name),
                new SQLParam("@Code", objCountryInfo.Code),
                new SQLParam("@Flag", objCountryInfo.Flag),
                new SQLParam("@Nationality", objCountryInfo.Nationality),
                new SQLParam("@Price", objCountryInfo.Price),
                new SQLParam("@CurrencySymbol", objCountryInfo.CurrencySymbol),
                new SQLParam("@AddedOn", objCountryInfo.AddedOn),
                new SQLParam("@AddedBy", objCountryInfo.AddedBy)

            };
            OutPutModel objOutPutModel = await sQLGetAsync.ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_Country_InsertUpdate]", param);
            return objOutPutModel;
        }
        public async Task<CountryInfo> CountryByID(int CountryID, int ParentID)
        {
            SQLGetAsync objSQLGetAsync = new SQLGetAsync();
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@CountryID", CountryID),
                new SQLParam("@ParentID", ParentID)
            };
            CountryInfo objCountryInfo = await objSQLGetAsync.ExecuteAsObjectAsync<CountryInfo>("[dbo].[usp_AppCountry_Select]", param);

            return objCountryInfo;
        }
        public async Task<List<CountryInfo>> CountryByParentID(int ParentID)
        {
            List<SQLParam> param = new List<SQLParam>()
            {
                new SQLParam("@ParentID", ParentID)
            };
            IList<CountryInfo> lst = await new SQLGetListAsync().ExecuteAsListAsync<CountryInfo>("[dbo].[usp_AppCountry_SelectByParentID]", param);
            return lst.ToList();
        }
        public async Task<SummaryCountry> CountryList(SummaryCountry objSummaryCountry)
        {
            SQLGetListAsync objSQLGetListAsync = new SQLGetListAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@Search", objSummaryCountry.Filter.Search)
            };

            var ds = await objSQLGetListAsync.ExecuteAsDataSetAsync("[dbo].[usp_AppCountry_ListAll]", param);
            objSummaryCountry.CountryInfos = DataTableToListObject.DataTableToList<CountryInfo>(ds.Tables[0]);
            objSummaryCountry.CountryInfo = DataTableToListObject.DataTableToList<CountryInfo>(ds.Tables[1]);

            return objSummaryCountry;
        }
        public async Task DeleteCountry(DeleteModelInfo objDeleteModel)
        {
            SQLExecuteNonQueryAsync sQLGetAsync = new SQLExecuteNonQueryAsync();
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@CountryID", objDeleteModel.DeletedID),
                new SQLParam("@DeletedBy", objDeleteModel.DeletedBy),
                new SQLParam("@DeletedOn", objDeleteModel.DeletedOn),
            };
            await sQLGetAsync.ExecuteNonQueryAsync("[dbo].[usp_AppCountry_Delete]", param);
        }
        #endregion
    }
}