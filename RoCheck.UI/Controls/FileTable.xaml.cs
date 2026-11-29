using RoCheck.Core.FileScan;
using System.Windows;
using System.Windows.Controls;

namespace RoCheck.UI.Controls;

public partial class FileTable : UserControl
{
    private List<FileEntry> _allEntries = new();
    private List<FileEntry> _filteredEntries = new();
    private int _currentPage = 0;
    private const int PageSize = 50;
    private System.Windows.Threading.DispatcherTimer? _searchDebounce;

    public List<FileEntry> Entries
    {
        get => (List<FileEntry>)GetValue(EntriesProperty);
        set => SetValue(EntriesProperty, value);
    }

    public static readonly DependencyProperty EntriesProperty =
        DependencyProperty.Register(nameof(Entries), typeof(List<FileEntry>), typeof(FileTable),
            new PropertyMetadata(new List<FileEntry>(), OnEntriesChanged));

    public FileTable()
    {
        InitializeComponent();


        _searchDebounce = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _searchDebounce.Tick += (_, _) =>
        {
            _searchDebounce.Stop();
            ApplyFilters();
        };
    }

    private static void OnEntriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FileTable table)
        {

            table._allEntries = (e.NewValue as List<FileEntry> ?? new List<FileEntry>())
                .OrderBy(en => en.FullPath, StringComparer.OrdinalIgnoreCase)
                .ToList();
            table.ApplyFilters();
        }
    }

    private void ApplyFilters()
    {
        var searchText = SearchTextBox.Text?.Trim();
        var filesOnly = FilesOnlyCheckBox.IsChecked == true;

        IEnumerable<FileEntry> query = _allEntries;

        if (filesOnly)
            query = query.Where(e => !e.IsDirectory);

        if (!string.IsNullOrEmpty(searchText))
        {
            query = query.Where(e =>
                e.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                e.FullPath.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                e.Extension.Contains(searchText, StringComparison.OrdinalIgnoreCase));
        }

        _filteredEntries = query.ToList();

        _currentPage = 0;
        UpdateGrid();
    }

    private void UpdateStats()
    {
        var totalCount = _allEntries.Count;
        var filteredCount = _filteredEntries.Count;
        var totalPages = (int)Math.Ceiling((double)filteredCount / PageSize);
        var currentPage = totalPages == 0 ? 0 : _currentPage;

        TotalCount.Text = $"{totalCount:N0} entries";
        FilteredCount.Text = $"{filteredCount:N0} shown";
        PageLabel.Text = $"Page {currentPage + 1} of {Math.Max(1, totalPages)}";

        FirstPageButton.IsEnabled = currentPage > 0;
        PrevPageButton.IsEnabled = currentPage > 0;
        NextPageButton.IsEnabled = currentPage < totalPages - 1;
        LastPageButton.IsEnabled = currentPage < totalPages - 1;
    }

    private void UpdateGrid()
    {
        var startIndex = _currentPage * PageSize;
        var pageEntries = _filteredEntries.Skip(startIndex).Take(PageSize).ToList();

        FileGrid.ItemsSource = pageEntries;
        UpdateStats();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounce?.Stop();
        _searchDebounce?.Start();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        ApplyFilters();
    }

    private void FileGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FileGrid.SelectedItem is FileEntry entry)
        {
            ShowDetails(entry);
        }
        else
        {
            DetailPanel.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowDetails(FileEntry entry)
    {
        DetailPanel.Visibility = Visibility.Visible;

        DetailName.Text = entry.Name;
        DetailType.Text = entry.IsDirectory ? "Folder" : "File";
        DetailPath.Text = entry.FullPath;
        DetailSize.Text = entry.SizeDisplay;
        DetailCreated.Text = entry.Created.ToString("yyyy-MM-dd HH:mm:ss");
        DetailModified.Text = entry.Modified.ToString("yyyy-MM-dd HH:mm:ss");
        DetailAccessed.Text = entry.Accessed.ToString("yyyy-MM-dd HH:mm:ss");
        DetailDrive.Text = entry.DriveName;
        DetailAttributes.Text = entry.AttributesDisplay;
    }

    private void CloseDetail_Click(object sender, RoutedEventArgs e)
    {
        DetailPanel.Visibility = Visibility.Collapsed;
        FileGrid.SelectedItem = null;
    }

    private void FirstPage_Click(object sender, RoutedEventArgs e)
    {
        _currentPage = 0;
        UpdateGrid();
    }

    private void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage > 0)
        {
            _currentPage--;
            UpdateGrid();
        }
    }

    private void NextPage_Click(object sender, RoutedEventArgs e)
    {
        var totalPages = (int)Math.Ceiling((double)_filteredEntries.Count / PageSize);
        if (_currentPage < totalPages - 1)
        {
            _currentPage++;
            UpdateGrid();
        }
    }

    private void LastPage_Click(object sender, RoutedEventArgs e)
    {
        var totalPages = (int)Math.Ceiling((double)_filteredEntries.Count / PageSize);
        _currentPage = Math.Max(0, totalPages - 1);
        UpdateGrid();
    }
}
