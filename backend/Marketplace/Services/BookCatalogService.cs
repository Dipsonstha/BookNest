using Marketplace.Api.Dtos;
using Marketplace.Data;
using Marketplace.Domain;
using Marketplace.Services.Search;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

/// <inheritdoc />
public sealed class BookCatalogService : IBookCatalogService
{
    /// <summary>Gutenberg's press, near enough. Anything earlier is a typo.</summary>
    private const int EarliestPublicationYear = 1450;

    private readonly MarketplaceDbContext db;
    private readonly IBookSearchStrategy search;

    public BookCatalogService(MarketplaceDbContext db, IBookSearchStrategy search)
    {
        this.db = db;
        this.search = search;
    }

    public async Task<PagedResult<BookSummaryDto>> SearchAsync(
        BookQuery query,
        CancellationToken cancellationToken = default)
    {
        // AsNoTracking: every read here is projected straight to a DTO, so the change tracker
        // would only cost memory and time.
        IQueryable<Book> books = db.Books.AsNoTracking().Where(b => b.DeletedAt == null);

        books = search.Apply(books, query);
        books = await ApplyCategoryFilterAsync(books, query, cancellationToken);

        // Counted before paging, and in SQL - never by materialising the catalogue.
        var totalCount = await books.CountAsync(cancellationToken);

        if (totalCount == 0)
        {
            return PagedResult<BookSummaryDto>.Empty(query.Page, query.PageSize);
        }

        var items = await ApplySort(books, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(b => new BookSummaryDto
            {
                Id = b.PublicId,
                Slug = b.Slug,
                Title = b.Title,
                Subtitle = b.Subtitle,
                // Projected inside the query, so the authors arrive with the books in one
                // round trip rather than one query per row.
                Authors = b.Authors.OrderBy(ba => ba.Ordinal).Select(ba => ba.Author.Name).ToList(),
                Isbn13 = b.Isbn13,
                PublicationYear = b.PublicationYear,
                CoverMediaId = b.CoverMediaId,
                Category = new BookCategoryDto
                {
                    Id = b.Category.CategoryId,
                    Name = b.Category.Name,
                    Slug = b.Category.Slug,
                },
                // Read-only projection over listings: the whole point of separating the work
                // from the offers is being able to say "3 offers from NPR 700".
                OfferCount = b.Listings.Count(l =>
                    l.Status == ListingStatus.Published && l.QuantityAvailable > 0 && l.DeletedAt == null),
                LowestPrice = b.Listings
                    .Where(l => l.Status == ListingStatus.Published && l.QuantityAvailable > 0 && l.DeletedAt == null)
                    .Min(l => (decimal?)l.Price),
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BookSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<BookDetailDto?> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return await db.Books
            .AsNoTracking()
            .Where(b => b.PublicId == publicId && b.DeletedAt == null)
            .Select(b => new BookDetailDto
            {
                Id = b.PublicId,
                Slug = b.Slug,
                Title = b.Title,
                Subtitle = b.Subtitle,
                Authors = b.Authors.OrderBy(ba => ba.Ordinal).Select(ba => ba.Author.Name).ToList(),
                Isbn13 = b.Isbn13,
                Isbn10 = b.Isbn10,
                Publisher = b.Publisher,
                Edition = b.Edition,
                LanguageCode = b.LanguageCode,
                PublicationYear = b.PublicationYear,
                Description = b.Description,
                CoverMediaId = b.CoverMediaId,
                Category = new BookCategoryDto
                {
                    Id = b.Category.CategoryId,
                    Name = b.Category.Name,
                    Slug = b.Category.Slug,
                },
                OfferCount = b.Listings.Count(l =>
                    l.Status == ListingStatus.Published && l.QuantityAvailable > 0 && l.DeletedAt == null),
                LowestPrice = b.Listings
                    .Where(l => l.Status == ListingStatus.Published && l.QuantityAvailable > 0 && l.DeletedAt == null)
                    .Min(l => (decimal?)l.Price),
                CreatedAt = b.CreatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<BookDetailDto> CreateAsync(
        CreateBookRequest request,
        Guid actingUserId,
        CancellationToken cancellationToken = default)
    {
        var isbn13 = NormalizeAndValidateIsbn13(request.Isbn13);
        var isbn10 = NormalizeAndValidateIsbn10(request.Isbn10);
        ValidatePublicationYear(request.PublicationYear);

        var authors = CleanAuthors(request.Authors);
        var category = await RequireCategoryAsync(request.CategoryId, cancellationToken);

        if (isbn13 is not null)
        {
            var duplicate = await db.Books
                .AsNoTracking()
                .AnyAsync(b => b.Isbn13 == isbn13 && b.DeletedAt == null, cancellationToken);

            if (duplicate)
            {
                // A conflict, not a validation error: the request is well formed and the
                // caller most likely wants the book that already exists.
                throw new ConflictException(
                    $"A book with ISBN {isbn13} is already in the catalogue.",
                    "duplicate_isbn");
            }
        }

        var book = new Book
        {
            PublicId = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Subtitle = Trimmed(request.Subtitle),
            Isbn13 = isbn13,
            Isbn10 = isbn10,
            Publisher = Trimmed(request.Publisher),
            Edition = Trimmed(request.Edition),
            LanguageCode = Trimmed(request.LanguageCode)?.ToLowerInvariant(),
            PublicationYear = request.PublicationYear,
            Description = Trimmed(request.Description),
            CoverMediaId = request.CoverMediaId,
            CategoryId = category.CategoryId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actingUserId,
        };

        book.Slug = await GenerateUniqueSlugAsync(book.Title, authors.FirstOrDefault(), null, cancellationToken);
        book.SearchText = search.BuildSearchText(book.Title, book.Subtitle, authors, book.Publisher);

        db.Books.Add(book);
        await AttachAuthorsAsync(book, authors, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(book.PublicId, cancellationToken)
               ?? throw new InvalidOperationException("The book was created but could not be read back.");
    }

    public async Task<BookDetailDto> UpdateAsync(
        Guid publicId,
        UpdateBookRequest request,
        Guid actingUserId,
        CancellationToken cancellationToken = default)
    {
        var book = await db.Books
            .Include(b => b.Authors)
            .FirstOrDefaultAsync(b => b.PublicId == publicId && b.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("Book", publicId);

        var isbn13 = NormalizeAndValidateIsbn13(request.Isbn13);
        var isbn10 = NormalizeAndValidateIsbn10(request.Isbn10);
        ValidatePublicationYear(request.PublicationYear);

        var authors = CleanAuthors(request.Authors);
        var category = await RequireCategoryAsync(request.CategoryId, cancellationToken);

        if (isbn13 is not null && isbn13 != book.Isbn13)
        {
            var duplicate = await db.Books
                .AsNoTracking()
                .AnyAsync(b => b.Isbn13 == isbn13 && b.BookId != book.BookId && b.DeletedAt == null, cancellationToken);

            if (duplicate)
            {
                throw new ConflictException(
                    $"A different book with ISBN {isbn13} is already in the catalogue.",
                    "duplicate_isbn");
            }
        }

        var titleChanged = !string.Equals(book.Title, request.Title.Trim(), StringComparison.Ordinal);

        book.Title = request.Title.Trim();
        book.Subtitle = Trimmed(request.Subtitle);
        book.Isbn13 = isbn13;
        book.Isbn10 = isbn10;
        book.Publisher = Trimmed(request.Publisher);
        book.Edition = Trimmed(request.Edition);
        book.LanguageCode = Trimmed(request.LanguageCode)?.ToLowerInvariant();
        book.PublicationYear = request.PublicationYear;
        book.Description = Trimmed(request.Description);
        book.CoverMediaId = request.CoverMediaId;
        book.CategoryId = category.CategoryId;
        book.UpdatedAt = DateTime.UtcNow;
        book.UpdatedBy = actingUserId;

        if (titleChanged)
        {
            // Only when the title actually changes: a slug is a public URL, and churning it on
            // every edit breaks links and search-engine results for no benefit.
            book.Slug = await GenerateUniqueSlugAsync(
                book.Title, authors.FirstOrDefault(), book.BookId, cancellationToken);
        }

        book.SearchText = search.BuildSearchText(book.Title, book.Subtitle, authors, book.Publisher);

        db.BookAuthors.RemoveRange(book.Authors);
        book.Authors.Clear();
        await AttachAuthorsAsync(book, authors, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(book.PublicId, cancellationToken)
               ?? throw new InvalidOperationException("The book was updated but could not be read back.");
    }

    // ---- filtering -------------------------------------------------------------------

    private async Task<IQueryable<Book>> ApplyCategoryFilterAsync(
        IQueryable<Book> books,
        BookQuery query,
        CancellationToken cancellationToken)
    {
        int? categoryId = query.CategoryId;

        if (categoryId is null && !string.IsNullOrWhiteSpace(query.Category))
        {
            var slug = query.Category.Trim().ToLowerInvariant();
            categoryId = await db.Categories
                .AsNoTracking()
                .Where(c => c.Slug == slug)
                .Select(c => (int?)c.CategoryId)
                .FirstOrDefaultAsync(cancellationToken);

            if (categoryId is null)
            {
                // An unknown slug is an empty result, not an error: it is usually a stale link,
                // and a 404 on a search endpoint is misleading.
                return books.Where(_ => false);
            }
        }

        if (categoryId is null)
        {
            return books;
        }

        if (!query.IncludeSubcategories)
        {
            return books.Where(b => b.CategoryId == categoryId);
        }

        var ids = await DescendantCategoryIdsAsync(categoryId.Value, cancellationToken);
        return books.Where(b => ids.Contains(b.CategoryId));
    }

    /// <summary>
    /// A category and everything beneath it. Walked in memory over the whole category list,
    /// which is a small table read once - cheaper and clearer than a recursive CTE here.
    /// </summary>
    private async Task<List<int>> DescendantCategoryIdsAsync(int rootId, CancellationToken cancellationToken)
    {
        var all = await db.Categories
            .AsNoTracking()
            .Select(c => new { c.CategoryId, c.ParentCategoryId })
            .ToListAsync(cancellationToken);

        var byParent = all
            .Where(c => c.ParentCategoryId != null)
            .GroupBy(c => c.ParentCategoryId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(c => c.CategoryId).ToList());

        var result = new List<int> { rootId };
        var pending = new Queue<int>([rootId]);

        while (pending.Count > 0)
        {
            var current = pending.Dequeue();
            if (!byParent.TryGetValue(current, out var children))
            {
                continue;
            }

            foreach (var child in children.Where(child => !result.Contains(child)))
            {
                result.Add(child);
                pending.Enqueue(child);
            }
        }

        return result;
    }

    private static IQueryable<Book> ApplySort(IQueryable<Book> books, BookSort sort) => sort switch
    {
        BookSort.Title => books.OrderBy(b => b.Title).ThenBy(b => b.BookId),
        BookSort.TitleDescending => books.OrderByDescending(b => b.Title).ThenBy(b => b.BookId),
        BookSort.Oldest => books.OrderBy(b => b.CreatedAt).ThenBy(b => b.BookId),
        BookSort.MostOffers => books
            .OrderByDescending(b => b.Listings.Count(l =>
                l.Status == ListingStatus.Published && l.QuantityAvailable > 0 && l.DeletedAt == null))
            .ThenByDescending(b => b.CreatedAt)
            .ThenBy(b => b.BookId),

        // Newest, and the default. The tie-break on the key makes paging deterministic - without
        // it two books created in the same tick can swap places between pages and a client sees
        // one twice while never seeing the other.
        _ => books.OrderByDescending(b => b.CreatedAt).ThenBy(b => b.BookId),
    };

    // ---- writing ---------------------------------------------------------------------

    private async Task<Category> RequireCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        return await db.Categories
                   .AsNoTracking()
                   .FirstOrDefaultAsync(c => c.CategoryId == categoryId, cancellationToken)
               ?? throw new NotFoundException("Category", categoryId);
    }

    /// <summary>
    /// Resolves author names to rows, reusing an existing author whenever the normalised name
    /// matches so that "J.K. Rowling" and "JK Rowling" do not become two people.
    /// </summary>
    private async Task AttachAuthorsAsync(Book book, IReadOnlyList<string> authors, CancellationToken cancellationToken)
    {
        var normalized = authors
            .Select(name => new { Name = name, Normalized = SqlBookSearchStrategy.Normalize(name) })
            .Where(a => a.Normalized.Length > 0)
            .GroupBy(a => a.Normalized)
            .Select(g => g.First())
            .ToList();

        var keys = normalized.Select(a => a.Normalized).ToList();

        // One query for all of them rather than one per author.
        var existing = await db.Authors
            .Where(a => keys.Contains(a.NormalizedName))
            .ToListAsync(cancellationToken);

        byte ordinal = 0;

        foreach (var candidate in normalized)
        {
            var author = existing.FirstOrDefault(a => a.NormalizedName == candidate.Normalized);

            if (author is null)
            {
                author = new Author
                {
                    Name = candidate.Name,
                    NormalizedName = candidate.Normalized,
                    CreatedAt = DateTime.UtcNow,
                };
                db.Authors.Add(author);
                existing.Add(author);
            }

            book.Authors.Add(new BookAuthor { Book = book, Author = author, Ordinal = ordinal++ });
        }
    }

    private async Task<string> GenerateUniqueSlugAsync(
        string title,
        string? firstAuthor,
        long? excludeBookId,
        CancellationToken cancellationToken)
    {
        var baseSlug = Slugify(string.IsNullOrWhiteSpace(firstAuthor) ? title : $"{title} {firstAuthor}");

        if (baseSlug.Length == 0)
        {
            baseSlug = "book";
        }

        if (baseSlug.Length > 200)
        {
            baseSlug = baseSlug[..200].TrimEnd('-');
        }

        var candidate = baseSlug;
        var suffix = 2;

        while (await db.Books.AsNoTracking().AnyAsync(
                   b => b.Slug == candidate && (excludeBookId == null || b.BookId != excludeBookId),
                   cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }

    private static string Slugify(string value)
    {
        var normalized = SqlBookSearchStrategy.Normalize(value);
        return normalized.Replace(' ', '-');
    }

    // ---- validation ------------------------------------------------------------------

    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static IReadOnlyList<string> CleanAuthors(IReadOnlyList<string> authors)
    {
        var cleaned = authors
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => a.Trim())
            .ToList();

        if (cleaned.Count == 0)
        {
            throw new BusinessRuleException("At least one author is required.", "author_required");
        }

        if (cleaned.Any(a => a.Length > 200))
        {
            throw new BusinessRuleException("An author name cannot exceed 200 characters.", "author_too_long");
        }

        return cleaned;
    }

    private static void ValidatePublicationYear(short? year)
    {
        if (year is null)
        {
            return;
        }

        // Next year is allowed: books are catalogued ahead of publication.
        var maximum = DateTime.UtcNow.Year + 1;

        if (year < EarliestPublicationYear || year > maximum)
        {
            throw new BusinessRuleException(
                $"Publication year must be between {EarliestPublicationYear} and {maximum}.",
                "invalid_publication_year");
        }
    }

    /// <summary>
    /// Validates an optional ISBN-13, including its check digit.
    /// </summary>
    /// <remarks>
    /// Optional by design. Second-hand books frequently pre-date ISBNs or have lost the barcode,
    /// so requiring one would make much of the catalogue unlistable. Supplying a wrong one,
    /// however, is worse than supplying none: it silently merges or splits catalogue entries.
    /// </remarks>
    private static string? NormalizeAndValidateIsbn13(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = SqlBookSearchStrategy.NormalizeIsbn(value);

        if (digits.Length != 13 || !digits.All(char.IsDigit))
        {
            throw new BusinessRuleException(
                "An ISBN-13 must be 13 digits. Leave it empty if the book does not have one.",
                "invalid_isbn13");
        }

        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            sum += (digits[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }

        var check = (10 - (sum % 10)) % 10;

        if (check != digits[12] - '0')
        {
            throw new BusinessRuleException(
                $"The ISBN-13 '{value}' has an invalid check digit.",
                "invalid_isbn13_checksum");
        }

        return digits;
    }

    private static string? NormalizeAndValidateIsbn10(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = SqlBookSearchStrategy.NormalizeIsbn(value);

        if (digits.Length != 10)
        {
            throw new BusinessRuleException(
                "An ISBN-10 must be 10 characters. Leave it empty if the book does not have one.",
                "invalid_isbn10");
        }

        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            if (!char.IsDigit(digits[i]))
            {
                throw new BusinessRuleException("An ISBN-10 must be 10 characters.", "invalid_isbn10");
            }

            sum += (digits[i] - '0') * (10 - i);
        }

        var last = digits[9];
        sum += last == 'X' ? 10 : last - '0';

        if (sum % 11 != 0)
        {
            throw new BusinessRuleException(
                $"The ISBN-10 '{value}' has an invalid check digit.",
                "invalid_isbn10_checksum");
        }

        return digits;
    }
}
