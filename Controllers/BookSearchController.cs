using LibraryManagementEF.Data;
using LibraryManagementEF.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;

namespace LibraryManagementEF.Controllers
{
    [Authorize(Roles = "Admin")]
    public class BookSearchController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ApplicationDbContext _context;

        public BookSearchController(
            IHttpClientFactory httpClientFactory,
            ApplicationDbContext context)
        {
            _httpClientFactory = httpClientFactory;
            _context = context;
        }

        // Searches the local catalogue first, then Open Library.
        // The endpoint accepts either a title/author phrase or an ISBN.
        [HttpGet]
        public async Task<IActionResult> Search(
            string query,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query))
                return Ok(Array.Empty<object>());

            query = query.Trim();

            var results = new List<BookSuggestion>();

            // Local catalogue lookup should never prevent the external lookup.
            try
            {
                var localTitles = await _context.Titles
                    .AsNoTracking()
                    .Where(t =>
                        (t.TitleName != null && t.TitleName.Contains(query)) ||
                        (t.Author != null && t.Author.Contains(query)) ||
                        (t.ISBN != null && t.ISBN.Contains(query)))
                    .OrderBy(t => t.TitleName)
                    .Take(5)
                    .Select(t => new BookSuggestion
                    {
                        Source = "local",
                        TitleId = t.TitleId,
                        Title = t.TitleName ?? string.Empty,
                        Author = t.Author ?? string.Empty,
                        Isbn = t.ISBN ?? string.Empty,
                        Cover = t.CoverImage ?? string.Empty,
                        Category = t.Category ?? string.Empty,
                        CopyCount = t.Books.Count()
                    })
                    .ToListAsync(cancellationToken);

                results.AddRange(localTitles);
            }
            catch
            {
                // Keep smart entry usable even if the local suggestion query fails.
            }

            try
            {
                var normalizedIsbn = NormalizeIsbn(query);
                var looksLikeIsbn = IsValidIsbnLength(normalizedIsbn);

                // Open Library's documented Search API supports title= and q= queries.
                // Use q=isbn:... for exact ISBN searches and request only the fields we use.
                var searchTerm = looksLikeIsbn
                    ? $"isbn:{normalizedIsbn}"
                    : query;

                var url =
                    $"search.json?q={Uri.EscapeDataString(searchTerm)}" +
                    "&fields=key,title,author_name,isbn,cover_i,cover_edition_key,edition_key,first_publish_year,subject" +
                    "&limit=6";

                var client = _httpClientFactory.CreateClient("OpenLibrary");
                using var response = await client.GetAsync(url, cancellationToken);

                if (!response.IsSuccessStatusCode)
                    return Ok(results.Take(8));

                var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);
                var json = JObject.Parse(jsonString);
                var docs = json["docs"] as JArray;

                if (docs == null)
                    return Ok(results.Take(8));

                foreach (var item in docs)
                {
                    var title = item["title"]?.ToString()?.Trim() ?? string.Empty;
                    var author = item["author_name"]?.FirstOrDefault()?.ToString()?.Trim() ?? "Unknown author";

                    if (string.IsNullOrWhiteSpace(title))
                        continue;

                    var isbn = SelectBestIsbn(item["isbn"]);
                    var editionKey =
                        item["cover_edition_key"]?.ToString() ??
                        item["edition_key"]?.FirstOrDefault()?.ToString() ??
                        string.Empty;

                    var cover = item["cover_i"] != null
                        ? $"https://covers.openlibrary.org/b/id/{item["cover_i"]}-M.jpg"
                        : string.Empty;

                    var firstPublishYear = item["first_publish_year"]?.ToObject<int?>();
                    var subjects = item["subject"]?
                        .Values<string>()
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Take(100)
                        .ToList() ?? new List<string>();
                    var category = BookCategoryCatalog.Classify(subjects, title);

                    // Do not show the same local title again as an external result.
                    var duplicate = results.Any(r =>
                        (!string.IsNullOrWhiteSpace(isbn) &&
                         NormalizeIsbn(r.Isbn) == NormalizeIsbn(isbn)) ||
                        (string.Equals(r.Title, title, StringComparison.OrdinalIgnoreCase) &&
                         string.Equals(r.Author, author, StringComparison.OrdinalIgnoreCase)));

                    if (duplicate)
                        continue;

                    results.Add(new BookSuggestion
                    {
                        Source = "openlibrary",
                        Title = title,
                        Author = author,
                        Isbn = isbn,
                        Cover = cover,
                        EditionKey = editionKey,
                        FirstPublishYear = firstPublishYear,
                        Category = category
                    });

                    if (results.Count >= 8)
                        break;
                }
            }
            catch
            {
                // External lookup is a convenience feature. Local catalogue
                // search and manual entry must continue working if it fails.
            }

            return Ok(results.Take(8));
        }

        // Gets edition details when a search result did not contain an ISBN.
        [HttpGet]
        public async Task<IActionResult> Details(
            string editionKey,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(editionKey))
                return NotFound();

            try
            {
                var client = _httpClientFactory.CreateClient("OpenLibrary");
                using var response = await client.GetAsync(
                    $"books/{Uri.EscapeDataString(editionKey)}.json",
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                    return NotFound();

                var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);
                var json = JObject.Parse(jsonString);

                var isbn13 = json["isbn_13"]?.FirstOrDefault()?.ToString();
                var isbn10 = json["isbn_10"]?.FirstOrDefault()?.ToString();

                return Ok(new
                {
                    isbn = isbn13 ?? isbn10,
                    isbn13,
                    isbn10,
                    publishDate = json["publish_date"]?.ToString(),
                    publishers = json["publishers"]?.FirstOrDefault()?.ToString()
                });
            }
            catch
            {
                return NotFound();
            }
        }

        private static string SelectBestIsbn(JToken? isbnToken)
        {
            if (isbnToken == null)
                return string.Empty;

            var values = isbnToken
                .Select(x => NormalizeIsbn(x.ToString()))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();

            return values.FirstOrDefault(x => x.Length == 13)
                ?? values.FirstOrDefault(x => x.Length == 10)
                ?? string.Empty;
        }

        private static bool IsValidIsbnLength(string value)
        {
            if (value.Length == 13)
                return value.All(char.IsDigit);

            if (value.Length == 10)
                return value.Take(9).All(char.IsDigit) &&
                       (char.IsDigit(value[9]) || value[9] == 'X');

            return false;
        }

        private static string NormalizeIsbn(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return new string(value
                .Where(c => char.IsDigit(c) || c == 'X' || c == 'x')
                .Select(char.ToUpperInvariant)
                .ToArray());
        }

        private sealed class BookSuggestion
        {
            public string Source { get; set; } = string.Empty;
            public int? TitleId { get; set; }
            public string Title { get; set; } = string.Empty;
            public string Author { get; set; } = string.Empty;
            public string Isbn { get; set; } = string.Empty;
            public string Cover { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public int CopyCount { get; set; }
            public string EditionKey { get; set; } = string.Empty;
            public int? FirstPublishYear { get; set; }
        }
    }
}
