using LogicLayers.DataProvider;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LogicLayers.BusinessController
{
    public class GalleryController : MainBusinessController
    {
        private readonly GalleryDataProvider _galleryDataProvider;

        public GalleryController()
        {
            _galleryDataProvider = new GalleryDataProvider();
        }

        public async Task GalleryAddAsync(GalleryInfo objGallery, Guid addedBy)
        {
            objGallery.AddedBy = addedBy;
            objGallery.AddedOn = CurrentDatetime;
            await _galleryDataProvider.AddGalleryAsync(objGallery);
        }

        public async Task GalleryUpdateAsync(GalleryInfo objGallery, Guid updatedBy)
        {
            objGallery.UpdatedBy = updatedBy; 
            await _galleryDataProvider.UpdateGalleryAsync(objGallery);
        }


        public async Task<GalleryInfo> GalleryGetByIDAsync(Guid galleryID)
        {
            return await _galleryDataProvider.GetGalleryByIDAsync(galleryID);
        }

        public async Task<GallerySummary> GalleryGetListAsync(GallerySummary gallerySummary)
        {
            if (gallerySummary.Filter == null)
            {
                gallerySummary.Filter = new FilterInfo();
            }

            GallerySummary objGallerySummary = new GallerySummary();

            IList<GalleryInfo> lstGallery = await _galleryDataProvider.GetGalleryListAsync(gallerySummary.Filter.Search,
                gallerySummary.Filter.IsVideo, gallerySummary.Filter.Row, gallerySummary.Filter.Fetch);

            objGallerySummary.PageGallery = new PageListed<GalleryInfo>().CreateListForView(lstGallery.ToList(), gallerySummary.Filter.Row, gallerySummary.Filter.Fetch);

            return objGallerySummary;
        }



        public async Task GalleryDeleteByIDAsync(Guid galleryID)
        {
            await _galleryDataProvider.DeleteGalleryByIDAsync(galleryID);
        }
    }
}
