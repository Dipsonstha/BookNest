using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace ModelEntities.CommonEntities
{
    public class PagingInfo
    {
        public bool HasNextPage { get; set; }
        public bool HasPreviousPage { get; set; }
        public int Next { get; set; }
        public int Prev { get; set; }

    }
    public class FilterInfo
    {
        public string Search { get; set; }
        public string Tags { get; set; }
        public int FilterIntID { get; set; }
        public int FilterIntIDTwo { get; set; }
        public Guid FilterGuidID { get; set; }
        public string Alies { get; set; }
        public Guid FilterGuidIDOne { get; set; }
        public Guid BranchGUID { get; set; }
        public int Status { get; set; }
        public string StatusWithComma { get; set; }
        public int Row { get; set; }
        public int Fetch { get; set; } = 20;

        public int DRow { get; set; } = 1;
        public int DFetch { get; set; } = 20;

        public int FRow { get; set; } = 1;
        public int FFetch { get; set; } = 4;

        public string From { get; set; }
        public DateTime? ForFrom { get; set; }
        public DateTime? ForTo { get; set; }
        public string To { get; set; }
        public string SearchTwo { get; set; }
        public bool IsTrue { get; set; }
        public int IsActive { get; set; }
        public Guid AddedBy { get; set; }
        public bool IsCancel { get; set; }
        public bool IsExport { get; set; }
        public bool IsVideo { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
    }

    public class NewFilterInfo
    {
        public string Search { get; set; } = string.Empty;
        public string Tags { get; set; }
        public int FilterIntID { get; set; }
        public int FilterIntIDTwo { get; set; }
        public Guid FilterGuidID { get; set; }
        public string Alies { get; set; }
        public Guid FilterGuidIDOne { get; set; }
        public Guid BranchGUID { get; set; }
        public int Status { get; set; }
        public string StatusWithComma { get; set; }
        public int Row { get; set; } = 1;
        public int Fetch { get; set; } = 10;
        public string From { get; set; }
        public DateTime? ForFrom { get; set; }
        public DateTime? ForTo { get; set; }
        public string To { get; set; }
        public string SearchTwo { get; set; }
        public bool IsTrue { get; set; }
        public int IsActive { get; set; }
        public Guid AddedBy { get; set; }
        public bool IsCancel { get; set; }
        public bool IsExport { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
    }

    public class RecaptchaResponse
    {
        public bool Success { get; set; }

        [JsonPropertyName("error-codes")]
        public List<string> ErrorCodes { get; set; }
    }
}
