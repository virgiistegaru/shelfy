using CommunityToolkit.Mvvm.ComponentModel;

namespace Shelfy.Models
{
    public class Book : ObservableObject
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public int Year { get; set; }
        private ReadingStatus _status;
        public ReadingStatus Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        private double _rating;
        public double Rating
        {
            get => _rating;
            set => SetProperty(ref _rating, value);
        }
        public string Description { get; set; } = string.Empty;
        public string? ImageCoverUrl { get; set; }
        public string OpenLibraryEditionKey { get; set; } = string.Empty;
        public string OpenLibraryWorkKey { get; set; } = string.Empty;
        public int PagesNumber { get; set; }
        public int? ISBN { get; set; }
        public Book()
        {
        }
        public Book(string title, string author)
        {
            Title = title;
            Author = author;
        }
        public override string ToString()
        {
            return $"{Title} by {Author} ({Year})";
        }

    }
}