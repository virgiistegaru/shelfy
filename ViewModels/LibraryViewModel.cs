using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Shelfy.Models;

namespace Shelfy.ViewModels
{
    public class LibraryViewModel : ViewModelBase
    {
        private ObservableCollection<Book> _allBooks;
        private ObservableCollection<Book> _filteredBooks = new ObservableCollection<Book>();
        private Book? _selectedBook;
        private bool _isAddBookPanelOpen;
        private string _searchText = "";
        private ReadingStatus _selectedBookStatus;
        private double _selectedBookRating;

        public ObservableCollection<Book> AllBooks
        {
            get => _allBooks;
            set { _allBooks = value; OnPropertyChanged(); OnPropertyChanged(nameof(TotalBooks)); }
        }

        public ObservableCollection<Book> FilteredBooks
        {
            get => _filteredBooks;
            set { _filteredBooks = value; OnPropertyChanged(); }
        }

        public int TotalBooks => AllBooks?.Count ?? 0;

        public Book? SelectedBook
        {
            get => _selectedBook;
            set
            {
                if (SetProperty(ref _selectedBook, value))
                {
                    OnPropertyChanged(nameof(IsBookDetailsVisible));
                    if (_selectedBook != null)
                    {
                        _selectedBookStatus = _selectedBook.Status;
                        _selectedBookRating = _selectedBook.Rating;
                        OnPropertyChanged(nameof(SelectedBookStatus));
                        OnPropertyChanged(nameof(SelectedBookRating));
                    }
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

        public ReadingStatus[] StatusOptions => (ReadingStatus[])Enum.GetValues(typeof(ReadingStatus));

        public ReadingStatus @SelectedBookStatus
        {
            get => _selectedBookStatus;
            set
            {
                if (SetProperty(ref _selectedBookStatus, value) && SelectedBook != null)
                {
                    SelectedBook.Status = value;
                }
            }
        }

        public double SelectedBookRating
        {
            get => _selectedBookRating;
            set
            {
                if (SetProperty(ref _selectedBookRating, value) && SelectedBook != null)
                {
                    SelectedBook.Rating = value;
                }
            }
        }

        public AddBookViewModel AddBookViewModel { get; }

        public ICommand ClearSearchCommand { get; }
        public ICommand RemoveBookCommand { get; }
        public ICommand AddBookCommand { get; }

        public LibraryViewModel(ObservableCollection<Book> globalBooks)
        {
            _allBooks = globalBooks;

            ClearSearchCommand = new RelayCommand(ClearSearch);
            RemoveBookCommand = new RelayCommand(RemoveBook);
            AddBookCommand = new RelayCommand(() => IsAddBookPanelOpen = true);

            AddBookViewModel = new AddBookViewModel();

            AddBookViewModel.OnSaveBook = (newBook) =>
            {
                AllBooks.Add(newBook); 
                SearchText = ""; 
                IsAddBookPanelOpen = false; 
                SelectedBook = newBook;
                ApplyFilter(); 
            };

            AddBookViewModel.OnCancel = () => IsAddBookPanelOpen = false;
        }

        public void ApplyFilter()
        {
            if (AllBooks == null) return;

            FilteredBooks.Clear();
            var query = AllBooks.AsEnumerable();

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
            
            OnPropertyChanged(nameof(TotalBooks));
        }

        private void ClearSearch()
        {
            SearchText = "";
        }

        private void RemoveBook()
        {
            if (SelectedBook != null)
            {
                AllBooks.Remove(SelectedBook);
                SelectedBook = null;
                ApplyFilter();
            }
        }
    }
}