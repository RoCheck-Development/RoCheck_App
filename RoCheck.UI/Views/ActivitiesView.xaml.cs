using RoCheck.Core.Activities;
using RoCheck.Core.Activities.Sources;
using RoCheck.Core.Utilities;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RoCheck.UI.Views;

public partial class ActivitiesView : UserControl
{
    private ActivityScanner? _activityScanner;
    private ActivityScanResult? _scanResult;
    private CancellationTokenSource? _cancellationTokenSource;
    private ActivityType? _currentFilter;

    public event Action<ActivityScanResult>? ScanCompleted;
    public event Action<string>? StatusMessage;

    public ActivitiesView()
    {
        InitializeComponent();
        InitializeScanner();
        UpdateAdminHintVisibility();
    }

    private void UpdateAdminHintVisibility()
    {
        if (IsRunningAsAdmin())
        {
            AdminHintBorder.Visibility = Visibility.Collapsed;
        }
    }

    private static bool IsRunningAsAdmin()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    private void InitializeScanner()
    {
        var hashProvider = new FileHashProvider();

        var sources = new List<IActivitySource>
        {
            new UserAssistActivitySource(),
            new ShimCacheActivitySource(),
            new RecentFilesActivitySource(),
            new RecycleBinActivitySource(),
            new BrowserDownloadActivitySource(),
            new EventLogActivitySource(),
            new JumpListActivitySource(),
            new PowerShellHistoryActivitySource(),
            new DownloadsFolderActivitySource(),
            new ProcessLogActivitySource(),
            new SrumActivitySource()
        };

        _activityScanner = new ActivityScanner(sources, hashProvider);
        _activityScanner.StatusChanged += OnScanStatusChanged;
    }

    private void OnScanStatusChanged(string status)
    {
        Dispatcher.Invoke(() =>
        {
            ScanStatus.Text = status;
            StatusMessage?.Invoke(status);
        });
    }

    private async void ScanButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activityScanner == null)
            return;

        ScanButton.IsEnabled = false;
        ScanStatus.Text = "Scanning...";
        StatusMessage?.Invoke("Scanning activities...");

        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            var since = GetSelectedTimeRange();
            _scanResult = await _activityScanner.ScanAsync(since, _cancellationTokenSource.Token);

            ActivityTable.Events = _scanResult.Events;
            ActivityTable.TypeFilter = _currentFilter;

            ScanStatus.Text = $"Scan complete: {_scanResult.Events.Count} events found";
            StatusMessage?.Invoke("Ready");
            ScanCompleted?.Invoke(_scanResult);
        }
        catch (OperationCanceledException)
        {
            ScanStatus.Text = "Scan cancelled";
            StatusMessage?.Invoke("Ready");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Scan failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            ScanStatus.Text = "Error";
            StatusMessage?.Invoke("Error");
        }
        finally
        {
            ScanButton.IsEnabled = true;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    private void RunAsAdmin_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath) || !System.IO.File.Exists(exePath))
            {
                MessageBox.Show("Could not find executable path.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }


            RoCheck.UI.App.SkipSelfDelete = true;

            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "--admin-restart",
                UseShellExecute = true,
                Verb = "runas"
            };

            System.Diagnostics.Process.Start(psi);
            Application.Current.Shutdown();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            MessageBox.Show("Administrator rights were denied.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to restart as admin: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ActivityFilter_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb)
        {
            _currentFilter = rb.Content switch
            {
                "All" => null,
                "Started" => ActivityType.Started,
                "Downloads" => ActivityType.Downloaded,
                "Deleted" => ActivityType.Deleted,
                "Other" => ActivityType.Other,
                _ => null
            };
            if (ActivityTable != null)
                ActivityTable.TypeFilter = _currentFilter;
        }
    }

    private DateTime GetSelectedTimeRange()
    {
        return TimeRangeComboBox.SelectedIndex switch
        {
            0 => DateTime.Now.AddHours(-24),
            1 => DateTime.Now.AddHours(-48),
            2 => DateTime.Now.AddDays(-7),
            3 => DateTime.Now.AddDays(-30),
            _ => DateTime.Now.AddHours(-24)
        };
    }
}
