using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Shelfy.Models;

namespace Shelfy.ViewModels
{
    public class DashboardViewModel : ViewModelBase
    {
        private readonly ObservableCollection<Book> _allBooks;

        public DashboardViewModel() : this(new ObservableCollection<Book>())
        {
        }

        public DashboardViewModel(ObservableCollection<Book> allBooks)
        {
            _allBooks = allBooks;
            _allBooks.CollectionChanged += OnBooksCollectionChanged;

            foreach (var book in _allBooks)
            {
                book.PropertyChanged += OnBookPropertyChanged;
            }
        }

        public int TotalBooks => _allBooks.Count;
        public int CompletedBooks => _allBooks.Count(b => b.Status == ReadingStatus.Completed);
        public int InProgressBooks => _allBooks.Count(b => b.Status == ReadingStatus.Reading);
        public int NotStartedBooks => _allBooks.Count(b => b.Status == ReadingStatus.NotStarted);
        public int AbandonedBooks => _allBooks.Count(b => b.Status == ReadingStatus.Abandoned);
        public int TotalPagesRead => _allBooks.Where(b => b.Status == ReadingStatus.Completed).Sum(b => b.PagesNumber);
        
        public double AverageRating => _allBooks.Any(b => b.Rating > 0) 
            ? Math.Round(_allBooks.Where(b => b.Rating > 0).Average(b => b.Rating), 1) 
            : 0.0;
        public ObservableCollection<Book> ReadingBooks => 
            new ObservableCollection<Book>(_allBooks.Where(b => b.Status == ReadingStatus.Reading));

        public ObservableCollection<Book> RecentBooks => 
            new ObservableCollection<Book>(_allBooks.AsEnumerable().Reverse().Take(5));

        public string TopGenre
        {
            get
            {
                if (!_allBooks.Any()) return "None";
                var top = _allBooks.GroupBy(b => b.Genre)
                                   .OrderByDescending(g => g.Count())
                                   .FirstOrDefault();
                return top != null ? top.Key : "None";
            }
        }

        public double CompletionRate
        {
            get
            {
                if (TotalBooks == 0) return 0.0;
                return Math.Round((double)CompletedBooks / TotalBooks * 100, 1);
            }
        }

        public double ReadingRate
        {
            get
            {
                if (TotalBooks == 0) return 0.0;
                return Math.Round((double)InProgressBooks / TotalBooks * 100, 1);
            }
        }

        private void OnBooksCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (Book newBook in e.NewItems)
                    newBook.PropertyChanged += OnBookPropertyChanged;
            }
            if (e.OldItems != null)
            {
                foreach (Book oldBook in e.OldItems)
                    oldBook.PropertyChanged -= OnBookPropertyChanged;
            }
            TriggerAllStatisticsRefresh();
        }

        private void OnBookPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Book.Status) || e.PropertyName == nameof(Book.Rating))
            {
                TriggerAllStatisticsRefresh();
            }
        }

        private void TriggerAllStatisticsRefresh()
        {
            OnPropertyChanged(nameof(TotalBooks));
            OnPropertyChanged(nameof(CompletedBooks));
            OnPropertyChanged(nameof(InProgressBooks));
            OnPropertyChanged(nameof(NotStartedBooks));
            OnPropertyChanged(nameof(TotalPagesRead));
            OnPropertyChanged(nameof(AverageRating));
            
            OnPropertyChanged(nameof(ReadingBooks));
            OnPropertyChanged(nameof(RecentBooks));
            OnPropertyChanged(nameof(TopGenre));
            OnPropertyChanged(nameof(CompletionRate));
            OnPropertyChanged(nameof(ReadingRate));
        }
    }
}