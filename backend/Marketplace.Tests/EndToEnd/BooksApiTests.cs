using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Marketplace.Api.Dtos;
using Xunit;

namespace Marketplace.Tests.EndToEnd;

/// <summary>
/// The book catalogue, driven over HTTP against the running application and the real
/// <c>booknest</c> database.
/// </summary>
/// <remarks>
/// Books created here are prefixed <c>zz-api-test</c> in their title so they are identifiable,
/// and each test that creates one works only with what it created. The catalogue is additive
/// and books are never hard-deleted, so nothing is torn down; the rows are harmless and the
/// prefix makes them easy to find.
/// </remarks>
[Collection("api pipeline")]
public class BooksApiTests
{
    private const string TestPrefix = "zz-api-test";

    private readonly ApiPipelineFixture site;

    public BooksApiTests(ApiPipelineFixture site)
    {
        this.site = site;
        site.RequireSite();
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private string AdminToken() => site.Token(role: "Administrator");

    private CreateBookRequest NewBook(string suffix, int? categoryId = null, string? isbn13 = null) => new()
    {
        Title = $"{TestPrefix} {suffix} {Guid.NewGuid():N}",
        Authors = ["Test Author " + suffix],
        CategoryId = categoryId ?? site.CategoryId,
        Isbn13 = isbn13,
        PublicationYear = 2020,
        Publisher = "Test Press",
    };

    private async Task<BookDetailDto> CreateAsync(CreateBookRequest request)
    {
        var message = site.Get("api/books", AdminToken());
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(request);

        var response = await site.Client.SendAsync(message);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Expected 201 but got {(int)response.StatusCode}: {body}");

        return JsonSerializer.Deserialize<BookDetailDto>(body, Json)!;
    }

    // ---- reading is anonymous ------------------------------------------------------

    [Fact]
    public async Task Listing_books_requires_no_authentication()
    {
        var response = await site.Client.GetAsync("api/books");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_page_carries_the_paging_envelope()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>("api/books?pageSize=5", Json);

        Assert.NotNull(page);
        Assert.Equal(1, page!.Page);
        Assert.Equal(5, page.PageSize);
        Assert.True(page.TotalCount >= 0);
        Assert.True(page.Items.Count <= 5);
    }

    [Fact]
    public async Task An_oversized_page_size_is_clamped_by_the_server()
    {
        // The catalogue must not be scrapable in one request.
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            "api/books?pageSize=100000", Json);

        Assert.Equal(BookQuery.MaxPageSize, page!.PageSize);
        Assert.True(page.Items.Count <= BookQuery.MaxPageSize);
    }

