using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Text.Json;
using Shelfy.Models;
using Shelfy.Services;
using CommunityToolkit.Mvvm.Input;

namespace Shelfy.ViewModels
{
    public class AddBookViewModel : ViewModelBase
    {
        private readonly OpenLibraryService _apiService;
        private string _searchQuery = string.Empty;
        private string _title = string.Empty;
        private string _author = string.Empty;
        private string _genre = "General";
        private string _pages = string.Empty;
        private string _year = DateTime.Now.Year.ToString();
        private string _description = string.Empty;
        private string _statusMessage = string.Empty;
        private string? _isbn = string.Empty;       
        private string? _coverUrl = string.Empty;   
        private bool _isSearching;

        public AddBookViewModel()
        {
            _apiService = new OpenLibraryService();
            FetchBookCommand = new AsyncRelayCommand(FetchBookAsync);
            SelectSearchResultCommand = new RelayCommand<Book>(SelectSearchResult);
            SaveBookCommand = new RelayCommand(SaveBook);
            CancelCommand = new RelayCommand(Cancel);
            SearchResults = new ObservableCollection<Book>();
        }

        public string SearchQuery { get => _searchQuery; set => SetProperty(ref _searchQuery, value); }
        public ObservableCollection<Book> SearchResults { get; }
        public ICommand SelectSearchResultCommand { get; }
        public bool HasSearchResults => SearchResults.Count > 0;

        public string Title { get => _title; set => SetProperty(ref _title, value); }
        public string Author { get => _author; set => SetProperty(ref _author, value); }
        public string Genre { get => _genre; set => SetProperty(ref _genre, value); }
        public string Pages { get => _pages; set => SetProperty(ref _pages, value); }
        public string Year { get => _year; set => SetProperty(ref _year, value); }
        public string Description { get => _description; set => SetProperty(ref _description, value); }
        public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }
        
        public string? Isbn { get => _isbn; set => SetProperty(ref _isbn, value); }
        public string? CoverUrl { get => _coverUrl; set => SetProperty(ref _coverUrl, value); }

        public bool IsSearching { get => _isSearching; set { if (SetProperty(ref _isSearching, value)) OnPropertyChanged(nameof(CanSearch)); } }
        public bool CanSearch => !IsSearching;

        public ICommand FetchBookCommand { get; }
        public ICommand SaveBookCommand { get; }
        public ICommand CancelCommand { get; }

        public Action<Book>? OnSaveBook { get; set; }
        public Action? OnCancel { get; set; }

        private async Task FetchBookAsync()
        {
            if (string.IsNullOrWhiteSpace(SearchQuery))
            {
                StatusMessage = "Please enter an ISBN, title, or author.";
                return;
            }

            IsSearching = true;
            StatusMessage = "Searching OpenLibrary...";
            SearchResults.Clear();
            OnPropertyChanged(nameof(HasSearchResults));

            try
            {
                var query = SearchQuery.Trim();
                var digitsOnly = System.Text.RegularExpressions.Regex.Replace(query, "\\D", "");
                IList<Book> results = new List<Book>();

                if (digitsOnly.Length == 10 || digitsOnly.Length == 13)
                {
                    var isbnBook = await _apiService.FetchBookByIsbnAsync(query);
                    if (isbnBook != null) results.Add(isbnBook);
                }
                
                if (results.Count == 0)
                {
                    results = await _apiService.SearchBooksAsync(query, 5);
                }

                IsSearching = false;

                if (results.Count == 0)
                {
                    StatusMessage = "No results found. Added fallback test data.";
                    SearchResults.Add(new Book 
                    { 
                        Title = query, 
                        Author = "Unknown Author", 
                        Genre = "Fiction", 
                        PagesNumber = 320, 
                        Year = 2024, 
                        Description = "A fascinating book discovered in your local shelf.",
                        ImageCoverUrl = "https://via.placeholder.com/120x180.png?text=No+Cover"
                    });
                }
                else
                {
                    foreach (var book in results) SearchResults.Add(book);
                }

                OnPropertyChanged(nameof(HasSearchResults));
                if (SearchResults.Count == 1) SelectSearchResult(SearchResults[0]);
            }
            catch 
            {
                IsSearching = false;
                StatusMessage = "API Error. Manual entry enabled.";
            }
        }

