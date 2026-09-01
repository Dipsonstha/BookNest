using Microsoft.SqlServer.Server;
using ModelEntities.AppPageSeoEntities;
using ModelEntities.BlogEntities;
using ModelEntities.CommonEntities;
using SQLHelper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LogicLayes.DataProvider
{
    internal class AppPageSeoDataProvider : ConnectionDataProvider
    {
        internal async Task AppPageSeoAddAsync(AppPageSeoInfo objAppPageSeo)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@AddedBy", objAppPageSeo.AddedBy),
                new SQLParam("@AddedOn", objAppPageSeo.AddedOn),
                new SQLParam("@AppPageSeoGUID", objAppPageSeo.AppPageSeoGUID),
                new SQLParam("@LinkGUID", objAppPageSeo.LinkGUID),
                new SQLParam("@Title", objAppPageSeo.Title),
                new SQLParam("@MetaDescription", objAppPageSeo.MetaDescription),
                new SQLParam("@Metakeywords", objAppPageSeo.Metakeywords),
                new SQLParam("@URLAlias", objAppPageSeo.URLAlias),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppPageSeo_update]", param);
        }
        internal async Task<AppPageSeoInfo> AppPageSeoGetByIDAsync(Guid AppPageSeoGUID)
        {
            //Your implementation logic
            List<SQLParam> param = new()
            {
                new SQLParam("@AppPageSeoGUID", AppPageSeoGUID),
            };
            AppPageSeoInfo objAppPageSeoInfo = await new SQLGetAsync().ExecuteAsObjectAsync<AppPageSeoInfo>("[dbo].[usp_AppPageSeo_select]", param);
            return objAppPageSeoInfo;
        }
        internal async Task<List<AppPageSeoInfo>> AppPageSeoGetListAsync(FilterInfo filterInfo)
        {
            //Your implementation logic
            List<SQLParam> param = new()
            {
                new SQLParam("@Search", filterInfo.Search),
                new SQLParam("@Row", filterInfo.Row),
                new SQLParam("@Fetch", filterInfo.Fetch),
            };
            var lstAppPageSeoInfo = await new SQLGetListAsync().ExecuteAsListAsync<AppPageSeoInfo>("[dbo].[usp_AppPageSeo_listAll]", param);
            return lstAppPageSeoInfo.ToList();
        }
        internal async Task AppPageSeoDeleteByIDAsync(DeleteModelInfo deleteModelInfo)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@DeletedGuidID", deleteModelInfo.DeletedGuidID),
                new SQLParam("@DeletedOn", deleteModelInfo.DeletedOn),
                new SQLParam("@DeletedBy", deleteModelInfo.DeletedBy),
            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppCategory_delete]", param);
        }
        #region Blog
        internal async Task<IList<AppBlogInfo>> AppBlogsGetListAsync(FilterInfo objFilter)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@row", objFilter.Row),
                new SQLParam("@Fetch", objFilter.Fetch),
                new SQLParam("@From", objFilter.From),
                new SQLParam("@To", objFilter.To),
                new SQLParam("@Search", objFilter.Search),
            };
            param.Add(new SQLParam("@PageID", null));
            if (objFilter.FilterGuidID != Guid.Empty)
            {
                param.Add(new SQLParam("@PageID", objFilter.FilterGuidID));
            }
            IList<AppBlogInfo> lstAppPagesInfo = await new SQLGetListAsync().ExecuteAsListAsync<AppBlogInfo>("[dbo].[usp_AppBlogs_listAll]", param);
            return lstAppPagesInfo;
        }

        internal async Task<DataSet> AppBlogsGetByIDAsync(Guid blogId)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@blogId", blogId)
            };
            DataSet ds = await new SQLGetListAsync().ExecuteAsDataSetAsync("[dbo].[usp_AppBlogs_select]", param);
            return ds;
        }
        internal async Task<OutPutModel> AppBlogsAddAsync(AppBlogInfo objAppBlog)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@PageID", objAppBlog.PageID),
                new SQLParam("@BlogID", objAppBlog.BlogID),
                new SQLParam("@Title", objAppBlog.Title),
                new SQLParam("@ContentType", objAppBlog.ContentType),
                new SQLParam("@Description", objAppBlog.Description),
                new SQLParam("@PageUrl", objAppBlog.PageUrl),
                new SQLParam("@Keyword", objAppBlog.Keyword),
                new SQLParam("@SeoImage", objAppBlog.SeoImage),
                new SQLParam("@IsActive", objAppBlog.IsActive),
                new SQLParam("@Content", objAppBlog.Content),
                new SQLParam("@IsDraft", objAppBlog.IsDraft),
                new SQLParam("@PostedOn", objAppBlog.PostedOn),
                new SQLParam("@AddedOn", objAppBlog.AddedOn),
                new SQLParam("@AddedBy", objAppBlog.AddedBy)
            };

            var outputvalue = await new SQLGetAsync().ExecuteAsObjectAsync<OutPutModel>("[dbo].[usp_AppBlogs_update]", param);
            return outputvalue;
        }
        private List<SqlDataRecord> MultipleCategory(AppBlogInfo objAppBlog)
        {
            List<SqlDataRecord> datatable = new List<SqlDataRecord>();
            SqlMetaData[] sqlMetaData = new SqlMetaData[4];

            sqlMetaData[0] = new SqlMetaData("PageID", SqlDbType.UniqueIdentifier);
            sqlMetaData[1] = new SqlMetaData("BlogID", SqlDbType.UniqueIdentifier);
            sqlMetaData[2] = new SqlMetaData("AddedOn", SqlDbType.DateTime);
            sqlMetaData[3] = new SqlMetaData("AddedBy", SqlDbType.UniqueIdentifier);
            SqlDataRecord row = new SqlDataRecord(sqlMetaData);
            for (int i = 0; i < objAppBlog.PageIDs.Length; i++)
            {
                row.SetValues(new object[] {
                       objAppBlog.PageIDs[i],
                        objAppBlog.BlogID,
                         objAppBlog.AddedOn,
                        objAppBlog.AddedBy
                    });
                datatable.Add(row);
                row = new SqlDataRecord(sqlMetaData);
            }
            return datatable;
        }
        internal async Task AppBlogsCategoryAsync(AppBlogInfo objAppBlog)
        {
            var data = MultipleCategory(objAppBlog);
            List<SQLParam> param = new()
            {
                new SQLParam("@multipleblogcategory", data)
            };
            await new SQLExecuteNonQueryAsync().ExecuteAsTableAsync("[dbo].[usp_TY_multipleblogcategory]", param, true);
        }
        internal async Task AppBlogDeleteAsync(DeleteModelInfo deleteModelInfo)
        {
            List<SQLParam> param = new()
            {
                new SQLParam("@DeletedGuidID", deleteModelInfo.DeletedGuidID),
                new SQLParam("@DeletedOn", deleteModelInfo.DeletedOn),
                new SQLParam("@DeletedBy", deleteModelInfo.DeletedBy),

            };
            await new SQLExecuteNonQueryAsync().ExecuteNonQueryAsync("[dbo].[usp_AppBlog_Delete]", param);
        }
        internal async Task<DataSet> AppPagesGetByUrlAsync(string PageUrl, string Menuurl)
        {

            List<SQLParam> param = new()
            {
                new SQLParam("@PageUrl", PageUrl),
                new SQLParam("@Menuurl", Menuurl),
            };

            DataSet ds = await new SQLGetListAsync().ExecuteAsDataSetAsync("[dbo].[usp_GetNewsEvent_select]", param);

           // var objAppPagesInfo = SQLH.ExecuteAsObject<AppPagesInfo>("[dbo].[usp_GetNewsEvent_select]", ParaMeterCollection);
            return ds;
        }

        #endregion


    }
}
