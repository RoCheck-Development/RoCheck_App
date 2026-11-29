using RoCheck.Core.Activities;
using System.Windows;
using System.Windows.Controls;

namespace RoCheck.UI.Controls;

public partial class ActivityTable : UserControl
{
    public static readonly DependencyProperty EventsProperty =
        DependencyProperty.Register(nameof(Events), typeof(List<ActivityEvent>), typeof(ActivityTable),
            new PropertyMetadata(new List<ActivityEvent>(), OnEventsChanged));

    public static readonly DependencyProperty TypeFilterProperty =
        DependencyProperty.Register(nameof(TypeFilter), typeof(ActivityType?), typeof(ActivityTable),
            new PropertyMetadata(null, OnTypeFilterChanged));

    private List<ActivityEvent> _allEvents = new();
    private List<ActivityEvent> _filteredEvents = new();
    private int _currentPage = 0;
    private const int PageSize = 50;

    public List<ActivityEvent> Events
    {
        get => (List<ActivityEvent>)GetValue(EventsProperty);
        set => SetValue(EventsProperty, value);
    }

    public ActivityType? TypeFilter
    {
        get => (ActivityType?)GetValue(TypeFilterProperty);
        set => SetValue(TypeFilterProperty, value);
    }

    public ActivityTable()
    {
        InitializeComponent();
    }

    private static void OnEventsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ActivityTable table)
        {
            table._allEvents = e.NewValue as List<ActivityEvent> ?? new List<ActivityEvent>();
            table.ApplyFilters();
        }
    }

    private static void OnTypeFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ActivityTable table)
        {
            table.ApplyFilters();
        }
    }

    private void ApplyFilters()
    {
        var searchText = SearchTextBox.Text?.Trim().ToLowerInvariant() ?? "";

        _filteredEvents = _allEvents
            .Where(e =>
            {

                if (TypeFilter.HasValue && e.Type != TypeFilter.Value)
                    return false;


                if (!string.IsNullOrEmpty(searchText))
                {
                    var matches = e.Name.ToLowerInvariant().Contains(searchText) ||
                                 (e.Path?.ToLowerInvariant().Contains(searchText) ?? false) ||
                                 e.Source.ToLowerInvariant().Contains(searchText);
                    if (!matches)
                        return false;
                }

                return true;
            })
            .OrderByDescending(e => e.Timestamp)
            .ToList();

        _currentPage = 0;
        UpdateGrid();
    }

    private void UpdateStats()
    {
        var totalCount = _allEvents.Count;
        var filteredCount = _filteredEvents.Count;
        var totalPages = (int)Math.Ceiling((double)filteredCount / PageSize);
        var currentPage = totalPages == 0 ? 0 : _currentPage;

        TotalCount.Text = $"{totalCount} entries";
        FilteredCount.Text = $"{filteredCount} shown";
        PageLabel.Text = $"Page {currentPage + 1} of {Math.Max(1, totalPages)}";

        FirstPageButton.IsEnabled = currentPage > 0;
        PrevPageButton.IsEnabled = currentPage > 0;
        NextPageButton.IsEnabled = currentPage < totalPages - 1;
        LastPageButton.IsEnabled = currentPage < totalPages - 1;
    }

    private void UpdateGrid()
    {
        var startIndex = _currentPage * PageSize;
        var pageEvents = _filteredEvents.Skip(startIndex).Take(PageSize).ToList();

        ActivityGrid.ItemsSource = pageEvents;
        UpdateStats();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void ActivityGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ActivityGrid.SelectedItem is ActivityEvent evt)
        {
            ShowDetails(evt);
        }
        else
        {
            DetailPanel.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowDetails(ActivityEvent evt)
    {
        DetailPanel.Visibility = Visibility.Visible;

        DetailName.Text = evt.Name;
        DetailType.Text = evt.Type.ToString();
        DetailTimestamp.Text = evt.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
        DetailPath.Text = evt.Path ?? "Not available";
        DetailSource.Text = evt.Source;
        DetailEvidence.Text = evt.EvidenceLevel.ToString();
        DetailHash.Text = evt.Hash ?? "Not computed";
        DetailFileSize.Text = evt.FileSize ?? "Unknown";
        DetailFileExists.Text = evt.FileExists ? "File still exists on disk" : "File no longer exists";
        DetailDescription.Text = evt.Details ?? "No additional details";

        if (evt.EndTimestamp.HasValue)
        {
            DetailDescription.Text += $"\n\nDuration: {evt.DurationText}";
        }
    }

    private void CloseDetail_Click(object sender, RoutedEventArgs e)
    {
        DetailPanel.Visibility = Visibility.Collapsed;
        ActivityGrid.SelectedItem = null;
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
        var totalPages = (int)Math.Ceiling((double)_filteredEvents.Count / PageSize);
        if (_currentPage < totalPages - 1)
        {
            _currentPage++;
            UpdateGrid();
        }
    }

    private void LastPage_Click(object sender, RoutedEventArgs e)
    {
        var totalPages = (int)Math.Ceiling((double)_filteredEvents.Count / PageSize);
        _currentPage = Math.Max(0, totalPages - 1);
        UpdateGrid();
    }
}
