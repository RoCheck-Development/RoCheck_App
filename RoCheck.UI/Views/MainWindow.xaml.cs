using RoCheck.Core.Activities;
using System.Windows;
using System.Windows.Controls;

namespace RoCheck.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ActivitiesPage.ScanCompleted += OnActivitiesScanCompleted;
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton rb)
            return;

        if (WelcomePage != null)
            WelcomePage.Visibility = ReferenceEquals(rb, NavWelcome) ? Visibility.Visible : Visibility.Collapsed;
        if (ActivitiesPage != null)
            ActivitiesPage.Visibility = ReferenceEquals(rb, NavActivities) ? Visibility.Visible : Visibility.Collapsed;
        if (FilesPage != null)
            FilesPage.Visibility = ReferenceEquals(rb, NavFiles) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnActivitiesScanCompleted(ActivityScanResult result)
    {
        Dispatcher.Invoke(() =>
        {
            var total = result.Events.Count;
            var started = result.Events.Count(e => e.Type == ActivityType.Started);
            var downloaded = result.Events.Count(e => e.Type == ActivityType.Downloaded);
            var deleted = result.Events.Count(e => e.Type == ActivityType.Deleted);
            var other = total - started - downloaded - deleted;

            StatTotal.Text = $"Total: {total}";
            StatStarted.Text = $"Started: {started}";
            StatDownloaded.Text = $"Downloaded: {downloaded}";
            StatDeleted.Text = $"Deleted: {deleted}";
            StatOther.Text = $"Other: {other}";
        });
    }

    private void Privacy_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "RoCheck Privacy Notice\n\n" +
            "RoCheck is a local PC inspection tool for Roblox Football Leagues.\n\n" +
            "Purpose:\n" +
            "- Overview of program and file activities from the last 24 hours\n" +
            "- Optional full file-system inventory (names, paths, sizes, timestamps)\n" +
            "- Support for manual PC checks\n" +
            "- Collection of Windows artifacts (UserAssist, ShimCache, Prefetch, Event Logs, Browser History, etc.)\n\n" +
            "Data Collection:\n" +
            "- RoCheck performs all checks locally on your PC\n" +
            "- No data is transmitted to external servers\n" +
            "- File contents are NEVER read - only names, paths, sizes and timestamps\n" +
            "- Personal documents, passwords, and private messages are not opened\n" +
            "- Scan results exist only in memory while the app is running\n\n" +
            "Limitations:\n" +
            "- Windows does not automatically log every activity\n" +
            "- Completeness depends on available artifacts\n" +
            "- Entries are not automatic cheat accusations\n" +
            "- Normal programs and files may also appear in the overview",
            "Privacy", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
