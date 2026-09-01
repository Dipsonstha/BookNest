using System.Collections.Generic;

namespace LogicLayes.ContentSources
{
    public enum ContentFieldType
    {
        Text,
        RichText,
        Image,
        Number,
        Date,
        Url,
        Boolean
    }

    public class ContentFieldDescriptor
    {
        public string FieldName { get; set; }
        public string DisplayName { get; set; }
        public ContentFieldType FieldType { get; set; }
    }

    public class ContentSourceQuery
    {
        public int ItemCount { get; set; } = 10;
        public string SortBy { get; set; }
        public bool SortDescending { get; set; }
        public Dictionary<string, string> Filters { get; set; } = new Dictionary<string, string>();
    }

    public class ContentItem
    {
        // Keyed by the source's own field names (see IContentSourceProvider.GetAvailableFields()).
        public Dictionary<string, object> Values { get; set; } = new Dictionary<string, object>();
    }
}
