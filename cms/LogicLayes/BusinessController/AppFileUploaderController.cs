using CommonServices.DataHandling;
using LogicLayes.DataProvider;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class AppFileUploaderController
    {
        public async Task UploadFiles(string Files, Guid UserID)
        {
            string mediaType = StringManuplation.CheckExtention(Files);
            FileModelInfo objFileModelInfo = new FileModelInfo()
            {
                MediaFile = Files,
                MediaType = mediaType,
                AddedBy = UserID
            };
            await new AppFileUploadDataProvider().UploadFiles(objFileModelInfo);
        }
        public async Task UploadFiles(string Files,string Mediatype, Guid UserID)
        {
            string mediaType = Mediatype;
            FileModelInfo objFileModelInfo = new FileModelInfo()
            {
                MediaFile = Files,
                MediaType = mediaType,
                AddedBy = UserID
            };
            await new AppFileUploadDataProvider().UploadFiles(objFileModelInfo);
        }
        public async Task<List<FileModelInfo>> GetAllUploadedImage(Guid UserID, int Row, int Fetch)
        {
            return await new AppFileUploadDataProvider().GetAllUploadedImage(UserID, Row, Fetch);
        }
        public async Task<List<FileModelInfo>> GetAllUploadedVideos(Guid UserID, int Row, int Fetch)
        {
            return await new AppFileUploadDataProvider().GetAllUploadedVideos(UserID, Row, Fetch);
        }
        public async Task AppProductImageUpdateAsync(AppProductImageInfo objAppProductImage, Guid AddedBy)
        {
            if (objAppProductImage.ImageswithOrders != null)
            {
                objAppProductImage.ImageswithOrders = objAppProductImage.ImageswithOrders.Where(x => !string.IsNullOrEmpty(x.Image)).ToList();
            }
            

            objAppProductImage.Images = new AppJson().Serialize(objAppProductImage.ImageswithOrders);
            objAppProductImage.AddedBy = AddedBy;
            await new AppFileUploadDataProvider().AppProductImageUpdateAsync(objAppProductImage);
        }
        public async Task<AppProductImageInfo> AppProductImageGetByIDAsync(Guid LinkGUID)
        {
            AppProductImageInfo objInfo = await new AppFileUploadDataProvider().AppProductImageGetByIDAsync(LinkGUID);
            if (objInfo == null)
            {
                objInfo = new AppProductImageInfo()
                {
                    LinkGUID = LinkGUID
                };
            }
            else
            {
                objInfo.ImageswithOrders = await new AppJson().Deserialize<List<ImageswithOrder>>(objInfo.Images);
            }
            return objInfo;
        }
        public async Task<IList<FileModelInfo>> AppMediaByType(string type)
        {
            return await new AppFileUploadDataProvider().AppMediaByType(type);
        }
    }
}
