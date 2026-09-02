using System.Globalization;
using System.Text;
using Marketplace.Api.Dtos;
using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services.Search;

/// <summary>
/// Catalogue text search against SQL Server, matching a maintained <c>SearchText</c> column.
/// </summary>
/// <remarks>
/// <para><b>Known limit.</b> A contains-match cannot seek on an index; SQL Server scans. That is
/// acceptable at the size this catalogue will be for a long time, and it is why the strategy is
/// behind an interface. The upgrade path when it stops being acceptable is a full-text index,
/// which is a SQL Server feature installation rather than a code change to anything but this
/// class.</para>
///
/// <para>Both the stored text and the search term go through <see cref="Normalize"/>, so
/// matching does not depend on case, accents or punctuation: searching <c>oconnor</c> finds
/// <c>O'Connor</c>.</para>
/// </remarks>
public sealed class SqlBookSearchStrategy : IBookSearchStrategy
{
    public IQueryable<Book> Apply(IQueryable<Book> books, BookQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = Normalize(query.Search);

            if (term.Length == 0)
            {
                // The caller searched for something, but it was entirely punctuation - "%",
                // "***". Normalisation has already made it harmless, but dropping the filter
                // and returning the whole catalogue would silently ignore what they asked for.
                // A search with no matchable content matches nothing.
                return books.Where(_ => false);
            }

            // EF.Functions.Like keeps the match in SQL. The escape still matters: normalisation
            // removes wildcards from a user's term, but this method is also the one a future
            // caller would reach for with a pre-normalised string.
            var pattern = "%" + EscapeLikePattern(term) + "%";
            books = books.Where(b => EF.Functions.Like(b.SearchText, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(query.Author))
        {
            // Against the normalised author name, so the join is an index lookup rather than a
            // scan of a denormalised text blob.
            var author = Normalize(query.Author);
            books = books.Where(b => b.Authors.Any(ba => ba.Author.NormalizedName.Contains(author)));
        }

        if (!string.IsNullOrWhiteSpace(query.Isbn))
        {
            // Digits only, so a hyphenated ISBN from a barcode scanner matches a stored one.
            var isbn = NormalizeIsbn(query.Isbn);
            books = books.Where(b => b.Isbn13 == isbn || b.Isbn10 == isbn);
        }

        return books;
    }

    public string BuildSearchText(string title, string? subtitle, IEnumerable<string> authors, string? publisher)
    {
        var parts = new List<string> { title };

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            parts.Add(subtitle);
        }

        parts.AddRange(authors.Where(a => !string.IsNullOrWhiteSpace(a)));

        if (!string.IsNullOrWhiteSpace(publisher))
        {
            parts.Add(publisher);
        }

        var text = Normalize(string.Join(' ', parts));

        // The column is nvarchar(1200). Truncating on a word boundary avoids a partial word at
        // the end matching something it should not.
        if (text.Length <= 1200)
        {
            return text;
        }

        var cut = text.LastIndexOf(' ', 1200 - 1);
        return cut > 0 ? text[..cut] : text[..1200];
    }

    /// <summary>
    /// Lower-cases, strips accents, drops punctuation, and collapses whitespace.
    /// Applied to both stored text and search terms so they always agree.
    /// </summary>
    /// <remarks>
    /// <para><b>Punctuation is removed, not turned into a space.</b> Only whitespace separates
    /// words. That distinction is the whole mechanism behind matching one author to one record:
    /// replacing the full stops in "J.K. Rowling" with spaces yields <c>j k rowling</c>, which
    /// does not match the <c>jk rowling</c> that "JK Rowling" produces - so the same person
    /// would become two authors and author-affinity results would be split between them.
    /// Dropping them yields <c>jk rowling</c> from both.</para>
    /// <para>Word boundaries still survive, because the space in "J.K. Rowling" is whitespace:
    /// "C++ Primer" becomes <c>c primer</c>, not <c>cprimer</c>.</para>
    /// </remarks>
    internal static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = true;

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                builder.Append(char.ToLowerInvariant(c));
                lastWasSpace = false;
            }
            else if (char.IsWhiteSpace(c) && !lastWasSpace)
            {
                builder.Append(' ');
                lastWasSpace = true;
            }

            // Anything else - apostrophes, full stops, ampersands - is dropped entirely.
        }

        return builder.ToString().Trim();
    }

    /// <summary>Strips everything but digits and a trailing X, which is a valid ISBN-10 check digit.</summary>
    internal static string NormalizeIsbn(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);

        foreach (var c in value)
        {
            if (char.IsDigit(c))
            {
                builder.Append(c);
            }
            else if (c is 'X' or 'x')
            {
                builder.Append('X');
            }
        }

        return builder.ToString();
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
}
