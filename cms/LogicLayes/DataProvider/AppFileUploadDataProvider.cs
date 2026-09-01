using ModelEntities.CommonEntities;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    internal class AppFileUploadDataProvider: ConnectionDataProvider
    {
        internal async Task UploadFiles(FileModelInfo objFileModelInfo)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                 new SQLParam("@MediaFile", objFileModelInfo.MediaFile),
                 new SQLParam("@AddedOn", objFileModelInfo.AddedOn),
                 new SQLParam("@MediaType", objFileModelInfo.MediaType),
                 new SQLParam("@AddedBy", objFileModelInfo.AddedBy),
            };

            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppMedias_Insert]", param);
        }
        internal async Task<List<FileModelInfo>> GetAllUploadedImage(Guid UserID, int Rows, int Fetch)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                 new SQLParam("@Rows", Rows),
                 new SQLParam("@Fetch", Fetch)
                //new KeyValuePair<string, object>("@UserID", UserID)
            };
            
            IList<FileModelInfo> ObjFileUpload = await new SQLGetListAsync().ExecuteAsListAsync<FileModelInfo>("[dbo].[usp_GetAllImages]", param);
            return ObjFileUpload.ToList();
        }
        internal async Task<List<FileModelInfo>> GetAllUploadedVideos(Guid UserID, int Rows, int Fetch)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                 new SQLParam("@Rows", Rows),
                 new SQLParam("@Fetch", Fetch)
                //new KeyValuePair<string, object>("@UserID", UserID)
            };
            IList<FileModelInfo> ObjFileUpload = await new SQLGetListAsync().ExecuteAsListAsync<FileModelInfo>("[dbo].[usp_GetAllVideos]", param);
            return ObjFileUpload.ToList();
        }
        internal async Task AppProductImageUpdateAsync(AppProductImageInfo objAppProductImage)
        {

            List<SQLParam> param = new List<SQLParam>
            {
                 new SQLParam("@ProductImageid", objAppProductImage.ProductImageid),
                 new SQLParam("@ProductImageGUID", objAppProductImage.ProductImageGUID),
                 new SQLParam("@LinkGUID", objAppProductImage.LinkGUID),
                 new SQLParam("@CoverImage", objAppProductImage.CoverImage),
                 new SQLParam("@Images", objAppProductImage.Images),
                 new SQLParam("@AddedOn", objAppProductImage.AddedOn),
                 new SQLParam("@AddedBy", objAppProductImage.AddedBy),
            };

            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppProductImage_update]", param);
        }
        internal async Task<AppProductImageInfo> AppProductImageGetByIDAsync(Guid LinkGUID)
        {
            //Your implementation logic
            List<SQLParam> param = new List<SQLParam>
            {
                 new SQLParam("@LinkGUID", LinkGUID),
            };
            AppProductImageInfo objAppProductImageInfo=  await new SQLGetAsync().ExecuteAsObjectAsync<AppProductImageInfo>("[dbo].[usp_AppProductImage_select]", param);
            return objAppProductImageInfo;
        }
        internal async Task<IList<FileModelInfo>> AppMediaByType(string type)
        {
            //Your implementation logic
            List<SQLParam> param = new ()
            {
                 new SQLParam("@MediaType", type),
            };
            IList<FileModelInfo> lstFileModel = await new SQLGetListAsync()
                .ExecuteAsListAsync<FileModelInfo>("[dbo].[usp_AppMedias_selectByType]", param);
            return lstFileModel;
        }
    }
}