    [Fact]
    public async Task A_page_beyond_the_end_returns_an_empty_list_not_an_error()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            "api/books?page=99999&pageSize=10", Json);

        Assert.Empty(page!.Items);
        Assert.Equal(99999, page.Page);
    }

    [Fact]
    public async Task An_unknown_book_returns_404_as_a_problem_document()
    {
        var response = await site.Client.GetAsync($"api/books/{Guid.NewGuid()}");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(body);
        Assert.Equal("not_found", document.RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task A_malformed_identifier_does_not_reach_the_service()
    {
        // The route constraint rejects it, and the response is still a problem document.
        var response = await site.Client.GetAsync("api/books/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // ---- writing is restricted -----------------------------------------------------

    [Fact]
    public async Task Creating_a_book_without_a_token_is_refused()
    {
        var response = await site.Client.PostAsJsonAsync("api/books", NewBook("anon"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Creating_a_book_as_an_ordinary_user_is_forbidden()
    {
        // The catalogue is shared by every seller. A registered user creates a listing, not a
        // canonical book record.
        var message = site.Get("api/books", site.Token(role: "User"));
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(NewBook("user"));

        var response = await site.Client.SendAsync(message);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_administrator_can_create_a_book_and_read_it_back()
    {
        var created = await CreateAsync(NewBook("create"));

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.False(string.IsNullOrWhiteSpace(created.Slug));
        Assert.Single(created.Authors);

        var fetched = await site.Client.GetFromJsonAsync<BookDetailDto>($"api/books/{created.Id}", Json);

        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal(created.Title, fetched.Title);

        // No listings exist for a brand new catalogue entry.
        Assert.Equal(0, fetched.OfferCount);
        Assert.Null(fetched.LowestPrice);
    }

    [Fact]
    public async Task An_administrator_can_update_a_book()
    {
        var created = await CreateAsync(NewBook("update"));

        var message = site.Get($"api/books/{created.Id}", AdminToken());
        message.Method = HttpMethod.Put;
        message.Content = JsonContent.Create(new UpdateBookRequest
        {
            Title = created.Title + " (revised)",
            Authors = ["Revised Author"],
            CategoryId = created.Category.Id,
            PublicationYear = 2021,
            Description = "Updated description.",
        });

        var response = await site.Client.SendAsync(message);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<BookDetailDto>(Json);
        Assert.EndsWith("(revised)", updated!.Title);
        Assert.Equal("Revised Author", Assert.Single(updated.Authors));
        Assert.Equal((short)2021, updated.PublicationYear);
    }

    // ---- validation ----------------------------------------------------------------

    [Fact]
    public async Task A_book_without_a_title_is_rejected()
    {
        var message = site.Get("api/books", AdminToken());
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(new CreateBookRequest
        {
            Title = "",
            Authors = ["Someone"],
            CategoryId = site.CategoryId,
        });

        var response = await site.Client.SendAsync(message);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_book_without_an_author_is_rejected()
    {
        var message = site.Get("api/books", AdminToken());
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(new CreateBookRequest
        {
            Title = $"{TestPrefix} no author",
            Authors = [],
            CategoryId = site.CategoryId,
        });

        var response = await site.Client.SendAsync(message);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("978013235088X")]
    [InlineData("9780132350880")]  // correct length, wrong check digit
    public async Task An_invalid_isbn13_is_rejected_with_an_error_code(string isbn)
    {
        var message = site.Get("api/books", AdminToken());
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(NewBook("badisbn") with { Isbn13 = isbn });

        var response = await site.Client.SendAsync(message);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var document = JsonDocument.Parse(body);
        Assert.StartsWith("invalid_isbn13", document.RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task A_valid_isbn13_is_accepted_and_stored_without_hyphens()
    {
        var isbn = RandomValidIsbn13();

        var created = await CreateAsync(NewBook("isbn") with { Isbn13 = isbn });

        Assert.Equal(isbn, created.Isbn13);
    }

    [Fact]
    public async Task A_second_book_with_the_same_isbn_is_a_conflict()
    {
        var isbn = RandomValidIsbn13();
        await CreateAsync(NewBook("dup-a") with { Isbn13 = isbn });

        var message = site.Get("api/books", AdminToken());
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(NewBook("dup-b") with { Isbn13 = isbn });

        var response = await site.Client.SendAsync(message);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("duplicate_isbn", document.RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task Two_books_without_an_isbn_do_not_conflict()
    {
        // Second-hand books often have no ISBN. The unique index is filtered for exactly this.
        await CreateAsync(NewBook("noisbn-a"));
        await CreateAsync(NewBook("noisbn-b"));
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(3000)]
    public async Task An_implausible_publication_year_is_rejected(int year)
    {
        var message = site.Get("api/books", AdminToken());
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(NewBook("year") with { PublicationYear = (short)year });

        var response = await site.Client.SendAsync(message);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("invalid_publication_year", document.RootElement.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task An_unknown_category_is_rejected_as_not_found()
    {
        var message = site.Get("api/books", AdminToken());
        message.Method = HttpMethod.Post;
        message.Content = JsonContent.Create(NewBook("badcat") with { CategoryId = 999_999 });

        var response = await site.Client.SendAsync(message);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---- searching -----------------------------------------------------------------

    [Fact]
    public async Task A_book_is_findable_by_a_word_from_its_title()
    {
        var marker = "findable" + Guid.NewGuid().ToString("N")[..8];
        var created = await CreateAsync(NewBook(marker));

        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            $"api/books?search={marker}", Json);

        Assert.Contains(page!.Items, b => b.Id == created.Id);
    }

    [Fact]
    public async Task A_book_is_findable_by_its_author()
    {
        var marker = "auth" + Guid.NewGuid().ToString("N")[..8];
        var created = await CreateAsync(NewBook("byauthor") with { Authors = [$"Unique {marker} Writer"] });

        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            $"api/books?author={marker}", Json);

        Assert.Contains(page!.Items, b => b.Id == created.Id);
    }

    [Fact]
    public async Task A_book_is_findable_by_isbn_even_when_hyphenated()
    {
        var isbn = RandomValidIsbn13();
        var created = await CreateAsync(NewBook("byisbn") with { Isbn13 = isbn });

        var hyphenated = $"{isbn[..3]}-{isbn[3..4]}-{isbn[4..8]}-{isbn[8..12]}-{isbn[12..]}";

        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            $"api/books?isbn={hyphenated}", Json);

        Assert.Contains(page!.Items, b => b.Id == created.Id);
    }

    [Fact]
    public async Task Search_ignores_punctuation_and_case()
    {
        var created = await CreateAsync(NewBook("punct") with { Authors = ["J.K. Testauthor"] });

        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            "api/books?author=jk%20testauthor", Json);

        Assert.Contains(page!.Items, b => b.Id == created.Id);
    }

    [Fact]
    public async Task A_search_matching_nothing_returns_an_empty_page_not_a_404()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            $"api/books?search=no-such-book-{Guid.NewGuid():N}", Json);

        Assert.Empty(page!.Items);
        Assert.Equal(0, page.TotalCount);
        Assert.Equal(0, page.TotalPages);
    }

    [Fact]
    public async Task A_search_term_containing_wildcards_is_treated_literally()
    {
        // Without escaping, "%" would match the whole catalogue.
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>("api/books?search=%25", Json);

        Assert.Equal(0, page!.TotalCount);
    }

    [Fact]
    public async Task Filtering_by_category_returns_only_that_category()
    {
        var categoryId = site.CategoryId;
        var created = await CreateAsync(NewBook("cat", categoryId));

        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            $"api/books?categoryId={categoryId}&pageSize=100", Json);

        Assert.All(page!.Items, b => Assert.Equal(categoryId, b.Category.Id));
        Assert.Contains(page.Items, b => b.Id == created.Id);
    }

    [Fact]
    public async Task An_unknown_category_slug_returns_an_empty_page()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            "api/books?category=no-such-category-slug", Json);

        Assert.Empty(page!.Items);
    }

    [Theory]
    [InlineData("Title")]
    [InlineData("TitleDescending")]
    [InlineData("Newest")]
    [InlineData("Oldest")]
    [InlineData("MostOffers")]
    public async Task Every_sort_order_is_accepted(string sort)
    {
        var response = await site.Client.GetAsync($"api/books?sort={sort}&pageSize=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Sorting_by_title_actually_orders_by_title()
    {
        var page = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            "api/books?sort=Title&pageSize=50", Json);

        var titles = page!.Items.Select(b => b.Title).ToList();
        Assert.Equal(titles.OrderBy(t => t, StringComparer.Ordinal), titles);
    }

    [Fact]
    public async Task Paging_does_not_repeat_or_skip_records()
    {
        // The order has a tie-break on the key. Without it, books created in the same tick can
        // swap between pages and a client sees one twice while never seeing another.
        var first = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            "api/books?page=1&pageSize=5&sort=Newest", Json);
        var second = await site.Client.GetFromJsonAsync<PagedResult<BookSummaryDto>>(
            "api/books?page=2&pageSize=5&sort=Newest", Json);

        if (first!.TotalCount < 6)
        {
            return;
        }

        var overlap = first.Items.Select(b => b.Id).Intersect(second!.Items.Select(b => b.Id));
        Assert.Empty(overlap);
    }

    /// <summary>Generates an ISBN-13 with a correct check digit so tests do not collide.</summary>
    private static string RandomValidIsbn13()
    {
        var random = new Random();
        var digits = new int[13];
        digits[0] = 9; digits[1] = 7; digits[2] = 8;

        for (var i = 3; i < 12; i++)
        {
            digits[i] = random.Next(0, 10);
        }

        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            sum += digits[i] * (i % 2 == 0 ? 1 : 3);
        }

        digits[12] = (10 - (sum % 10)) % 10;

        return string.Concat(digits);
    }
}
