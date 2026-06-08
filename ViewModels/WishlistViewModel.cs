using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Shelfy.Models;

namespace Shelfy.ViewModels
{
    public class WishlistViewModel : ViewModelBase
    {
        private ObservableCollection<Book> _wishlistBooks = new ObservableCollection<Book>();
        private ObservableCollection<Book> _filteredBooks = new ObservableCollection<Book>();
        private Book? _selectedBook;
        private bool _isAddBookPanelOpen;
        private string _searchText = "";

        public ObservableCollection<Book> WishlistBooks
        {
            get => _wishlistBooks;
            set
            {
                if (SetProperty(ref _wishlistBooks, value))
                {
                    OnPropertyChanged(nameof(TotalWishlisted));
                    ApplyFilter();
                }
            }
        }

        public ObservableCollection<Book> FilteredBooks
        {
            get => _filteredBooks;
            set => SetProperty(ref _filteredBooks, value);
        }

        public int TotalWishlisted => WishlistBooks?.Count ?? 0;

        public Book? SelectedBook
        {
            get => _selectedBook;
            set
            {
                if (SetProperty(ref _selectedBook, value))
                {
                    OnPropertyChanged(nameof(IsBookDetailsVisible));
                }
            }
        }

        public bool IsBookDetailsVisible => SelectedBook != null;

        public bool IsAddBookPanelOpen
        {
            get => _isAddBookPanelOpen;
            set => SetProperty(ref _isAddBookPanelOpen, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ApplyFilter();
                }
            }
        }

        public AddBookViewModel AddBookViewModel { get; }

        public ICommand AddBookCommand { get; }
        public ICommand ClearSearchCommand { get; }
        public ICommand RemoveBookCommand { get; }
        public ICommand MoveToLibraryCommand { get; }
        public ICommand SelectBookCommand { get; }
        public ICommand ExportToPdfCommand { get; }

        public Action<Book>? OnBookMovedToLibrary { get; set; }

        public WishlistViewModel(ObservableCollection<Book> globalWishlist)
        {
            WishlistBooks = globalWishlist;

            AddBookCommand = new RelayCommand(() => IsAddBookPanelOpen = true);
            ClearSearchCommand = new RelayCommand(ClearSearch);
            RemoveBookCommand = new RelayCommand(RemoveBook);
            MoveToLibraryCommand = new RelayCommand(MoveToLibrary);
            SelectBookCommand = new RelayCommand<Book>((book) => SelectedBook = book);
            
            ExportToPdfCommand = new RelayCommand(ExportToPdf);

            AddBookViewModel = new AddBookViewModel();

            AddBookViewModel.OnSaveBook = (newBook) =>
            {
                WishlistBooks.Add(newBook);
                SearchText = "";
                IsAddBookPanelOpen = false;
                SelectedBook = newBook; 
                ApplyFilter();
            };

            AddBookViewModel.OnCancel = () => IsAddBookPanelOpen = false;

            ApplyFilter();
        }

        public void ApplyFilter()
        {
            if (WishlistBooks == null) return;

            FilteredBooks.Clear();
            var query = WishlistBooks.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                query = query.Where(b => 
                    b.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase) || 
                    b.Author.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            }

            foreach (var book in query)
            {
                FilteredBooks.Add(book);
            }

