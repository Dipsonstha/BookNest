using System.Linq.Expressions;
using Marketplace.Api.Dtos;
using Marketplace.Data;
using Marketplace.Domain;
using Marketplace.Services.Search;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

/// <inheritdoc />
public sealed class ListingService : IListingService
{
    /// <summary>
    /// Statuses in which a seller may edit price, quantity, condition or notes.
    /// </summary>
    /// <remarks>
    /// Not <see cref="ListingStatus.PendingModeration"/>: a listing under review must not change
    /// under the moderator. Not Rejected, Suspended or Archived either - those are resolved by a
    /// transition, not by an edit. Editing a live listing's price or stock is routine and does
    /// not send it back for re-moderation; changing which book it offers is impossible, because
    /// that is a different offer and the request carries no book.
    /// </remarks>
    private static readonly HashSet<ListingStatus> EditableStatuses =
    [
        ListingStatus.Draft,
        ListingStatus.ChangesRequested,
        ListingStatus.Approved,
        ListingStatus.Published,
    ];

    private readonly MarketplaceDbContext db;
    private readonly IBookSearchStrategy search;

    public ListingService(MarketplaceDbContext db, IBookSearchStrategy search)
    {
        this.db = db;
        this.search = search;
    }

    // ---- reading ---------------------------------------------------------------------

