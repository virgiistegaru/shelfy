using System;
using System.Collections.ObjectModel;
using Avalonia;
using Shelfy.Models;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace Shelfy.ViewModels;

public class SettingsViewModel : ViewModelBase
{
    private bool notificationsEnabled = true;
    private bool syncEnabled = true;
    private bool autoCoverDownload = true;
    private string selectedSyncFrequency = "Daily";
    private string lastSyncTime = DateTime.Now.ToString("g");

    public ObservableCollection<string> SyncFrequencies { get; } = new ObservableCollection<string> { "Daily", "Weekly", "Monthly" };

    public bool NotificationsEnabled
    {
        get => notificationsEnabled;
        set => SetProperty(ref notificationsEnabled, value);
    }

    public bool SyncEnabled
    {
        get => syncEnabled;
        set => SetProperty(ref syncEnabled, value);
    }

    public bool AutoCoverDownload
    {
        get => autoCoverDownload;
        set => SetProperty(ref autoCoverDownload, value);
    }

    public string SelectedSyncFrequency
    {
        get => selectedSyncFrequency;
        set => SetProperty(ref selectedSyncFrequency, value);
    }

    public string LastSyncTime
    {
        get => lastSyncTime;
        set => SetProperty(ref lastSyncTime, value);
    }

    public ICommand ResetDefaultsCommand { get; }

    public SettingsViewModel()
    {
        ResetDefaultsCommand = new RelayCommand(() => ResetDefaults());
    }

    private void ResetDefaults()
    {
        NotificationsEnabled = true;
        SyncEnabled = true;
        AutoCoverDownload = true;
        SelectedSyncFrequency = "Daily";
        LastSyncTime = DateTime.Now.ToString("g");
    }
}