            OnPropertyChanged(nameof(TotalWishlisted));
        }

        private void ClearSearch()
        {
            SearchText = "";
        }

        private void RemoveBook()
        {
            if (SelectedBook != null)
            {
                WishlistBooks.Remove(SelectedBook);
                SelectedBook = null;
                ApplyFilter();
            }
        }

        private void MoveToLibrary()
        {
            if (SelectedBook != null)
            {
                OnBookMovedToLibrary?.Invoke(SelectedBook);
                SelectedBook = null;
                ApplyFilter();
            }
        }

        private void ExportToPdf()
        {
            try
            {
                var sb = new System.Text.StringBuilder();

                sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>Shelfy - Wishlist Export</title>");
                sb.Append("<style>");
                sb.Append("body { font-family: 'Segoe UI', Arial, sans-serif; margin: 40px; color: #111827; background-color: #ffffff; }");
                sb.Append(".header { border-bottom: 2px solid #4F46E5; padding-bottom: 20px; margin-bottom: 30px; }");
                sb.Append(".header h1 { margin: 0; color: #4F46E5; font-size: 28px; }");
                sb.Append(".header p { margin: 5px 0 0 0; color: #6B7280; font-size: 14px; }");
                sb.Append(".book-table { width: 100%; border-collapse: collapse; margin-top: 20px; page-break-inside: auto; }");
                sb.Append(".book-table tr { page-break-inside: avoid; page-break-after: auto; }");
                sb.Append(".book-table th { background-color: #F9FAFB; border-bottom: 2px solid #E5E7EB; text-align: left; padding: 12px; font-weight: 600; color: #374151; }");
                sb.Append(".book-table td { padding: 16px 12px; border-bottom: 1px solid #E5E7EB; vertical-align: top; }");
                sb.Append(".book-cover { width: 45px; height: 65px; object-fit: cover; border-radius: 4px; background-color: #F3F4F6; box-shadow: 0 1px 3px rgba(0,0,0,0.1); }");
                sb.Append(".title { font-weight: 600; color: #111827; margin: 0; font-size: 15px; }");
                sb.Append(".author { color: #4B5563; margin: 2px 0 0 0; font-size: 13px; }");
                sb.Append(".badge { background-color: #EEF2F6; color: #374151; padding: 3px 8px; border-radius: 4px; font-size: 11px; font-weight: 500; display: inline-block; }");
                sb.Append(".footer { margin-top: 50px; text-align: center; font-size: 12px; color: #9CA3AF; border-top: 1px solid #E5E7EB; padding-top: 20px; }");
                sb.Append("@media print { body { margin: 20px; } .no-print { display: none; } }");
                sb.Append("</style></head><body>");

                sb.Append("<div class='header'>");
                sb.Append("<h1>Shelfy – Wishlist Report</h1>");
                sb.Append($"<p>Generat la data de: {DateTime.Now.ToString("dd.MM.yyyy HH:mm")} | Total: {FilteredBooks.Count} cărți listate</p>");
                sb.Append("</div>");

                sb.Append("<table class='book-table'>");
                sb.Append("<thead><tr><th style='width: 60px;'>Copertă</th><th>Detalii Carte</th><th>Gen</th><th style='width: 80px; text-align: right;'>Pagini</th></tr></thead>");
                sb.Append("<tbody>");

                foreach (var book in FilteredBooks)
                {
                    sb.Append("<tr>");
                    
                    string coverSrc = !string.IsNullOrWhiteSpace(book.ImageCoverUrl) ? book.ImageCoverUrl : "https://via.placeholder.com/120x180.png?text=No+Cover";
                    sb.Append($"<td><img class='book-cover' src='{coverSrc}' alt='Copertă'></td>");

                    sb.Append("<td>");
                    sb.Append($"<p class='title'>{System.Web.HttpUtility.HtmlEncode(book.Title)}</p>");
                    sb.Append($"<p class='author'>de {System.Web.HttpUtility.HtmlEncode(book.Author)} ({book.Year})</p>");
                    sb.Append("</td>");
                    
                    string genreText = !string.IsNullOrWhiteSpace(book.Genre) ? book.Genre : "General";
                    sb.Append($"<td><span class='badge'>{System.Web.HttpUtility.HtmlEncode(genreText)}</span></td>");
                    
                    string pagesText = book.PagesNumber > 0 ? book.PagesNumber.ToString() : "-";
                    sb.Append($"<td style='text-align: right; font-weight: 500;'>{pagesText}</td>");
                    
                    sb.Append("</tr>");
                }

                sb.Append("</tbody></table>");

                sb.Append("<div class='footer'>Export realizat cu succes prin aplicația Shelfy.</div>");
                sb.Append("<script>window.onload = function() { window.print(); }</script>");
                sb.Append("</body></html>");

                string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Shelfy_Wishlist_Export.html");
                System.IO.File.WriteAllText(tempPath, sb.ToString(), System.Text.Encoding.UTF8);

                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = tempPath,
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Eroare la generarea exportului: {ex.Message}");
            }
        }
    }
}