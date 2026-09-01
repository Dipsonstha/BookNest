namespace ModelEntities.SystemManageModel
{
    // Generic replacement for the old travel-specific dashboard stats model.
    public sealed class GenericDashboardStats
    {
        public int TotalPages { get; set; }
        public int TotalSections { get; set; }
        public int TotalReviews { get; set; }
        public int TotalGalleryItems { get; set; }
        public int TotalMembers { get; set; }
        public int TotalEvents { get; set; }
    }
}
