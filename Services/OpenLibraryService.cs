using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Shelfy.Models;

namespace Shelfy.Services
{
    public class OpenLibraryService
    {
        private readonly HttpClient _httpClient;

        public OpenLibraryService()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("https://openlibrary.org/")
            };
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "ShelfyApp/1.0 (vsteg@desktop.com)");
        }

        public async Task<Book?> FetchBookByIsbnAsync(string isbn)
        {
            string cleanIsbn = isbn.Replace("-", "").Replace(" ", "").Trim();
            if (string.IsNullOrEmpty(cleanIsbn)) return null;

            try
            {
                string url = $"api/books?bibkeys=ISBN:{cleanIsbn}&jscmd=data&format=json";
                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode) return null;

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);
                var root = doc.RootElement;

                string key = $"ISBN:{cleanIsbn}";
                if (!root.TryGetProperty(key, out var bookData))
                {
                    return null;
                }

                var book = new Book
                {
                    Title = bookData.TryGetProperty("title", out var t) ? t.GetString() ?? "Unknown Title" : "Unknown Title",
                    Year = bookData.TryGetProperty("publish_date", out var y) ? ExtractYear(y.GetString()) : DateTime.Now.Year,
                    PagesNumber = bookData.TryGetProperty("number_of_pages", out var p) ? p.GetInt32() : ExtractPages(bookData),
                    Status = ReadingStatus.NotStarted,
                    Rating = 0.0,
                    Description = ExtractDescription(bookData) ?? "Fetched from OpenLibrary."
                };

                if (bookData.TryGetProperty("authors", out var authorsList) && authorsList.GetArrayLength() > 0)
                {
                    book.Author = authorsList[0].TryGetProperty("name", out var name) ? name.GetString() ?? "Unknown Author" : "Unknown Author";
                }
                else
                {
                    book.Author = "Unknown Author";
                }

                if (bookData.TryGetProperty("subjects", out var subjectsList) && subjectsList.GetArrayLength() > 0)
                {
                    book.Genre = subjectsList[0].TryGetProperty("name", out var gName) ? gName.GetString() ?? "General" : "General";
                }
                else if (bookData.TryGetProperty("subject", out var subjectList) && subjectList.GetArrayLength() > 0)
                {
                    book.Genre = subjectList[0].GetString() ?? "General";
                }
                else
                {
                    book.Genre = "General";
                }

                return book;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<Book?> FetchBookAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;

            string cleanQuery = query.Trim();
            string digitsOnly = System.Text.RegularExpressions.Regex.Replace(cleanQuery, "\\D", "");

            if (digitsOnly.Length == 10 || digitsOnly.Length == 13)
            {
                return await FetchBookByIsbnAsync(cleanQuery);
            }

            var results = await SearchBooksAsync(cleanQuery, 1);
            return results.Count > 0 ? results[0] : null;
        }

        public async Task<IList<Book>> SearchBooksAsync(string query, int limit = 5)
        {
            var books = await SearchBooksInternalAsync($"search.json?q={Uri.EscapeDataString(query)}&limit={limit}");
            if (books.Count > 0)
            {
                return books;
            }

            return await SearchBooksInternalAsync($"search.json?q={Uri.EscapeDataString(query)}&language=romanian&limit={limit}");
        }

        public async Task<IList<Book>> SearchBooksByTitleAsync(string titleQuery, int limit = 5)
        {
            var books = await SearchBooksInternalAsync($"search.json?title={Uri.EscapeDataString(titleQuery)}&limit={limit}");
            if (books.Count > 0)
            {
                return books;
            }

            return await SearchBooksInternalAsync($"search.json?title={Uri.EscapeDataString(titleQuery)}&language=romanian&limit={limit}");
        }

        private async Task<IList<Book>> SearchBooksInternalAsync(string url)
        {
            var books = new List<Book>();
            try
            {
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return books;

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);
                var root = doc.RootElement;

                if (!root.TryGetProperty("docs", out var docs) || docs.GetArrayLength() == 0)
                {
                    return books;
                }

                foreach (var item in docs.EnumerateArray())
                {
                    var book = new Book
                    {
                        Title = item.TryGetProperty("title", out var title) ? title.GetString() ?? "Unknown Title" : "Unknown Title",
                        Author = item.TryGetProperty("author_name", out var authorNames) && authorNames.GetArrayLength() > 0
                            ? authorNames[0].GetString() ?? "Unknown Author"
                            : "Unknown Author",
                        Genre = ExtractGenre(item),
                        Year = item.TryGetProperty("first_publish_year", out var year) ? year.GetInt32() : DateTime.Now.Year,
                        PagesNumber = item.TryGetProperty("number_of_pages_median", out var pages) ? pages.GetInt32() : ExtractPages(item),
                        Status = ReadingStatus.NotStarted,
                        Rating = 0.0,
                        Description = ExtractDescription(item) ?? "Fetched from OpenLibrary search."
                    };

                    book.OpenLibraryWorkKey = item.TryGetProperty("key", out var workKey) ? workKey.GetString() ?? string.Empty : string.Empty;
                    if (item.TryGetProperty("cover_edition_key", out var coverEditionKey) && coverEditionKey.ValueKind == JsonValueKind.String)
                    {
                        book.OpenLibraryEditionKey = coverEditionKey.GetString() ?? string.Empty;
                    }
                    else if (item.TryGetProperty("edition_key", out var editionKeys) && editionKeys.ValueKind == JsonValueKind.Array && editionKeys.GetArrayLength() > 0)
                    {
                        book.OpenLibraryEditionKey = editionKeys[0].GetString() ?? string.Empty;
                    }

                    books.Add(book);
                }
            }
            catch (Exception)
            {
            }

            return books;
        }

        private int ExtractYear(string? dateStr)
        {
            if (string.IsNullOrEmpty(dateStr)) return DateTime.Now.Year;
            var match = System.Text.RegularExpressions.Regex.Match(dateStr, @"\d{4}");
            return match.Success ? int.Parse(match.Value) : DateTime.Now.Year;
        }

        private int ExtractPages(JsonElement element)
        {
            if (element.TryGetProperty("pagination", out var pagination) && pagination.ValueKind == JsonValueKind.String)
            {
                var pageText = pagination.GetString() ?? string.Empty;
                var match = System.Text.RegularExpressions.Regex.Match(pageText, @"(\d+)");
                if (match.Success && int.TryParse(match.Value, out var pages))
                {
                    return pages;
                }
            }

            return 0;
        }

        private string ExtractGenre(JsonElement element)
        {
            if (element.TryGetProperty("subject", out var subjects) && subjects.GetArrayLength() > 0)
            {
                return subjects[0].GetString() ?? "General";
            }

            if (element.TryGetProperty("subject_facet", out var facets) && facets.GetArrayLength() > 0)
            {
                return facets[0].GetString() ?? "General";
            }

            return "General";
        }

        private string? ExtractDescription(JsonElement element)
        {
            if (element.TryGetProperty("description", out var description))
            {
                if (description.ValueKind == JsonValueKind.String)
                {
                    return description.GetString();
                }

                if (description.ValueKind == JsonValueKind.Object && description.TryGetProperty("value", out var value))
                {
                    return value.GetString();
                }
            }

            if (element.TryGetProperty("first_sentence", out var firstSentence))
            {
                if (firstSentence.ValueKind == JsonValueKind.String)
                {
                    return firstSentence.GetString();
                }

                if (firstSentence.ValueKind == JsonValueKind.Object && firstSentence.TryGetProperty("value", out var value))
                {
                    return value.GetString();
                }
            }

            return null;
        }

        public async Task<Book?> FetchBookByOpenLibraryEditionKeyAsync(string editionKey)
        {
            if (string.IsNullOrWhiteSpace(editionKey)) return null;
            try
            {
                var response = await _httpClient.GetAsync($"books/{Uri.EscapeDataString(editionKey)}.json");
                if (!response.IsSuccessStatusCode) return null;

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);
                var bookData = doc.RootElement;

                var book = new Book
                {
                    Title = bookData.TryGetProperty("title", out var t) ? t.GetString() ?? "Unknown Title" : "Unknown Title",
                    Author = ExtractAuthorFromEdition(bookData),
                    Genre = ExtractGenre(bookData),
                    Year = bookData.TryGetProperty("publish_date", out var y) ? ExtractYear(y.GetString()) : DateTime.Now.Year,
                    PagesNumber = bookData.TryGetProperty("number_of_pages", out var pages) ? pages.GetInt32() : ExtractPages(bookData),
                    Status = ReadingStatus.NotStarted,
                    Rating = 0.0,
                    Description = ExtractDescription(bookData) ?? "Fetched from OpenLibrary.",
                    OpenLibraryEditionKey = editionKey
                };

                if (bookData.TryGetProperty("works", out var works) && works.ValueKind == JsonValueKind.Array && works.GetArrayLength() > 0)
                {
                    book.OpenLibraryWorkKey = works[0].TryGetProperty("key", out var workKey) ? workKey.GetString() ?? string.Empty : string.Empty;
                }

                return book;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<Book?> FetchBookByOpenLibraryWorkKeyAsync(string workKey)
        {
            if (string.IsNullOrWhiteSpace(workKey)) return null;
            try
            {
                var response = await _httpClient.GetAsync($"works/{Uri.EscapeDataString(workKey.TrimStart('/'))}.json");
                if (!response.IsSuccessStatusCode) return null;

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);
                var workData = doc.RootElement;

                var book = new Book
                {
                    Title = workData.TryGetProperty("title", out var t) ? t.GetString() ?? "Unknown Title" : "Unknown Title",
                    Author = string.Empty,
                    Genre = ExtractGenre(workData),
                    Year = workData.TryGetProperty("first_publish_date", out var y) ? ExtractYear(y.GetString()) : DateTime.Now.Year,
                    PagesNumber = 0,
                    Status = ReadingStatus.NotStarted,
                    Rating = 0.0,
                    Description = ExtractDescription(workData) ?? "Fetched from OpenLibrary.",
                    OpenLibraryWorkKey = workKey
                };

                return book;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private string ExtractAuthorFromEdition(JsonElement editionData)
        {
            if (editionData.TryGetProperty("authors", out var authors) && authors.ValueKind == JsonValueKind.Array && authors.GetArrayLength() > 0)
            {
                if (authors[0].TryGetProperty("key", out var authorKey) && authorKey.ValueKind == JsonValueKind.String)
                {
                    return authorKey.GetString() ?? "Unknown Author";
                }
            }
            return "Unknown Author";
        }
    }
}