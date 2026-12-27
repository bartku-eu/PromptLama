using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace PromptLama;

/// <summary>Model z konkretnego profilu serwera.</summary>
public sealed record ModelChoice(string ProfileId, string Model, string ProfileName, bool IsCloud)
{
    public string Key => $"{ProfileId}|{Model}";
    public override string ToString() => $"{Model} — {ProfileName}";
}

/// <summary>
/// Wybór modelu z polem wyszukiwania na górze listy, etykietą profilu i ulubionymi na początku.
/// Wspólny dla nagłówka czatu i Ustawień.
/// </summary>
public sealed class ModelPickerControl : UserControl
{
    private static readonly Geometry CloudGeometry = StreamGeometry.Parse(
        "M 6,18 C 3.6,18 1.5,16 1.5,13.5 C 1.5,11.2 3.2,9.3 5.5,9 C 6.2,5.9 9,3.5 12.4,3.5 C 16.2,3.5 19.4,6.3 19.8,10 C 21.6,10.7 23,12.4 23,14.5 C 23,16.4 21.5,18 19.6,18 Z");

    private readonly Button _trigger;
    private readonly TextBlock _selectedText;
    private readonly TextBlock _selectedStar;
    private readonly Avalonia.Controls.Shapes.Path _selectedCloud;
    private readonly Image _brandImage;
    private readonly Avalonia.Controls.Shapes.Path _chevronPath;
    private readonly Popup _popup;
    private readonly Border _popupBorder;
    private readonly TextBox _searchBox;
    private readonly StackPanel _rowsPanel;
    private readonly ScrollViewer _scrollViewer;
    private List<ModelChoice> _models = [];
    private HashSet<string> _favoriteKeys = new(StringComparer.OrdinalIgnoreCase);
    private string? _selectedKey;
    private string? _selectedUnavailableLabel;
    private string _emptyText = "Brak modeli";
    private bool _showBrandIcon = true;

    public string AutoOptionText { get; set; } = string.Empty;
    public double PopupMinWidth { get; set; }
    public PlacementMode PopupPlacement { get; set; } = PlacementMode.BottomEdgeAlignedLeft;

    public string? SelectedKey => _selectedKey;
    public ModelChoice? SelectedChoice => _models.FirstOrDefault(choice => string.Equals(choice.Key, _selectedKey, StringComparison.OrdinalIgnoreCase));
    public IReadOnlyList<ModelChoice> Models => _models;
    public IReadOnlyList<string> FavoriteKeys => _favoriteKeys.ToList();

    public event EventHandler? SelectedChanged;
    public event EventHandler? FavoritesChanged;

    public Bitmap? BrandIcon
    {
        get => _brandImage.Source as Bitmap;
        set { _brandImage.Source = value; UpdateBrandVisibility(); }
    }

    public bool ShowBrandIcon
    {
        get => _showBrandIcon;
        set { _showBrandIcon = value; UpdateBrandVisibility(); }
    }

    public ModelPickerControl()
    {
        _brandImage = new Image
        {
            Width = 18, Height = 18, Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0),
            IsVisible = false, IsHitTestVisible = false
        };

        _selectedText = new TextBlock
        {
            FontSize = 14, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1
        };

        _selectedCloud = new Avalonia.Controls.Shapes.Path
        {
            Data = CloudGeometry, Fill = ThemeManager.BrushFor("#3E7CB1"),
            Width = 15, Height = 15, Stretch = Stretch.Uniform,
            Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false, IsHitTestVisible = false
        };

        _selectedStar = new TextBlock
        {
            Text = "★", FontSize = 13, Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center, IsVisible = false
        };

