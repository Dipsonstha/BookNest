using CMSEngineV2.Repos;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.AppCollection;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Controllers
{
    public class CollectionController : BaseController
    {
        private readonly ICheckPermission checkPermission;
        public CollectionController(ICheckPermission checkPermission) : base(checkPermission)
        {
            this.checkPermission = checkPermission;
        }
        #region CollectionInfo
        [HttpGet]
        public async Task<IActionResult> AddCollectionAsync(int CollectionID, int ParentID)
        {
            CollectionInfo objCollectionInfo = new CollectionInfo();
            objCollectionInfo.CollectionID = CollectionID;
            objCollectionInfo.ParentID = ParentID;
            if (CollectionID == 0 && ParentID == 0)
            {
                return View();
            }
            else if (CollectionID == 0 && ParentID != 0)
            {
                return View(objCollectionInfo);
            }
            objCollectionInfo = await new AppCollectionController().CollectionByID(CollectionID, ParentID);
            return View(objCollectionInfo);
        }
        [HttpPost]
        public async Task<IActionResult> AddCollection(CollectionInfo objCollectionInfo)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(objCollectionInfo);
                }
                var imagePath = Request.Form.Files.Where(x => x.Name == "collectionImage").FirstOrDefault();
                if (imagePath != null)
                {
                    string filepathImage = new FileUploadController(checkPermission).SingleUploadimage("\\media\\Logo", "collection", imagePath);
                    objCollectionInfo.Image = filepathImage;
                    //objCollectionInfo.Image = new ProcessImage(hostEnv).MediumSize(objCollectionInfo.Image);
                    //await new ProcessImage(hostEnv).DeleteImageAsync(filepath[0]);
                }
                var userdetails = GetUserData();
                OutPutModel objOutPutModel = await new AppCollectionController().CollectionAddUpdate(objCollectionInfo, userdetails);
                if (objOutPutModel.OutValue == 1)
                {
                    SetMessage("Name Already Exists!", false);
                    return View(objCollectionInfo);
                }
                SetMessage("Added Successfully", true);
            }
            catch (Exception ex)
            {
                SetMessage(ex.Message, false);
            }
            return RedirectToAction("CollectionList");

            //            else
            //            {
            //                OutPutModel objOutPutModel = await objAppJson.Deserialize<OutPutModel>(tuple.Item1);
            //                if (objOutPutModel.OutValue == 1)
            //                {
            //                    SetMessage("Name Already Exists!", false);
            //                    return View(objCollectionInfo);
            //    }
            //    SummaryStaticCollection.staticSummaryCollection = null;
            //                SetMessage(UpdateMessage, true);
            //                if (objCollectionInfo.ParentID == 0 && objCollectionInfo.CollectionID == 0 || objCollectionInfo.ParentID != 0 && objCollectionInfo.CollectionID == 0)
            //                {
            //                    SetMessage(AddedMessage, true);
            //}
            //            }

            // // return url
        }
        [HttpGet]
        public async Task<IActionResult> CollectionList(SummaryCollection objSummaryCollection)
        {
            objSummaryCollection = await new AppCollectionController().GetCollectionList(objSummaryCollection);
            return View(objSummaryCollection);
        }
        [HttpGet]
        public IActionResult DeleteCollection()
        {
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteCollection([FromBody] DeleteModelInfo objDeleteModel)
        {
            if (objDeleteModel == null || objDeleteModel.DeletedID == 0)
            {
                return PartialView("_deleteunsuccess");
            }
            await new AppCollectionController().DeleteCollection(objDeleteModel);
            SummaryStaticCollection.staticSummaryCollection = null;
            return PartialView("_deleteSuccess");
        }
        #endregion
        #region CountryInfo
        [HttpGet]
        public async Task<IActionResult> CountryByParentID(int ParentID)
        {
            if (ParentID == 0)
            {
                return Ok();
            }
            List<CountryInfo> lstCountry = await new AppCollectionController().CountryByParentID(ParentID);
            return Ok(lstCountry);
        }

        [HttpGet]
        public async Task<IActionResult> AddCountry(int CountryID, int ParentID)
        {
            CommonParameter objCommonParameter = new CommonParameter();
            CountryInfo objCountryInfo = new CountryInfo();
            objCommonParameter.CommonIdOne = ParentID;
            objCommonParameter.CommonIdTwo = CountryID;
            objCountryInfo.CountryID = CountryID;
            objCountryInfo.ParentID = ParentID;
            if (CountryID == 0 && ParentID == 0)
            {
                return View();
            }
            else if (CountryID == 0 && ParentID != 0)
            {
                return View(objCountryInfo);
            }
            objCountryInfo = await new AppCollectionController().CountryByID(CountryID, ParentID);
            return View(objCountryInfo);
        }

        [HttpPost]
        [Route("AddCountry")]
        public async Task<IActionResult> AddCountry(CountryInfo objCountryInfo)
        {
            if (!ModelState.IsValid)
            {
                return View(objCountryInfo);
            }
            var flagPath = Request.Form.Files.Where(x => x.Name == "countryFlag").FirstOrDefault();

            if (flagPath != null)
            {
                string filepathFlag = new FileUploadController(checkPermission).SingleUploadimage("\\media\\Flag", "country", flagPath);
                objCountryInfo.Flag = filepathFlag;
                //objCollectionInfo.Image = new ProcessImage(hostEnv).MediumSize(objCollectionInfo.Image);
                //await new ProcessImage(hostEnv).DeleteImageAsync(filepath[0]);
            }
            var profile = GetUserData();
            var outPutModel = await new AppCollectionController().CountryAddUpdate(objCountryInfo, profile);

            SetMessage("Update Successfully", true);
            if (outPutModel.OutValue == 1)
            {
                SetMessage("Name Already Exists!", false);
                return View(objCountryInfo);
            }
            if (objCountryInfo.ParentID == 0 && objCountryInfo.CountryID == 0 || objCountryInfo.ParentID != 0 && objCountryInfo.CountryID == 0)
            {
                SetMessage("Added SuccessFully", true);
            }
            //checkPermission.RemoveMemoryCache(Company);
            //await ClearWebsiteMemoryCache(Company);
            return RedirectToAction("CountryList"); // return url
        }
        [HttpGet]
        public async Task<IActionResult> CountryList(SummaryCountry objSummaryCountry)
        {
            objSummaryCountry = await new AppCollectionController().GetCountryList(objSummaryCountry);
            return View(objSummaryCountry);

        }
        [HttpGet]
        public async Task<IActionResult> DeleteCountry()
        {
            return PartialView("_delete");
        }
        [HttpPost]
        public async Task<IActionResult> DeleteCountry([FromBody] DeleteModelInfo objDeleteModel)
        {
            try
            {
                if (objDeleteModel == null || objDeleteModel.DeletedID == 0)
                {
                    return PartialView("_deleteunsuccess");
                }
                var profile = GetUserData();
                await new AppCollectionController().DeleteCountry(objDeleteModel, profile.UserID);
            }
            catch (Exception ex)
            {

                return PartialView("_deleteunsuccess");
            }
            return PartialView("_deleteSuccess");
        }
        #endregion
    }
}