    public async Task<PagedResult<ListingSummaryDto>> SearchAsync(
        ListingQuery query,
        CancellationToken cancellationToken = default)
    {
        var listings = PubliclyVisible(query.IncludeSoldOut);

        // Offer-level filters.
        if (query.BookId is { } bookPublicId)
        {
            listings = listings.Where(l => l.Book.PublicId == bookPublicId);
        }

        if (query.Condition is { } condition)
        {
            listings = listings.Where(l => l.Condition == condition);
        }

        if (query.SellerId is { } sellerId)
        {
            listings = listings.Where(l => l.SellerUserId == sellerId);
        }

        if (query.MinPrice is { } minPrice)
        {
            listings = listings.Where(l => l.Price >= minPrice);
        }

        if (query.MaxPrice is { } maxPrice)
        {
            listings = listings.Where(l => l.Price <= maxPrice);
        }

        // Book-level filters, applied through the relationship rather than duplicated onto the
        // listing. Reuses the catalogue's own search implementation: composed as a subquery so
        // EF emits EXISTS and the whole thing stays one statement.
        if (query.HasBookFilters)
        {
            var books = await MatchingBooksAsync(query, cancellationToken);
            listings = listings.Where(l => books.Contains(l.BookId));
        }

        var totalCount = await listings.CountAsync(cancellationToken);

        if (totalCount == 0)
        {
            return PagedResult<ListingSummaryDto>.Empty(query.Page, query.PageSize);
        }

        var items = await ApplySort(listings, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(SummaryProjection)
            .ToListAsync(cancellationToken);

        return new PagedResult<ListingSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<ListingDetailDto?> GetAsync(
        Guid publicId,
        Guid? callerUserId,
        CancellationToken cancellationToken = default)
    {
        var listing = await db.Listings
            .AsNoTracking()
            .Where(l => l.PublicId == publicId && l.DeletedAt == null)
            .Select(DetailProjection)
            .FirstOrDefaultAsync(cancellationToken);

        if (listing is null)
        {
            return null;
        }

        var isOwner = callerUserId is { } caller && caller == listing.SellerId;

        // A non-owner sees a listing only while it is published. Anything else - a draft, a
        // rejected offer, one under review - is not a public thing, and answering "it exists but
        // you may not see it" would leak that it exists at all.
        if (!isOwner && listing.Status != ListingStatus.Published)
        {
            return null;
        }

        return isOwner
            ? listing
            : listing with { Status = null, QuantitySold = null };
    }

    public async Task<PagedResult<ListingDetailDto>> GetMineAsync(
        Guid sellerUserId,
        MyListingQuery query,
        CancellationToken cancellationToken = default)
    {
        var listings = db.Listings
            .AsNoTracking()
            .Where(l => l.SellerUserId == sellerUserId && l.DeletedAt == null);

        if (query.Status is { } status)
        {
            listings = listings.Where(l => l.Status == status);
        }

        var totalCount = await listings.CountAsync(cancellationToken);

        if (totalCount == 0)
        {
            return PagedResult<ListingDetailDto>.Empty(query.Page, query.PageSize);
        }

        var items = await ApplySort(listings, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(DetailProjection)
            .ToListAsync(cancellationToken);

        return new PagedResult<ListingDetailDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
        };
    }

    // ---- writing ---------------------------------------------------------------------

    public async Task<ListingDetailDto> CreateAsync(
        CreateListingRequest request,
        Guid sellerUserId,
        CancellationToken cancellationToken = default)
    {
        ValidateCondition(request.Condition);

        var book = await db.Books
            .AsNoTracking()
            .Where(b => b.PublicId == request.BookId && b.DeletedAt == null)
            .Select(b => new { b.BookId })
            .FirstOrDefaultAsync(cancellationToken);

        if (book is null)
        {
            // Deliberately not "so we created it". The catalogue is shared, and a seller writing
            // to it through a listing endpoint is exactly how a catalogue fills with duplicates.
            // Adding a book is the catalogue-admin workflow from Step 7.
            throw new NotFoundException("Book", request.BookId);
        }

        var now = DateTime.UtcNow;

        var listing = new Listing
        {
            PublicId = Guid.NewGuid(),

            // From the token, never from the request - the request has no such field.
            SellerUserId = sellerUserId,

            BookId = book.BookId,
            Condition = request.Condition,
            Price = request.Price,
            QuantityAvailable = request.QuantityAvailable,
            QuantitySold = 0,

            // Always Draft. A seller cannot post a listing straight to Published.
            Status = ListingStatus.Draft,

            SellerNotes = Trimmed(request.SellerNotes),
            LocationText = Trimmed(request.LocationText),
            CreatedAt = now,
            CreatedBy = sellerUserId,
        };

        db.Listings.Add(listing);
        await db.SaveChangesAsync(cancellationToken);

        return await RequireDetailAsync(listing.PublicId, cancellationToken);
    }

    public async Task<ListingDetailDto> UpdateAsync(
        Guid publicId,
        UpdateListingRequest request,
        Guid sellerUserId,
        CancellationToken cancellationToken = default)
    {
        ValidateCondition(request.Condition);

        var listing = await RequireOwnedAsync(publicId, sellerUserId, cancellationToken);

        if (!EditableStatuses.Contains(listing.Status))
        {
            throw new ConflictException(
                $"A listing cannot be edited while it is {listing.Status}.",
                "listing_not_editable");
        }

        listing.Condition = request.Condition;
        listing.Price = request.Price;
        listing.QuantityAvailable = request.QuantityAvailable;
        listing.SellerNotes = Trimmed(request.SellerNotes);
        listing.LocationText = Trimmed(request.LocationText);
        listing.UpdatedAt = DateTime.UtcNow;
        listing.UpdatedBy = sellerUserId;

        await SaveWithConcurrencyCheckAsync(cancellationToken);

        return await RequireDetailAsync(publicId, cancellationToken);
    }

    public async Task ArchiveAsync(
        Guid publicId,
        Guid sellerUserId,
        CancellationToken cancellationToken = default)
    {
        var listing = await RequireOwnedAsync(publicId, sellerUserId, cancellationToken);

        if (listing.Status == ListingStatus.Archived)
        {
            return;
        }

        // Through the state machine, which refuses to archive a suspended listing - a seller
        // must not be able to make a moderator's decision disappear.
        var result = ListingStateMachine.Validate(
            listing.Status, ListingStatus.Archived, ListingActor.Owner, reason: null);

        if (!result.IsAllowed)
        {
            throw new ConflictException(result.Error!, "invalid_listing_transition");
        }

        listing.Status = ListingStatus.Archived;
        listing.UpdatedAt = DateTime.UtcNow;
        listing.UpdatedBy = sellerUserId;

        await SaveWithConcurrencyCheckAsync(cancellationToken);
    }

    public async Task<ListingDetailDto> TransitionAsync(
        Guid publicId,
        ListingStatus target,
        Guid actingUserId,
        CancellationToken cancellationToken = default)
    {
        var listing = await RequireOwnedAsync(publicId, actingUserId, cancellationToken);

        var result = ListingStateMachine.Validate(
            listing.Status, target, ListingActor.Owner, reason: null);

        if (!result.IsAllowed)
        {
            throw new ConflictException(result.Error!, "invalid_listing_transition");
        }

        ApplyStatus(listing, target, actingUserId);
        await SaveWithConcurrencyCheckAsync(cancellationToken);

        return await RequireDetailAsync(publicId, cancellationToken);
    }

    public async Task<ListingDetailDto> ModerateAsync(
        Guid publicId,
        ModerateListingRequest request,
        Guid moderatorUserId,
        CancellationToken cancellationToken = default)
    {
        var listing = await db.Listings
            .FirstOrDefaultAsync(l => l.PublicId == publicId && l.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("Listing", publicId);

        var target = request.Decision switch
        {
            ModerationDecision.Approved => ListingStatus.Approved,
            ModerationDecision.Rejected => ListingStatus.Rejected,
            ModerationDecision.ChangesRequested => ListingStatus.ChangesRequested,
            ModerationDecision.Suspended => ListingStatus.Suspended,
            ModerationDecision.Reinstated => ListingStatus.Approved,
            _ => throw new BusinessRuleException("Unknown moderation decision.", "unknown_decision"),
        };

        var result = ListingStateMachine.Validate(
            listing.Status, target, ListingActor.Moderator, request.Reason);

        if (!result.IsAllowed)
        {
            throw new ConflictException(result.Error!, "invalid_listing_transition");
        }

        var from = listing.Status;
        ApplyStatus(listing, target, moderatorUserId);

        // Append-only: who decided what, when and why stays recoverable.
        db.ListingModerations.Add(new ListingModeration
        {
            ListingId = listing.ListingId,
            ModeratorUserId = moderatorUserId,
            Decision = request.Decision,
            Reason = Trimmed(request.Reason),
            FromStatus = from,
            ToStatus = target,
            CreatedAt = DateTime.UtcNow,
        });

        await SaveWithConcurrencyCheckAsync(cancellationToken);

        // Approval puts the offer on sale in the same action, which is what a moderator
        // approving a listing means in practice.
        if (target == ListingStatus.Approved && request.Decision == ModerationDecision.Approved)
        {
            ApplyStatus(listing, ListingStatus.Published, moderatorUserId);
            await SaveWithConcurrencyCheckAsync(cancellationToken);
        }

        return await RequireDetailAsync(publicId, cancellationToken);
    }

    // ---- helpers ---------------------------------------------------------------------

    /// <summary>
    /// Offers a buyer may see: published, not deleted, and by default in stock.
    /// </summary>
    /// <remarks>
    /// Mirrors <see cref="Listing.IsPurchasable"/>, expressed as a query so it runs in SQL. The
    /// filtered index <c>IX_MktListing_Purchasable</c> covers exactly this predicate.
    /// </remarks>
    private IQueryable<Listing> PubliclyVisible(bool includeSoldOut)
    {
        var listings = db.Listings
            .AsNoTracking()
            .Where(l => l.Status == ListingStatus.Published && l.DeletedAt == null);

        return includeSoldOut ? listings : listings.Where(l => l.QuantityAvailable > 0);
    }

    private async Task<List<long>> MatchingBooksAsync(ListingQuery query, CancellationToken cancellationToken)
    {
        var bookQuery = query.ToBookQuery();
        var books = search.Apply(db.Books.AsNoTracking().Where(b => b.DeletedAt == null), bookQuery);

        if (query.CategoryId is { } categoryId)
        {
            books = query.IncludeSubcategories
                ? books.Where(b => DescendantIds(categoryId).Contains(b.CategoryId))
                : books.Where(b => b.CategoryId == categoryId);
        }
        else if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var slug = query.Category.Trim().ToLowerInvariant();
            books = books.Where(b => b.Category.Slug == slug);
        }

        return await books.Select(b => b.BookId).ToListAsync(cancellationToken);
    }

    private List<int> DescendantIds(int rootId)
    {
        var all = db.Categories.AsNoTracking()
            .Select(c => new { c.CategoryId, c.ParentCategoryId })
            .ToList();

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

            foreach (var child in children.Where(c => !result.Contains(c)))
            {
                result.Add(child);
                pending.Enqueue(child);
            }
        }

        return result;
    }

    private static IQueryable<Listing> ApplySort(IQueryable<Listing> listings, ListingSort sort) => sort switch
    {
        ListingSort.PriceLowToHigh => listings.OrderBy(l => l.Price).ThenBy(l => l.ListingId),
        ListingSort.PriceHighToLow => listings.OrderByDescending(l => l.Price).ThenBy(l => l.ListingId),

        // Condition is stored ascending from New, so ordering ascending puts the best first.
        ListingSort.ConditionBest => listings.OrderBy(l => l.Condition).ThenBy(l => l.ListingId),

        // Newest, and the default. Tie-broken on the key so paging is deterministic: without it
        // two listings published in the same tick can swap places between pages.
        _ => listings.OrderByDescending(l => l.PublishedAt ?? l.CreatedAt).ThenBy(l => l.ListingId),
    };

    /// <summary>
    /// Projections as expression trees, not methods.
    /// </summary>
    /// <remarks>
    /// EF Core translates an expression tree into SQL. A call to an ordinary static method is
    /// opaque to it, so the query materialises the entity and runs the method client-side -
    /// where the navigation properties are null because nothing loaded them, and the book comes
    /// back as a NullReferenceException. Keeping these as <see cref="Expression{TDelegate}"/>
    /// fields means the book, its authors and its category are selected in the same statement.
    /// </remarks>
    private static readonly Expression<Func<Listing, ListingSummaryDto>> SummaryProjection = l => new ListingSummaryDto
    {
        Id = l.PublicId,
        SellerId = l.SellerUserId,
        Book = new ListingBookDto
        {
            Id = l.Book.PublicId,
            Slug = l.Book.Slug,
            Title = l.Book.Title,
            Subtitle = l.Book.Subtitle,
            Authors = l.Book.Authors.OrderBy(ba => ba.Ordinal).Select(ba => ba.Author.Name).ToList(),
            Isbn13 = l.Book.Isbn13,
            PublicationYear = l.Book.PublicationYear,
            CoverMediaId = l.Book.CoverMediaId,
            Category = new BookCategoryDto
            {
                Id = l.Book.Category.CategoryId,
                Name = l.Book.Category.Name,
                Slug = l.Book.Category.Slug,
            },
        },
        Condition = l.Condition,
        Price = l.Price,
        QuantityAvailable = l.QuantityAvailable,
        IsAvailable = l.QuantityAvailable > 0,
        LocationText = l.LocationText,
        PublishedAt = l.PublishedAt,
    };

    private static readonly Expression<Func<Listing, ListingDetailDto>> DetailProjection = l => new ListingDetailDto
    {
        Id = l.PublicId,
        SellerId = l.SellerUserId,
        Book = new ListingBookDto
        {
            Id = l.Book.PublicId,
            Slug = l.Book.Slug,
            Title = l.Book.Title,
            Subtitle = l.Book.Subtitle,
            Authors = l.Book.Authors.OrderBy(ba => ba.Ordinal).Select(ba => ba.Author.Name).ToList(),
            Isbn13 = l.Book.Isbn13,
            PublicationYear = l.Book.PublicationYear,
            CoverMediaId = l.Book.CoverMediaId,
            Category = new BookCategoryDto
            {
                Id = l.Book.Category.CategoryId,
                Name = l.Book.Category.Name,
                Slug = l.Book.Category.Slug,
            },
        },
        Condition = l.Condition,
        Price = l.Price,
        QuantityAvailable = l.QuantityAvailable,
        IsAvailable = l.Status == ListingStatus.Published && l.QuantityAvailable > 0,
        SellerNotes = l.SellerNotes,
        LocationText = l.LocationText,
        Status = l.Status,
        QuantitySold = l.QuantitySold,
        ImageMediaIds = l.Images.OrderBy(i => i.SortOrder).Select(i => i.MediaId).ToList(),
        PublishedAt = l.PublishedAt,
        CreatedAt = l.CreatedAt,
    };

    private async Task<ListingDetailDto> RequireDetailAsync(Guid publicId, CancellationToken cancellationToken)
    {
        return await db.Listings
                   .AsNoTracking()
                   .Where(l => l.PublicId == publicId)
                   .Select(DetailProjection)
                   .FirstOrDefaultAsync(cancellationToken)
               ?? throw new InvalidOperationException("The listing was written but could not be read back.");
    }

    /// <summary>
    /// Loads a listing for modification, refusing when the caller is not its seller.
    /// </summary>
    /// <remarks>
    /// The 404-before-403 order is deliberate: a listing that does not exist and one that exists
    /// but belongs to someone else are distinguishable here only because the caller is
    /// authenticated and the identifier is an unguessable GUID.
    /// </remarks>
    private async Task<Listing> RequireOwnedAsync(
        Guid publicId,
        Guid sellerUserId,
        CancellationToken cancellationToken)
    {
        var listing = await db.Listings
            .FirstOrDefaultAsync(l => l.PublicId == publicId && l.DeletedAt == null, cancellationToken)
            ?? throw new NotFoundException("Listing", publicId);

        if (listing.SellerUserId != sellerUserId)
        {
            throw new ForbiddenException("This listing belongs to another seller.");
        }

        return listing;
    }

    private static void ApplyStatus(Listing listing, ListingStatus target, Guid actingUserId)
    {
        listing.Status = target;
        listing.UpdatedAt = DateTime.UtcNow;
        listing.UpdatedBy = actingUserId;

        if (target == ListingStatus.PendingModeration)
        {
            listing.SubmittedAt = DateTime.UtcNow;
        }

        if (target == ListingStatus.Published)
        {
            listing.PublishedAt ??= DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Saves, turning a lost optimistic-concurrency race into a 409 rather than a 500.
    /// </summary>
    /// <remarks>
    /// <c>MktListing.RowVersion</c> is a <c>rowversion</c>, so EF adds it to the WHERE clause of
    /// every UPDATE and the write affects no rows if someone else changed the listing first. The
    /// caller is told to re-read rather than silently overwriting the other change.
    /// </remarks>
    private async Task SaveWithConcurrencyCheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "This listing was changed by someone else while you were editing it. Reload and try again.",
                "listing_concurrency_conflict");
        }
    }

    private static void ValidateCondition(BookCondition condition)
    {
        if (!Enum.IsDefined(typeof(BookCondition), condition))
        {
            throw new BusinessRuleException(
                $"'{condition}' is not a valid book condition.",
                "invalid_condition");
        }
    }

    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
