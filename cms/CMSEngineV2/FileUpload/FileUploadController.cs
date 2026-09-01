using CMSEngineV2.Repos;
using LogicLayes.BusinessController;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Controllers
{
    public class FileUploadController : BaseController
    {
        private readonly ICheckPermission checkPermission;

        public FileUploadController(ICheckPermission checkPermission) : base(checkPermission)
        {
            this.checkPermission = checkPermission;
        }
        internal string SingleUploadimage(string uploadpath, string startfilename, IFormFile file)
        {
            try
            {
                int i = 0;
                CreateDirectory(uploadpath);
                if (new ImageValidation().IsValidExtension(file))
                {
                    var filename = new ImageValidation().GetNewFileName(startfilename + i, file);
                    startfilename = uploadpath + @"\" + filename;
                    string fullpath = checkPermission.GetHostEnvironment().WebRootPath + uploadpath + $@"\{filename}";
                    using FileStream fs = System.IO.File.Create(fullpath);
                    file.CopyTo(fs);
                    fs.Flush();
                    fs.Close();

                }

                return startfilename;
            }
            catch (Exception)
            {

                throw;
            }
        }


        private void CreateDirectory(string uploadpath)
        {
            // Directory.CreateDirectory recursively creates every missing intermediate
            // folder and no-ops if the path already exists, so this works for upload
            // paths of any depth (e.g. \media\gallery\albums\covers), unlike the
            // previous version which only ever created the first two path segments.
            string hoststr = checkPermission.GetHostEnvironment().WebRootPath;
            Directory.CreateDirectory(hoststr + uploadpath);
        }

        public async Task<IActionResult> UploadSiteImage()
        {
            string[] strFileNames;
            var profile = GetUserData();
            string vMessage = "Upload Successfully";
            try
            {
                if (profile == null)
                {
                    strFileNames = new string[0];
                    strFileNames[0] = "Session Expired. Please Login in Browser";
                    vMessage = "Session Expired. Please Login in Browser";
                    string vOutput = "<script>window.parent.CKEDITOR.tools.callFunction(" + 1 + ", \"" + strFileNames[0].Replace("\\", "/") + "\", \"" + vMessage + "\");</script>";
                    return Content(vOutput, "text/html");
                }
                var files = Request.Form.Files;
                strFileNames = Uploadimage("\\media\\site", "appmedia", files);
                await SaveImagesAsync(strFileNames[0]);
            }
            catch (Exception ex)
            {
                strFileNames = new string[1];
                strFileNames[0] = ex.Message;
            }
            if (!(strFileNames[0] == "Invalid File"))
            {
                //AppMedias ObjappMedias = new AppMedias()
                //{
                //    MediaFile = strFileNames[0]
                //};
                //new AppPagesController().SaveMediaFiles(ObjappMedias);
                string vOutput = "<script>window.parent.CKEDITOR.tools.callFunction(" + 1 + ", \"" + strFileNames[0].Replace("\\", "/") + "\", \"" + vMessage + "\");</script>";
                return Content(vOutput, "text/html");
            }
            else
            {
                vMessage = "Invalid File. Choose only Image";
                string vOutput = "<script>window.parent.CKEDITOR.tools.callFunction(" + 1 + ", \"" + strFileNames[0].Replace("\\", "/") + "\", \"" + vMessage + "\");</script>";
                return Content(vOutput, "text/html");
            }
        }
        // GET: /<controller>/
        internal string[] Uploadimage(string uploadpath, string startfilename, IFormFileCollection files)
        {
            try
            {
                int i = 0;
                CreateDirectory(uploadpath);
                string[] strFileNames = new string[files.Count];
                ImageValidation objImageValidation = new ImageValidation();
                foreach (var file in files)
                {
                    if (objImageValidation.IsValidExtension(file))
                    {
                        var filename = objImageValidation.GetNewFileName(startfilename + i, file);
                        strFileNames[i] = uploadpath + @"\" + filename;
                        i++;
                        string fullpath = checkPermission.GetHostEnvironment().WebRootPath + uploadpath + $@"\{filename}";
                        using FileStream fs = System.IO.File.Create(fullpath);
                        file.CopyTo(fs);
                        fs.Flush();
                        fs.Close();
                        //new Proccess(_hostingEnv).ResizeImage(fullpath);

                    }
                }
                return strFileNames;
            }
            catch (Exception)
            {

                throw;
            }

        }
        internal string[] Uploadimage(string uploadpath, string startfilename, IEnumerable<IFormFile> files)
        {
            try
            {
                int i = 0;
                CreateDirectory(uploadpath);
                string[] strFileNames = new string[files.Count()];
                ImageValidation objImageValidation = new ImageValidation();
                foreach (var file in files)
                {
                    if (objImageValidation.IsValidExtension(file))
                    {
                        var filename = objImageValidation.GetNewFileName(startfilename + i, file);
                        strFileNames[i] = uploadpath + @"\" + filename;
                        i++;
                        string fullpath = checkPermission.GetHostEnvironment().WebRootPath + uploadpath + $@"\{filename}";
                        using FileStream fs = System.IO.File.Create(fullpath);
                        file.CopyTo(fs);
                        fs.Flush();
                        fs.Close();
                        //new Proccess(_hostingEnv).ResizeImage(fullpath);

                    }
                }
                return strFileNames;
            }
            catch (Exception)
            {

                throw;
            }

        }

        internal string[] UploadCsvFiles(string uploadpath, string startfilename, IFormFileCollection files)
        {
            try
            {
                int i = 0;
                CreateDirectory(uploadpath);
                string[] strFileNames = new string[files.Count];
                foreach (var file in files)
                {
                    string exetension = file.FileName.Split('.').Last();
                    if (exetension == "csv")
                    {
                        var filename = new ImageValidation().GetNewFileName(startfilename + i, file);
                        strFileNames[i] = uploadpath + @"\" + filename;
                        i++;
                        string fullpath = checkPermission.GetHostEnvironment().WebRootPath + uploadpath + $@"\{filename}";
                        using (FileStream fs = System.IO.File.Create(fullpath))
                        {
                            file.CopyTo(fs);
                            fs.Flush();
                            fs.Close();
                            //new Proccess(_hostingEnv).ResizeImage(fullpath);
                        }

                    }
                }
                return strFileNames;
            }
            catch (Exception)
            {

                throw;
            }

        }
        public IActionResult UploadFilesWihtLocation()
        {
            string hoststr = checkPermission.GetHostEnvironment().WebRootPath;

            string[] strFileNames;
            ///string url = "";
            try
            {
                long size = 0;
                var files = Request.Form.Files;
                strFileNames = new string[files.Count];
                string fileLocation = Request.Form["UploadLocation"].ToString();
                string fileInitals = Request.Form["FileInitials"].ToString();
                if (string.IsNullOrEmpty(fileLocation))
                {
                    fileLocation = "\\media\\banner\\";
                }
                if (string.IsNullOrEmpty(fileInitals))
                {
                    fileInitals = "banner";
                }
                int i = 0;

                // UploadLocation arrives in the request body, so it must be resolved against
                // wwwroot and rejected if it escapes - otherwise a path containing ".." lets
                // an authenticated caller write anywhere the process can reach (audit E-09).
                string targetDirectory = ImageValidation.ResolveWithin(hoststr, fileLocation);
                if (targetDirectory == null)
                {
                    return Json(new[] { "Invalid upload location" });
                }
                Directory.CreateDirectory(targetDirectory);

                ImageValidation objImageValidation = new ImageValidation();

                foreach (var file in files)
                {
                    if (objImageValidation.IsValidExtension(file))
                    {
                        var filename = objImageValidation.GetNewFileName(fileInitals + i, file);
                        strFileNames[i] = fileLocation + filename;
                        string fullpath = Path.Combine(targetDirectory, filename);
                        size += file.Length;
                        using (FileStream fs = System.IO.File.Create(fullpath))
                        {
                            file.CopyTo(fs);
                            fs.Flush();
                            fs.Close();
                        }
                    }
                    else
                    {
                        strFileNames = new string[1];
                        strFileNames[0] = "Invalid File";
                    }
                    i = i + 1;
                }
            }
            catch (Exception ex)
            {
                strFileNames = new string[1];
                strFileNames[0] = ex.Message;
            }
            return Json(strFileNames);
        }
        public async Task<IActionResult> GetAllUploadedImages()
        {
            List<FileModelInfo> objList = await new AppFileUploaderController().GetAllUploadedImage(GetUserData().UserID, 0, 30);
            return View(objList);
        }
        public async Task<IActionResult> GetAllUploadedVideos()
        {
            List<FileModelInfo> objList = await new AppFileUploaderController().GetAllUploadedVideos(GetUserData().UserID, 0, 30);
            return View(objList);
        }
        internal string[] IsExists(string path)
        {
            var serv = checkPermission.GetHostEnvironment().WebRootPath;
            string[] pathname = path.Split(',');
            if (!Directory.Exists(serv + "\\" + pathname[0]))
            {
                Directory.CreateDirectory(serv + "\\" + pathname[0]);
            }
            if (!Directory.Exists(serv + "\\" + pathname[0] + "\\" + pathname[1]))
            {
                Directory.CreateDirectory(serv + pathname[0] + "\\" + pathname[1]);
            }
            return pathname;
        }
    }
}