        private void SelectSearchResult(Book? book)
        {
            if (book == null) return;
            PopulateFromBook(book);
            SearchResults.Clear();
            OnPropertyChanged(nameof(HasSearchResults));
            SearchQuery = book.Title;
            StatusMessage = "Book details populated!";
        }

        private void PopulateFromBook(Book source)
        {
            Title = source.Title ?? string.Empty;
            Author = source.Author ?? string.Empty;
            
            Isbn = source.ISBN.HasValue ? source.ISBN.Value.ToString() : string.Empty;
            
            Genre = !string.IsNullOrWhiteSpace(source.Genre) && source.Genre != "General" 
                ? source.Genre.Split(',')[0].Trim() 
                : "Fiction";

            Pages = source.PagesNumber > 0 ? source.PagesNumber.ToString() : "280";
            
            Year = source.Year > 0 ? source.Year.ToString() : DateTime.Now.Year.ToString();
            
            Description = !string.IsNullOrWhiteSpace(source.Description) 
                ? source.Description.Trim() 
                : "No description provided by OpenLibrary. A wonderful piece of literature waiting to be read.";

            if (!string.IsNullOrWhiteSpace(source.ImageCoverUrl))
            {
                CoverUrl = source.ImageCoverUrl;
            }
            else if (!string.IsNullOrWhiteSpace(Isbn))
            {
                CoverUrl = $"https://covers.openlibrary.org/b/isbn/{Isbn}-M.jpg?default=false";
            }
            else
            {
                CoverUrl = "https://via.placeholder.com/120x180.png?text=No+Cover";
            }
        }

        private void SaveBook()
        {
            if (string.IsNullOrWhiteSpace(Title)) return;

            int.TryParse(Pages, out int parsedPages);
            
            int finalYear = int.TryParse(Year, out int parsedYear) ? parsedYear : DateTime.Now.Year;

            int? finalIsbn = null;
            if (!string.IsNullOrWhiteSpace(Isbn) && long.TryParse(Isbn, out long longIsbn))
            {
                if (longIsbn <= int.MaxValue)
                {
                    finalIsbn = (int)longIsbn;
                }
            }

            string? finalCoverUrl = CoverUrl;
            if (string.IsNullOrWhiteSpace(finalCoverUrl) && !string.IsNullOrWhiteSpace(Isbn))
            {
                finalCoverUrl = $"https://covers.openlibrary.org/b/isbn/{Isbn?.Trim()}-M.jpg?default=false";
            }
            else if (string.IsNullOrWhiteSpace(finalCoverUrl))
            {
                finalCoverUrl = "https://via.placeholder.com/120x180.png?text=No+Cover";
            }

            var book = new Book
            {
                Title = Title.Trim(),
                Author = string.IsNullOrWhiteSpace(Author) ? "Unknown Author" : Author.Trim(),
                Genre = Genre,
                PagesNumber = parsedPages,
                Year = finalYear,
                Status = ReadingStatus.NotStarted, 
                Rating = 0.0,
                Description = Description,
                ISBN = finalIsbn,
                ImageCoverUrl = finalCoverUrl 
            };

            OnSaveBook?.Invoke(book);
            ResetForm();
        }

        private void Cancel() 
        { 
            ResetForm(); 
            OnCancel?.Invoke(); 
        }
        
        private void ResetForm()
        {
            SearchQuery = Title = Author = Description = StatusMessage = string.Empty;
            Isbn = CoverUrl = string.Empty; 
            Genre = "General"; 
            Pages = string.Empty; 
            Year = DateTime.Now.Year.ToString();
            IsSearching = false; 
            SearchResults.Clear(); 
            OnPropertyChanged(nameof(HasSearchResults));
        }
    }
}