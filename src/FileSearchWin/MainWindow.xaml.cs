using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using FileSearchWin.Models;
using FileSearchWin.Services;
using Forms = System.Windows.Forms;

namespace FileSearchWin;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private const int WmMouseHWheel = 0x020E;
    private readonly SearchService _searchService = new();
    private CancellationTokenSource? _searchCancellation;
    private HwndSource? _hwndSource;
    private SearchResult? _selectedResult;
    private string _statusText = "Ready";
    private string _footerText = "No active search.";

    public MainWindow()
    {
        InitializeComponent();
        ThemeService.ApplyAppTheme(System.Windows.Application.Current);
        DataContext = this;
        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => RestoreQueryFocus();
        FolderTextBox.Text = Environment.CurrentDirectory;
        SearchNamesCheckBox.IsChecked = true;
        SearchContentsCheckBox.IsChecked = true;
    }

    public ObservableCollection<SearchResult> Results { get; } = [];

    public string StatusText
    {
        get => _statusText;
        set
        {
            if (_statusText != value)
            {
                _statusText = value;
                OnPropertyChanged();
            }
        }
    }

    public string FooterText
    {
        get => _footerText;
        set
        {
            if (_footerText != value)
            {
                _footerText = value;
                OnPropertyChanged();
            }
        }
    }

    public string ResultsSummary => $"{Results.Count} match(es)";

    public event PropertyChangedEventHandler? PropertyChanged;

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        var query = QueryTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            StatusText = "Enter a search term before starting.";
            RestoreQueryFocus();
            return;
        }

        var folder = FolderTextBox.Text.Trim();
        if (!Directory.Exists(folder))
        {
            StatusText = "Choose a valid folder to search.";
            RestoreQueryFocus();
            return;
        }

        if (SearchNamesCheckBox.IsChecked != true && SearchContentsCheckBox.IsChecked != true)
        {
            StatusText = "Enable file name/path search, content search, or both.";
            RestoreQueryFocus();
            return;
        }

        try
        {
            _ = UseRegexCheckBox.IsChecked == true
                ? new Regex(query)
                : null;
        }
        catch (Exception ex)
        {
            Results.Clear();
            OnPropertyChanged(nameof(ResultsSummary));
            _selectedResult = null;
            UpdatePreview();
            StatusText = $"Invalid regular expression: {ex.Message}";
            FooterText = UseRegexCheckBox.IsChecked == true
                ? BuildRegexHelpText(query)
                : "Search could not be started.";
            RestoreQueryFocus();
            return;
        }

        SetSearchState(isSearching: true);
        Results.Clear();
        OnPropertyChanged(nameof(ResultsSummary));
        _selectedResult = null;
        UpdatePreview();
        StatusText = "Searching...";
        FooterText = $"Scanning in {folder}";

        var options = new SearchOptions
        {
            RootPath = folder,
            Query = query,
            SearchNames = SearchNamesCheckBox.IsChecked == true,
            SearchContents = SearchContentsCheckBox.IsChecked == true,
            CaseSensitive = CaseSensitiveCheckBox.IsChecked == true,
            UseRegex = UseRegexCheckBox.IsChecked == true,
            SearchBinaryFiles = SearchBinaryCheckBox.IsChecked == true,
            FuzzyNameMatch = FuzzyNamesCheckBox.IsChecked == true,
        };

        _searchCancellation = new CancellationTokenSource();

        var progress = new Progress<SearchProgressInfo>(info =>
        {
            FooterText = $"Scanning {info.ScannedFiles} file(s), found {info.MatchedResults} match(es). Current: {info.CurrentPath}";
        });

        var results = new Progress<SearchResult>(result =>
        {
            Results.Add(result);
            OnPropertyChanged(nameof(ResultsSummary));
        });

        try
        {
            var summary = await _searchService.SearchAsync(options, progress, results, _searchCancellation.Token);
            StatusText = summary.Cancelled
                ? $"Search cancelled after {summary.ScannedFiles} file(s)."
                : $"Search complete: {summary.MatchedResults} match(es) in {summary.ElapsedMilliseconds} ms.";
            FooterText = summary.Cancelled
                ? $"Cancelled after {summary.ScannedFiles} file(s)."
                : $"Completed: scanned {summary.ScannedFiles} file(s), found {summary.MatchedResults} match(es) in {summary.ElapsedMilliseconds} ms.";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Search cancelled.";
            FooterText = "Search cancelled.";
        }
        catch (Exception ex)
        {
            StatusText = $"Search failed: {ex.Message}";
            FooterText = "Search failed.";
        }
        finally
        {
            _searchCancellation?.Dispose();
            _searchCancellation = null;
            SetSearchState(isSearching: false);
            RestoreQueryFocus();
        }
    }

    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        _searchCancellation?.Cancel();
        StatusText = "Stopping search...";
    }

    private void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Choose the folder to search recursively.",
            UseDescriptionForTitle = true,
            InitialDirectory = Directory.Exists(FolderTextBox.Text) ? FolderTextBox.Text : Environment.CurrentDirectory,
            ShowNewFolderButton = false,
        };

        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            FolderTextBox.Text = dialog.SelectedPath;
        }
    }

    private void ResultsListView_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _selectedResult = ResultsListView.SelectedItem as SearchResult;
        UpdatePreview();
    }

    private void ResultsListView_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_selectedResult is not null)
        {
            OpenFile(_selectedResult.FilePath);
        }
    }

    private void ResultsListView_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            return;
        }

        e.Handled = ScrollResultsHorizontally(-(e.Delta / 3.0));
    }

    private void OpenFileButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedResult is not null)
        {
            OpenFile(_selectedResult.FilePath);
        }
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedResult is not null)
        {
            OpenContainingFolder(_selectedResult.FilePath);
        }
    }

    private void OpenFile(string filePath)
    {
        try
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            StatusText = $"Opened {filePath}";
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to open file: {ex.Message}";
        }
    }

    private void OpenContainingFolder(string filePath)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{filePath}\"") { UseShellExecute = true });
            StatusText = $"Opened folder for {filePath}";
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to open folder: {ex.Message}";
        }
    }

    private void UpdatePreview()
    {
        if (_selectedResult is null)
        {
            SelectedKindTextBlock.Text = "Select a result";
            SelectedPathTextBlock.Text = "Pick a result to see its details here.";
            SelectedPreviewTextBlock.Text = "No preview available.";
            OpenFileButton.IsEnabled = false;
            OpenFolderButton.IsEnabled = false;
            return;
        }

        SelectedKindTextBlock.Text = _selectedResult.Score is int score
            ? $"{_selectedResult.Kind} match (score {score})"
            : $"{_selectedResult.Kind} match";
        SelectedPathTextBlock.Text = _selectedResult.FilePath;
        SelectedPreviewTextBlock.Text = _selectedResult.Preview;
        OpenFileButton.IsEnabled = true;
        OpenFolderButton.IsEnabled = true;
    }

    private void SetSearchState(bool isSearching)
    {
        SearchButton.IsEnabled = !isSearching;
        StopButton.IsEnabled = isSearching;
        BrowseFolderButtonState(isSearching);
    }

    private void BrowseFolderButtonState(bool isSearching)
    {
        QueryTextBox.IsEnabled = !isSearching;
        FolderTextBox.IsEnabled = !isSearching;
        BrowseFolderButton.IsEnabled = !isSearching;
        SearchNamesCheckBox.IsEnabled = !isSearching;
        SearchContentsCheckBox.IsEnabled = !isSearching;
        CaseSensitiveCheckBox.IsEnabled = !isSearching;
        UseRegexCheckBox.IsEnabled = !isSearching;
        SearchBinaryCheckBox.IsEnabled = !isSearching;
        FuzzyNamesCheckBox.IsEnabled = !isSearching;
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_hwndSource is not null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }

        base.OnClosed(e);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                return match;
            }

            var nestedMatch = FindDescendant<T>(child);
            if (nestedMatch is not null)
            {
                return nestedMatch;
            }
        }

        return null;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        ThemeService.ApplyWindowTheme(this);

        _hwndSource = PresentationSource.FromVisual(this) as HwndSource;
        _hwndSource?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmMouseHWheel && IsPointerOverElement(ResultsListView))
        {
            var delta = unchecked((short)(((long)wParam >> 16) & 0xFFFF));
            handled = ScrollResultsHorizontally(delta / 3.0);
        }

        return IntPtr.Zero;
    }

    private bool ScrollResultsHorizontally(double delta)
    {
        if (FindDescendant<ScrollViewer>(ResultsListView) is not { } scrollViewer || scrollViewer.ScrollableWidth <= 0)
        {
            return false;
        }

        var nextOffset = scrollViewer.HorizontalOffset + delta;
        nextOffset = Math.Max(0, Math.Min(scrollViewer.ScrollableWidth, nextOffset));
        scrollViewer.ScrollToHorizontalOffset(nextOffset);
        return true;
    }

    private void RestoreQueryFocus()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!QueryTextBox.IsEnabled)
            {
                return;
            }

            QueryTextBox.Focus();
            Keyboard.Focus(QueryTextBox);
            QueryTextBox.CaretIndex = QueryTextBox.Text.Length;
            QueryTextBox.Select(QueryTextBox.CaretIndex, 0);
        }, DispatcherPriority.Input);
    }

    private static bool IsPointerOverElement(FrameworkElement element)
    {
        if (!element.IsVisible || element.ActualWidth <= 0 || element.ActualHeight <= 0)
        {
            return false;
        }

        var cursorPosition = Forms.Control.MousePosition;
        var point = element.PointFromScreen(new System.Windows.Point(cursorPosition.X, cursorPosition.Y));
        return point.X >= 0 && point.Y >= 0 && point.X <= element.ActualWidth && point.Y <= element.ActualHeight;
    }

    private static string BuildRegexHelpText(string query)
    {
        var inner = query.Trim('*');
        if (string.IsNullOrWhiteSpace(inner))
        {
            inner = query;
        }

        var escaped = Regex.Escape(inner);
        return $"Try a regex like .*{escaped}.* or turn off Use regex to search for plain text.";
    }
}