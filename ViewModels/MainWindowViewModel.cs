using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows.Input;
using Shelfy.Models;
using CommunityToolkit.Mvvm.Input;

namespace Shelfy.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        private const string BooksFilePath = "library.json"; 
        private const string WishlistFilePath = "wishlist.json";

        private object? _currentView;

        public ObservableCollection<Book> GlobalBooks { get; } = new ObservableCollection<Book>();
        public ObservableCollection<Book> GlobalWishlist { get; } = new ObservableCollection<Book>();

        private readonly DashboardViewModel _dashboardVm;
        private readonly LibraryViewModel _libraryVm;
        private readonly WishlistViewModel _wishlistVm;
        private readonly StatisticsViewModel _statisticsVm;
        private readonly SettingsViewModel _settingsVm = new SettingsViewModel();

public MainWindowViewModel()
{
    _statisticsVm = new StatisticsViewModel(GlobalBooks);

    LoadBooksFromFile();
    LoadWishlistFromFile();


    _dashboardVm = new DashboardViewModel(GlobalBooks);
    _libraryVm = new LibraryViewModel(GlobalBooks); 
    _wishlistVm = new WishlistViewModel(GlobalWishlist); 

    _currentView = _dashboardVm;

    ShowDashboardCommand = new RelayCommand(() => CurrentView = _dashboardVm);
    ShowLibraryCommand = new RelayCommand(() => CurrentView = _libraryVm);
    ShowWishlistCommand = new RelayCommand(() => CurrentView = _wishlistVm);
    ShowStatisticsCommand = new RelayCommand(() => CurrentView = _statisticsVm);
    ShowSettingsCommand = new RelayCommand(() => CurrentView = _settingsVm);

    _wishlistVm.OnBookMovedToLibrary = (book) =>
    {
        GlobalBooks.Add(book);
        GlobalWishlist.Remove(book); 
        _libraryVm.ApplyFilter();
        _wishlistVm.ApplyFilter();
        SaveBooksToFile();
        SaveWishlistToFile(); 
    };

    _libraryVm.ApplyFilter(); 
    _wishlistVm.ApplyFilter(); 

    GlobalBooks.CollectionChanged += (s, e) => SaveBooksToFile();
    GlobalWishlist.CollectionChanged += (s, e) => SaveWishlistToFile();
}

        public object? CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        public ICommand ShowDashboardCommand { get; }
        public ICommand ShowLibraryCommand { get; }
        public ICommand ShowStatisticsCommand { get; }
        public ICommand ShowSettingsCommand { get; }
        public ICommand ShowWishlistCommand { get; }

        private void SaveBooksToFile()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string jsonString = JsonSerializer.Serialize(GlobalBooks, options);
                File.WriteAllText(BooksFilePath, jsonString);
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Eroare salvare cărți: {ex.Message}"); }
        }

        private void LoadBooksFromFile()
        {
            try
            {
                if (!File.Exists(BooksFilePath)) return;
                string jsonString = File.ReadAllText(BooksFilePath);
                var deserializedBooks = JsonSerializer.Deserialize<ObservableCollection<Book>>(jsonString);
                if (deserializedBooks != null)
                {
                    GlobalBooks.Clear();
                    foreach (var book in deserializedBooks) GlobalBooks.Add(book);
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Eroare încărcare cărți: {ex.Message}"); }
        }

        private void SaveWishlistToFile()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string jsonString = JsonSerializer.Serialize(GlobalWishlist, options);
                File.WriteAllText(WishlistFilePath, jsonString);
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Eroare salvare favorite: {ex.Message}"); }
        }

        private void LoadWishlistFromFile()
        {
            try
            {
                if (!File.Exists(WishlistFilePath)) return;
                string jsonString = File.ReadAllText(WishlistFilePath);
                var deserializedWishlist = JsonSerializer.Deserialize<ObservableCollection<Book>>(jsonString);
                if (deserializedWishlist != null)
                {
                    GlobalWishlist.Clear();
                    foreach (var book in deserializedWishlist) GlobalWishlist.Add(book);
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Eroare încărcare favorite: {ex.Message}"); }
        }
    }
}