using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("MktCategory");

        builder.HasKey(c => c.CategoryId);
        builder.Property(c => c.CategoryId).UseIdentityColumn();

        builder.Property(c => c.Name).HasMaxLength(120).IsRequired();
        builder.Property(c => c.Slug).HasMaxLength(140).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(1000);
        builder.Property(c => c.DisplayOrder).HasDefaultValue(0);
        builder.Property(c => c.IsActive).HasDefaultValue(true);
        builder.Property(c => c.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(c => c.Slug).IsUnique().HasDatabaseName("UX_MktCategory_Slug");
        builder.HasIndex(c => c.ParentCategoryId).HasDatabaseName("IX_MktCategory_Parent");

        // NoAction: a self-referencing cascade is rejected by SQL Server, and deleting a
        // parent out from under its children should be refused rather than silently cascade.
        builder.HasOne(c => c.ParentCategory)
            .WithMany(c => c.Children)
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class AuthorConfiguration : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> builder)
    {
        builder.ToTable("MktAuthor");

        builder.HasKey(a => a.AuthorId);
        builder.Property(a => a.AuthorId).UseIdentityColumn();

        builder.Property(a => a.Name).HasMaxLength(200).IsRequired();
        builder.Property(a => a.NormalizedName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Unique on the normalised form so "J.K. Rowling" and "JK Rowling" cannot become two
        // authors - which is what makes the author-affinity recommendation trustworthy.
        builder.HasIndex(a => a.NormalizedName).IsUnique().HasDatabaseName("UX_MktAuthor_NormalizedName");
    }
}

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("MktBook");

        builder.HasKey(b => b.BookId);
        builder.Property(b => b.BookId).UseIdentityColumn();

        builder.Property(b => b.PublicId).HasDefaultValueSql("NEWID()");
        builder.Property(b => b.Slug).HasMaxLength(220).IsRequired();
        builder.Property(b => b.Title).HasMaxLength(400).IsRequired();
        builder.Property(b => b.Subtitle).HasMaxLength(400);

        // Digits only, no hyphens, so equality means what it looks like.
        builder.Property(b => b.Isbn13).HasMaxLength(13).IsFixedLength(false);
        builder.Property(b => b.Isbn10).HasMaxLength(10);

        builder.Property(b => b.Publisher).HasMaxLength(200);
        builder.Property(b => b.Edition).HasMaxLength(100);
        builder.Property(b => b.LanguageCode).HasMaxLength(8);
        builder.Property(b => b.Description).HasMaxLength(4000);
        builder.Property(b => b.SearchText).HasMaxLength(1200).IsRequired();

        builder.Property(b => b.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.HasIndex(b => b.PublicId).IsUnique().HasDatabaseName("UX_MktBook_PublicId");
        builder.HasIndex(b => b.Slug).IsUnique().HasDatabaseName("UX_MktBook_Slug");

        // Filtered: a great many books legitimately have no ISBN, and NULLs would otherwise
        // collide under a plain unique index in SQL Server.
        builder.HasIndex(b => b.Isbn13)
            .IsUnique()
            .HasFilter("[Isbn13] IS NOT NULL")
            .HasDatabaseName("UX_MktBook_Isbn13");

        builder.HasIndex(b => b.CategoryId).HasDatabaseName("IX_MktBook_Category");
        builder.HasIndex(b => b.SearchText).HasDatabaseName("IX_MktBook_SearchText");
        builder.HasIndex(b => b.Title).HasDatabaseName("IX_MktBook_Title");

        builder.HasOne(b => b.Category)
            .WithMany(c => c.Books)
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);

        // CoverMediaId points at AppMedias.MediaId. No FK: AppMedias belongs to the CMS and is
        // deliberately not mapped by this context.
        builder.Property(b => b.CoverMediaId);
    }
}

public class BookAuthorConfiguration : IEntityTypeConfiguration<BookAuthor>
{
    public void Configure(EntityTypeBuilder<BookAuthor> builder)
    {
        builder.ToTable("MktBookAuthor");

        builder.HasKey(ba => new { ba.BookId, ba.AuthorId });
        builder.Property(ba => ba.Ordinal).HasDefaultValue((byte)0);

        builder.HasOne(ba => ba.Book)
            .WithMany(b => b.Authors)
            .HasForeignKey(ba => ba.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        // NoAction: removing an author must not silently strip credits from books.
        builder.HasOne(ba => ba.Author)
            .WithMany(a => a.Books)
            .HasForeignKey(ba => ba.AuthorId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(ba => ba.AuthorId).HasDatabaseName("IX_MktBookAuthor_Author");
    }
}
