using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Shelfy.Models;

namespace Shelfy.ViewModels
{
    public class StatisticsViewModel : ViewModelBase
    {
        private readonly ObservableCollection<Book> _books;

        public StatisticsViewModel(ObservableCollection<Book> books)
        {
            _books = books ?? throw new ArgumentNullException(nameof(books));
            AttachCollectionHandlers();
            RefreshStats();
        }

        private void AttachCollectionHandlers()
        {
            foreach (var b in _books)
                b.PropertyChanged += OnBookPropertyChanged;

            _books.CollectionChanged += OnBooksCollectionChanged;
        }

        private void OnBooksCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (Book nb in e.NewItems)
                    nb.PropertyChanged += OnBookPropertyChanged;
            }
            if (e.OldItems != null)
            {
                foreach (Book ob in e.OldItems)
                    ob.PropertyChanged -= OnBookPropertyChanged;
            }

            RefreshStats();
        }

        private void OnBookPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Book.Status) || 
                e.PropertyName == nameof(Book.Rating) || 
                e.PropertyName == nameof(Book.PagesNumber) || 
                e.PropertyName == nameof(Book.Genre))
            {
                RefreshStats();
            }
        }

        public int TotalBooks => _books.Count;
        public int TotalPages => _books.Sum(book => book.PagesNumber);
        public double AverageRating => TotalBooks == 0 ? 0 : Math.Round(_books.Average(book => book.Rating), 1);
        public double CompletedRate => TotalBooks == 0 ? 0 : Math.Round(_books.Count(book => book.Status == ReadingStatus.Completed) * 100.0 / TotalBooks, 1);
        public double ReadingRate => TotalBooks == 0 ? 0 : Math.Round(_books.Count(book => book.Status == ReadingStatus.Reading) * 100.0 / TotalBooks, 1);
        public double NotStartedRate => TotalBooks == 0 ? 0 : Math.Round(_books.Count(book => book.Status == ReadingStatus.NotStarted) * 100.0 / TotalBooks, 1);
        public double AbandonedRate => TotalBooks == 0 ? 0 : Math.Round(_books.Count(book => book.Status == ReadingStatus.Abandoned) * 100.0 / TotalBooks, 1);
        public string FavoriteGenre => _books
            .GroupBy(book => book.Genre)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .FirstOrDefault() ?? "None";

        private void RefreshStats()
        {
            OnPropertyChanged(nameof(TotalBooks));
            OnPropertyChanged(nameof(TotalPages));
            OnPropertyChanged(nameof(AverageRating));
            OnPropertyChanged(nameof(CompletedRate));
            OnPropertyChanged(nameof(ReadingRate));
            OnPropertyChanged(nameof(NotStartedRate));
            OnPropertyChanged(nameof(AbandonedRate));
            OnPropertyChanged(nameof(FavoriteGenre));
        }
    }
}