        _chevronPath = new Avalonia.Controls.Shapes.Path
        {
            Data = StreamGeometry.Parse("M 1,1 L 5,5 L 9,1"),
            StrokeThickness = 1.7, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Width = 10, Height = 6, Stretch = Stretch.Uniform, IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        var chevronHost = new Viewbox { Width = 10, Height = 6, Child = _chevronPath, IsHitTestVisible = false, Margin = new Thickness(8, 0, 0, 0) };

        var triggerContent = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto,Auto"), VerticalAlignment = VerticalAlignment.Center };
        triggerContent.Children.Add(_brandImage);
        Grid.SetColumn(_selectedText, 1);
        triggerContent.Children.Add(_selectedText);
        Grid.SetColumn(_selectedCloud, 2);
        triggerContent.Children.Add(_selectedCloud);
        Grid.SetColumn(_selectedStar, 3);
        triggerContent.Children.Add(_selectedStar);
        Grid.SetColumn(chevronHost, 4);
        triggerContent.Children.Add(chevronHost);

        _trigger = new Button
        {
            Content = triggerContent,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Focusable = true
        };
        _trigger.Classes.Add("modelPicker");
        AutomationProperties.SetName(_trigger, "Wybór modelu");
        _trigger.Click += (_, _) => TogglePopup();

        _searchBox = new TextBox
        {
            PlaceholderText = "Szukaj modelu lub profilu…",
            Height = 34,
            Margin = new Thickness(0, 0, 0, 6),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _searchBox.Classes.Add("modelSearch");
        _searchBox.TextChanged += (_, _) => RebuildRows();
        _searchBox.KeyDown += SearchBox_KeyDown;

        _rowsPanel = new StackPanel { Spacing = 1 };
        _scrollViewer = new ScrollViewer
        {
            Content = _rowsPanel,
            MaxHeight = 320,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        var popupContent = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto") };
        popupContent.Children.Add(_searchBox);
        Grid.SetRow(_scrollViewer, 1);
        popupContent.Children.Add(_scrollViewer);

        _popupBorder = new Border { Child = popupContent };
        _popupBorder.Classes.Add("modelPopup");

        _popup = new Popup
        {
            PlacementTarget = this,
            IsLightDismissEnabled = true,
            Child = _popupBorder
        };
        _popup.Closed += (_, _) =>
        {
            if (!string.IsNullOrEmpty(_searchBox.Text)) _searchBox.Text = string.Empty;
        };

        var root = new Grid();
        root.Children.Add(_trigger);
        root.Children.Add(_popup);
        Content = root;
        RefreshTheme();
        UpdateTrigger();
    }

    public void SetModels(IEnumerable<ModelChoice> models, IEnumerable<string>? favoriteKeys = null)
    {
        _models = models
            .Where(choice => !string.IsNullOrWhiteSpace(choice.Model))
            .GroupBy(choice => choice.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
        if (favoriteKeys is not null)
            _favoriteKeys = new HashSet<string>(favoriteKeys.Where(key => !string.IsNullOrWhiteSpace(key)), StringComparer.OrdinalIgnoreCase);
        if (_selectedKey is not null && SelectedChoice is not null)
            _selectedUnavailableLabel = null;
        UpdateTrigger();
    }

    public void SetFavorites(IEnumerable<string> favoriteKeys)
    {
        _favoriteKeys = new HashSet<string>(favoriteKeys.Where(key => !string.IsNullOrWhiteSpace(key)), StringComparer.OrdinalIgnoreCase);
        UpdateTrigger();
        if (_popup.IsOpen) RebuildRows();
    }

    public void SetEmptyText(string? text)
    {
        _emptyText = string.IsNullOrWhiteSpace(text) ? "Brak modeli" : text;
        UpdateTrigger();
    }

    /// <summary>Ustawia wybór bez wywoływania zdarzenia (np. podczas wczytywania listy).</summary>
    public void SetSelectedKeySilently(string? key, string? unavailableLabel = null)
    {
        _selectedKey = string.IsNullOrWhiteSpace(key) ? null : key;
        _selectedUnavailableLabel = string.IsNullOrWhiteSpace(unavailableLabel) ? null : unavailableLabel;
        UpdateTrigger();
    }

    public void Select(ModelChoice? choice, bool raiseEvent = true)
    {
        SelectKey(choice?.Key, raiseEvent);
    }

    public void SelectKey(string? key, bool raiseEvent = true)
    {
        var normalized = string.IsNullOrWhiteSpace(key) ? null : key;
        if (string.Equals(_selectedKey, normalized, StringComparison.OrdinalIgnoreCase))
        {
            UpdateTrigger();
            return;
        }
        _selectedKey = normalized;
        _selectedUnavailableLabel = null;
        UpdateTrigger();
        if (raiseEvent) SelectedChanged?.Invoke(this, EventArgs.Empty);
    }

    public void FocusTrigger() => _trigger.Focus();

    public void RefreshTheme()
    {
        _chevronPath.Stroke = ThemeManager.BrushFor("#1B1B16");
        _selectedStar.Foreground = ThemeManager.BrushFor("#C08A2E");
        _selectedCloud.Fill = ThemeManager.BrushFor("#3E7CB1");
        UpdateTrigger();
        if (_popup.IsOpen) RebuildRows();
    }

    internal static List<ModelChoice> FilterAndOrderModels(IEnumerable<ModelChoice> models, IReadOnlySet<string> favorites, string? query)
    {
        var text = (query ?? string.Empty).Trim();
        return models
            .Where(choice => text.Length == 0 || Matches(choice, text))
            .OrderBy(choice => favorites.Contains(choice.Key) ? 0 : 1)
            .ToList();
    }

    private static bool Matches(ModelChoice choice, string query)
        => choice.Model.Contains(query, StringComparison.OrdinalIgnoreCase)
           || choice.ProfileName.Contains(query, StringComparison.OrdinalIgnoreCase)
           || (choice.IsCloud && ("chmura cloud".Contains(query, StringComparison.OrdinalIgnoreCase) || query.Contains("chmura", StringComparison.OrdinalIgnoreCase)));

    private void UpdateBrandVisibility()
        => _brandImage.IsVisible = _showBrandIcon && _brandImage.Source is not null;

    private void UpdateTrigger()
    {
        var choice = SelectedChoice;
        var hasSelection = _selectedKey is not null;
        if (choice is not null) _selectedText.Text = choice.Model;
        else if (hasSelection) _selectedText.Text = _selectedUnavailableLabel ?? "Model niedostępny";
        else _selectedText.Text = string.IsNullOrEmpty(AutoOptionText) ? _emptyText : AutoOptionText;

        _selectedCloud.IsVisible = choice?.IsCloud == true;
        _selectedStar.IsVisible = hasSelection && choice is not null && _favoriteKeys.Contains(choice.Key);
        _selectedText.Foreground = ThemeManager.BrushFor(
            !hasSelection && string.IsNullOrEmpty(AutoOptionText) ? "#7A7A6E" : hasSelection && choice is null ? "#B04637" : "#1B1B16");
        _selectedText.FontWeight = hasSelection ? FontWeight.SemiBold : FontWeight.Normal;
        ToolTip.SetTip(_trigger, choice is not null
            ? $"{choice.Model}\nProfil: {choice.ProfileName}{(choice.IsCloud ? " (chmura)" : string.Empty)}\nKliknij, aby zmienić model"
            : _selectedKey is not null ? _selectedText.Text : "Wybierz model");
    }

    private void TogglePopup()
    {
        if (_popup.IsOpen)
        {
            _popup.IsOpen = false;
            return;
        }

        _popup.Placement = PopupPlacement;
        var popupWidth = Math.Max(Bounds.Width, PopupMinWidth);
        if (popupWidth > 0) _popupBorder.Width = popupWidth;
        if (!string.IsNullOrEmpty(_searchBox.Text)) _searchBox.Text = string.Empty;
        RefreshTheme();
        RebuildRows();
        _popup.IsOpen = true;
        Dispatcher.UIThread.Post(() =>
        {
            _searchBox.Focus();
            _searchBox.SelectAll();
        }, DispatcherPriority.Input);
    }

    private void RebuildRows()
    {
        _rowsPanel.Children.Clear();
        var query = (_searchBox.Text ?? string.Empty).Trim();
        var hasQuery = query.Length > 0;

        if (!string.IsNullOrEmpty(AutoOptionText) && !hasQuery)
            _rowsPanel.Children.Add(CreateRow(null, isSelected: _selectedKey is null, isAuto: true));

        var filtered = FilterAndOrderModels(_models, _favoriteKeys, query);
        foreach (var choice in filtered)
            _rowsPanel.Children.Add(CreateRow(choice, isSelected: string.Equals(_selectedKey, choice.Key, StringComparison.OrdinalIgnoreCase), isAuto: false));

        if (filtered.Count == 0 && (_selectedKey is not null || string.IsNullOrEmpty(AutoOptionText) || hasQuery))
        {
            _rowsPanel.Children.Add(new TextBlock
            {
                Text = hasQuery ? "Brak modeli pasujących do wyszukiwania." : _emptyText,
                FontSize = 13,
                Foreground = ThemeManager.BrushFor("#7A7A6E"),
                Margin = new Thickness(8, 8, 8, 8),
                TextWrapping = TextWrapping.Wrap
            });
        }
    }

    private Button CreateRow(ModelChoice? choice, bool isSelected, bool isAuto)
    {
        var isFavorite = choice is not null && _favoriteKeys.Contains(choice.Key);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), VerticalAlignment = VerticalAlignment.Center };
        var star = new TextBlock
        {
            Text = isFavorite ? "★" : string.Empty,
            Width = 18,
            FontSize = 14,
            Foreground = ThemeManager.BrushFor("#C08A2E"),
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(star);

        var name = new TextBlock
        {
            Text = choice?.Model ?? AutoOptionText,
            FontSize = 13,
            FontWeight = isSelected || isAuto ? FontWeight.SemiBold : FontWeight.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1
        };
        Grid.SetColumn(name, 1);
        grid.Children.Add(name);

        var profileHost = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0), IsVisible = choice is not null
        };
        if (choice is { IsCloud: true })
        {
            profileHost.Children.Add(new Avalonia.Controls.Shapes.Path
            {
                Data = CloudGeometry, Fill = ThemeManager.BrushFor("#3E7CB1"),
                Width = 13, Height = 13, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center
            });
        }
        profileHost.Children.Add(new TextBlock
        {
            Text = choice?.ProfileName ?? string.Empty,
            FontSize = 11,
            Foreground = ThemeManager.BrushFor("#7A7A6E"),
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 150,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1
        });
        Grid.SetColumn(profileHost, 2);
        grid.Children.Add(profileHost);

        var check = new TextBlock
        {
            Text = isSelected ? "✓" : string.Empty,
            FontSize = 13,
            Width = 18,
            TextAlignment = TextAlignment.Center,
            Foreground = ThemeManager.BrushFor("#5E8C2C"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        Grid.SetColumn(check, 3);
        grid.Children.Add(check);

        var row = new Button
        {
            Content = grid,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Focusable = true
        };
        row.Classes.Add("modelRow");
        if (isSelected) row.Classes.Add("selected");
        if (choice is not null)
        {
            var favoriteHint = isFavorite ? "Kliknij prawym przyciskiem, aby usunąć z ulubionych" : "Kliknij prawym przyciskiem, aby dodać do ulubionych";
            ToolTip.SetTip(row, $"{choice.Model}\nProfil: {choice.ProfileName}{(choice.IsCloud ? " (chmura)" : string.Empty)}\n{favoriteHint}");
            var menu = new ContextMenu();
            var favItem = new MenuItem { Header = isFavorite ? "Usuń z ulubionych" : "Dodaj do ulubionych" };
            var captured = choice;
            favItem.Click += (_, _) => ToggleFavorite(captured.Key);
            menu.Items.Add(favItem);
            row.ContextMenu = menu;
        }
        row.Click += (_, _) =>
        {
            SelectKey(choice?.Key, raiseEvent: true);
            _popup.IsOpen = false;
            _trigger.Focus();
        };
        return row;
    }

    private void ToggleFavorite(string key)
    {
        if (!_favoriteKeys.Add(key)) _favoriteKeys.Remove(key);
        UpdateTrigger();
        RebuildRows();
        FavoritesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _popup.IsOpen = false;
            _trigger.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            var query = (_searchBox.Text ?? string.Empty).Trim();
            var first = FilterAndOrderModels(_models, _favoriteKeys, query).FirstOrDefault();
            if (first is not null)
            {
                SelectKey(first.Key, raiseEvent: true);
                _popup.IsOpen = false;
                _trigger.Focus();
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Down)
        {
            if (_rowsPanel.Children.OfType<Button>().FirstOrDefault() is { } firstRow)
            {
                firstRow.Focus();
                e.Handled = true;
            }
        }
    }
}
