using RoCheck.Core.FileScan;
using System.Windows;
using System.Windows.Controls;

namespace RoCheck.UI.Views;

public partial class FilesView : UserControl
{
    private PcFileScanner? _pcFileScanner;
    private CancellationTokenSource? _fileScanCts;

    public event Action<string>? StatusMessage;

    public FilesView()
    {
        InitializeComponent();
        InitializeScanner();
    }

    private void InitializeScanner()
    {
        _pcFileScanner = new PcFileScanner();
        _pcFileScanner.StatusChanged += status =>
            Dispatcher.Invoke(() =>
            {
                FileScanStatus.Text = status;
                StatusMessage?.Invoke(status);
            });
        _pcFileScanner.ProgressChanged += count =>
            Dispatcher.InvokeAsync(() =>
            {
                FileScanStatus.Text = $"Scanning files... {count:N0} entries";
            });
    }

    private async void FileScanButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pcFileScanner == null)
            return;

        FileScanButton.IsEnabled = false;
        FileScanStatus.Text = "Scanning PC files...";
        StatusMessage?.Invoke("Scanning PC files...");

        _fileScanCts = new CancellationTokenSource();

        try
        {
            var result = await _pcFileScanner.ScanAsync(_fileScanCts.Token);
            FilesTable.Entries = result.Entries;

            FileScanStatus.Text = $"Scan complete: {result.Entries.Count:N0} entries ({result.DrivesScanned} drives)";
            StatusMessage?.Invoke("Ready");
        }
        catch (OperationCanceledException)
        {
            FileScanStatus.Text = "File scan cancelled";
            StatusMessage?.Invoke("Ready");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"File scan failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            FileScanStatus.Text = "Error";
            StatusMessage?.Invoke("Error");
        }
        finally
        {
            FileScanButton.IsEnabled = true;
            _fileScanCts?.Dispose();
            _fileScanCts = null;
        }
    }
}
