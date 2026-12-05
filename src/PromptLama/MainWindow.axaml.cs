using System.Globalization;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;

namespace PromptLama;

public partial class MainWindow : Window
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif"
    };

    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".md", ".csv", ".json", ".xml", ".yaml", ".yml", ".log", ".cs", ".py", ".js", ".ts", ".html", ".css", ".sql"
    };

    private static readonly (string Key, string GeometryKey, string Title, string Description)[] CapabilityDefinitions =
    [
        ("vision", "IconEye", "VISION", "Model przyjmuje obrazy i może je analizować."),
        ("thinking", "IconBulb", "THINKING", "Model obsługuje osobny tryb rozumowania."),
        ("tools", "IconWrench", "TOOLS", "Model potrafi wywoływać narzędzia, np. wyszukiwanie w sieci.")
    ];

    private const long MaxAttachmentSizeBytes = 20 * 1024 * 1024;
    private const int MaxAttachmentCount = 8;

    private static readonly Lazy<Bitmap> ModernLogo = new(
        () => new Bitmap(AssetLoader.Open(new Uri("avares://PromptLama/PromptLama.png"))));
    private static readonly Lazy<Bitmap> RetroLogo = new(
        () => new Bitmap(AssetLoader.Open(new Uri("avares://PromptLama/PromptLama_Retro.png"))));

    private static readonly HttpClient SharedHttpClient = new()
    {
        Timeout = TimeSpan.FromMinutes(10)
    };

    private readonly OllamaClient _ollama = new(SharedHttpClient);
    private readonly List<ChatMessage> _conversation = [];
    private readonly List<ChatSession> _chats = [];
    private readonly List<SelectedAttachment> _attachments = [];
    private readonly Dictionary<string, HashSet<string>> _capabilitiesByModel = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _loadedModelDetails = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _unsupportedThinkingModels = new(StringComparer.OrdinalIgnoreCase);
    private string? _loadedEndpoint;
    private readonly Dictionary<Guid, CancellationTokenSource> _generationCancellations = [];
    private readonly SemaphoreSlim _historySaveLock = new(1, 1);
    private readonly Dictionary<Guid, ChatStreamUpdate> _streamingResponses = [];
    private AppSettings _settings = new();
    private ConnectionState _connectionState = ConnectionState.Unknown;
    private bool _isLoadingModels;
    private bool _isBusy => _generationCancellations.ContainsKey(_activeChat.Id);
    private bool _isPrivateMode;
    private bool _updatingPrivateToggle;
    private bool _isTranscriptSelectionMode;
    private bool _changingChatSelection;
    private ChatSession _activeChat = new();
    private string HistoryFilePath => PlatformServices.HistoryFilePath;

    public MainWindow()
    {
        InitializeComponent();

        // Ustawienia odczytujemy PRZED jakąkolwiek inicjalizacją połączenia,
        // aby zapisany host/port nie został nadpisany wartościami domyślnymi.
        _settings = SettingsStore.Load();
        ThemeManager.Apply(_settings.Theme);
        ApplySettingsToControls();
        ApplySavedWindowSize();
        ApplyThemeToWindow();

        SetDisplayedBuildVersion();
        ThemePicker.SelectionChanged += ThemePicker_SelectionChanged;
        ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;
        DefaultModeToggle.IsCheckedChanged += DefaultModeToggle_Changed;
        PrivateModeToggle.IsCheckedChanged += PrivateMode_Changed;
        HostInput.TextChanged += EndpointInput_Changed;
        PortInput.TextChanged += EndpointInput_Changed;
        HistoryPathLabel.Text = HistoryFilePath;
        Opened += MainWindow_Loaded;
        MessageInput.AddHandler(KeyDownEvent, MessageInput_PreviewKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, Window_PreviewKeyDown, RoutingStrategies.Tunnel);
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, Window_PreviewDragOver);
        AddHandler(DragDrop.DropEvent, Window_PreviewDrop);
        UpdateConnectionMode();
    }

    protected override void OnClosed(EventArgs e)
    {
        foreach (var generation in _generationCancellations.Values.ToArray()) generation.Cancel();
        PersistSettings(silent: true);
        base.OnClosed(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && MaximizeWindowIcon is not null)
        {
            var maximized = WindowState == WindowState.Maximized;
            MaximizeWindowIcon.Data = Geometry.Parse(maximized
                ? "M 1,4 L 8,4 L 8,11 L 1,11 Z M 4,4 L 4,1 L 11,1 L 11,8 L 8,8"
                : "M 1,1 L 11,1 L 11,11 L 1,11 Z");
            ToolTip.SetTip(MaximizeWindowButton, maximized ? "Przywróć rozmiar" : "Maksymalizuj");
        }
    }

    private void MinimizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeWindow_Click(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow_Click(object? sender, RoutedEventArgs e) => Close();

    private async void MainWindow_Loaded(object? sender, EventArgs e)
    {
        await LoadChatsAsync();
        await RefreshModelsAsync();
    }

    private async void RefreshModels_Click(object? sender, RoutedEventArgs e) => await RefreshModelsAsync();

    private void Settings_Click(object? sender, RoutedEventArgs e)
    {
        ChatView.IsVisible = false;
        SettingsView.IsVisible = true;
        HideSettingsStatus();
    }

    private void SetDisplayedBuildVersion()
    {
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "wersja nieznana";
        var parts = version.Split('+', 2);
        AppVersionText.Text = parts.Length == 2
            ? $"PromptLama {parts[0]} · kompilacja {parts[1]}"
            : $"PromptLama {version}";
    }

    private async void BackToChat_Click(object? sender, RoutedEventArgs e)
    {
        SettingsView.IsVisible = false;
        ChatView.IsVisible = true;

        // Dymki odświeżamy po powrocie, bo zapis ustawień mógł zmienić nick przy ukrytym czacie.
        if (_conversation.Count > 0)
        {
            RenderChatMessages(_activeChat);
        }

        try
        {
            var endpoint = GetBaseAddress().AbsoluteUri;
            if (!string.Equals(endpoint, _loadedEndpoint, StringComparison.OrdinalIgnoreCase))
            {
                await RefreshModelsAsync();
            }
        }
        catch (Exception exception)
        {
            ShowConnectionError(exception);
        }
    }

    // ----- Ustawienia -----

    private void ApplySettingsToControls()
    {
        var selectedTheme = ThemeManager.Normalize(_settings.Theme);
        ThemePicker.SelectedItem = ThemePicker.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Content?.ToString(), selectedTheme, StringComparison.Ordinal));
        DefaultModeToggle.IsChecked = _settings.UseDefaultServer;
        SchemePicker.SelectedIndex = string.Equals(_settings.NormalizedScheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        HostInput.Text = _settings.NormalizedHost;
        PortInput.Text = _settings.NormalizedPort.ToString(CultureInfo.InvariantCulture);
        NicknameInput.Text = _settings.NormalizedNickname;
    }

    private void ThemePicker_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ThemePicker.SelectedItem is not ComboBoxItem item) return;
        var selectedTheme = ThemeManager.Normalize(item.Content?.ToString());
        _settings.Theme = selectedTheme;
        ThemeManager.Apply(selectedTheme);

        try
        {
            SettingsStore.Save(_settings.Clone());
            HideSettingsStatus();
        }
        catch (Exception exception)
        {
            ShowSettingsStatus($"Nie udało się zapisać motywu: {exception.Message}", true);
        }
    }

    private void ThemeManager_ThemeChanged(object? sender, EventArgs e)
    {
        ApplyThemeToWindow();
        if (ModelPicker.SelectedItem is string model && _capabilitiesByModel.TryGetValue(model, out var capabilities))
            RenderCapabilityIndicators(capabilities);
        if (_conversation.Count > 0)
            RenderChatMessages(_activeChat);
    }

    private void ApplyThemeToWindow()
    {
        Classes.Set("modern", ThemeManager.IsModern);
        Classes.Set("retro", !ThemeManager.IsModern);
        SetThemeIcon(CopyConversationIcon, "IconCopy");
        SetThemeIcon(TranscriptIcon, "IconTranscript");

        // Ikona okna i grafiki wewnątrz aplikacji podążają za rodziną motywu.
        Icon = ThemeManager.WindowIcon;
        var logo = ThemeManager.IsModern ? ModernLogo.Value : RetroLogo.Value;
        WelcomeLogo.Source = logo;
        BrandIcon.Source = logo;
        ModelPickerIcon.Source = logo;
    }

    private void SetThemeIcon(Avalonia.Controls.Shapes.Path icon, string geometryKey)
    {
        var modernGeometry = ThemeManager.IsModern ? TryGetGeometry(geometryKey + "Modern") : null;
        var useModernGeometry = modernGeometry is not null;
        icon.Data = modernGeometry ?? TryGetGeometry(geometryKey);
        var brush = ThemeManager.BrushFor("#5E8C2C");
        icon.Fill = useModernGeometry ? Brushes.Transparent : brush;
        icon.Stroke = useModernGeometry ? brush : null;
        icon.StrokeThickness = useModernGeometry ? 1.6 : 0;
        icon.StrokeLineCap = PenLineCap.Round;
        icon.StrokeJoin = PenLineJoin.Round;
    }

    private void ApplySavedWindowSize()
    {
        if (_settings.WindowWidth is { } width && width >= MinWidth && width <= 10000) Width = width;
        if (_settings.WindowHeight is { } height && height >= MinHeight && height <= 10000) Height = height;
    }

    /// <summary>Odczytuje wartości z kontrolek, zachowując ostatni poprawny port.</summary>
    private AppSettings ReadSettingsFromControls()
    {
        var settings = _settings.Clone();
        settings.UseDefaultServer = DefaultModeToggle.IsChecked == true;
        settings.Scheme = SchemePicker.SelectedIndex == 1 ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;

        var host = (HostInput.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(host)) settings.Host = host;

        if (int.TryParse((PortInput.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) &&
            port is >= 1 and <= 65535)
        {
            settings.Port = port;
        }

        settings.Nickname = (NicknameInput.Text ?? string.Empty).Trim();
        settings.Theme = ThemeManager.Normalize((ThemePicker.SelectedItem as ComboBoxItem)?.Content?.ToString());
        return settings;
    }

    private void PersistSettings(bool silent)
    {
        try
        {
            var settings = ReadSettingsFromControls();
            settings.WindowWidth = Bounds.Width;
            settings.WindowHeight = Bounds.Height;
            _settings = settings.Clone();
            SettingsStore.Save(settings);
        }
        catch (Exception) when (silent)
        {
            // Zapis konfiguracji nie może blokować zamknięcia aplikacji.
        }
    }

    private bool TryValidateEndpoint(out string error)
    {
        error = string.Empty;
        if (DefaultModeToggle.IsChecked == true) return true;

        var host = (HostInput.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            error = "Wpisz adres IP lub nazwę hosta Ollama.";
            return false;
        }

        if (!int.TryParse((PortInput.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) ||
            port is < 1 or > 65535)
        {
            error = "Port musi być liczbą od 1 do 65535.";
            return false;
        }

        if (host.Contains("://", StringComparison.Ordinal) &&
            (!Uri.TryCreate(host, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
        {
            error = "Adres musi być poprawnym URL-em HTTP lub HTTPS.";
            return false;
        }

        return true;
    }

    private void ShowSettingsStatus(string message, bool isError)
    {
        SettingsStatusText.Text = message;
        SettingsStatusText.Foreground = ThemeManager.BrushFor(isError ? "#A8402F" : "#5E8C2C");
        SettingsStatusText.IsVisible = true;
    }

    private void HideSettingsStatus() => SettingsStatusText.IsVisible = false;

    private async void TestConnection_Click(object? sender, RoutedEventArgs e)
    {
        if (!TryValidateEndpoint(out var error))
        {
            ShowSettingsStatus(error, true);
            return;
        }

        TestConnectionButton.IsEnabled = false;
        ShowSettingsStatus("Testowanie połączenia…", false);
        try
        {
            var models = await _ollama.GetModelsAsync(GetBaseAddress());
            ShowSettingsStatus(models.Count == 0
                ? "Serwer odpowiada, ale nie ma pobranych modeli."
                : $"Połączenie działa. Wykryte modele: {models.Count}.", false);
        }
        catch (Exception exception)
        {
            ShowSettingsStatus($"Błąd połączenia: {exception.Message}", true);
        }
        finally
        {
            TestConnectionButton.IsEnabled = true;
        }
    }

    private async void SaveSettings_Click(object? sender, RoutedEventArgs e)
    {
        if (!TryValidateEndpoint(out var error))
        {
            ShowSettingsStatus(error, true);
            return;
        }

        try
        {
            PersistSettings(silent: false);
            ShowSettingsStatus("Ustawienia zostały zapisane.", false);
        }
        catch (Exception exception)
        {
            ShowSettingsStatus($"Nie udało się zapisać ustawień: {exception.Message}", true);
            return;
        }

        await RefreshModelsAsync();
    }

    private string UserDisplayName =>
        string.IsNullOrWhiteSpace(_settings.NormalizedNickname) ? "Ty" : _settings.NormalizedNickname;

    // ----- Rozmowy -----

    private void NewChat_Click(object? sender, RoutedEventArgs e) => StartNewChat();

    private void StartNewChat()
    {
        SetTranscriptSelectionMode(false);
        _conversation.Clear();
        TranscriptSelectionButton.IsEnabled = false;
        _activeChat = new ChatSession { Title = _isPrivateMode ? "Tryb prywatny" : "Nowa rozmowa" };
        UpdateBusyState();
        ChatTitle.Text = _activeChat.Title;
        _changingChatSelection = true;
        ChatHistoryList.SelectedItem = null;
        _changingChatSelection = false;
        MessageList.Children.Clear();
        MessageList.IsVisible = false;
        WelcomePanel.IsVisible = true;
        MessageInput.Clear();
        _attachments.Clear();
        AttachmentLabel.Text = string.Empty;
        AttachmentLabel.IsVisible = false;
        SettingsView.IsVisible = false;
        ChatView.IsVisible = true;
        SetComposerMode(false);
        WelcomeDescription.Text = _isPrivateMode
            ? "Tryb prywatny jest włączony. Ta rozmowa nie trafi do historii i zniknie po zamknięciu aplikacji."
            : "Wybierz model u góry i wpisz wiadomość, aby rozpocząć.";
        MessageInput.Focus();
    }

    /// <summary>Przenosi edytor między ekranem startowym (67% szerokości) a dołem rozmowy (pełna szerokość).</summary>
    private void SetComposerMode(bool conversation)
    {
        var target = conversation ? ChatComposerHost : WelcomeComposerHost;
        if (!ReferenceEquals(ComposerBlock.Parent, target))
        {
            if (ComposerBlock.Parent is Panel current) current.Children.Remove(ComposerBlock);
            target.Children.Add(ComposerBlock);
        }

        Grid.SetColumn(ComposerBlock, conversation ? 0 : 1);
        ChatComposerHost.IsVisible = conversation;
    }

    private void PrivateMode_Changed(object? sender, RoutedEventArgs e)
    {
        if (_updatingPrivateToggle) return;
        SetPrivateMode(PrivateModeToggle.IsChecked == true);
    }

    private void SetPrivateMode(bool enabled)
    {
        _isPrivateMode = enabled;
        _updatingPrivateToggle = true;
        PrivateModeToggle.IsChecked = enabled;
        _updatingPrivateToggle = false;
        ChatView.Classes.Set("private", enabled);
        StartNewChat();
    }

    private async void ClearAllChats_Click(object? sender, RoutedEventArgs e)
    {
        if (_chats.Count == 0)
        {
            await DialogService.ShowAsync(this, "Historia rozmów jest już pusta.", "Historia rozmów");
            return;
        }

        if (!await DialogService.ConfirmAsync(this, "Usunąć wszystkie zapisane rozmowy? Tej operacji nie można cofnąć.", "Wyczyść historię"))
        {
            return;
        }

        foreach (var chat in _chats)
            if (_generationCancellations.TryGetValue(chat.Id, out var generation)) generation.Cancel();
        _chats.Clear();
        if (!_isPrivateMode) StartNewChat();
        RefreshHistoryList();
        await SaveChatsAsync();
    }

    private void DefaultModeToggle_Changed(object? sender, RoutedEventArgs e)
    {
        UpdateConnectionMode();
    }

    private void UpdateConnectionMode()
    {
        var useDefaults = DefaultModeToggle.IsChecked == true;
        EndpointPanel.IsEnabled = !useDefaults;
        EndpointPanel.Opacity = useDefaults ? 0.55 : 1;
        ModeDescription.Text = useDefaults
            ? "Używaj standardowego adresu lokalnego Ollama."
            : "Wpisz adres hosta i port, pod którym działa serwer Ollama.";
        ModeBadge.Text = useDefaults ? "DOMYŚLNE" : "WŁASNE";
        EndpointNote.Text = useDefaults
            ? $"Adres domyślny: {AppSettings.DefaultScheme}://{AppSettings.DefaultHost}:{AppSettings.DefaultPort}"
            : $"Adres własny: {DescribeEndpoint()}";
        HideSettingsStatus();
    }

    private void EndpointInput_Changed(object? sender, TextChangedEventArgs e)
    {
        if (DefaultModeToggle is not null && DefaultModeToggle.IsChecked == false)
        {
            EndpointNote.Text = $"Adres własny: {DescribeEndpoint()}";
        }
    }

    private string DescribeEndpoint()
    {
        try
        {
            return GetBaseAddress().AbsoluteUri.TrimEnd('/');
        }
        catch
        {
            return "nieprawidłowy adres";
        }
    }

    private async Task RefreshModelsAsync()
    {
        if (_isLoadingModels)
        {
            return;
        }

        _isLoadingModels = true;
        ModelPicker.IsHitTestVisible = false;
        ModelPicker.Focusable = false;
        SetConnectionState(ConnectionState.Connecting);

        try
        {
            var endpoint = GetBaseAddress();
            var previousSelection = ModelPicker.SelectedItem as string;
            var models = await _ollama.GetModelsAsync(endpoint);

            if (!string.Equals(_loadedEndpoint, endpoint.AbsoluteUri, StringComparison.OrdinalIgnoreCase))
            {
                _capabilitiesByModel.Clear();
                _loadedModelDetails.Clear();
                _unsupportedThinkingModels.Clear();
            }

            _loadedEndpoint = endpoint.AbsoluteUri;
            ModelPicker.Items.Clear();

            if (models.Count == 0)
            {
                RenderCapabilityIndicators([]);
                ModelPicker.Items.Add(new ComboBoxItem { Content = "Brak pobranych modeli", IsEnabled = false });
                ModelPicker.SelectedIndex = 0;
                WelcomeDescription.Text = "Ollama działa, ale nie ma pobranych modeli. Pobierz model w Ollama i spróbuj ponownie.";
                SetConnectionState(ConnectionState.NoModels);
                return;
            }

            foreach (var model in models)
            {
                ModelPicker.Items.Add(model.Name);
                _capabilitiesByModel[model.Name] = new HashSet<string>(model.Capabilities, StringComparer.OrdinalIgnoreCase);
                // Tags replace the cached capabilities; refresh show at the same endpoint as well.
                _loadedModelDetails.Remove(model.Name);
                _unsupportedThinkingModels.Remove(model.Name);
            }

            var selectedIndex = previousSelection is null
                ? -1
                : models.ToList().FindIndex(model => string.Equals(model.Name, previousSelection, StringComparison.OrdinalIgnoreCase));
            ModelPicker.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
            WelcomeDescription.Text = "Wybierz model u góry i wpisz wiadomość, aby rozpocząć.";
            SetConnectionState(ConnectionState.Connected);
            await RefreshSelectedModelCapabilitiesAsync();
        }
        catch (Exception exception)
        {
            _loadedEndpoint = null;
            RenderCapabilityIndicators([]);
            ModelPicker.Items.Clear();
            ModelPicker.Items.Add(new ComboBoxItem { Content = "Ollama niedostępna", IsEnabled = false });
            ModelPicker.SelectedIndex = 0;
            WelcomeDescription.Text = $"Nie udało się połączyć z Ollama. Sprawdź, czy Ollama działa pod wybranym adresem. {exception.Message}";
            SetConnectionState(ConnectionState.Offline, exception.Message);
        }
        finally
        {
            _isLoadingModels = false;
            UpdateBusyState();
        }
    }

    private Uri GetBaseAddress()
    {
        if (DefaultModeToggle.IsChecked == true)
        {
            return new UriBuilder(AppSettings.DefaultScheme, AppSettings.DefaultHost, AppSettings.DefaultPort).Uri;
        }

        var host = (HostInput.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException("Wpisz adres IP lub nazwę hosta Ollama.");
        }

        if (!int.TryParse((PortInput.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) ||
            port is < 1 or > 65535)
        {
            throw new InvalidOperationException("Port musi być liczbą od 1 do 65535.");
        }

        if (host.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(host, UriKind.Absolute, out var supplied) ||
                (supplied.Scheme != Uri.UriSchemeHttp && supplied.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException("Wpisz poprawny adres serwera HTTP lub HTTPS.");
            }

            return new UriBuilder(supplied.Scheme, supplied.Host, port).Uri;
        }

        var scheme = SchemePicker.SelectedIndex == 1 ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
        try
        {
            return new UriBuilder(scheme, host, port).Uri;
        }
        catch (UriFormatException exception)
        {
            throw new InvalidOperationException("Wpisz poprawny adres IP lub nazwę hosta.", exception);
        }
    }

    private void SetConnectionState(ConnectionState state, string? detail = null)
    {
        _connectionState = state;

        var (color, label) = state switch
        {
            ConnectionState.Connecting => ("#C08A2E", "Łączenie"),
            ConnectionState.Connected => ("#7CB342", "Połączono"),
            ConnectionState.NoModels => ("#C08A2E", "Brak modeli"),
            ConnectionState.Offline => ("#A8402F", "Brak połączenia"),
            _ => ("#A8402F", "Błąd połączenia")
        };

        ConnectionIcon.Stroke = ThemeManager.BrushFor(color);
        ConnectionButton.Classes.Set("offline", state is ConnectionState.Offline or ConnectionState.Error);

        var tip = $"{label} · {DescribeEndpoint()}";
        if (!string.IsNullOrWhiteSpace(detail)) tip += $"\n{detail}";
        tip += "\nKliknij, aby ponowić połączenie.";
        ToolTip.SetTip(ConnectionButton, tip);
    }

    private void ShowConnectionError(Exception exception)
    {
        _loadedEndpoint = null;
        RenderCapabilityIndicators([]);
        ModelPicker.Items.Clear();
        ModelPicker.Items.Add(new ComboBoxItem { Content = "Ollama niedostępna", IsEnabled = false });
        ModelPicker.SelectedIndex = 0;
        WelcomeDescription.Text = $"Nie udało się połączyć z Ollama. {exception.Message}";
        SetConnectionState(ConnectionState.Offline, exception.Message);
    }

    private void Send_Click(object? sender, RoutedEventArgs e)
    {
        if (_generationCancellations.TryGetValue(_activeChat.Id, out var activeGeneration))
        {
            activeGeneration.Cancel();
            SendButton.IsEnabled = false;
            SetConnectionState(ConnectionState.Connecting, "Przerywanie generowania…");
            return;
        }

        _ = SendCurrentMessageAsync();
    }

    private async void AttachFile_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Wybierz pliki", AllowMultiple = true,
                FileTypeFilter = [new FilePickerFileType("Obsługiwane pliki")
                { Patterns = ImageExtensions.Concat(TextExtensions).Append(".pdf").Select(extension => "*" + extension).ToArray() }, FilePickerFileTypes.All]
            });
            AddAttachments(files.Select(file => file.TryGetLocalPath()).OfType<string>());
        }
        catch (Exception exception) { await DialogService.ShowAsync(this, exception.Message, "Załączniki"); }
    }

    private void Window_PreviewDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = !_isBusy && e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_PreviewDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is not null) AddAttachments(files.Select(file => file.TryGetLocalPath()).OfType<string>());
        e.Handled = true;
    }

    private async void AddAttachments(IEnumerable<string> filePaths)
    {
        if (_isBusy)
        {
            return;
        }

        var rejected = new List<string>();
        foreach (var path in filePaths)
        {
            if (_attachments.Any(existing => string.Equals(existing.Path, path, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)))
            {
                continue;
            }

            if (_attachments.Count >= MaxAttachmentCount)
            {
                rejected.Add($"Maksymalna liczba załączników to {MaxAttachmentCount}.");
                break;
            }

            var extension = Path.GetExtension(path);
            var isImage = ImageExtensions.Contains(extension);
            var isPdf = string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase);
            if (!isImage && !isPdf && !TextExtensions.Contains(extension))
            {
                rejected.Add($"{Path.GetFileName(path)} — ten typ pliku nie jest obsługiwany.");
                continue;
            }

            try
            {
                var file = new FileInfo(path);
                if (!file.Exists)
                {
                    rejected.Add($"{Path.GetFileName(path)} — plik nie istnieje.");
                    continue;
                }

                if (file.Length > MaxAttachmentSizeBytes)
                {
                    rejected.Add($"{file.Name} — plik przekracza limit 20 MB.");
                    continue;
                }

                _attachments.Add(new SelectedAttachment(file.FullName, file.Name, isImage, isPdf));
            }
            catch (Exception exception)
            {
                rejected.Add($"{Path.GetFileName(path)} — {exception.Message}");
            }
        }

        AttachmentLabel.Text = _attachments.Count == 1
            ? _attachments[0].Name
            : $"{_attachments.Count} załączniki: {string.Join(", ", _attachments.Select(file => file.Name))}";
        AttachmentLabel.IsVisible = _attachments.Count > 0;

        if (rejected.Count > 0)
        {
            await DialogService.ShowAsync(this, string.Join(Environment.NewLine, rejected), "Nie dodano części plików");
        }
    }

    private async void ModelPicker_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingModels || _isBusy || ModelPicker.SelectedItem is not string)
        {
            return;
        }

        await RefreshSelectedModelCapabilitiesAsync();
    }

    private async Task RefreshSelectedModelCapabilitiesAsync(CancellationToken cancellationToken = default)
    {
        if (ModelPicker.SelectedItem is not string model)
        {
            RenderCapabilityIndicators([]);
            return;
        }

        if (!_capabilitiesByModel.TryGetValue(model, out var capabilities))
        {
            capabilities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _capabilitiesByModel[model] = capabilities;
        }

        RenderCapabilityIndicators(capabilities);

        if (_loadedModelDetails.Contains(model))
        {
            return;
        }

        try
        {
            var details = await _ollama.GetModelDetailsAsync(GetBaseAddress(), model, cancellationToken);
            capabilities.UnionWith(details.Capabilities);
            if (details.SupportsThinking == false)
            {
                _unsupportedThinkingModels.Add(model);
                capabilities.Remove("thinking");
            }
            else
            {
                _unsupportedThinkingModels.Remove(model);
            }
            _loadedModelDetails.Add(model);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch
        {
            // The list endpoint may already provide enough capability information.
        }

        if (string.Equals(ModelPicker.SelectedItem as string, model, StringComparison.OrdinalIgnoreCase))
        {
            RenderCapabilityIndicators(capabilities);
        }
    }

    /// <summary>
    /// Rysuje stały zestaw ikon możliwości modelu. Ikony są wyłącznie informacją:
    /// czarne = potwierdzone przez API, szare = brak potwierdzenia.
    /// </summary>
    private void RenderCapabilityIndicators(IEnumerable<string> capabilities)
    {
        CapabilityPanel.Children.Clear();
        var available = new HashSet<string>(capabilities, StringComparer.OrdinalIgnoreCase);
        foreach (var capability in CapabilityDefinitions)
        {
            CapabilityPanel.Children.Add(CreateCapabilityBadge(capability, available.Contains(capability.Key)));
        }

        UpdateOptionAvailability(available);
    }

    /// <summary>
    /// Opcje, których wybrany model nie obsługuje, zostają widoczne, ale wyłączone
    /// i z wyjaśnieniem w podpowiedzi.
    /// </summary>
    private void UpdateOptionAvailability(HashSet<string> available)
    {
        var supportsThinking = available.Contains("thinking");
        var supportsTools = available.Contains("tools");

        ThinkingToggle.IsEnabled = supportsThinking;
        WebSearchToggle.IsEnabled = supportsTools;
        if (!supportsThinking && ThinkingToggle.IsChecked == true) ThinkingToggle.IsChecked = false;
        if (!supportsTools && WebSearchToggle.IsChecked == true) WebSearchToggle.IsChecked = false;

        ThinkingLabel.Foreground = ThemeManager.BrushFor(supportsThinking ? "#1B1B16" : "#B3B1A2");
        WebSearchLabel.Foreground = ThemeManager.BrushFor(supportsTools ? "#1B1B16" : "#B3B1A2");

        ToolTip.SetTip(ThinkingToggle, supportsThinking
            ? "Osobny tryb rozumowania. Model zgłasza obsługę Thinking."
            : "Wybrany model nie zgłasza obsługi Thinking, więc opcja jest wyłączona.");
        ToolTip.SetTip(WebSearchToggle, supportsTools
            ? "Lokalny model wyszukuje przez DuckDuckGo. Zapytanie trafia do internetu."
            : "Wybrany model nie zgłasza obsługi narzędzi, więc Web Search jest wyłączony.");
    }

    private Control CreateCapabilityBadge((string Key, string GeometryKey, string Title, string Description) capability, bool supported)
    {
        var modernGeometryKey = capability.GeometryKey + "Modern";
        var useModernGeometry = ThemeManager.IsModern && TryGetGeometry(modernGeometryKey) is not null;
        var iconBrush = ThemeManager.BrushFor(supported ? "#1B1B16" : "#C4C2B4");
        var icon = new Avalonia.Controls.Shapes.Path
        {
            Width = 16,
            Height = 16,
            Stretch = Stretch.Fill,
            Fill = useModernGeometry ? Brushes.Transparent : iconBrush,
            Stroke = useModernGeometry ? iconBrush : null,
            StrokeThickness = useModernGeometry ? 1.7 : 0,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        if (TryGetGeometry(useModernGeometry ? modernGeometryKey : capability.GeometryKey) is { } geometry) icon.Data = geometry;

        var tip = new StackPanel { MaxWidth = 250, Spacing = 3 };
        tip.Children.Add(new TextBlock
        {
            Text = capability.Title,
            FontSize = 12,
            FontWeight = FontWeight.Bold,
            Foreground = ThemeManager.BrushFor("#1B1B16")
        });
        tip.Children.Add(new TextBlock
        {
            Text = supported ? capability.Description : "Model nie zgłasza tej możliwości.",
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            Foreground = ThemeManager.BrushFor("#5A5A4E")
        });
        var badge = new Border
        {
            Width = 22,
            Height = 42,
            Background = Brushes.Transparent,
            Child = icon,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        ToolTip.SetTip(badge, tip);
        return badge;
    }

    private Geometry? TryGetGeometry(string key)
        => Resources.TryGetResource(key, null, out var value) && value is Geometry geometry ? geometry : null;

    private async void MessageInput_PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            e.Handled = true;
            await SendCurrentMessageAsync();
        }
    }

    private async Task SendCurrentMessageAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var chat = _activeChat;
        var privateMode = _isPrivateMode;
        var text = (MessageInput.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(text) && _attachments.Count == 0)
        {
            MessageInput.Focus();
            return;
        }

        if (ModelPicker.SelectedItem is not string model || string.IsNullOrWhiteSpace(model))
        {
            WelcomeDescription.Text = "Nie ma dostępnego modelu. Sprawdź, czy Ollama działa i czy pobrano co najmniej jeden model.";
            ModelPicker.Focus();
            return;
        }

        Uri endpoint;
        try
        {
            endpoint = GetBaseAddress();
        }
        catch (Exception exception)
        {
            ShowConnectionError(exception);
            return;
        }

        var attachments = _attachments.ToArray();
        var thinkingEnabled = ThinkingToggle.IsChecked == true;
        var webSearchEnabled = WebSearchToggle.IsChecked == true;
        var firstMessage = chat.Messages.Count == 0;
        var generation = new CancellationTokenSource();
        _generationCancellations[chat.Id] = generation;
        UpdateBusyState();
        var streamTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        ChatStreamUpdate? displayedUpdate = null;
        streamTimer.Tick += (_, _) =>
        {
            if (IsActiveChat(chat) && _streamingResponses.TryGetValue(chat.Id, out var update) && !ReferenceEquals(update, displayedUpdate))
            {
                UpdateVisibleStreamingResponse(chat, update, privateMode);
                displayedUpdate = update;
            }
        };
        var responseMessageIndex = -1;
        var userMessageAdded = false;
        var responseCompleted = false;
        var token = generation.Token;
        var visibleText = string.IsNullOrWhiteSpace(text) ? "Przeanalizuj załączone pliki." : text;

        try
        {
            if (IsActiveChat(chat)) SetConnectionState(ConnectionState.Connecting, "Przygotowuję zapytanie…");

            await RefreshSelectedModelCapabilitiesAsync(token);
            token.ThrowIfCancellationRequested();
            _capabilitiesByModel.TryGetValue(model, out var selectedCapabilities);
            if (thinkingEnabled && (_unsupportedThinkingModels.Contains(model) || selectedCapabilities?.Contains("thinking") != true))
            {
                await DialogService.ShowAsync(this, $"Model „{model}” nie zgłasza obsługi Thinking. Wyłącz tę opcję albo wybierz model z aktywną ikoną Thinking.", "Thinking niedostępne");
                return;
            }

            if (webSearchEnabled && selectedCapabilities?.Contains("tools") != true)
            {
                await DialogService.ShowAsync(this, $"Model „{model}” nie zgłasza obsługi narzędzi. Web Search wymaga modelu z aktywną ikoną Tools.", "Web Search niedostępny");
                return;
            }

            var imageAttachments = attachments.Where(attachment => attachment.IsImage).ToArray();
            if (imageAttachments.Length > 0)
            {
                if (selectedCapabilities?.Contains("vision") != true)
                {
                    await DialogService.ShowAsync(this, $"Model „{model}” nie zgłasza obsługi Vision. Wybierz model z aktywną ikoną Vision, aby wysłać obraz.", "Model nie obsługuje obrazów");
                    if (IsActiveChat(chat)) SetConnectionState(ConnectionState.Connected, "Model nie obsługuje obrazów.");
                    return;
                }
            }

            var images = new List<string>();
            var prompt = visibleText;
            foreach (var attachment in attachments)
            {
                token.ThrowIfCancellationRequested();
                if (attachment.IsImage)
                {
                    var bytes = await File.ReadAllBytesAsync(attachment.Path, token);
                    images.Add(Convert.ToBase64String(bytes));
                }
                else if (attachment.IsPdf)
                {
                    var fileContent = await ExtractPdfTextAsync(attachment.Path, token);
                    if (string.IsNullOrWhiteSpace(fileContent))
                    {
                        throw new InvalidOperationException($"Nie udało się odczytać tekstu z pliku „{attachment.Name}”. Dokument może być pusty albo jego skan ma zbyt niską jakość.");
                    }
                    prompt += $"\n\n--- Tekst z PDF: {attachment.Name} ---\n{fileContent}\n--- Koniec PDF ---";
                }
                else
                {
                    var fileContent = await File.ReadAllTextAsync(attachment.Path, token);
                    prompt += $"\n\n--- Załącznik: {attachment.Name} ---\n{fileContent}\n--- Koniec załącznika ---";
                }
            }

            var displayText = attachments.Length == 0
                ? visibleText
                : $"{visibleText}\n\nZałączniki: {string.Join(", ", attachments.Select(attachment => attachment.Name))}";
            var userMessage = new ChatMessage("user", prompt, images, displayText);
            if (!privateMode) EnsureChatInHistory(chat);
            chat.Messages.Add(userMessage);
            userMessageAdded = true;
            var requestMessages = chat.Messages.ToArray();
            chat.UpdatedAt = DateTimeOffset.Now;
            if (!privateMode) await SaveChatsAsync();

            responseMessageIndex = chat.Messages.Count;
            var initialUpdate = new ChatStreamUpdate(string.Empty, string.Empty, ChatStreamPhase.Waiting, "Oczekiwanie na model…");
            _streamingResponses[chat.Id] = initialUpdate;
            chat.Messages.Add(new ChatMessage("assistant", string.Empty));
            streamTimer.Start();

            if (IsActiveChat(chat))
            {
                SetTranscriptSelectionMode(false);
                RenderChatMessages(chat);
                MessageInput.Clear();
                if (!privateMode) ChatHistoryList.SelectedItem = chat;
                await Dispatcher.UIThread.InvokeAsync(() => MessagesScroll.ScrollToEnd(), DispatcherPriority.Background);
                SetConnectionState(ConnectionState.Connecting, "Oczekiwanie na odpowiedź modelu…");
            }

            var response = await _ollama.ChatAsync(
                endpoint,
                model,
                requestMessages,
                thinkingEnabled,
                webSearchEnabled,
                token,
                update =>
                {
                    _streamingResponses[chat.Id] = update;
                    chat.Messages[responseMessageIndex] = new ChatMessage("assistant", update.MessageText);
                });
            streamTimer.Stop();
            _streamingResponses.Remove(chat.Id);
            chat.Messages[responseMessageIndex] = new ChatMessage("assistant", response);
            responseCompleted = true;
            chat.UpdatedAt = DateTimeOffset.Now;
            if (IsActiveChat(chat))
            {
                RenderChatMessages(chat);
            }
            if (firstMessage && !privateMode)
                await GenerateChatTitleAsync(chat, endpoint, model, text, attachments, token);
            if (!privateMode) await SaveChatsAsync();
            if (IsActiveChat(chat))
            {
                _attachments.Clear();
                AttachmentLabel.Text = string.Empty;
                AttachmentLabel.IsVisible = false;
                SetConnectionState(ConnectionState.Connected);
            }
        }
        catch (OperationCanceledException)
        {
            if (responseMessageIndex >= 0 && !responseCompleted)
            {
                var partial = _streamingResponses.GetValueOrDefault(chat.Id)?.MessageText;
                _streamingResponses.Remove(chat.Id);
                chat.Messages[responseMessageIndex] = new ChatMessage("assistant", string.IsNullOrWhiteSpace(partial)
                    ? "Generowanie zostało zatrzymane." : partial + "\n\n[Generowanie zostało zatrzymane.]");
                if (IsActiveChat(chat)) RenderChatMessages(chat);
                if (!privateMode) await SaveChatsAsync();
            }
            if (IsActiveChat(chat)) SetConnectionState(ConnectionState.Connected, "Generowanie przerwane przez użytkownika.");
        }
        catch (Exception exception)
        {
            var error = responseMessageIndex >= 0
                ? $"Nie udało się uzyskać odpowiedzi. {exception.Message}"
                : $"Nie udało się przygotować załączników. {exception.Message}";
            if (responseMessageIndex >= 0)
            {
                var partial = _streamingResponses.GetValueOrDefault(chat.Id)?.MessageText
                    ?? (responseCompleted ? chat.Messages[responseMessageIndex].Content : null);
                _streamingResponses.Remove(chat.Id);
                chat.Messages[responseMessageIndex] = new ChatMessage("assistant", string.IsNullOrWhiteSpace(partial) ? error : partial + "\n\n" + error);
            }
            else
            {
                chat.Messages.Add(new ChatMessage("assistant", error));
                if (userMessageAdded) responseMessageIndex = chat.Messages.Count - 1;
            }
            if (IsActiveChat(chat))
            {
                RenderChatMessages(chat);
                if (!userMessageAdded && WelcomePanel.IsVisible == true)
                {
                    WelcomeDescription.Text = error;
                    MessageList.IsVisible = false;
                }
                SetConnectionState(ConnectionState.Error, exception.Message);
            }
            if (!privateMode && chat.Messages.Count > 0) await SaveChatsAsync();
        }
        finally
        {
            streamTimer.Stop();
            _streamingResponses.Remove(chat.Id);
            _generationCancellations.Remove(chat.Id);
            generation.Dispose();
            if (IsActiveChat(chat))
            {
                UpdateBusyState();
                MessageInput.Focus();
            }
        }
    }

    private static Task<string> ExtractPdfTextAsync(string path, CancellationToken token)
        => PdfAttachmentService.ExtractPdfTextAsync(path, token);

    private void Window_PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (_isTranscriptSelectionMode || e.Key != Key.A || e.KeyModifiers != KeyModifiers.Control || MessageInput.IsKeyboardFocusWithin) return;
        if (!MessagesScroll.IsPointerOver && !MessagesScroll.IsKeyboardFocusWithin) return;
        CopyConversation();
        e.Handled = true;
    }

    private void CopyConversation_Click(object? sender, RoutedEventArgs e) => CopyConversation();

    private void ToggleTranscriptSelection_Click(object? sender, RoutedEventArgs e)
    {
        if (_conversation.Count == 0) return;
        if (!_isTranscriptSelectionMode)
        {
            SelectableTranscript.Text = BuildConversationTranscript();
            _isTranscriptSelectionMode = true;
            MessageList.IsVisible = false;
            WelcomePanel.IsVisible = false;
            SelectableTranscript.IsVisible = true;
            TranscriptSelectionButton.Classes.Set("active", true);
            ToolTip.SetTip(TranscriptSelectionButton, "Wróć do widoku wiadomości");
            SelectableTranscript.Focus();
            return;
        }

        SetTranscriptSelectionMode(false);
    }

    private void SetTranscriptSelectionMode(bool enabled)
    {
        _isTranscriptSelectionMode = enabled;
        SelectableTranscript.IsVisible = enabled;
        TranscriptSelectionButton.Classes.Set("active", enabled);
        ToolTip.SetTip(TranscriptSelectionButton, enabled ? "Wróć do widoku wiadomości" : "Pokaż rozmowę jako zwykły tekst");
        if (enabled) return;
        SelectableTranscript.Clear();
        MessageList.IsVisible = _conversation.Count > 0;
        WelcomePanel.IsVisible = !(_conversation.Count > 0);
    }

    private void CopyConversation()
    {
        if (_conversation.Count == 0)
        {
            return;
        }

        var transcript = BuildConversationTranscript();
        if (!string.IsNullOrWhiteSpace(transcript)) _ = SetClipboardAsync(transcript);
    }

    private string BuildConversationTranscript() => string.Join(Environment.NewLine + Environment.NewLine, _conversation.Select(message =>
    {
        var author = message.Role == "user" ? UserDisplayName : "PromptLama";
        var content = message.Role == "user" ? message.DisplayContent ?? message.Content : message.Content;
        return $"{author}:\n{content}";
    }));

    private bool IsActiveChat(ChatSession chat) => _activeChat.Id == chat.Id;

    private void RenderChatMessages(ChatSession chat)
    {
        _conversation.Clear();
        _conversation.AddRange(chat.Messages);
        ChatTitle.Text = chat.Title;
        MessageList.Children.Clear();
        foreach (var message in chat.Messages)
        {
            var isUser = message.Role == "user";
            var card = CreateMessageCard(isUser ? UserDisplayName : "PROMPTLAMA", message.DisplayContent ?? message.Content, isUser, _isPrivateMode);
            if (ReferenceEquals(message, chat.Messages.LastOrDefault()) && !isUser && _streamingResponses.TryGetValue(chat.Id, out var update))
                UpdateStreamingMessageCard(card, update, _isPrivateMode);
            MessageList.Children.Add(card);
        }

        var hasMessages = chat.Messages.Count > 0;
        MessageList.IsVisible = hasMessages;
        WelcomePanel.IsVisible = !hasMessages;
        SetComposerMode(hasMessages);
        TranscriptSelectionButton.IsEnabled = !_isBusy && hasMessages;
    }

    private void UpdateBusyState()
    {
        var isBusy = _isBusy;
        MessageInput.IsEnabled = !isBusy;
        AttachFileButton.IsEnabled = !isBusy;
        SendButton.IsEnabled = true;
        SendIcon.IsVisible = !isBusy;
        StopIcon.IsVisible = isBusy;
        ToolTip.SetTip(SendButton, isBusy ? "Zatrzymaj generowanie" : "Wyślij wiadomość");
        ModelPicker.IsHitTestVisible = !isBusy && !_isLoadingModels;
        ModelPicker.Focusable = !isBusy && !_isLoadingModels;
        NewChatButton.IsEnabled = true;
        PrivateModeToggle.IsEnabled = true;
        TranscriptSelectionButton.IsEnabled = !isBusy && _conversation.Count > 0;
    }

    private void EnsureChatInHistory(ChatSession chat)
    {
        if (_chats.Any(existing => existing.Id == chat.Id))
        {
            return;
        }

        _chats.Insert(0, chat);
        RefreshHistoryList();
        _changingChatSelection = true;
        ChatHistoryList.SelectedItem = IsActiveChat(chat) ? chat : ChatHistoryList.SelectedItem;
        _changingChatSelection = false;
    }

    private void RefreshHistoryList()
    {
        var selectedId = _activeChat.Id;
        _changingChatSelection = true;
        try
        {
            ChatHistoryList.ItemsSource = _chats.OrderByDescending(chat => chat.UpdatedAt).ToList();
            ChatHistoryList.SelectedItem = _chats.FirstOrDefault(chat => chat.Id == selectedId);
        }
        finally
        {
            _changingChatSelection = false;
        }
    }

    private async Task LoadChatsAsync()
    {
        try
        {
            if (File.Exists(HistoryFilePath))
            {
                var json = await File.ReadAllTextAsync(HistoryFilePath);
                var loaded = JsonSerializer.Deserialize<List<ChatSession>>(json) ?? [];
                _chats.Clear();
                _chats.AddRange(loaded.Where(chat => chat.Messages.Count > 0).OrderByDescending(chat => chat.UpdatedAt));
                RefreshHistoryList();
            }
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, $"Nie udało się wczytać historii rozmów. {exception.Message}", "Historia rozmów");
        }
    }

    private async Task SaveChatsAsync()
    {
        await _historySaveLock.WaitAsync();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(HistoryFilePath)!);
            var json = JsonSerializer.Serialize(_chats, new JsonSerializerOptions { WriteIndented = true });
            var temporaryPath = HistoryFilePath + ".tmp";
            await File.WriteAllTextAsync(temporaryPath, json);
            File.Move(temporaryPath, HistoryFilePath, overwrite: true);
            RefreshHistoryList();
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, $"Nie udało się zapisać historii rozmów. {exception.Message}", "Historia rozmów");
        }
        finally
        {
            _historySaveLock.Release();
        }
    }

    private async Task GenerateChatTitleAsync(ChatSession chat, Uri endpoint, string model, string prompt, IReadOnlyList<SelectedAttachment> attachments, CancellationToken cancellationToken)
    {
        if (chat.IsManuallyNamed) return;
        var fallback = CreateFallbackTitle(prompt, attachments);
        var candidate = fallback;
        try
        {
            var title = await _ollama.GenerateTitleAsync(endpoint, model, string.IsNullOrWhiteSpace(prompt) ? fallback : prompt, cancellationToken);
            title = Regex.Replace(title, @"\s+", " ").Trim();
            candidate = string.IsNullOrWhiteSpace(title) ? fallback : title.Length > 48 ? title[..48].TrimEnd() : title;
        }
        catch
        {
            // Keep the local fallback when title generation fails or is cancelled.
        }

        if (chat.IsManuallyNamed) return;
        chat.Title = candidate;
        chat.UpdatedAt = DateTimeOffset.Now;
        if (IsActiveChat(chat)) ChatTitle.Text = chat.Title;
        RefreshHistoryList();
    }

    private static string CreateFallbackTitle(string prompt, IReadOnlyList<SelectedAttachment> attachments)
    {
        var source = string.IsNullOrWhiteSpace(prompt) && attachments.Count > 0
            ? $"Analiza {string.Join(" ", attachments.Select(file => Path.GetFileNameWithoutExtension(file.Name)))}"
            : prompt;
        var title = Regex.Replace(source, @"\s+", " ").Trim().Trim('.', '?', '!');
        return title.Length <= 42 ? title : title[..42].TrimEnd() + "…";
    }

    private void ChatHistoryList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_changingChatSelection || ChatHistoryList.SelectedItem is not ChatSession chat || chat.Id == _activeChat.Id)
        {
            return;
        }

        if (_isPrivateMode)
        {
            SetPrivateMode(false);
        }
        SetTranscriptSelectionMode(false);
        _changingChatSelection = true;
        ChatHistoryList.SelectedItem = chat;
        _changingChatSelection = false;

        _activeChat = chat;
        RenderChatMessages(chat);
        UpdateBusyState();
        MessageInput.Clear();
        _attachments.Clear();
        AttachmentLabel.Text = string.Empty;
        AttachmentLabel.IsVisible = false;
        _ = Dispatcher.UIThread.InvokeAsync(() => MessagesScroll.ScrollToEnd(), DispatcherPriority.Background);
    }

    private void ChatHistoryMenu_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not ChatSession chat)
        {
            return;
        }

        var menu = new ContextMenu();
        var rename = new MenuItem { Header = "✎  Zmień nazwę" };
        rename.Click += (_, _) => RenameChat(chat);
        var delete = new MenuItem { Header = "Usuń rozmowę" };
        delete.Click += async (_, _) => await DeleteChatAsync(chat);
        menu.Items.Add(rename);
        menu.Items.Add(delete);
        button.ContextMenu = menu;
        menu.Open(button);
        e.Handled = true;
    }

    private async void RenameChat(ChatSession chat)
    {
        var name = await DialogService.PromptAsync(this, "Zmień nazwę rozmowy", chat.Title);
        if (string.IsNullOrWhiteSpace(name)) return;
        chat.Title = Regex.Replace(name, @"\s+", " ").Trim();
        chat.IsManuallyNamed = true;
        if (IsActiveChat(chat)) ChatTitle.Text = chat.Title;
        await SaveChatsAsync();
    }

    private async Task DeleteChatAsync(ChatSession chat)
    {
        if (!await DialogService.ConfirmAsync(this, $"Usunąć rozmowę „{chat.Title}”?", "Usuń rozmowę"))
        {
            return;
        }

        RemoveChat(chat);
        await SaveChatsAsync();
    }

    private void RemoveChat(ChatSession chat)
    {
        if (_generationCancellations.TryGetValue(chat.Id, out var generation)) generation.Cancel();
        _chats.Remove(chat);
        if (IsActiveChat(chat)) StartNewChat();
        RefreshHistoryList();
    }

    private void UpdateVisibleStreamingResponse(ChatSession chat, ChatStreamUpdate update, bool privateMode)
    {
        if (!IsActiveChat(chat)) return;
        var followEnd = MessagesScroll.Extent.Height - MessagesScroll.Viewport.Height - MessagesScroll.Offset.Y < 48;
        if (MessageList.Children.OfType<Border>().LastOrDefault() is { } card)
            UpdateStreamingMessageCard(card, update, privateMode);
        _conversation.Clear();
        _conversation.AddRange(chat.Messages);
        var status = update.Phase switch
        {
            ChatStreamPhase.Thinking => "Model myśli…",
            ChatStreamPhase.Answering => "Model pisze…",
            ChatStreamPhase.Searching => "Wyszukiwanie w sieci…",
            ChatStreamPhase.AnalyzingResults => "Analiza wyników…",
            _ => "Oczekiwanie na model…"
        };
        SetConnectionState(ConnectionState.Connecting, status);
        if (followEnd) _ = Dispatcher.UIThread.InvokeAsync(() => MessagesScroll.ScrollToEnd(), DispatcherPriority.Background);
    }

    private static void UpdateStreamingMessageCard(Border card, ChatStreamUpdate update, bool privateMode)
    {
        if (card.Child is not StackPanel content || content.Children[1] is not ContentControl body) return;
        if (body.Content is not StreamingMessageView view)
        {
            view = new StreamingMessageView(privateMode);
            body.Content = view;
        }
        view.Update(update);
        if (content.Children[0] is Grid header && header.Children.OfType<Button>().FirstOrDefault() is { } copy)
            copy.Tag = update.MessageText;
    }

    private sealed class StreamingMessageView : StackPanel
    {
        private readonly TextBlock _status;
        private readonly SelectableTextBlock _thinking;
        private readonly Expander _thinkingSection;
        private readonly SelectableTextBlock _answer;

        public StreamingMessageView(bool privateMode)
        {
            _status = new TextBlock
            {
                FontSize = 12, Foreground = ThemeManager.BrushFor("#8E8E82"),
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
            };
            _thinking = CreateSelectableText(string.Empty, privateMode);
            _thinking.FontSize = 12;
            _thinkingSection = new Expander
            {
                Header = "Myślenie modelu", Content = _thinking, IsVisible = false,
                Foreground = _status.Foreground, FontSize = 12, Margin = new Thickness(0, 0, 0, 10)
            };
            _answer = CreateSelectableText(string.Empty, privateMode);
            Children.Add(_status);
            Children.Add(_thinkingSection);
            Children.Add(_answer);
        }

        public void Update(ChatStreamUpdate update)
        {
            _status.Text = update.Status;
            if (!string.IsNullOrEmpty(update.Thinking))
            {
                if (_thinkingSection.IsVisible != true)
                {
                    _thinkingSection.IsVisible = true;
                    _thinkingSection.IsExpanded = true;
                }
                UpdateText(_thinking, update.Thinking);
            }
            UpdateText(_answer, update.Content);
        }

        private static void UpdateText(SelectableTextBlock target, string text)
        {
            if (text == target.Text) return;
            target.Text = text;
        }
    }

    private Border CreateMessageCard(string author, string message, bool isUser, bool privateMode = false)
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 5) };
        header.Children.Add(new TextBlock
        {
            Text = author, FontSize = 11, FontWeight = FontWeight.Bold, LetterSpacing = 1, VerticalAlignment = VerticalAlignment.Center,
            Foreground = ThemeManager.BrushFor(isUser ? "#6F6F63" : "#5E8C2C")
        });
        var modernCopyGeometry = ThemeManager.IsModern ? TryGetGeometry("IconCopyModern") : null;
        var copyIcon = new Avalonia.Controls.Shapes.Path
        {
            Width = 16,
            Height = 16,
            Stretch = Stretch.Uniform,
            Fill = modernCopyGeometry is null ? ThemeManager.BrushFor("#5E8C2C") : Brushes.Transparent,
            Stroke = modernCopyGeometry is null ? null : ThemeManager.BrushFor("#5E8C2C"),
            StrokeThickness = modernCopyGeometry is null ? 0 : 1.5,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var copyGeometry = modernCopyGeometry ?? TryGetGeometry("IconCopy");
        if (copyGeometry is not null) copyIcon.Data = copyGeometry;

        var copy = new Button { Content = copyIcon, Tag = message, Width = 26, Height = 24, Padding = new Thickness(0) };
        copy.Classes.Add("iconBtn");
        ToolTip.SetTip(copy, "Kopiuj wiadomość");
        copy.Click += CopyText_Click;
        Grid.SetColumn(copy, 1);
        header.Children.Add(copy);
        var content = new StackPanel();
        content.Children.Add(header);
        content.Children.Add(new ContentControl { Content = BuildMessageBody(message, !isUser, privateMode), HorizontalContentAlignment = HorizontalAlignment.Stretch });

        return new Border
        {
            Background = ThemeManager.BrushFor(isUser ? "#EFF5E4" : "#F2F1EA"),
            BorderBrush = ThemeManager.BrushFor(isUser ? "#CBE59B" : "#DEDCCF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 12, 16, 12),
            Child = content,
            MaxWidth = isUser ? 660 : 820,
            MinWidth = isUser ? 0 : 520,
            HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Margin = new Thickness(isUser ? 44 : 0, 0, isUser ? 0 : 44, 18)
        };
    }

    private Control BuildMessageBody(string message, bool isAssistant, bool privateMode)
        => isAssistant ? MarkdownMessageRenderer.Create(message, privateMode, CreateCodeBlock) : CreateSelectableText(message, privateMode);

    private static SelectableTextBlock CreateSelectableText(string text, bool privateMode = false) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = ThemeManager.BrushFor("#2A2A24"),
        FontFamily = new FontFamily(ThemeManager.IsModern ? "Segoe UI" : "Cascadia Mono,Consolas,DejaVu Sans Mono,monospace"),
        FontSize = 14, LineHeight = 22, HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private Border CreateCodeBlock(string language, string code)
    {
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Background = ThemeManager.BrushFor("#32322A"), Margin = new Thickness(0), MinHeight = 36 };
        header.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(language) ? "kod" : language, Foreground = ThemeManager.BrushFor("#D8D6C8"), FontSize = 11, Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center });
        var copy = new Button { Content = "Kopiuj", Tag = code };
        copy.Classes.Add("codeAction");
        copy.Click += CopyText_Click;
        Grid.SetColumn(copy, 1);
        header.Children.Add(copy);
        var download = new Button { Content = "↓ Pobierz" };
        download.Classes.Add("codeAction");
        download.Click += async (_, _) => await DownloadCodeAsync(code, language);
        Grid.SetColumn(download, 2);
        header.Children.Add(download);
        layout.Children.Add(header);
        var editor = new TextEditor
        {
            Text = code, IsReadOnly = true, ShowLineNumbers = true, WordWrap = false,
            FontFamily = new FontFamily("Cascadia Code,Consolas,DejaVu Sans Mono,monospace"), FontSize = 12,
            Foreground = ThemeManager.BrushFor("#E7E5D8"), Background = ThemeManager.BrushFor("#26261F"), Padding = new Thickness(6, 9),
            Height = Math.Clamp((code.Count(character => character == '\n') + 1) * 19 + 24, 60, 420),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Visible
        };
        // Pasek przewijania nie chowa się po przewinięciu, więc szerokość bloku nie skacze.
        ScrollViewer.SetAllowAutoHide(editor, false);
        editor.TextArea.TextView.LineTransformers.Add(new CodeColorizer());
        editor.AddHandler(PointerWheelChangedEvent, (_, e) =>
        {
            var delta = Math.Abs(e.Delta.X) > 0 ? e.Delta.X : e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? e.Delta.Y : 0;
            if (delta == 0) return;
            var scroll = editor.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
            if (scroll is null || scroll.Extent.Width <= scroll.Viewport.Width) return;
            scroll.Offset = new Vector(Math.Clamp(scroll.Offset.X - delta * 48, 0, scroll.Extent.Width - scroll.Viewport.Width), scroll.Offset.Y);
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        Grid.SetRow(editor, 1);
        layout.Children.Add(editor);
        return new Border { Child = layout, CornerRadius = new CornerRadius(8), ClipToBounds = true, Margin = new Thickness(0, 8, 0, 12), HorizontalAlignment = HorizontalAlignment.Stretch };
    }

    private async void CopyText_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string text }) await SetClipboardAsync(text);
    }

    private async Task SetClipboardAsync(string text)
    {
        try { if (Clipboard is { } clipboard) await clipboard.SetTextAsync(text); }
        catch (Exception exception) { await DialogService.ShowAsync(this, exception.Message, "Schowek"); }
    }

    private async Task DownloadCodeAsync(string code, string language)
    {
        var extension = language.Trim().ToLowerInvariant() switch
        {
            "html" or "htm" => "html", "css" => "css", "cs" or "c#" or "csharp" => "cs", "xaml" => "xaml",
            "js" or "javascript" => "js", "ts" or "typescript" => "ts", "json" => "json", "xml" => "xml",
            "py" or "python" => "py", "sql" => "sql", "yaml" or "yml" => "yaml", "sh" or "bash" => "sh", _ => "txt"
        };
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Zapisz kod", SuggestedFileName = $"plik.{extension}", DefaultExtension = extension,
                FileTypeChoices = [new FilePickerFileType($"Plik .{extension}") { Patterns = ["*." + extension] }, FilePickerFileTypes.All]
            });
            if (file is null) return;
            await using var stream = await file.OpenWriteAsync();
            stream.SetLength(0);
            await using var writer = new StreamWriter(stream);
            await writer.WriteAsync(code);
        }
        catch (Exception exception) { await DialogService.ShowAsync(this, exception.Message, "Zapis kodu"); }
    }
}

internal enum ConnectionState
{
    Unknown,
    Connecting,
    Connected,
    NoModels,
    Offline,
    Error
}

internal sealed record SelectedAttachment(string Path, string Name, bool IsImage, bool IsPdf = false);

internal sealed class ChatSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Nowa rozmowa";
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.Now;
    public bool IsManuallyNamed { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
    public string Preview
    {
        get
        {
            var text = Messages.LastOrDefault()?.DisplayContent ?? Messages.LastOrDefault()?.Content ?? "Nowa rozmowa";
            return Regex.Replace(text[..Math.Min(text.Length, 240)], @"\s+", " ").Trim();
        }
    }
}
