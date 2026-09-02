using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Marketplace.Api.Dtos;
using Marketplace.Domain;
using Xunit;

namespace Marketplace.Tests.EndToEnd;

/// <summary>
/// Seller offers, driven over HTTP against the running application and the real database.
/// </summary>
/// <remarks>
/// The central concern is ownership. BookNest has no seller role - every user sells - so the
/// only thing standing between one seller and another seller's listing is a comparison of the
/// token's subject against <c>SellerUserId</c>. These tests exercise that from both sides.
/// </remarks>
[Collection("api pipeline")]
public class ListingsApiTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ApiPipelineFixture site;

    public ListingsApiTests(ApiPipelineFixture site)
    {
        this.site = site;
        site.RequireSite();
    }

    // ---- helpers -------------------------------------------------------------------

    private async Task<Guid> ACatalogueBookAsync()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>("api/books?pageSize=1", Json);

        Assert.True(page!.Items.Count > 0, "No catalogue books. Run the Books tests or seed a book first.");
        return page.Items[0].Id;
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, string? token, object? body = null)
    {
        var message = site.Get(path, token);
        message.Method = method;

        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        return await site.Client.SendAsync(message);
    }

    private async Task<ListingDetailDto> CreateListingAsync(string token, Guid? bookId = null, decimal price = 500m)
    {
        var response = await SendAsync(HttpMethod.Post, "api/listings", token, new CreateListingRequest
        {
            BookId = bookId ?? await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = price,
            QuantityAvailable = 3,
            LocationText = "Kathmandu",
            SellerNotes = "Lightly used.",
        });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"Expected 201, got {(int)response.StatusCode}: {body}");

        return JsonSerializer.Deserialize<ListingDetailDto>(body, Json)!;
    }

    /// <summary>Takes a listing all the way to Published, which needs a moderator.</summary>
    private async Task<ListingDetailDto> PublishedListingAsync(string sellerToken, decimal price = 500m)
    {
        var listing = await CreateListingAsync(sellerToken, price: price);

        var submitted = await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/submit", sellerToken);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);

        var moderated = await SendAsync(
            HttpMethod.Post, $"api/listings/{listing.Id}/moderate", site.Token(role: "Moderator"),
            new ModerateListingRequest { Decision = ModerationDecision.Approved });

        var body = await moderated.Content.ReadAsStringAsync();
        Assert.True(moderated.StatusCode == HttpStatusCode.OK, $"Moderation failed: {body}");

        var published = JsonSerializer.Deserialize<ListingDetailDto>(body, Json)!;
        Assert.Equal(ListingStatus.Published, published.Status);

        return published;
    }

    // ---- anonymous access ----------------------------------------------------------

    [Fact]
    public async Task Anyone_can_browse_listings()
    {
        var response = await site.Client.GetAsync("api/listings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task An_anonymous_caller_cannot_create_a_listing()
    {
        var response = await site.Client.PostAsJsonAsync("api/listings", new CreateListingRequest
        {
            BookId = await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = 100m,
            QuantityAvailable = 1,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_anonymous_caller_cannot_update_or_delete()
    {
        var seller = site.Token();
        var listing = await CreateListingAsync(seller);

        var update = await site.Client.PutAsJsonAsync($"api/listings/{listing.Id}", new UpdateListingRequest
        {
            Condition = BookCondition.New,
            Price = 999m,
            QuantityAvailable = 1,
        });
        var delete = await site.Client.DeleteAsync($"api/listings/{listing.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, update.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
    }

    [Fact]
    public async Task A_forged_token_cannot_create_a_listing()
    {
        var response = await SendAsync(HttpMethod.Post, "api/listings", site.ForgedToken(), new CreateListingRequest
        {
            BookId = await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = 100m,
            QuantityAvailable = 1,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_cannot_create_a_listing()
    {
        var expired = site.Token(lifetimeMinutes: -5);

        var response = await SendAsync(HttpMethod.Post, "api/listings", expired, new CreateListingRequest
        {
            BookId = await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = 100m,
            QuantityAvailable = 1,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---- creating ------------------------------------------------------------------

    [Fact]
    public async Task Any_authenticated_user_can_create_a_listing_without_a_seller_role()
    {
        // No role claim at all. BookNest is consumer to consumer: everybody sells.
        var listing = await CreateListingAsync(site.Token());

        Assert.NotEqual(Guid.Empty, listing.Id);
        Assert.Equal(ListingStatus.Draft, listing.Status);
        Assert.Equal(0, listing.QuantitySold);
    }

    [Fact]
    public async Task A_new_listing_is_owned_by_the_token_subject()
    {
        var sellerId = Guid.NewGuid();
        var listing = await CreateListingAsync(site.Token(userId: sellerId));

        Assert.Equal(sellerId, listing.SellerId);
    }

    [Fact]
    public async Task A_new_listing_is_not_publicly_visible()
    {
        var listing = await CreateListingAsync(site.Token());

        var anonymous = await site.Client.GetAsync($"api/listings/{listing.Id}");

        Assert.Equal(HttpStatusCode.NotFound, anonymous.StatusCode);
    }

    [Fact]
    public async Task Listing_a_book_that_is_not_catalogued_is_refused_rather_than_improvised()
    {
        // The catalogue is shared. A listing endpoint must not write to it.
        var response = await SendAsync(HttpMethod.Post, "api/listings", site.Token(), new CreateListingRequest
        {
            BookId = Guid.NewGuid(),
            Condition = BookCondition.Good,
            Price = 100m,
            QuantityAvailable = 1,
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task A_non_positive_price_is_rejected(decimal price)
    {
        var response = await SendAsync(HttpMethod.Post, "api/listings", site.Token(), new CreateListingRequest
        {
            BookId = await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = price,
            QuantityAvailable = 1,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(100_000)]
    public async Task An_invalid_quantity_is_rejected(int quantity)
    {
        var response = await SendAsync(HttpMethod.Post, "api/listings", site.Token(), new CreateListingRequest
        {
            BookId = await ACatalogueBookAsync(),
            Condition = BookCondition.Good,
            Price = 100m,
            QuantityAvailable = quantity,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_undefined_condition_is_rejected()
    {
        var response = await SendAsync(HttpMethod.Post, "api/listings", site.Token(), new
        {
            bookId = await ACatalogueBookAsync(),
            condition = 99,
            price = 100m,
            quantityAvailable = 1,
        });

        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity,
            $"Expected 400 or 422, got {(int)response.StatusCode}");
    }

    // ---- ownership -----------------------------------------------------------------

    [Fact]
    public async Task A_seller_can_update_their_own_listing()
    {
        var sellerId = Guid.NewGuid();
        var listing = await CreateListingAsync(site.Token(userId: sellerId));

        var response = await SendAsync(
            HttpMethod.Put, $"api/listings/{listing.Id}", site.Token(userId: sellerId),
            new UpdateListingRequest
            {
                Condition = BookCondition.LikeNew,
                Price = 750m,
                QuantityAvailable = 5,
                LocationText = "Pokhara",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<ListingDetailDto>(Json);
        Assert.Equal(750m, updated!.Price);
        Assert.Equal(5, updated.QuantityAvailable);
        Assert.Equal(BookCondition.LikeNew, updated.Condition);
        Assert.Equal("Pokhara", updated.LocationText);
    }

    [Fact]
    public async Task A_seller_cannot_update_another_sellers_listing()
    {
        var owner = Guid.NewGuid();
        var listing = await CreateListingAsync(site.Token(userId: owner));

        var response = await SendAsync(
            HttpMethod.Put, $"api/listings/{listing.Id}", site.Token(userId: Guid.NewGuid()),
            new UpdateListingRequest
            {
                Condition = BookCondition.New,
                Price = 1m,
                QuantityAvailable = 1,
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_seller_cannot_delete_another_sellers_listing()
    {
        var owner = Guid.NewGuid();
        var listing = await CreateListingAsync(site.Token(userId: owner));

        var response = await SendAsync(
            HttpMethod.Delete, $"api/listings/{listing.Id}", site.Token(userId: Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_catalogue_administrator_does_not_bypass_seller_ownership()
    {
        // Catalogue administration is authority over MktBook, not over other people's offers.
        var owner = Guid.NewGuid();
        var listing = await CreateListingAsync(site.Token(userId: owner));

        var response = await SendAsync(
            HttpMethod.Put, $"api/listings/{listing.Id}", site.Token(role: "Administrator"),
            new UpdateListingRequest
            {
                Condition = BookCondition.New,
                Price = 1m,
                QuantityAvailable = 1,
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_seller_cannot_submit_another_sellers_listing()
    {
        var listing = await CreateListingAsync(site.Token(userId: Guid.NewGuid()));

        var response = await SendAsync(
            HttpMethod.Post, $"api/listings/{listing.Id}/submit", site.Token(userId: Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ---- archiving -----------------------------------------------------------------

    [Fact]
    public async Task A_seller_can_archive_their_own_listing()
    {
        var sellerId = Guid.NewGuid();
        var listing = await CreateListingAsync(site.Token(userId: sellerId));

        var response = await SendAsync(HttpMethod.Delete, $"api/listings/{listing.Id}", site.Token(userId: sellerId));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Archived, not gone: the row must survive because orders may reference it.
        var reread = await SendAsync(HttpMethod.Get, $"api/listings/{listing.Id}", site.Token(userId: sellerId));
        Assert.Equal(HttpStatusCode.OK, reread.StatusCode);

        var archived = await reread.Content.ReadFromJsonAsync<ListingDetailDto>(Json);
        Assert.Equal(ListingStatus.Archived, archived!.Status);
    }

    [Fact]
    public async Task An_archived_listing_disappears_from_public_browse()
    {
        var sellerId = Guid.NewGuid();
        var listing = await PublishedListingAsync(site.Token(userId: sellerId));

        var beforeArchive = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?pageSize=100", Json);
        Assert.Contains(beforeArchive!.Items, l => l.Id == listing.Id);

        await SendAsync(HttpMethod.Delete, $"api/listings/{listing.Id}", site.Token(userId: sellerId));

        var afterArchive = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?pageSize=100", Json);
        Assert.DoesNotContain(afterArchive!.Items, l => l.Id == listing.Id);
    }

    // ---- lifecycle -----------------------------------------------------------------

    [Fact]
    public async Task A_seller_cannot_publish_a_draft_without_moderation()
    {
        var sellerId = Guid.NewGuid();
        var listing = await CreateListingAsync(site.Token(userId: sellerId));

        var response = await SendAsync(
            HttpMethod.Post, $"api/listings/{listing.Id}/publish", site.Token(userId: sellerId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        Assert.Equal("invalid_listing_transition", document.RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task An_approved_listing_becomes_publicly_visible()
    {
        var listing = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()));

        var anonymous = await site.Client.GetAsync($"api/listings/{listing.Id}");

        Assert.Equal(HttpStatusCode.OK, anonymous.StatusCode);
    }

    [Fact]
    public async Task An_anonymous_reader_does_not_see_owner_only_fields()
    {
        var listing = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()));

        var seen = await site.Client.GetFromJsonAsync<ListingDetailDto>($"api/listings/{listing.Id}", Json);

        Assert.Null(seen!.Status);
        Assert.Null(seen.QuantitySold);
    }

    [Fact]
    public async Task A_seller_can_take_a_listing_off_sale_and_put_it_back()
    {
        var sellerId = Guid.NewGuid();
        var token = site.Token(userId: sellerId);
        var listing = await PublishedListingAsync(token);

        var off = await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/unpublish", token);
        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await site.Client.GetAsync($"api/listings/{listing.Id}")).StatusCode);

        // Back on sale without re-entering moderation.
        var on = await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/publish", token);
        Assert.Equal(HttpStatusCode.OK, on.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await site.Client.GetAsync($"api/listings/{listing.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_listing_under_review_cannot_be_edited()
    {
        var sellerId = Guid.NewGuid();
        var token = site.Token(userId: sellerId);
        var listing = await CreateListingAsync(token);

        await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/submit", token);

        var response = await SendAsync(HttpMethod.Put, $"api/listings/{listing.Id}", token, new UpdateListingRequest
        {
            Condition = BookCondition.New,
            Price = 1m,
            QuantityAvailable = 1,
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Moderation_requires_the_moderator_policy()
    {
        var listing = await CreateListingAsync(site.Token(userId: Guid.NewGuid()));

        var response = await SendAsync(
            HttpMethod.Post, $"api/listings/{listing.Id}/moderate", site.Token(role: "User"),
            new ModerateListingRequest { Decision = ModerationDecision.Approved });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Rejecting_without_a_reason_is_refused()
    {
        var sellerToken = site.Token(userId: Guid.NewGuid());
        var listing = await CreateListingAsync(sellerToken);
        await SendAsync(HttpMethod.Post, $"api/listings/{listing.Id}/submit", sellerToken);

        var response = await SendAsync(
            HttpMethod.Post, $"api/listings/{listing.Id}/moderate", site.Token(role: "Moderator"),
            new ModerateListingRequest { Decision = ModerationDecision.Rejected });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---- querying ------------------------------------------------------------------

    [Fact]
    public async Task Only_published_listings_appear_in_browse()
    {
        var draft = await CreateListingAsync(site.Token(userId: Guid.NewGuid()));

        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?pageSize=100", Json);

        Assert.DoesNotContain(page!.Items, l => l.Id == draft.Id);
    }

    [Fact]
    public async Task Page_size_is_clamped()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?pageSize=100000", Json);

        Assert.Equal(ListingQuery.MaxPageSize, page!.PageSize);
    }

    [Fact]
    public async Task A_page_beyond_the_end_is_empty()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?page=99999", Json);

        Assert.Empty(page!.Items);
    }

    [Fact]
    public async Task Listings_can_be_filtered_by_seller()
    {
        var sellerId = Guid.NewGuid();
        var listing = await PublishedListingAsync(site.Token(userId: sellerId));

        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            $"api/listings?sellerId={sellerId}&pageSize=100", Json);

        Assert.All(page!.Items, l => Assert.Equal(sellerId, l.SellerId));
        Assert.Contains(page.Items, l => l.Id == listing.Id);
    }

    [Fact]
    public async Task Listings_can_be_filtered_by_book()
    {
        var bookId = await ACatalogueBookAsync();
        var listing = await PublishedListingAsync(site.Token(userId: Guid.NewGuid()));

        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            $"api/listings?bookId={listing.Book.Id}&pageSize=100", Json);

        Assert.All(page!.Items, l => Assert.Equal(listing.Book.Id, l.Book.Id));
    }

    [Fact]
    public async Task Listings_can_be_filtered_by_price_range()
    {
        await PublishedListingAsync(site.Token(userId: Guid.NewGuid()), price: 250m);
        await PublishedListingAsync(site.Token(userId: Guid.NewGuid()), price: 2500m);

        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?minPrice=200&maxPrice=300&pageSize=100", Json);

        Assert.All(page!.Items, l => Assert.InRange(l.Price, 200m, 300m));
    }

    [Fact]
    public async Task Listings_can_be_filtered_by_condition()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?condition=Good&pageSize=100", Json);

        Assert.All(page!.Items, l => Assert.Equal(BookCondition.Good, l.Condition));
    }

    [Fact]
    public async Task Sold_out_listings_are_hidden_unless_asked_for()
    {
        var sellerId = Guid.NewGuid();
        var token = site.Token(userId: sellerId);
        var listing = await PublishedListingAsync(token);

        // Out of stock, still published.
        await SendAsync(HttpMethod.Put, $"api/listings/{listing.Id}", token, new UpdateListingRequest
        {
            Condition = BookCondition.Good,
            Price = 500m,
            QuantityAvailable = 0,
        });

        var normal = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            $"api/listings?sellerId={sellerId}&pageSize=100", Json);
        Assert.DoesNotContain(normal!.Items, l => l.Id == listing.Id);

        var withSoldOut = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            $"api/listings?sellerId={sellerId}&includeSoldOut=true&pageSize=100", Json);
        var found = Assert.Single(withSoldOut!.Items, l => l.Id == listing.Id);
        Assert.False(found.IsAvailable);
    }

    [Theory]
    [InlineData("PriceLowToHigh")]
    [InlineData("PriceHighToLow")]
    [InlineData("ConditionBest")]
    [InlineData("Newest")]
    public async Task Every_sort_order_is_accepted(string sort)
    {
        var response = await site.Client.GetAsync($"api/listings?sort={sort}&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Sorting_by_price_actually_orders_by_price()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?sort=PriceLowToHigh&pageSize=50", Json);

        var prices = page!.Items.Select(l => l.Price).ToList();
        Assert.Equal(prices.OrderBy(p => p), prices);
    }

    [Fact]
    public async Task Paging_does_not_repeat_records()
    {
        var first = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?page=1&pageSize=3", Json);
        var second = await site.Client.GetFromJsonAsync<PagedResult<ListingSummaryDto>>(
            "api/listings?page=2&pageSize=3", Json);

        if (first!.TotalCount < 4)
        {
            return;
        }

        Assert.Empty(first.Items.Select(l => l.Id).Intersect(second!.Items.Select(l => l.Id)));
    }

    [Fact]
    public async Task An_unknown_listing_returns_404_as_a_problem_document()
    {
        var response = await site.Client.GetAsync($"api/listings/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // ---- a seller's own listings ---------------------------------------------------

    [Fact]
    public async Task A_seller_sees_their_own_drafts()
    {
        var sellerId = Guid.NewGuid();
        var token = site.Token(userId: sellerId);
        var listing = await CreateListingAsync(token);

        var mine = await SendAsync(HttpMethod.Get, "api/listings/mine?pageSize=100", token);
        var page = await mine.Content.ReadFromJsonAsync<PagedResult<ListingDetailDto>>(Json);

        Assert.Contains(page!.Items, l => l.Id == listing.Id);
        Assert.All(page.Items, l => Assert.Equal(sellerId, l.SellerId));
    }

    [Fact]
    public async Task A_seller_sees_only_their_own_listings()
    {
        var mine = Guid.NewGuid();
        var other = Guid.NewGuid();

        await CreateListingAsync(site.Token(userId: mine));
        var theirs = await CreateListingAsync(site.Token(userId: other));

        var response = await SendAsync(HttpMethod.Get, "api/listings/mine?pageSize=100", site.Token(userId: mine));
        var page = await response.Content.ReadFromJsonAsync<PagedResult<ListingDetailDto>>(Json);

        Assert.DoesNotContain(page!.Items, l => l.Id == theirs.Id);
    }

    [Fact]
    public async Task My_listings_requires_authentication()
    {
        var response = await site.Client.GetAsync("api/listings/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
