using Marketplace.Api.Dtos;
using Marketplace.Services.Search;
using Xunit;

namespace Marketplace.Tests;

/// <summary>
/// Query binding and clamping. A client controls these values, so the limits have to hold
/// whatever it sends - the legacy application had no pagination at all and returned the entire
/// catalogue on every page load.
/// </summary>
public class BookQueryTests
{
    [Theory]
    [InlineData(0, BookQuery.DefaultPageSize)]
    [InlineData(-1, BookQuery.DefaultPageSize)]
    [InlineData(-1000, BookQuery.DefaultPageSize)]
    [InlineData(1, 1)]
    [InlineData(50, 50)]
    [InlineData(BookQuery.MaxPageSize, BookQuery.MaxPageSize)]
    [InlineData(BookQuery.MaxPageSize + 1, BookQuery.MaxPageSize)]
    [InlineData(1_000_000, BookQuery.MaxPageSize)]
    [InlineData(int.MaxValue, BookQuery.MaxPageSize)]
    public void Page_size_is_clamped(int requested, int expected)
    {
        Assert.Equal(expected, new BookQuery { PageSize = requested }.PageSize);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(int.MinValue, 1)]
    [InlineData(1, 1)]
    [InlineData(7, 7)]
    public void Page_is_never_below_one(int requested, int expected)
    {
        Assert.Equal(expected, new BookQuery { Page = requested }.Page);
    }

    [Fact]
    public void Defaults_are_sane()
    {
        var query = new BookQuery();

        Assert.Equal(1, query.Page);
        Assert.Equal(BookQuery.DefaultPageSize, query.PageSize);
        Assert.Equal(BookSort.Newest, query.Sort);
        Assert.Null(query.Search);
    }

    [Fact]
    public void Total_pages_rounds_up()
    {
        var page = new PagedResult<string> { Items = [], Page = 1, PageSize = 20, TotalCount = 41 };

        Assert.Equal(3, page.TotalPages);
        Assert.True(page.HasNextPage);
        Assert.False(page.HasPreviousPage);
    }

    [Fact]
    public void An_empty_result_reports_no_pages()
    {
        var page = PagedResult<string>.Empty(1, 20);

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
        Assert.Equal(0, page.TotalPages);
        Assert.False(page.HasNextPage);
    }
}

/// <summary>
/// Text normalisation. Search terms and stored search text both pass through this, so if it is
/// wrong nothing matches - and it decides whether "O'Connor" is findable as "oconnor".
/// </summary>
public class SearchNormalizationTests
{
    private readonly SqlBookSearchStrategy strategy = new();

    [Theory]
    [InlineData("Clean Code", "clean code")]
    [InlineData("  Clean   Code  ", "clean code")]
    [InlineData("O'Connor", "oconnor")]
    [InlineData("J.K. Rowling", "jk rowling")]
    [InlineData("Café", "cafe")]
    [InlineData("नमस्ते", "नमसत")]
    [InlineData("C++ Primer", "c primer")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalize_folds_case_accents_and_punctuation(string? input, string expected)
    {
        Assert.Equal(expected, SqlBookSearchStrategy.Normalize(input));
    }

    [Theory]
    [InlineData("978-0-13-235088-4", "9780132350884")]
    [InlineData("978 0 13 235088 4", "9780132350884")]
    [InlineData("0-306-40615-2", "0306406152")]
    [InlineData("043942089X", "043942089X")]
    [InlineData("043942089x", "043942089X")]
    public void Isbn_normalization_keeps_digits_and_the_check_character(string input, string expected)
    {
        Assert.Equal(expected, SqlBookSearchStrategy.NormalizeIsbn(input));
    }

    [Fact]
    public void Search_text_combines_the_fields_a_reader_would_search_by()
    {
        var text = strategy.BuildSearchText(
            "Clean Code", "A Handbook of Agile Software Craftsmanship",
            ["Robert C. Martin"], "Prentice Hall");

        Assert.Contains("clean code", text);
        Assert.Contains("handbook", text);
        Assert.Contains("robert c martin", text);
        Assert.Contains("prentice hall", text);
    }

    [Fact]
    public void Search_text_fits_the_column()
    {
        var text = strategy.BuildSearchText(
            new string('a', 400), new string('b', 400),
            Enumerable.Range(0, 20).Select(_ => new string('c', 200)), new string('d', 200));

        Assert.True(text.Length <= 1200, $"SearchText was {text.Length} characters; the column holds 1200");
    }

    [Fact]
    public void Search_text_omits_absent_fields_without_leaving_gaps()
    {
        var text = strategy.BuildSearchText("Solo", null, ["One Author"], null);

        Assert.Equal("solo one author", text);
    }
}
