using CommonServices.DataHandling;
using LogicLayes.DataProvider;
using ModelEntities.AppPageSeoEntities;
using ModelEntities.BlogEntities;
using ModelEntities.CommonEntities;
using ModelEntities.PageListing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.BusinessController
{
    public class AppPageSeoController
    {
        #region Seo
        public async Task AppPageSeoAddAsync(AppPageSeoInfo objAppPageSeo, Guid Addedby)
        {
            objAppPageSeo.AddedBy = Addedby;
            objAppPageSeo.URLAlias = StringManuplation.GenerateSlug(objAppPageSeo.URLAlias);
            await new AppPageSeoDataProvider().AppPageSeoAddAsync(objAppPageSeo);
        }
        //public void AppPageSeoUpdate(AppPageSeoInfo objAppPageSeo)
        //{
        //    AppPageSeoDataProvider objAppPageSeoProvider = new AppPageSeoDataProvider();
        //    objAppPageSeoProvider.AppPageSeoUpdate(objAppPageSeo);
        //}
        public async Task<AppPageSeoInfo> AppPageSeoGetByIDAsync(Guid AppPageseoGuid)
        {
            AppPageSeoInfo objInfo = await new AppPageSeoDataProvider().AppPageSeoGetByIDAsync(AppPageseoGuid);
            if (objInfo == null)
            {
                objInfo = new AppPageSeoInfo()
                {
                    LinkGUID = AppPageseoGuid
                };
            }
            return objInfo;
        }
        public async Task<SummaryAppPageSeoInfo> AppPageSeoGetListAsync(SummaryAppPageSeoInfo summaryAppPageSeo)
        {
            summaryAppPageSeo.ListPage = await new AppPageSeoDataProvider().AppPageSeoGetListAsync(summaryAppPageSeo.Filter);
            summaryAppPageSeo.Page = new PageListed<AppPageSeoInfo>
               (summaryAppPageSeo.ListPage, summaryAppPageSeo.Filter.Row, summaryAppPageSeo.Filter.Fetch).CreateListForView();
            summaryAppPageSeo.Paging.HasNextPage = summaryAppPageSeo.Page.HasNextPage;
            summaryAppPageSeo.Paging.HasPreviousPage = summaryAppPageSeo.Page.HasPreviousPage;
            summaryAppPageSeo.Paging.Next = summaryAppPageSeo.Page.Next;
            summaryAppPageSeo.Paging.Prev = summaryAppPageSeo.Page.Prev;
            return summaryAppPageSeo;
        }
        public async Task AppPageSeoDeleteByIDAsync(DeleteModelInfo deleteModelInfo, Guid deletedBy)
        {
            deleteModelInfo.DeletedBy = deletedBy;
            AppPageSeoDataProvider objAppPageSeoProvider = new AppPageSeoDataProvider();
            await objAppPageSeoProvider.AppPageSeoDeleteByIDAsync(deleteModelInfo);
        }
        #endregion
        #region Blog
        public async Task<SummaryAppBlog> AppBlogsGetListAsync(FilterInfo objFilter)
        {

            SummaryAppBlog objSummaryAppBlog = new SummaryAppBlog();


            objSummaryAppBlog.LstBlog = await new AppPageSeoDataProvider().AppBlogsGetListAsync(objFilter);
            objSummaryAppBlog.Page = new PageListed<AppBlogInfo>
               (objSummaryAppBlog.LstBlog, objSummaryAppBlog.Filter.Row, objSummaryAppBlog.Filter.Fetch).CreateListForView();

            objSummaryAppBlog.Paging.HasNextPage = objSummaryAppBlog.Page.HasNextPage;
            objSummaryAppBlog.Paging.HasPreviousPage = objSummaryAppBlog.Page.HasPreviousPage;
            objSummaryAppBlog.Paging.Next = objSummaryAppBlog.Page.Next;
            objSummaryAppBlog.Paging.Prev = objSummaryAppBlog.Page.Prev;

            return objSummaryAppBlog;
        }
        public async Task<AppBlogInfo> AppBlogsGetByIDAsync(Guid blogID)
        {
            var ds = await new AppPageSeoDataProvider().AppBlogsGetByIDAsync(blogID);
            AppBlogInfo objInfo = new AppBlogInfo();
            var lstpageid = new List<OnlyPageID>();
            if (ds != null && ds.Tables != null && ds.Tables.Count > 0)
            {
                objInfo = DataTableToListObject.DataTableToList<AppBlogInfo>(ds.Tables[0])[0];
                if (objInfo == null)
                {
                    return null;
                }
                lstpageid = DataTableToListObject.DataTableToList<OnlyPageID>(ds.Tables[1]);
            }
            return objInfo;
        }
        public async Task<OutPutModel> AppPagesBlogAddAsync(AppBlogInfo objAppblog, Guid UserID)
        {
            if (objAppblog.PageID == Guid.Empty)
            {
                objAppblog.PageID = Guid.NewGuid();
            }
            objAppblog.IsActive = true;
            if (string.IsNullOrEmpty(objAppblog.PageUrl))
            {
                objAppblog.PageUrl = StringManuplation.GenerateSlug(objAppblog.Title);
            }
            objAppblog.AddedBy = UserID;
            AppPageSeoDataProvider objAppPagesDataProvider = new AppPageSeoDataProvider();
            OutPutModel objoutPutModel = await objAppPagesDataProvider.AppBlogsAddAsync(objAppblog);
            objAppblog.BlogID = objoutPutModel.BlogID;
            //await objAppPagesDataProvider.AppBlogsCategoryAsync(objAppblog);
            return objoutPutModel;
        }
        public async Task DeleteBlogAsync(DeleteModelInfo deleteModelInfo, Guid UserID)
        {
            deleteModelInfo.DeletedBy = UserID;
            await new AppPageSeoDataProvider().AppBlogDeleteAsync(deleteModelInfo);
        }

        public async Task<BlogSite> AppPagesGetByUrlAsync(string PageUrl, string Menuurl)
        {
            var ds = await new AppPageSeoDataProvider().AppPagesGetByUrlAsync(PageUrl, Menuurl);
            BlogSite ObjBlogSite = new BlogSite();
            if (ds != null && ds.Tables != null && ds.Tables.Count > 0)
            {
                ObjBlogSite.Recommended = DataTableToListObject.DataTableToList<BlogInfo>(ds.Tables[0]);
                var list = DataTableToListObject.DataTableToList<AppBlogInfo>(ds.Tables[1]);
                if (list != null && list.Count != 0)
                {
                    ObjBlogSite.Blog = list[0];
                }
                ObjBlogSite.RecentPost = DataTableToListObject.DataTableToList<BlogInfo>(ds.Tables[2]);
            }
            return ObjBlogSite;
        }
        #endregion
    }
}
