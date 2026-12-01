using System;

namespace HmKorozyon.Models
{
    public class ProductItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Name_EN { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Description_EN { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public string IconClass { get; set; } = string.Empty;
        public string LinkUrl { get; set; } = string.Empty;
        public bool IsDynamic { get; set; }
        public string PageContent { get; set; } = string.Empty;
        public string PageContent_EN { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? DataSheetPath { get; set; }
        public int OrderIndex { get; set; } = 0;
    }

    public class CategoryItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Name_EN { get; set; } = string.Empty;
        public string IconClass { get; set; } = string.Empty;
        public string ParentCategoryId { get; set; } = string.Empty;
    }

    public class ServiceItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Name_EN { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Description_EN { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public string IconClass { get; set; } = string.Empty;
        public string LinkUrl { get; set; } = string.Empty;
        public bool IsDynamic { get; set; }
        public string PageContent { get; set; } = string.Empty;
        public string PageContent_EN { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
    }

    public class ServiceCategoryItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Name_EN { get; set; } = string.Empty;
        public string IconClass { get; set; } = string.Empty;
    }

    public class BlogItem
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Title_EN { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Summary_EN { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Content_EN { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsPublished { get; set; } = true;
    }

    public class GalleryItem
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Title_EN { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
