using ModelEntities.SystemManageModel;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LogicLayers.DataProvider
{
    public class GalleryDataProvider : LogicLayes.DataProvider.ConnectionDataProvider
    {
        private readonly SQLExecuteNonQueryAsync _sqlExecuteNonQueryAsync;
        private readonly SQLGetListAsync _sqlGetListAsync;
        private readonly SQLGetAsync _sqlGetAsync;

        public GalleryDataProvider()
        {
            _sqlExecuteNonQueryAsync = new SQLExecuteNonQueryAsync();
            _sqlGetListAsync = new SQLGetListAsync();
            _sqlGetAsync = new SQLGetAsync();
        }

        public async Task AddGalleryAsync(GalleryInfo objGallery)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@GalleryName", objGallery.GalleryName),
                new SQLParam("@CoverImage", objGallery.CoverImage),
                new SQLParam("@Image", objGallery.Image),
                new SQLParam("@IsActive", objGallery.IsActive),
                new SQLParam("@IsVideo", objGallery.IsVideo),
                //new SQLParam("@AddedOn", objGallery.AddedOn),
                new SQLParam("@AddedBy", objGallery.AddedBy),
                new SQLParam("@Category", objGallery.Category),
                new SQLParam("@VideoLink", objGallery.VideoLink)
            };
            await _sqlExecuteNonQueryAsync.ExecuteNonQueryAsync("[dbo].[usp_Gallery_Insert]", param);
        }

        public async Task UpdateGalleryAsync(GalleryInfo objGallery)
        {
            List<SQLParam> param = new List<SQLParam>
            {
            new SQLParam("@GalleryID", objGallery.GalleryID),
            new SQLParam("@GalleryName", objGallery.GalleryName),
            new SQLParam("@CoverImage", objGallery.CoverImage),
            new SQLParam("@Image", objGallery.Image),
            new SQLParam("@DeleteImg", objGallery.DeleteImg),
            new SQLParam("@IsActive", objGallery.IsActive),
            new SQLParam("@IsVideo", objGallery.IsVideo),
            new SQLParam("@UpdatedBy", objGallery.UpdatedBy),
            new SQLParam("@Category", objGallery.Category),
            new SQLParam("@VideoLink", objGallery.VideoLink)
            };

            await _sqlExecuteNonQueryAsync.ExecuteNonQueryAsync("[dbo].[usp_Gallery_Update]", param);
        }


        public async Task<GalleryInfo> GetGalleryByIDAsync(Guid galleryID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@GalleryID", galleryID)
            };
            return await _sqlGetAsync.ExecuteAsObjectAsync<GalleryInfo>("[dbo].[usp_Gallery_SelectByID]", param);
        }

        public async Task<IList<GalleryInfo>> GetGalleryListAsync(string search = null, bool IsVideo=false, int row = 0, int fetch = 10)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                 new SQLParam("@Search", search),
                 new SQLParam("@IsVideo", IsVideo),
                 new SQLParam("@Row", row),
                 new SQLParam("@Fetch", fetch)
             };
            return await _sqlGetListAsync.ExecuteAsListAsync<GalleryInfo>("[dbo].[usp_Gallery_List]", param);
        }



        public async Task DeleteGalleryByIDAsync(Guid galleryID)
        {
            List<SQLParam> param = new List<SQLParam>
            {
                new SQLParam("@GalleryID", galleryID)
            };
            await _sqlExecuteNonQueryAsync.ExecuteNonQueryAsync("[dbo].[usp_Gallery_Delete]", param);
        }
    }
}
