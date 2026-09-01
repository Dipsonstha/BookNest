using Microsoft.AspNetCore.Http;
using System.Collections.Generic;

namespace CMSEngineV2.Models
{
    public sealed class DocumentUploadRow
    {
        public string DocumentType { get; set; }
        public List<IFormFile> Files { get; set; } = new();
    }
}
