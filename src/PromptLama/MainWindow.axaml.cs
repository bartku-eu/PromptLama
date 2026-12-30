using System.Globalization;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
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

    private static readonly Dictionary<string, string> CapabilityColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vision"] = "#3E7CB1",
        ["thinking"] = "#C08A2E",
        ["tools"] = "#5E8C2C",
        ["embedding"] = "#7B61C9",
        ["insert"] = "#2A9D8F",
        ["audio"] = "#C2557A",
        ["generic"] = "#7CB342"
    };

    private static readonly (string Key, string GeometryKey, string Title, string Description)[] CapabilityDefinitions =
    [
        ("vision", "IconCapVision", "VISION", "Capability.Vision.Description"),
        ("thinking", "IconCapThinking", "THINKING", "Capability.Thinking.Description"),
        ("tools", "IconCapTools", "TOOLS", "Capability.Tools.Description"),
        ("embedding", "IconCapEmbedding", "EMBEDDING", "Capability.Embedding.Description"),
        ("insert", "IconCapInsert", "INSERT", "Capability.Insert.Description"),
        ("audio", "IconCapAudio", "AUDIO", "Capability.Audio.Description")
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

    private readonly List<ChatMessage> _conversation = [];
    private readonly List<ChatSession> _chats = [];
    private readonly List<SelectedAttachment> _attachments = [];
    private readonly Dictionary<Guid, List<QueuedPrompt>> _queuedPrompts = [];
    private bool _queuePaused;
    private bool _queueExpanded = true;
    private bool _updatingFolderUi;
    private bool _loadingGenerationUi;
    private readonly DispatcherTimer _historyHoldTimer = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private ListBoxItem? _historyHoldItem;
    private ChatSession? _historyHoldChat;
    private readonly List<ModelChoice> _availableModels = [];
    private readonly Dictionary<Guid, ProfileRuntime> _profileRuntimes = [];
    private readonly Dictionary<string, HashSet<string>> _capabilitiesByModel = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _loadedModelDetails = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _unsupportedThinkingModels = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _contextLengths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Guid, CancellationTokenSource> _generationCancellations = [];
    private readonly SemaphoreSlim _historySaveLock = new(1, 1);
    private readonly Dictionary<Guid, ChatStreamUpdate> _streamingResponses = [];
    private AppSettings _settings = new();
    private ConnectionState _connectionState = ConnectionState.Unknown;
    private string? _connectionDetail;
    private bool _loadingLanguageUi;
    private string _modelPickerEmptyKey = "Models.SelectModel";
    private bool _isLoadingModels;
    private bool _isBusy => _generationCancellations.ContainsKey(_activeChat.Id);
    private bool _isPrivateMode;
    private readonly DispatcherTimer _newChatHoldTimer = new() { Interval = TimeSpan.FromMilliseconds(650) };
    private bool _newChatHolding;
    private bool _newChatLongPressTriggered;
    private bool _changingChatSelection;
    private ChatSession _activeChat = new();
    private string? _overrideSelectedKey;
    private bool _overridesExpanded;
    private Guid? _editingProfileId;
    private string _activeSettingsCategory = "general";
    private static readonly string[] SettingsCategories = ["general", "profiles", "models", "conversation", "history", "about"];
    private string HistoryFilePath => PlatformServices.HistoryFilePath;

    public MainWindow()
    {
        InitializeComponent();

        // Ustawienia odczytujemy PRZED jakąkolwiek inicjalizacją połączenia,
        // aby zapisany host/port nie został nadpisany wartościami domyślnymi.
        _settings = SettingsStore.Load();
        Localizer.Instance.SetLanguage(_settings.Language);
        DefaultModelPicker.AutoOptionText = Loc.T("Models.AutoOption");
        ThemeManager.Apply(_settings.Theme);
        ApplySettingsToControls();
        ApplySavedWindowSize();
        ApplyThemeToWindow();

        SetDisplayedBuildVersion();
        ThemePicker.SelectionChanged += ThemePicker_SelectionChanged;
        LanguagePicker.SelectionChanged += LanguagePicker_SelectionChanged;
        Localizer.Instance.LanguageChanged += Localizer_LanguageChanged;
        ShowMessageTimeCheck.Click += (_, _) => ApplyMessageDisplayOptions();
        ShowMessageStatsCheck.Click += (_, _) => ApplyMessageDisplayOptions();
        ShowMessageStatsTooltipCheck.Click += (_, _) => ApplyMessageDisplayOptions();
        ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;
        ProfileTypePicker.SelectionChanged += (_, _) => UpdateProfileFormVisibility();
        ProfileDefaultToggle.IsCheckedChanged += (_, _) => UpdateProfileFormVisibility();
        ProfileShowApiKeyCheck.Click += (_, _) =>
        {
            ProfileApiKeyInput.PasswordChar = ProfileShowApiKeyCheck.IsChecked == true ? '\0' : '●';
        };
        ModelPicker.SelectedChanged += ModelPicker_SelectedChanged;
        ModelPicker.FavoritesChanged += ModelPicker_FavoritesChanged;
        DefaultModelPicker.SelectedChanged += DefaultModelPicker_SelectedChanged;
        DefaultModelPicker.FavoritesChanged += ModelPicker_FavoritesChanged;
        OverrideModelPicker.SelectedChanged += OverrideModelPicker_SelectedChanged;
        OverrideModelPicker.FavoritesChanged += ModelPicker_FavoritesChanged;
        ChatHistoryList.AddHandler(PointerPressedEvent, ChatHistoryList_PointerPressed, RoutingStrategies.Tunnel);
        ChatHistoryList.AddHandler(PointerReleasedEvent, (_, _) => CancelHistoryHold(), RoutingStrategies.Tunnel);
        ChatHistoryList.AddHandler(PointerCaptureLostEvent, (_, _) => CancelHistoryHold(), RoutingStrategies.Tunnel);
        _historyHoldTimer.Tick += (_, _) =>
        {
            _historyHoldTimer.Stop();
            if (_historyHoldItem is null || _historyHoldChat is null) return;
            var chat = _historyHoldChat;
            var item = _historyHoldItem;
            CancelHistoryHold();
            OpenChatHistoryMenu(chat, item);
        };
        ToolsToggle.IsCheckedChanged += (_, _) => OnToolsToggleChanged();
        AccessModeToggle.IsCheckedChanged += (_, _) => OnAccessModeToggleChanged();
        RagToggle.IsCheckedChanged += (_, _) => OnRagToggleChanged();
        HistoryPathLabel.Text = HistoryFilePath;
        Opened += MainWindow_Loaded;
        MessageInput.AddHandler(KeyDownEvent, MessageInput_PreviewKeyDown, RoutingStrategies.Tunnel);
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, Window_PreviewDragOver);
        AddHandler(DragDrop.DropEvent, Window_PreviewDrop);
        NewChatButton.AddHandler(PointerPressedEvent, NewChatButton_PointerPressed, RoutingStrategies.Tunnel);
        NewChatButton.AddHandler(PointerReleasedEvent, NewChatButton_PointerReleased, RoutingStrategies.Tunnel);
        NewChatButton.AddHandler(PointerCaptureLostEvent, (_, _) => CancelNewChatHold(), RoutingStrategies.Tunnel);
        NewChatButton.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (_newChatHolding && e.GetCurrentPoint(NewChatButton).Properties.PointerUpdateKind != PointerUpdateKind.Other)
                CancelNewChatHold();
        }, RoutingStrategies.Tunnel);
        _newChatHoldTimer.Tick += (_, _) =>
        {
            _newChatHoldTimer.Stop();
            if (!_newChatHolding) return;
            _newChatHolding = false;
            _newChatLongPressTriggered = true;
            StartPrivateChat();
        };
        ShowSettingsCategory(_activeSettingsCategory);
        RefreshProfilesUi();
        UpdateContextRing();
    }

    private void NewChatButton_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetCurrentPoint(NewChatButton);
        if (!point.Properties.IsLeftButtonPressed && e.Pointer.Type == PointerType.Mouse) return;
        _newChatLongPressTriggered = false;
        _newChatHolding = true;
        _newChatHoldTimer.Stop();
        _newChatHoldTimer.Start();
    }

    private void NewChatButton_PointerReleased(object? sender, PointerReleasedEventArgs e) => CancelNewChatHold();

    private void CancelNewChatHold()
    {
        _newChatHolding = false;
        _newChatHoldTimer.Stop();
    }

    private void StartPrivateChat()
    {
        StartNewChatCore(true);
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
            ToolTip.SetTip(MaximizeWindowButton, maximized ? Loc.T("Window.Restore") : Loc.T("Window.Maximize"));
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

    private void SetChatTitlebarVisible(bool visible)
    {
        ChatTitle.IsVisible = visible;
        TitlebarModelPanel.IsVisible = visible;
    }

    private void Settings_Click(object? sender, RoutedEventArgs e)
    {
        ChatView.IsVisible = false;
        SettingsView.IsVisible = true;
        SetChatTitlebarVisible(false);
        HideSettingsStatus();
        ShowSettingsCategory(_activeSettingsCategory);
        RefreshProfilesUi();
        RefreshModelOverridesUi();
    }

    private bool? _aboutNarrow;

    private void SetDisplayedBuildVersion()
    {
        var (version, build) = AboutInfo.ReadCurrent();
        AboutVersionValue.Text = version;
        AboutBuildValue.Text = build;

        AboutTagline.Text = Loc.T("About.Tagline");
        AboutDescription.Text = Loc.T("About.Description");
        AboutVersionLabel.Text = Loc.T("About.Version");
        AboutBuildLabel.Text = Loc.T("About.Build");
        AboutCreatorHeading.Text = Loc.T("About.Creator");
        AboutWebsiteLabel.Text = Loc.T("About.Website");
        AboutGitHubLabel.Text = Loc.T("About.GitHub");
        AboutFacebookLabel.Text = Loc.T("About.Facebook");
        AboutXLabel.Text = Loc.T("About.X");
        AboutFacebookSoon.Text = Loc.T("About.Soon");
        AboutXSoon.Text = Loc.T("About.Soon");
        AutomationProperties.SetName(AboutWebsiteButton, Loc.T("About.WebsiteAutomation"));
        AutomationProperties.SetName(AboutGitHubButton, Loc.T("About.GitHubAutomation"));
        AutomationProperties.SetName(AboutFacebookSlot, Loc.T("About.FacebookAutomation"));
        AutomationProperties.SetName(AboutXSlot, Loc.T("About.XAutomation"));
        ToolTip.SetTip(AboutFacebookSlot, Loc.T("About.Soon"));
        ToolTip.SetTip(AboutXSlot, Loc.T("About.Soon"));

        AboutCopyrightText.Text = Loc.T("About.Copyright", DateTime.Now.Year);
        var system = OperatingSystem.IsWindows() ? "Windows"
            : OperatingSystem.IsLinux() ? "Linux"
            : OperatingSystem.IsMacOS() ? "macOS"
            : RuntimeInformation.OSDescription;
        var architecture = RuntimeInformation.OSArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            Architecture.X86 => "x86",
            Architecture.Arm => "arm",
            _ => RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()
        };
        AboutSystemText.Text = $"{Loc.T("About.System")}: {system} · {architecture}";
        AboutRuntimeText.Text = $"{Loc.T("About.Runtime")}: .NET {Environment.Version.Major}";
        AboutInterfaceText.Text = $"{Loc.T("About.Interface")}: Avalonia UI";
    }

    private void AboutPaneGrid_SizeChanged(object? sender, SizeChangedEventArgs e) => UpdateAboutLayout(e.NewSize.Width);

    private void UpdateAboutLayout(double width)
    {
        var narrow = width < 560;
        if (_aboutNarrow == narrow) return;
        _aboutNarrow = narrow;
        if (narrow)
        {
            AboutPaneGrid.ColumnDefinitions = new ColumnDefinitions("*");
            AboutPaneGrid.RowDefinitions = new RowDefinitions("Auto,Auto,Auto");
            Grid.SetRow(AboutAppPane, 0);
            Grid.SetColumn(AboutAppPane, 0);
            AboutAppPane.Margin = new Thickness(16);
            Grid.SetRow(AboutSeparator, 1);
            Grid.SetColumn(AboutSeparator, 0);
            AboutSeparator.Height = 1;
            AboutSeparator.Width = double.NaN;
            AboutSeparator.HorizontalAlignment = HorizontalAlignment.Stretch;
            AboutSeparator.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(AboutCreatorPane, 2);
            Grid.SetColumn(AboutCreatorPane, 0);
            AboutCreatorContent.Margin = new Thickness(16);
            AboutLogo.Width = AboutLogo.Height = 48;
        }
        else
        {
            AboutPaneGrid.ColumnDefinitions = new ColumnDefinitions("1.5*,1,1*");
            AboutPaneGrid.RowDefinitions = new RowDefinitions("*");
            Grid.SetRow(AboutAppPane, 0);
            Grid.SetColumn(AboutAppPane, 0);
            AboutAppPane.Margin = new Thickness(24, 20, 24, 20);
            Grid.SetRow(AboutSeparator, 0);
            Grid.SetColumn(AboutSeparator, 1);
            AboutSeparator.Height = double.NaN;
            AboutSeparator.Width = double.NaN;
            AboutSeparator.HorizontalAlignment = HorizontalAlignment.Stretch;
            AboutSeparator.VerticalAlignment = VerticalAlignment.Stretch;
            Grid.SetRow(AboutCreatorPane, 0);
            Grid.SetColumn(AboutCreatorPane, 2);
            AboutCreatorContent.Margin = new Thickness(24, 20, 24, 20);
            AboutLogo.Width = AboutLogo.Height = 56;
        }
    }

    private async void AboutLink_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string address } || !Uri.TryCreate(address, UriKind.Absolute, out var uri))
            return;

        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is not null) await topLevel.Launcher.LaunchUriAsync(uri);
        }
        catch
        {
            // Brak systemowego mechanizmu otwierania linków — pozostawiamy przycisk bez efektu.
        }
    }

    private void BackToChat_Click(object? sender, RoutedEventArgs e)
    {
        SettingsView.IsVisible = false;
        ChatView.IsVisible = true;
        SetChatTitlebarVisible(true);
        if (_conversation.Count > 0) RenderChatMessages(_activeChat);
    }

    // ----- Ustawienia -----

    private void ApplySettingsToControls()
    {
        var selectedTheme = ThemeManager.Normalize(_settings.Theme);
        ThemePicker.SelectedItem = ThemePicker.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Content?.ToString(), selectedTheme, StringComparison.Ordinal));
        NicknameInput.Text = _settings.NormalizedNickname;
        ShowMessageTimeCheck.IsChecked = _settings.ShowMessageTime;
        ShowMessageStatsCheck.IsChecked = _settings.ShowMessageStats;
        ShowMessageStatsTooltipCheck.IsChecked = _settings.ShowMessageStatsTooltip;
        RefreshLanguagePicker();
        ShowSettingsCategory(_activeSettingsCategory);
        RefreshProfilesUi();
        LoadGenerationControls();
    }

    private void RefreshLanguagePicker()
    {
        if (LanguagePicker is null) return;
        _loadingLanguageUi = true;
        try
        {
            var selected = Localizer.Instance.CurrentLanguage;
            LanguagePicker.Items.Clear();
            foreach (var language in Localizer.Instance.Languages)
                LanguagePicker.Items.Add(new ComboBoxItem { Content = language.DisplayName, Tag = language.Code });
            LanguagePicker.SelectedItem = LanguagePicker.Items
                .OfType<ComboBoxItem>()
                .FirstOrDefault(item => string.Equals(item.Tag as string, selected, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            _loadingLanguageUi = false;
        }
    }

    private void LanguagePicker_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_loadingLanguageUi || LanguagePicker.SelectedItem is not ComboBoxItem { Tag: string code }) return;
        if (string.Equals(_settings.Language, code, StringComparison.OrdinalIgnoreCase)) return;
        _settings.Language = code;
        try
        {
            SettingsStore.Save(_settings.Clone());
            HideSettingsStatus();
        }
        catch (Exception exception)
        {
            ShowSettingsStatus(Loc.T("Settings.SaveFailed", exception.Message), true);
            return;
        }
        Localizer.Instance.SetLanguage(code);
    }

    private void Localizer_LanguageChanged(object? sender, EventArgs e)
    {
        if (_loadingLanguageUi) return;
        RefreshLanguagePicker();
        SetDisplayedBuildVersion();
        UpdateProfileFormVisibility();
        RefreshProfilesUi();
        RefreshModelOverridesUi();
        DefaultModelPicker.AutoOptionText = Loc.T("Models.AutoOption");
        ModelPicker.SetEmptyText(Loc.T(_modelPickerEmptyKey));
        ModelPicker.RefreshLanguage();
        DefaultModelPicker.RefreshLanguage();
        OverrideModelPicker.RefreshLanguage();
        if (ModelPicker.SelectedKey is string key && _capabilitiesByModel.TryGetValue(key, out var capabilities))
            RenderCapabilityIndicators(capabilities);
        UpdateOptionAvailability(_capabilitiesByModel.TryGetValue(ModelPicker.SelectedKey ?? string.Empty, out var currentCaps)
            ? currentCaps : []);
        UpdateBusyState();
        UpdateFolderUi();
        UpdateContextRing();
        SetConnectionState(_connectionState, _connectionDetail);
        RefreshHistoryList();
        if (_activeChat.Messages.Count > 0)
        {
            RenderChatMessages(_activeChat);
        }
        else
        {
            _activeChat.Title = _isPrivateMode ? Loc.T("Chat.PrivateTitle") : Loc.T("Chat.NewTitle");
            ChatTitle.Text = _activeChat.Title;
            WelcomeDescription.Text = _isPrivateMode ? Loc.T("Welcome.PrivateDescription") : Loc.T("Welcome.StartDescription");
        }
        if (_activeSettingsCategory == "about")
            UpdateAboutLayout(AboutPaneGrid.Bounds.Width);
    }

    private void SettingsCategory_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string category }) ShowSettingsCategory(category);
    }

    private void ShowSettingsCategory(string category)
    {
        if (!SettingsCategories.Contains(category, StringComparer.OrdinalIgnoreCase)) category = "general";
        _activeSettingsCategory = category.ToLowerInvariant();
        GeneralPanel.IsVisible = _activeSettingsCategory == "general";
        ProfilesPanel.IsVisible = _activeSettingsCategory == "profiles";
        ModelsPanel.IsVisible = _activeSettingsCategory == "models";
        ConversationPanel.IsVisible = _activeSettingsCategory == "conversation";
        HistoryPanel.IsVisible = _activeSettingsCategory == "history";
        AboutPanel.IsVisible = _activeSettingsCategory == "about";
        if (AboutPanel.IsVisible && AboutPaneGrid.Bounds.Width > 0)
            UpdateAboutLayout(AboutPaneGrid.Bounds.Width);
        foreach (var (button, key) in new[]
                 {
                     (CategoryGeneralButton, "general"), (CategoryProfilesButton, "profiles"),
                     (CategoryModelsButton, "models"), (CategoryConversationButton, "conversation"),
                     (CategoryHistoryButton, "history"), (CategoryAboutButton, "about")
                 })
        {
            button.Classes.Set("active", key == _activeSettingsCategory);
        }
    }

    private sealed class ProfileRuntime
    {
        public bool? Reachable { get; set; }
        public int ModelCount { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    private ProfileRuntime RuntimeFor(Guid profileId)
    {
        if (!_profileRuntimes.TryGetValue(profileId, out var runtime))
        {
            runtime = new ProfileRuntime();
            _profileRuntimes[profileId] = runtime;
        }
        return runtime;
    }

    private static OllamaClient ClientFor(OllamaProfile profile) => new(SharedHttpClient)
    {
        ApiKey = profile.IsCloud ? profile.ApiKey : string.Empty
    };

    private static Uri GetBaseAddressFor(OllamaProfile profile)
    {
        if (profile.IsCloud) return new UriBuilder(Uri.UriSchemeHttps, "ollama.com", 443).Uri;
        if (profile.UseDefaultServer)
            return new UriBuilder(AppSettings.DefaultScheme, AppSettings.DefaultHost, AppSettings.DefaultPort).Uri;

        var host = (profile.Host ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(host)) throw new InvalidOperationException(Loc.T("Settings.ProfileHostRequired"));
        var port = profile.Port is >= 1 and <= 65535 ? profile.Port : AppSettings.DefaultPort;
        if (host.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(host, UriKind.Absolute, out var supplied) ||
                (supplied.Scheme != Uri.UriSchemeHttp && supplied.Scheme != Uri.UriSchemeHttps))
                throw new InvalidOperationException(Loc.T("Settings.ProfileHostHttpInvalid"));
            return new UriBuilder(supplied.Scheme, supplied.Host, port).Uri;
        }
        var scheme = string.Equals(profile.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
        try { return new UriBuilder(scheme, host, port).Uri; }
        catch (UriFormatException exception) { throw new InvalidOperationException(Loc.T("Settings.ProfileHostInvalid"), exception); }
    }

    private static string FormatProfileAddress(OllamaProfile profile)
    {
        if (profile.IsCloud) return "https://ollama.com:443";
        try { return GetBaseAddressFor(profile).AbsoluteUri.TrimEnd('/'); }
        catch { return $"{profile.Scheme}://{profile.Host}:{profile.Port}"; }
    }

    private static bool TryParseProfileAddress(string? text, out string scheme, out string host, out int port, out string error)
    {
        scheme = Uri.UriSchemeHttp;
        host = string.Empty;
        port = AppSettings.DefaultPort;
        error = string.Empty;
        var value = (text ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            error = Loc.T("Settings.ProfileAddressRequired");
            return false;
        }
        if (!value.Contains("://", StringComparison.Ordinal)) value = "http://" + value;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            error = Loc.T("Settings.ProfileAddressInvalid");
            return false;
        }
        scheme = uri.Scheme;
        host = uri.Host;
        port = uri.IsDefaultPort ? (uri.Scheme == Uri.UriSchemeHttps ? 443 : 80) : uri.Port;
        if (port is < 1 or > 65535)
        {
            error = Loc.T("Settings.ProfilePortInvalid");
            return false;
        }
        return true;
    }

    private static Border CreateProfileBadge(string text, bool accent)
    {
        return new Border
        {
            Background = ThemeManager.BrushFor(accent ? "#E6F0D3" : "#EDEBE0"),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(6, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = text, FontSize = 10.5, FontWeight = FontWeight.SemiBold,
                Foreground = ThemeManager.BrushFor(accent ? "#5E8C2C" : "#5A5A4E")
            }
        };
    }

    private void RefreshProfilesUi()
    {
        if (ProfileListPanel is null) return;
        ProfileListPanel.Children.Clear();
        for (var index = 0; index < _settings.Profiles.Count; index++)
        {
            if (index > 0)
                ProfileListPanel.Children.Add(new Border { Height = 1, Background = ThemeManager.BrushFor("#EDEBE0") });
            ProfileListPanel.Children.Add(CreateProfileCard(_settings.Profiles[index]));
        }
    }

    private Border CreateProfileCard(OllamaProfile profile)
    {
        var runtime = RuntimeFor(profile.Id);
        var runtimeExisted = _profileRuntimes.ContainsKey(profile.Id);
        var dotColor = runtime.Reachable switch { true => "#5E8C2C", false => "#B04637", _ => "#B3B1A2" };

        var card = new Border { Padding = new Thickness(0, 10, 0, 10) };

        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var left = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(new Border
        {
            Width = 8, Height = 8, CornerRadius = new CornerRadius(4),
            Background = ThemeManager.BrushFor(dotColor), VerticalAlignment = VerticalAlignment.Center
        });
        titleRow.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(profile.Name) ? Loc.T("Settings.ProfileFallbackName") : profile.Name,
            FontSize = 14, FontWeight = FontWeight.Bold, Foreground = ThemeManager.BrushFor("#1B1B16"),
            VerticalAlignment = VerticalAlignment.Center
        });
        titleRow.Children.Add(CreateProfileBadge(profile.IsCloud ? Loc.T("Settings.ProfileBadgeCloud") : Loc.T("Settings.ProfileBadgeLocal"), false));
        if (profile.IsEnabled) titleRow.Children.Add(CreateProfileBadge(Loc.T("Settings.ProfileBadgeEnabled"), true));
        left.Children.Add(titleRow);

        left.Children.Add(new TextBlock
        {
            Text = FormatProfileAddress(profile), FontSize = 12, Foreground = ThemeManager.BrushFor("#5A5A4E"),
            Margin = new Thickness(15, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis
        });
        if (runtimeExisted && !string.IsNullOrWhiteSpace(runtime.Status))
        {
            left.Children.Add(new TextBlock
            {
                Text = runtime.Status, FontSize = 11,
                Foreground = ThemeManager.BrushFor(runtime.Reachable == true ? "#5E8C2C" : runtime.Reachable == false ? "#B04637" : "#7A7A6E"),
                Margin = new Thickness(15, 0, 0, 0), TextWrapping = TextWrapping.Wrap
            });
        }
        layout.Children.Add(left);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        var test = new Button { Content = Loc.T("Settings.ProfileTest"), FontSize = 11, Padding = new Thickness(8, 4), VerticalAlignment = VerticalAlignment.Center };
        test.Classes.Add("ghost");
        test.Click += async (_, _) => await TestProfileFromCardAsync(profile);
        actions.Children.Add(test);

        var toggle = new ToggleSwitch { IsChecked = profile.IsEnabled, VerticalAlignment = VerticalAlignment.Center };
        toggle.Classes.Add("option");
        toggle.IsCheckedChanged += async (_, _) => await ToggleProfileEnabledAsync(profile, toggle);
        actions.Children.Add(toggle);

        var edit = new Button { Content = new Avalonia.Controls.Shapes.Path
        {
            Width = 14, Height = 14, Stretch = Stretch.Uniform, Stroke = ThemeManager.BrushFor("#5A5A4E"),
            StrokeThickness = 1.7, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Data = TryGetGeometry("IconCapInsert")
        }, Padding = new Thickness(5), Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        edit.Classes.Add("composerAction");
        ToolTip.SetTip(edit, Loc.T("Settings.ProfileEdit"));
        edit.Click += (_, _) => OpenEditProfile(profile);
        actions.Children.Add(edit);

        var remove = new Button { Content = new Avalonia.Controls.Shapes.Path
        {
            Width = 12, Height = 12, Stretch = Stretch.Uniform, Stroke = ThemeManager.BrushFor("#B04637"),
            StrokeThickness = 1.8, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Data = TryGetGeometry("IconClose")
        }, Padding = new Thickness(5), Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        remove.Classes.Add("composerAction");
        ToolTip.SetTip(remove, Loc.T("Settings.ProfileRemove"));
        remove.Click += async (_, _) => await DeleteProfileAsync(profile);
        actions.Children.Add(remove);

        Grid.SetColumn(actions, 1);
        layout.Children.Add(actions);
        card.Child = layout;
        return card;
    }

    private async Task ToggleProfileEnabledAsync(OllamaProfile profile, ToggleSwitch toggle)
    {
        var enabled = toggle.IsChecked == true;
        if (enabled == profile.IsEnabled) return;
        if (!enabled && _settings.Profiles.Count(item => item.IsEnabled) <= 1)
        {
            toggle.IsChecked = true;
            ShowSettingsStatus(Loc.T("Settings.ProfileAtLeastOne"), true);
            return;
        }
        profile.Enabled = enabled;
        try { SettingsStore.Save(_settings.Clone()); } catch { }
        ShowSettingsStatus(enabled ? Loc.T("Settings.ProfileEnabled", profile.Name) : Loc.T("Settings.ProfileDisabled", profile.Name), false);
        RefreshProfilesUi();
        RefreshModelOverridesUi();
        await RefreshModelsAsync();
    }

    private async Task<(bool Ok, string Message)> TestProfileConfigurationAsync(OllamaProfile profile)
    {
        try
        {
            var models = await ClientFor(profile).GetModelsAsync(GetBaseAddressFor(profile));
            return (true, models.Count == 0 ? Loc.T("Settings.ProfileConnected") : Loc.T("Settings.ProfileConnectedCount", models.Count));
        }
        catch (Exception exception)
        {
            var text = profile.IsCloud ? DescribeOllamaError(exception) : exception.Message;
            return (false, Loc.T("Settings.ProfileConnectionError", text));
        }
    }

    private async Task TestProfileFromCardAsync(OllamaProfile profile)
    {
        var runtime = RuntimeFor(profile.Id);
        runtime.Status = Loc.T("Settings.ProfileTestCard");
        runtime.Reachable = null;
        RefreshProfilesUi();
        var result = await TestProfileConfigurationAsync(profile);
        runtime.Reachable = result.Ok;
        runtime.Status = result.Message;
        RefreshProfilesUi();
        ShowSettingsStatus($"{profile.Name}: {result.Message}", !result.Ok);
    }

    private void UpdateProfileFormVisibility()
    {
        if (ProfileLocalPanel is null) return;
        var isCloud = ProfileTypePicker.SelectedIndex == 1;
        ProfileLocalPanel.IsVisible = !isCloud;
        ProfileCloudPanel.IsVisible = isCloud;
        ProfileAddressRow.IsVisible = !isCloud && ProfileDefaultToggle.IsChecked != true;
        var editing = _editingProfileId is Guid id ? _settings.FindProfile(id) : null;
        var hasSavedKey = editing?.IsCloud == true && !string.IsNullOrWhiteSpace(editing.ApiKey);
        ProfileApiKeyInput.PlaceholderText = hasSavedKey
            ? Loc.T("Settings.ProfileApiKeyKeepPlaceholder")
            : Loc.T("Settings.ProfileApiKeyPlaceholder");
        ProfileApiKeyHint.Text = hasSavedKey
            ? Loc.T("Settings.ProfileApiKeyKeepHint")
            : Loc.T("Settings.ProfileApiKeyHint");
        ProfileFormHint.Text = isCloud
            ? Loc.T("Settings.ProfileCloudHint")
            : Loc.T("Settings.ProfileFormHint");
    }

    private void OpenProfileForm(Guid? editingProfileId)
    {
        _editingProfileId = editingProfileId;
        var profile = editingProfileId is Guid id ? _settings.FindProfile(id) : null;
        ProfileFormTitle.Text = profile is null ? Loc.T("Settings.ProfileAddTitle") : Loc.T("Settings.ProfileEditTitle");
        ProfileNameInput.Text = profile?.Name ?? string.Empty;
        ProfileTypePicker.SelectedIndex = profile?.IsCloud == true ? 1 : 0;
        ProfileDefaultToggle.IsChecked = profile is null || (!profile.IsCloud && profile.UseDefaultServer);
        ProfileAddressInput.Text = profile is null ? "http://localhost:11434" : FormatProfileAddress(profile);
        ProfileApiKeyInput.Text = string.Empty;
        ProfileShowApiKeyCheck.IsChecked = false;
        ProfileApiKeyInput.PasswordChar = '●';
        ProfileFormStatusText.IsVisible = false;
        ProfileFormPanel.IsVisible = true;
        UpdateProfileFormVisibility();
        ProfileNameInput.Focus();
        ProfileFormPanel.BringIntoView();
    }

    private void AddProfile_Click(object? sender, RoutedEventArgs e) => OpenProfileForm(null);

    private void OpenEditProfile(OllamaProfile profile) => OpenProfileForm(profile.Id);

    private void ProfileCancel_Click(object? sender, RoutedEventArgs e)
    {
        _editingProfileId = null;
        ProfileFormPanel.IsVisible = false;
        ProfileFormStatusText.IsVisible = false;
    }

    private bool TryBuildProfileFromForm(out OllamaProfile profile, out string error)
    {
        profile = _editingProfileId is Guid id ? _settings.FindProfile(id)?.Clone() ?? new OllamaProfile() : new OllamaProfile();
        error = string.Empty;
        var name = (ProfileNameInput.Text ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            error = Loc.T("Settings.ProfileNameRequired");
            return false;
        }
        var isCloud = ProfileTypePicker.SelectedIndex == 1;
        profile.Name = name;
        profile.Enabled ??= true;
        if (isCloud)
        {
            var typedKey = (ProfileApiKeyInput.Text ?? string.Empty).Trim();
            var keepExistingKey = _editingProfileId is not null && profile.IsCloud && typedKey.Length == 0;
            profile.IsCloud = true;
            profile.UseDefaultServer = false;
            profile.Scheme = Uri.UriSchemeHttps;
            profile.Host = "ollama.com";
            profile.Port = 443;
            profile.ApiKey = keepExistingKey ? profile.ApiKey : typedKey;
            return true;
        }

        profile.IsCloud = false;
        profile.ApiKey = string.Empty;
        profile.UseDefaultServer = ProfileDefaultToggle.IsChecked == true;
        if (profile.UseDefaultServer)
        {
            profile.Scheme = AppSettings.DefaultScheme;
            profile.Host = AppSettings.DefaultHost;
            profile.Port = AppSettings.DefaultPort;
            return true;
        }
        if (!TryParseProfileAddress(ProfileAddressInput.Text, out var scheme, out var host, out var port, out error)) return false;
        profile.Scheme = scheme;
        profile.Host = host;
        profile.Port = port;
        return true;
    }

    private void ProfileSave_Click(object? sender, RoutedEventArgs e)
    {
        if (!TryBuildProfileFromForm(out var profile, out var error))
        {
            ShowProfileFormStatus(error, true);
            return;
        }
        var isNew = _editingProfileId is null;
        if (isNew)
        {
            profile.Id = Guid.NewGuid();
            profile.Enabled = true;
            _settings.Profiles.Add(profile);
            if (_settings.ActiveProfileId is null) _settings.ActiveProfileId = profile.Id;
        }
        else
        {
            var index = _settings.Profiles.FindIndex(item => item.Id == profile.Id);
            if (index >= 0) _settings.Profiles[index] = profile;
        }
        try { SettingsStore.Save(_settings.Clone()); } catch (Exception exception) { ShowProfileFormStatus(Loc.T("Settings.SaveFailed", exception.Message), true); return; }
        _editingProfileId = null;
        ProfileFormPanel.IsVisible = false;
        ProfileFormStatusText.IsVisible = false;
        ShowSettingsStatus(isNew ? Loc.T("Settings.ProfileAdded", profile.Name) : Loc.T("Settings.ProfileSaved", profile.Name), false);
        RefreshProfilesUi();
        RefreshModelOverridesUi();
        _ = RefreshModelsAsync();
    }

    private async void ProfileTest_Click(object? sender, RoutedEventArgs e)
    {
        if (!TryBuildProfileFromForm(out var profile, out var error))
        {
            ShowProfileFormStatus(error, true);
            return;
        }
        ProfileTestButton.IsEnabled = false;
        ShowProfileFormStatus(Loc.T("Settings.ProfileTesting"), false);
        try
        {
            var result = await TestProfileConfigurationAsync(profile);
            ShowProfileFormStatus(result.Message, !result.Ok);
        }
        finally
        {
            ProfileTestButton.IsEnabled = true;
        }
    }

    private void ShowProfileFormStatus(string message, bool isError)
    {
        ProfileFormStatusText.Text = message;
        ProfileFormStatusText.Foreground = ThemeManager.BrushFor(isError ? "#A8402F" : "#5E8C2C");
        ProfileFormStatusText.IsVisible = true;
    }

    private async Task DeleteProfileAsync(OllamaProfile profile)
    {
        if (_settings.Profiles.Count <= 1)
        {
            await DialogService.ShowAsync(this, Loc.T("Settings.ProfileDeleteOnly"), Loc.T("Settings.Category.Profiles"));
            return;
        }
        if (!await DialogService.ConfirmAsync(this, Loc.T("Settings.ProfileDeleteConfirm", profile.Name), Loc.T("Settings.ProfileDeleteTitle"))) return;
        _settings.Profiles.RemoveAll(item => item.Id == profile.Id);
        _profileRuntimes.Remove(profile.Id);
        if (_editingProfileId == profile.Id)
        {
            _editingProfileId = null;
            ProfileFormPanel.IsVisible = false;
        }
        if (!_settings.Profiles.Any(item => item.IsEnabled)) _settings.Profiles[0].Enabled = true;
        if (_settings.DefaultModelProfileId == profile.Id)
        {
            _settings.DefaultModelProfileId = null;
            _settings.DefaultModel = string.Empty;
        }
        if (_settings.ActiveProfileId == profile.Id) _settings.ActiveProfileId = _settings.Profiles[0].Id;
        try { SettingsStore.Save(_settings.Clone()); } catch { }
        ShowSettingsStatus(Loc.T("Settings.ProfileDeleted", profile.Name), false);
        RefreshProfilesUi();
        RefreshModelOverridesUi();
        await RefreshModelsAsync();
    }

    private static readonly int?[] DefaultNumCtxValues = [null, 4096, 8192, 16384, 32768, 65536, 131072];

    private void LoadGenerationControls()
    {
        _loadingGenerationUi = true;
        var def = _settings.GenerationDefaults;
        var index = Array.FindIndex(DefaultNumCtxValues, value => value == def.NumCtx);
        DefaultNumCtxPicker.SelectedIndex = index >= 0 ? index : 0;
        DefaultTemperatureBox.Text = def.Temperature?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        DefaultTopPBox.Text = def.TopP?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        DefaultTopKBox.Text = def.TopK?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        DefaultSeedBox.Text = def.Seed?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        _loadingGenerationUi = false;
        RefreshModelOverridesUi();
    }

    private static bool TryParseOptionalDouble(string? text, out double? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)) { value = parsed; return true; }
        return false;
    }

    private static bool TryParseOptionalInt(string? text, out int? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) { value = parsed; return true; }
        return false;
    }

    private void SaveGenerationDefaults_Click(object? sender, RoutedEventArgs e)
    {
        if (!TryParseOptionalDouble(DefaultTemperatureBox.Text, out var temperature) ||
            !TryParseOptionalDouble(DefaultTopPBox.Text, out var topP) ||
            !TryParseOptionalInt(DefaultTopKBox.Text, out var topK) ||
            !TryParseOptionalInt(DefaultSeedBox.Text, out var seed))
        {
            ShowSettingsStatus(Loc.T("Settings.InvalidDefaults"), true);
            return;
        }
        var numCtx = DefaultNumCtxPicker.SelectedIndex >= 0 && DefaultNumCtxPicker.SelectedIndex < DefaultNumCtxValues.Length
            ? DefaultNumCtxValues[DefaultNumCtxPicker.SelectedIndex] : null;
        _settings.GenerationDefaults = new GenerationOptions
        {
            NumCtx = numCtx, Temperature = temperature, TopP = topP, TopK = topK, Seed = seed
        };
        try
        {
            SettingsStore.Save(_settings.Clone());
            ShowSettingsStatus(Loc.T("Settings.DefaultsSaved"), false);
        }
        catch (Exception exception) { ShowSettingsStatus(Loc.T("Settings.SaveFailed", exception.Message), true); }
        RefreshModelOverridesUi();
        UpdateContextRing();
    }

    private static string DescribeOptions(GenerationOptions options)
    {
        var parts = new List<string>();
        if (options.NumCtx is { } ctx) parts.Add(Loc.T("Settings.DescribeContext", ctx));
        if (options.Temperature is { } temp) parts.Add($"Temp {temp.ToString("0.##", CultureInfo.InvariantCulture)}");
        if (options.TopP is { } topP) parts.Add($"top_p {topP.ToString("0.##", CultureInfo.InvariantCulture)}");
        if (options.TopK is { } topK) parts.Add($"top_k {topK}");
        if (options.Seed is { } seed) parts.Add($"seed {seed}");
        if (options.RepeatPenalty is { } repeat) parts.Add($"rep {repeat.ToString("0.##", CultureInfo.InvariantCulture)}");
        if (options.NumPredict is { } predict) parts.Add(Loc.T("Settings.DescribeMax", predict));
        return parts.Count == 0 ? "Auto (Ollama)" : string.Join(" · ", parts);
    }

    private static string ModelKeyFor(Guid profileId, string model) => $"{profileId:N}|{model.Trim()}";

    private static bool TrySplitModelKey(string key, out Guid profileId, out string model)
    {
        profileId = Guid.Empty;
        model = string.Empty;
        var separator = key.IndexOf('|');
        if (separator <= 0 || separator >= key.Length - 1) return false;
        if (!Guid.TryParseExact(key[..separator], "N", out profileId)) return false;
        model = key[(separator + 1)..].Trim();
        return model.Length > 0;
    }

    private HashSet<string> BuildFavoriteKeys()
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in _settings.Profiles)
            foreach (var favorite in profile.FavoriteModels)
                if (!string.IsNullOrWhiteSpace(favorite)) keys.Add(ModelKeyFor(profile.Id, favorite));
        return keys;
    }

    private ModelChoice? FindAvailableChoice(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        return _availableModels.FirstOrDefault(choice => string.Equals(choice.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    private string DefaultModelKey()
    {
        if (_settings.DefaultModelProfileId is not Guid profileId || string.IsNullOrWhiteSpace(_settings.DefaultModel))
            return string.Empty;
        return ModelKeyFor(profileId, _settings.DefaultModel);
    }

    private string DefaultModelUnavailableLabel()
    {
        if (_settings.DefaultModelProfileId is not Guid profileId || string.IsNullOrWhiteSpace(_settings.DefaultModel))
            return string.Empty;
        var profile = _settings.FindProfile(profileId);
        return Loc.T("Settings.ProfileUnavailable", _settings.DefaultModel, profile?.Name ?? Loc.T("Settings.ProfileFallbackProfile"));
    }

    private ModelChoice? ResolveDefaultChoice()
    {
        if (_availableModels.Count == 0) return null;
        var defaultKey = DefaultModelKey();
        if (defaultKey.Length > 0)
        {
            var saved = FindAvailableChoice(defaultKey);
            if (saved is not null) return saved;
        }
        var favorites = BuildFavoriteKeys();
        var favorite = _availableModels.FirstOrDefault(choice => favorites.Contains(choice.Key));
        return favorite ?? _availableModels[0];
    }

    private ModelChoice? ResolvePreferredChoice(ChatSession chat)
    {
        if (_availableModels.Count == 0) return null;
        if (!string.IsNullOrWhiteSpace(chat.LastModel))
        {
            if (chat.LastProfileId is Guid profileId)
            {
                var exact = FindAvailableChoice(ModelKeyFor(profileId, chat.LastModel));
                if (exact is not null) return exact;
            }
            else
            {
                var legacy = _availableModels.FirstOrDefault(choice => string.Equals(choice.Model, chat.LastModel, StringComparison.OrdinalIgnoreCase));
                if (legacy is not null) return legacy;
            }
        }
        return ResolveDefaultChoice();
    }

    private async Task ApplyModelForCurrentChatAsync()
    {
        if (_isLoadingModels) return;
        var selected = ResolvePreferredChoice(_activeChat);
        ModelPicker.SetSelectedKeySilently(selected?.Key);
        if (selected is not null) await RefreshSelectedModelCapabilitiesAsync();
        else RenderCapabilityIndicators([]);
        UpdateContextRing();
    }

    private void RefreshModelOverridesUi()
    {
        if (OverrideModelPicker is null || DefaultModelPicker is null) return;
        var favorites = BuildFavoriteKeys();
        var models = _availableModels.ToList();

        _loadingGenerationUi = true;
        DefaultModelPicker.SetModels(models, favorites);
        var defaultKey = DefaultModelKey();
        DefaultModelPicker.SetSelectedKeySilently(defaultKey.Length == 0 ? null : defaultKey, DefaultModelUnavailableLabel());

        OverrideModelPicker.SetModels(models, favorites);
        if (FindAvailableChoice(_overrideSelectedKey) is null)
            _overrideSelectedKey = models.FirstOrDefault()?.Key;
        OverrideModelPicker.SetSelectedKeySilently(_overrideSelectedKey);
        _loadingGenerationUi = false;

        RefreshOverrideSummaryAndList();
    }

    private void DefaultModelPicker_SelectedChanged(object? sender, EventArgs e)
    {
        if (_loadingGenerationUi) return;
        var choice = DefaultModelPicker.SelectedChoice;
        _settings.DefaultModelProfileId = choice is null || !Guid.TryParseExact(choice.ProfileId, "N", out var profileId) ? null : profileId;
        _settings.DefaultModel = choice?.Model ?? string.Empty;
        try { SettingsStore.Save(_settings.Clone()); } catch { }
        if (!_isBusy && _activeChat.Messages.Count == 0)
        {
            _activeChat.LastModel = null;
            _activeChat.LastProfileId = null;
            var selected = ResolveDefaultChoice();
            ModelPicker.SetSelectedKeySilently(selected?.Key);
            _ = RefreshSelectedModelCapabilitiesAsync();
            UpdateContextRing();
        }
    }

    private void OverrideModelPicker_SelectedChanged(object? sender, EventArgs e)
    {
        if (_loadingGenerationUi) return;
        _overrideSelectedKey = OverrideModelPicker.SelectedKey;
        RefreshOverrideSummaryAndList();
    }

    private void ModelPicker_FavoritesChanged(object? sender, EventArgs e)
    {
        var source = sender as ModelPickerControl;
        var favoriteKeys = new HashSet<string>(source?.FavoriteKeys ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        var availableByProfile = _availableModels.GroupBy(choice => choice.ProfileId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Select(choice => choice.Model).ToList(), StringComparer.OrdinalIgnoreCase);
        foreach (var profile in _settings.Profiles)
        {
            var pid = profile.Id.ToString("N");
            var loaded = availableByProfile.TryGetValue(pid, out var names) ? names : [];
            // Ulubione modeli chwilowo niedostępnych zachowujemy; dla wczytanych modeli bierzemy aktualny stan pickera.
            var kept = profile.FavoriteModels
                .Where(model => !loaded.Contains(model, StringComparer.OrdinalIgnoreCase))
                .ToList();
            var current = _availableModels
                .Where(choice => string.Equals(choice.ProfileId, pid, StringComparison.OrdinalIgnoreCase) && favoriteKeys.Contains(choice.Key))
                .Select(choice => choice.Model);
            profile.FavoriteModels = kept.Concat(current).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        var keys = BuildFavoriteKeys();
        foreach (var picker in new[] { ModelPicker, DefaultModelPicker, OverrideModelPicker })
        {
            if (!ReferenceEquals(picker, source)) picker.SetFavorites(keys);
        }
        try { SettingsStore.Save(_settings.Clone()); } catch { }
    }

    private void RefreshOverrideSummaryAndList()
    {
        if (OverrideSummaryText is null || OverriddenModelsPanel is null) return;
        var choice = FindAvailableChoice(_overrideSelectedKey);
        var hasSelection = choice is not null;
        EditOverrideButton.IsEnabled = hasSelection;
        var key = hasSelection ? _overrideSelectedKey! : string.Empty;
        GenerationOptions? custom = null;
        if (hasSelection) _settings.ModelOverrides.TryGetValue(key, out custom);

        if (!hasSelection)
        {
            OverrideSummaryText.Text = _availableModels.Count == 0
                ? Loc.T("Settings.OverridesNoModels")
                : Loc.T("Settings.OverrideSelectModel");
            OverrideSummaryText.Foreground = ThemeManager.BrushFor("#7A7A6E");
            ClearOverrideButton.IsVisible = false;
        }
        else if (custom is null)
        {
            var profileId = Guid.ParseExact(choice!.ProfileId, "N");
            OverrideSummaryText.Text = Loc.T("Settings.OverrideInherits", choice.Model, choice.ProfileName, DescribeOptions(_settings.ResolveModelOptions(profileId, choice.Model)));
            OverrideSummaryText.Foreground = ThemeManager.BrushFor("#7A7A6E");
            ClearOverrideButton.IsVisible = false;
        }
        else
        {
            OverrideSummaryText.Text = Loc.T("Settings.OverrideOverridden", choice!.Model, choice.ProfileName, DescribeOptions(custom));
            OverrideSummaryText.Foreground = ThemeManager.BrushFor("#5E8C2C");
            ClearOverrideButton.IsVisible = true;
        }

        var entries = _settings.ModelOverrides
            .Select(pair =>
            {
                TrySplitModelKey(pair.Key, out var profileId, out var model);
                var profile = _settings.FindProfile(profileId);
                return (Key: pair.Key, Model: model, ProfileId: profileId, ProfileName: profile?.Name ?? Loc.T("Settings.ProfileDeletedLabel"), IsCloud: profile?.IsCloud == true, Options: pair.Value);
            })
            .OrderBy(entry => entry.ProfileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Model, StringComparer.OrdinalIgnoreCase)
            .ToList();
        OverridesExpanderButton.Content = Loc.T("Settings.OverriddenModels", _overridesExpanded ? "▾" : "▸", entries.Count);
        OverriddenModelsScroll.IsVisible = _overridesExpanded;
        OverriddenModelsPanel.Children.Clear();
        if (entries.Count == 0)
        {
            OverriddenModelsPanel.Children.Add(new TextBlock
            {
                Text = Loc.T("Settings.OverridesEmpty"),
                FontSize = 12, Foreground = ThemeManager.BrushFor("#7A7A6E"), TextWrapping = TextWrapping.Wrap
            });
            return;
        }
        foreach (var entry in entries)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 6 };
            var info = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock
            {
                Text = $"{entry.Model} — {entry.ProfileName}", FontSize = 12, FontWeight = FontWeight.SemiBold,
                Foreground = ThemeManager.BrushFor("#1B1B16"), TextTrimming = TextTrimming.CharacterEllipsis
            });
            info.Children.Add(new TextBlock
            {
                Text = DescribeOptions(entry.Options), FontSize = 11,
                Foreground = ThemeManager.BrushFor("#7A7A6E"), TextTrimming = TextTrimming.CharacterEllipsis
            });
            row.Children.Add(info);

            var captured = entry;
            var edit = new Button { Content = Loc.T("Common.Edit"), FontSize = 11, Padding = new Thickness(8, 3) };
            edit.Classes.Add("ghost");
            edit.Click += async (_, _) =>
            {
                _overrideSelectedKey = captured.Key;
                OverrideModelPicker.SetSelectedKeySilently(captured.Key, FindAvailableChoice(captured.Key) is null ? Loc.T("Settings.OverrideUnavailable", captured.Model, captured.ProfileName) : null);
                RefreshOverrideSummaryAndList();
                await EditModelOverrideAsync(captured.ProfileId, captured.Model, captured.ProfileName);
            };
            Grid.SetColumn(edit, 1);
            row.Children.Add(edit);

            var remove = new Button { Content = Loc.T("Common.Remove"), FontSize = 11, Padding = new Thickness(8, 3) };
            remove.Classes.Add("ghost");
            remove.Click += (_, _) =>
            {
                _settings.ModelOverrides.Remove(captured.Key);
                try { SettingsStore.Save(_settings.Clone()); } catch { }
                RefreshOverrideSummaryAndList();
                UpdateContextRing();
            };
            Grid.SetColumn(remove, 2);
            row.Children.Add(remove);
            OverriddenModelsPanel.Children.Add(row);
        }
    }

    private async void EditModelOverride_Click(object? sender, RoutedEventArgs e)
    {
        var choice = FindAvailableChoice(_overrideSelectedKey);
        if (choice is null || !Guid.TryParseExact(choice.ProfileId, "N", out var profileId)) return;
        await EditModelOverrideAsync(profileId, choice.Model, choice.ProfileName);
    }

    private void ClearModelOverride_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_overrideSelectedKey)) return;
        _settings.ModelOverrides.Remove(_overrideSelectedKey);
        try { SettingsStore.Save(_settings.Clone()); } catch { }
        RefreshOverrideSummaryAndList();
        UpdateContextRing();
    }

    private void OverridesExpander_Click(object? sender, RoutedEventArgs e)
    {
        _overridesExpanded = !_overridesExpanded;
        RefreshOverrideSummaryAndList();
    }

    private async Task EditModelOverrideAsync(Guid profileId, string model, string profileName)
    {
        var key = _settings.ModelOverrideKey(profileId, model);
        _settings.ModelOverrides.TryGetValue(key, out var custom);
        var inherited = _settings.GenerationDefaults.Clone();
        var result = await ModelSettingsDialog.ShowAsync(this, $"{model} — {profileName}", custom, inherited);
        if (result is null) return;
        var isEmpty = result.NumCtx is null && result.Temperature is null && result.TopP is null &&
                      result.TopK is null && result.Seed is null && result.RepeatPenalty is null && result.NumPredict is null;
        if (isEmpty) _settings.ModelOverrides.Remove(key);
        else _settings.ModelOverrides[key] = result;
        try { SettingsStore.Save(_settings.Clone()); } catch { }
        RefreshModelOverridesUi();
        UpdateContextRing();
    }

    private void ApplyMessageDisplayOptions()
    {
        _settings.ShowMessageTime = ShowMessageTimeCheck.IsChecked == true;
        _settings.ShowMessageStats = ShowMessageStatsCheck.IsChecked == true;
        _settings.ShowMessageStatsTooltip = ShowMessageStatsTooltipCheck.IsChecked == true;
        try { SettingsStore.Save(_settings.Clone()); } catch { }
        RenderChatMessages(_activeChat);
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
            ShowSettingsStatus(Loc.T("Settings.ThemeSaveFailed", exception.Message), true);
        }
    }

    private void ThemeManager_ThemeChanged(object? sender, EventArgs e)
    {
        ApplyThemeToWindow();
        UpdateContextRing();
        ModelPicker.RefreshTheme();
        DefaultModelPicker.RefreshTheme();
        OverrideModelPicker.RefreshTheme();
        RefreshProfilesUi();
        RefreshModelOverridesUi();
        if (ModelPicker.SelectedKey is string key && _capabilitiesByModel.TryGetValue(key, out var capabilities))
            RenderCapabilityIndicators(capabilities);
        if (_conversation.Count > 0)
            RenderChatMessages(_activeChat);
    }

    private void ApplyThemeToWindow()
    {
        Classes.Set("modern", ThemeManager.IsModern);
        Classes.Set("retro", !ThemeManager.IsModern);
        Classes.Set("noir", ThemeManager.IsNoir);

        // Ikona okna i grafiki wewnątrz aplikacji podążają za rodziną motywu.
        Icon = ThemeManager.WindowIcon;
        var logo = ThemeManager.IsModern ? ModernLogo.Value : RetroLogo.Value;
        WelcomeLogo.Source = logo;
        AboutLogo.Source = logo;
        BrandIcon.Source = logo;
        ModelPicker.BrandIcon = logo;
    }

    private void SetThemeIcon(Avalonia.Controls.Shapes.Path icon, string geometryKey)
    {
        icon.Data = TryGetGeometry(geometryKey);
        var brush = ThemeManager.BrushFor("#5E8C2C");
        icon.Fill = Brushes.Transparent;
        icon.Stroke = brush;
        icon.StrokeThickness = 1.7;
        icon.StrokeLineCap = PenLineCap.Round;
        icon.StrokeJoin = PenLineJoin.Round;
    }

    private void ApplySavedWindowSize()
    {
        WindowStartupLocation = WindowStartupLocation.Manual;
        if (_settings.WindowWidth is { } width && width >= MinWidth && width <= 10000) Width = width;
        if (_settings.WindowHeight is { } height && height >= MinHeight && height <= 10000) Height = height;
        FitWindowToWorkArea(center: true);
        Opened += (_, _) => FitWindowToWorkArea(center: true);
        Screens.Changed += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (WindowState == WindowState.Normal) FitWindowToWorkArea(center: true);
        });
    }

    /// <summary>
    /// Klamruje rozmiar i pozycję okna do obszaru roboczego ekranu w DIP, uwzględniając skalowanie DPI.
    /// Bez tego na Surface Go 2 (150%) pasek tytułu mógłby znaleźć się poza ekranem.
    /// </summary>
    private void FitWindowToWorkArea(bool center)
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null) return;
        var desiredWidth = Width > 0 ? Width : 1440;
        var desiredHeight = Height > 0 ? Height : 920;
        var fitted = WindowBounds.FitToWorkArea(desiredWidth, desiredHeight, MinWidth, MinHeight, screen.WorkingArea, screen.Scaling);
        Width = fitted.Width;
        Height = fitted.Height;
        if (center) Position = fitted.Position;
    }

    /// <summary>Odczytuje wartości z kontrolek ogólnych (profile zapisują się od razu w swoich akcjach).</summary>
    private AppSettings ReadSettingsFromControls()
    {
        var settings = _settings.Clone();
        settings.Nickname = (NicknameInput.Text ?? string.Empty).Trim();
        settings.Theme = ThemeManager.Normalize((ThemePicker.SelectedItem as ComboBoxItem)?.Content?.ToString());
        settings.ShowMessageTime = ShowMessageTimeCheck.IsChecked == true;
        settings.ShowMessageStats = ShowMessageStatsCheck.IsChecked == true;
        settings.ShowMessageStatsTooltip = ShowMessageStatsTooltipCheck.IsChecked == true;
        return settings;
    }

    private void PersistSettings(bool silent)
    {
        try
        {
            var settings = ReadSettingsFromControls();
            if (WindowState == WindowState.Normal)
            {
                settings.WindowWidth = Bounds.Width;
                settings.WindowHeight = Bounds.Height;
            }
            else
            {
                settings.WindowWidth = _settings.WindowWidth;
                settings.WindowHeight = _settings.WindowHeight;
            }
            _settings = settings.Clone();
            SettingsStore.Save(settings);
        }
        catch (Exception) when (silent)
        {
            // Zapis konfiguracji nie może blokować zamknięcia aplikacji.
        }
    }

    private static string DescribeOllamaError(Exception exception)
    {
        if (exception is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden })
            return Loc.T("Error.CloudAuth");
        var text = exception.Message;
        if (text.Contains("401", StringComparison.Ordinal) || text.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase))
            return Loc.T("Error.CloudAuth");
        return text;
    }

    private void ShowSettingsStatus(string message, bool isError)
    {
        if (SettingsStatusText is null) return;
        SettingsStatusText.Text = message;
        SettingsStatusText.Foreground = ThemeManager.BrushFor(isError ? "#A8402F" : "#5E8C2C");
        SettingsStatusText.IsVisible = true;
    }

    private void HideSettingsStatus()
    {
        if (SettingsStatusText is not null) SettingsStatusText.IsVisible = false;
    }

    private async void SaveSettings_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            PersistSettings(silent: false);
            ShowSettingsStatus(Loc.T("Settings.SettingsSaved"), false);
        }
        catch (Exception exception)
        {
            ShowSettingsStatus(Loc.T("Settings.SettingsSaveFailed", exception.Message), true);
            return;
        }
        await RefreshModelsAsync();
    }

    private string UserDisplayName =>
        string.IsNullOrWhiteSpace(_settings.NormalizedNickname) ? Loc.T("Message.You") : _settings.NormalizedNickname;

    // ----- Rozmowy -----

    private void NewChat_Click(object? sender, RoutedEventArgs e)
    {
        if (_newChatLongPressTriggered)
        {
            _newChatLongPressTriggered = false;
            return;
        }
        StartNewChat();
    }

    private void StartNewChat() => StartNewChatCore(false);

    private void StartPrivateChatFromUi(bool enabled) => StartNewChatCore(enabled);

    private void StartNewChatCore(bool privateMode)
    {
        _conversation.Clear();
        SetPrivateMode(privateMode);
        _activeChat = new ChatSession { Title = _isPrivateMode ? Loc.T("Chat.PrivateTitle") : Loc.T("Chat.NewTitle") };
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
        SetChatTitlebarVisible(true);
        SetComposerMode(false);
        UpdateFolderUi();
        WelcomeDescription.Text = _isPrivateMode
            ? Loc.T("Welcome.PrivateDescription")
            : Loc.T("Welcome.StartDescription");
        _ = ApplyModelForCurrentChatAsync();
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

        // W rozmowie pasek folderu/kolejki jest pływający nad treścią (bez odbierania miejsca wiadomościom).
        if (conversation)
        {
            while (WelcomeFloatingInfoHost.Children.Count > 0)
            {
                var child = WelcomeFloatingInfoHost.Children[0];
                WelcomeFloatingInfoHost.Children.RemoveAt(0);
                ChatFloatingInfoHost.Children.Add(child);
            }
        }
        else
        {
            while (ChatFloatingInfoHost.Children.Count > 0)
            {
                var child = ChatFloatingInfoHost.Children[0];
                ChatFloatingInfoHost.Children.RemoveAt(0);
                WelcomeFloatingInfoHost.Children.Add(child);
            }
        }
        ChatFloatingInfoHost.IsVisible = conversation;
        UpdateMessagesBottomPadding();
    }

    private void UpdateMessagesBottomPadding()
    {
        if (MessagesContent is null) return;
        var hasFloating = _conversation.Count > 0 && (FolderBar.IsVisible || QueuePanel.IsVisible);
        var top = _conversation.Count > 0 ? 38 : 0;
        MessagesContent.Margin = new Thickness(34, top, 34, hasFloating ? 58 : 26);
    }

    private void SetPrivateMode(bool enabled)
    {
        _isPrivateMode = enabled;
        ChatView.Classes.Set("private", enabled);
        ThemeManager.SetNoir(enabled);
    }

    private async void ExportHistory_Click(object? sender, RoutedEventArgs e)
    {
        if (_isBusy) { await DialogService.ShowAsync(this, Loc.T("History.Busy"), Loc.T("History.ExportTitle")); return; }
        if (_chats.Count == 0) { await DialogService.ShowAsync(this, Loc.T("History.ExportEmpty"), Loc.T("History.ExportTitle")); return; }
        try
        {
            var choose = await DialogService.ChooseAsync(
                this, Loc.T("History.ExportTitle"),
                Loc.T("History.ExportDescription", _chats.Count),
                Loc.T("History.ExportJson"), Loc.T("Common.Cancel"));
            if (choose != "primary") return;
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Loc.T("History.ExportDialogTitle"),
                SuggestedFileName = $"PromptLama-{Loc.T("History.ExportFilePrefix")}-{DateTime.Now:yyyyMMdd-HHmm}.json",
                DefaultExtension = "json",
                FileTypeChoices = [new FilePickerFileType("JSON (*.json)") { Patterns = ["*.json"] }]
            });
            var path = file?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path)) return;
            var exported = new
            {
                Format = "promptlama-history",
                Version = 1,
                ExportedAt = DateTimeOffset.Now,
                App = "PromptLama Beta",
                Chats = _chats
            };
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(exported, new JsonSerializerOptions { WriteIndented = true }));
            await DialogService.ShowAsync(this, Loc.T("History.ExportedCount", _chats.Count, path), Loc.T("History.ExportTitle"));
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, Loc.T("History.ExportFailed", exception.Message), Loc.T("History.ExportTitle"));
        }
    }

    private async void ImportHistory_Click(object? sender, RoutedEventArgs e)
    {
        if (_isBusy) { await DialogService.ShowAsync(this, Loc.T("History.Busy"), Loc.T("History.ImportTitle")); return; }
        try
        {
            var file = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = Loc.T("History.ImportDialogTitle"), AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("JSON (*.json)") { Patterns = ["*.json"] }, FilePickerFileTypes.All]
            });
            var path = file.FirstOrDefault()?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path)) return;
            var info = new FileInfo(path);
            if (info.Length > 150 * 1024 * 1024)
            {
                await DialogService.ShowAsync(this, Loc.T("History.ImportTooLarge"), Loc.T("History.ImportTitle"));
                return;
            }
            var json = await File.ReadAllTextAsync(path);
            List<ChatSession>? imported;
            using (var document = JsonDocument.Parse(json))
            {
                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("Chats", out var chatsElement))
                    imported = JsonSerializer.Deserialize<List<ChatSession>>(chatsElement.GetRawText());
                else if (document.RootElement.ValueKind == JsonValueKind.Array)
                    imported = JsonSerializer.Deserialize<List<ChatSession>>(json);
                else
                    imported = null;
            }
            imported = (imported ?? []).Where(chat => chat.Messages is { Count: > 0 }).ToList();
            foreach (var chat in imported)
            {
                chat.Messages = chat.Messages.Where(message => message.Role is "user" or "assistant").ToList();
                if (string.IsNullOrWhiteSpace(chat.Title)) chat.Title = Loc.T("Chat.ImportedTitle");
                if (chat.Id == Guid.Empty) chat.Id = Guid.NewGuid();
            }
            imported = imported.Where(chat => chat.Messages.Count > 0).GroupBy(chat => chat.Id).Select(group => group.First()).ToList();
            if (imported.Count == 0)
            {
                await DialogService.ShowAsync(this, Loc.T("History.ImportNotFound"), Loc.T("History.ImportTitle"));
                return;
            }
            var choice = await DialogService.ChooseAsync(
                this, Loc.T("History.ImportTitle"),
                Loc.T("History.ImportFound", imported.Count),
                Loc.T("History.Merge"), Loc.T("History.Replace"));
            if (choice is null) return;
            var merge = choice == "primary";
            int added = 0, updated = 0, skipped = 0;
            if (merge)
            {
                foreach (var importedChat in imported)
                {
                    var existing = _chats.FirstOrDefault(chat => chat.Id == importedChat.Id);
                    if (existing is null) { _chats.Add(importedChat); added++; }
                    else if (importedChat.UpdatedAt > existing.UpdatedAt)
                    {
                        var index = _chats.IndexOf(existing);
                        _chats[index] = importedChat;
                        updated++;
                    }
                    else skipped++;
                }
            }
            else
            {
                foreach (var generation in _generationCancellations.Values.ToArray()) generation.Cancel();
                _chats.Clear();
                _chats.AddRange(imported);
                added = imported.Count;
                _activeChat = new ChatSession();
            }
            if (_isPrivateMode) SetPrivateMode(false);
            RefreshHistoryList();
            StartNewChat();
            await SaveChatsAsync();
            await DialogService.ShowAsync(this, Loc.T("History.ImportSummary", added, updated, skipped), Loc.T("History.ImportTitle"));
        }
        catch (JsonException exception)
        {
            await DialogService.ShowAsync(this, Loc.T("History.ImportInvalidJson", exception.Message), Loc.T("History.ImportTitle"));
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, Loc.T("History.ImportFailed", exception.Message), Loc.T("History.ImportTitle"));
        }
    }

    private async void ClearAllChats_Click(object? sender, RoutedEventArgs e)
    {
        if (_chats.Count == 0)
        {
            await DialogService.ShowAsync(this, Loc.T("History.AlreadyEmpty"), Loc.T("Settings.Category.History"));
            return;
        }

        if (!await DialogService.ConfirmAsync(this, Loc.T("History.ClearConfirm"), Loc.T("History.ClearTitle")))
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

    private string DescribeSelectedEndpoint()
    {
        var choice = ModelPicker.SelectedChoice;
        if (choice is not null && Guid.TryParseExact(choice.ProfileId, "N", out var profileId) && _settings.FindProfile(profileId) is { } selectedProfile)
        {
            try { return GetBaseAddressFor(selectedProfile).AbsoluteUri.TrimEnd('/'); }
            catch { return Loc.T("Models.InvalidAddress"); }
        }
        var first = _settings.GetEnabledProfiles().FirstOrDefault() ?? _settings.Profiles.FirstOrDefault();
        if (first is not null)
        {
            try { return GetBaseAddressFor(first).AbsoluteUri.TrimEnd('/'); }
            catch { return Loc.T("Models.InvalidAddress"); }
        }
        return Loc.T("Models.NoProfile");
    }

    private void SetModelPickerEmptyText(string key)
    {
        _modelPickerEmptyKey = key;
        ModelPicker.SetEmptyText(Loc.T(key));
    }

    private async Task RefreshModelsAsync()
    {
        if (_isLoadingModels) return;
        _isLoadingModels = true;
        ModelPicker.IsEnabled = false;
        SetConnectionState(ConnectionState.Connecting);

        try
        {
            var enabledProfiles = _settings.GetEnabledProfiles();
            var previousKey = ModelPicker.SelectedKey;
            var results = await Task.WhenAll(enabledProfiles.Select(async profile =>
            {
                try
                {
                    var models = await ClientFor(profile).GetModelsAsync(GetBaseAddressFor(profile));
                    return (Profile: profile, Models: models, Error: (string?)null);
                }
                catch (Exception exception)
                {
                    var message = profile.IsCloud ? DescribeOllamaError(exception) : exception.Message;
                    return (Profile: profile, Models: (IReadOnlyList<OllamaModel>)[], Error: message);
                }
            }));

            _availableModels.Clear();
            _capabilitiesByModel.Clear();
            _loadedModelDetails.Clear();
            _unsupportedThinkingModels.Clear();
            _contextLengths.Clear();
            SetModelPickerEmptyText("Models.SelectModel");

            var errors = new List<string>();
            foreach (var result in results)
            {
                var runtime = RuntimeFor(result.Profile.Id);
                if (result.Error is null)
                {
                    runtime.Reachable = true;
                    runtime.ModelCount = result.Models.Count;
                    runtime.Status = result.Models.Count == 0
                        ? Loc.T("Settings.ProfileConnected")
                        : Loc.T("Settings.ProfileConnectedCount", result.Models.Count);
                    var profileKey = result.Profile.Id.ToString("N");
                    foreach (var model in result.Models)
                    {
                        var choice = new ModelChoice(profileKey, model.Name, result.Profile.Name, result.Profile.IsCloud);
                        _availableModels.Add(choice);
                        _capabilitiesByModel[choice.Key] = new HashSet<string>(model.Capabilities, StringComparer.OrdinalIgnoreCase);
                    }
                }
                else
                {
                    runtime.Reachable = false;
                    runtime.ModelCount = 0;
                    runtime.Status = Loc.T("Settings.ProfileStatusError", result.Error);
                    errors.Add($"{result.Profile.Name}: {result.Error}");
                }
            }

            var favorites = BuildFavoriteKeys();
            ModelPicker.SetModels(_availableModels, favorites);

            if (enabledProfiles.Count == 0)
            {
                ModelPicker.SetSelectedKeySilently(null);
                SetModelPickerEmptyText("Models.NoEnabledProfiles");
                RenderCapabilityIndicators([]);
                WelcomeDescription.Text = Loc.T("Welcome.NoProfiles");
                RefreshModelOverridesUi();
                UpdateContextRing();
                SetConnectionState(ConnectionState.Offline, Loc.T("Connection.EmptyProfiles"));
                return;
            }

            var selected = ResolvePreferredChoice(_activeChat);
            if ((selected is null || string.IsNullOrWhiteSpace(_activeChat.LastModel)) &&
                _activeChat.Messages.Count > 0 && FindAvailableChoice(previousKey) is { } previousChoice)
            {
                selected = previousChoice;
            }
            ModelPicker.SetSelectedKeySilently(selected?.Key);

            if (_availableModels.Count == 0)
            {
                RenderCapabilityIndicators([]);
                SetModelPickerEmptyText(errors.Count > 0 ? "Models.NoAvailable" : "Models.NoDownloaded");
                WelcomeDescription.Text = errors.Count > 0
                    ? Loc.T("Welcome.ModelsFetchFailed", string.Join(" · ", errors))
                    : Loc.T("Welcome.NoDownloadedModels");
                RefreshModelOverridesUi();
                UpdateContextRing();
                SetConnectionState(errors.Count > 0 ? ConnectionState.Offline : ConnectionState.NoModels,
                    errors.Count > 0 ? string.Join("\n", errors) : null);
                return;
            }

            WelcomeDescription.Text = Loc.T("Welcome.StartDescription");
            RefreshModelOverridesUi();
            SetConnectionState(ConnectionState.Connected, errors.Count > 0 ? Loc.T("Connection.PartialProfiles", string.Join(" · ", errors)) : null);
            await RefreshSelectedModelCapabilitiesAsync();
            UpdateContextRing();
        }
        catch (Exception exception)
        {
            _availableModels.Clear();
            _capabilitiesByModel.Clear();
            RenderCapabilityIndicators([]);
            ModelPicker.SetModels([], BuildFavoriteKeys());
            ModelPicker.SetSelectedKeySilently(null);
            SetModelPickerEmptyText("Models.OllamaUnavailable");
            WelcomeDescription.Text = Loc.T("Welcome.ModelsListFailed", exception.Message);
            SetConnectionState(ConnectionState.Offline, exception.Message);
            RefreshModelOverridesUi();
            UpdateContextRing();
        }
        finally
        {
            _isLoadingModels = false;
            RefreshProfilesUi();
            UpdateBusyState();
        }
    }

    private void SetConnectionState(ConnectionState state, string? detail = null)
    {
        _connectionState = state;
        _connectionDetail = detail;

        var (color, label) = state switch
        {
            ConnectionState.Connecting => ("#C08A2E", Loc.T("Connection.Connecting")),
            ConnectionState.Connected => ("#7CB342", Loc.T("Connection.Connected")),
            ConnectionState.NoModels => ("#C08A2E", Loc.T("Connection.NoModels")),
            ConnectionState.Offline => ("#A8402F", Loc.T("Connection.Offline")),
            _ => ("#A8402F", Loc.T("Connection.Error"))
        };

        ConnectionIcon.Stroke = ThemeManager.BrushFor(color);
        ConnectionButton.Classes.Set("offline", state is ConnectionState.Offline or ConnectionState.Error);

        var tip = $"{label} · {DescribeSelectedEndpoint()}";
        if (!string.IsNullOrWhiteSpace(detail)) tip += $"\n{detail}";
        tip += "\n" + Loc.T("Connection.ReconnectHint");
        ToolTip.SetTip(ConnectionButton, tip);
    }

    private void ShowConnectionError(Exception exception)
    {
        _availableModels.Clear();
        _capabilitiesByModel.Clear();
        RenderCapabilityIndicators([]);
        ModelPicker.SetModels([], BuildFavoriteKeys());
        ModelPicker.SetSelectedKeySilently(null);
        SetModelPickerEmptyText("Models.OllamaUnavailable");
        WelcomeDescription.Text = Loc.T("Welcome.ConnectFailed", exception.Message);
        SetConnectionState(ConnectionState.Offline, exception.Message);
        RefreshModelOverridesUi();
    }

    private void Send_Click(object? sender, RoutedEventArgs e)
    {
        if (_generationCancellations.TryGetValue(_activeChat.Id, out var activeGeneration))
        {
            _queuePaused = true;
            UpdateQueueUi();
            activeGeneration.Cancel();
            SendButton.IsEnabled = false;
            SetConnectionState(ConnectionState.Connecting, Loc.T("Connection.Aborting"));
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
                Title = Loc.T("Attachments.PickTitle"), AllowMultiple = true,
                FileTypeFilter = [new FilePickerFileType(Loc.T("Attachments.SupportedFiles"))
                { Patterns = ImageExtensions.Concat(TextExtensions).Append(".pdf").Select(extension => "*" + extension).ToArray() }, FilePickerFileTypes.All]
            });
            AddAttachments(files.Select(file => file.TryGetLocalPath()).OfType<string>());
        }
        catch (Exception exception) { await DialogService.ShowAsync(this, exception.Message, Loc.T("Attachments.Title")); }
    }

    private void Window_PreviewDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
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
        var rejected = new List<string>();
        foreach (var path in filePaths)
        {
            if (_attachments.Any(existing => string.Equals(existing.Path, path, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)))
            {
                continue;
            }

            if (_attachments.Count >= MaxAttachmentCount)
            {
                rejected.Add(Loc.T("Attachments.TooMany", MaxAttachmentCount));
                break;
            }

            var extension = Path.GetExtension(path);
            var isImage = ImageExtensions.Contains(extension);
            var isPdf = string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase);
            if (!isImage && !isPdf && !TextExtensions.Contains(extension))
            {
                rejected.Add(Loc.T("Attachments.Unsupported", Path.GetFileName(path)));
                continue;
            }

            try
            {
                var file = new FileInfo(path);
                if (!file.Exists)
                {
                    rejected.Add(Loc.T("Attachments.Missing", Path.GetFileName(path)));
                    continue;
                }

                if (file.Length > MaxAttachmentSizeBytes)
                {
                    rejected.Add(Loc.T("Attachments.TooLarge", file.Name));
                    continue;
                }

                _attachments.Add(new SelectedAttachment(file.FullName, file.Name, isImage, isPdf));
            }
            catch (Exception exception)
            {
                rejected.Add($"{Path.GetFileName(path)} — {exception.Message}");
            }
        }

        RefreshAttachmentLabel();

        if (rejected.Count > 0)
        {
            await DialogService.ShowAsync(this, string.Join(Environment.NewLine, rejected), Loc.T("Attachments.RejectedTitle"));
        }
    }

    private async void ModelPicker_SelectedChanged(object? sender, EventArgs e)
    {
        if (_isLoadingModels || _isBusy) return;
        var choice = ModelPicker.SelectedChoice;
        if (choice is null) return;

        var changed = !string.Equals(_activeChat.LastModel, choice.Model, StringComparison.OrdinalIgnoreCase) ||
                      _activeChat.LastProfileId?.ToString("N") != choice.ProfileId;
        if (changed)
        {
            _activeChat.LastModel = choice.Model;
            _activeChat.LastProfileId = Guid.TryParseExact(choice.ProfileId, "N", out var profileId) ? profileId : null;
            if (!_isPrivateMode && _chats.Any(chat => chat.Id == _activeChat.Id))
                _ = SaveChatsAsync();
        }

        await RefreshSelectedModelCapabilitiesAsync();
        UpdateContextRing();
    }

    private async Task RefreshSelectedModelCapabilitiesAsync(CancellationToken cancellationToken = default)
    {
        var choice = ModelPicker.SelectedChoice;
        if (choice is null)
        {
            RenderCapabilityIndicators([]);
            return;
        }
        var key = choice.Key;
        if (!_capabilitiesByModel.TryGetValue(key, out var capabilities))
        {
            capabilities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _capabilitiesByModel[key] = capabilities;
        }

        RenderCapabilityIndicators(capabilities);

        if (_loadedModelDetails.Contains(key)) return;

        try
        {
            if (!Guid.TryParseExact(choice.ProfileId, "N", out var profileId)) return;
            var profile = _settings.FindProfile(profileId);
            if (profile is null) return;
            var details = await ClientFor(profile).GetModelDetailsAsync(GetBaseAddressFor(profile), choice.Model, cancellationToken);
            if (details.ContextLength is > 0) _contextLengths[key] = details.ContextLength.Value;
            capabilities.UnionWith(details.Capabilities);
            if (details.SupportsThinking == false)
            {
                _unsupportedThinkingModels.Add(key);
                capabilities.Remove("thinking");
            }
            else
            {
                _unsupportedThinkingModels.Remove(key);
            }
            _loadedModelDetails.Add(key);
        }
        catch (OperationCanceledException) { return; }
        catch
        {
            // The list endpoint may already provide enough capability information.
        }

        if (string.Equals(ModelPicker.SelectedKey, key, StringComparison.OrdinalIgnoreCase))
        {
            RenderCapabilityIndicators(capabilities);
            UpdateContextRing();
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
        var known = CapabilityDefinitions.Select(definition => definition.Key).Append("completion").ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var extra in available.Where(key => !known.Contains(key)).OrderBy(key => key, StringComparer.OrdinalIgnoreCase))
        {
            CapabilityPanel.Children.Add(CreateCapabilityBadge(
                (extra, "IconCapGeneric", extra.ToUpperInvariant(), Loc.T("Capability.Extra", extra)), true));
        }

        ModelPicker.SetCustomToolTip(ModelPicker.SelectedChoice is null && available.Count == 0
            ? null
            : BuildCapabilitiesToolTip(available));
        UpdateOptionAvailability(available);
    }

    private Control BuildCapabilitiesToolTip(HashSet<string> available)
    {
        var panel = new StackPanel { Width = 376, Spacing = 8 };
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("Capability.Heading"), FontSize = 10, LetterSpacing = 1,
            Foreground = ThemeManager.BrushFor("#7A7A6E")
        });

        void AddRow(string title, string description, string geometryKey, string colorHex, bool supported)
        {
            var accent = Color.Parse(colorHex);
            var icon = new Avalonia.Controls.Shapes.Path
            {
                Data = TryGetGeometry(geometryKey),
                Width = 17, Height = 17, Stretch = Stretch.Uniform,
                Stroke = supported ? new SolidColorBrush(accent) : new SolidColorBrush(Color.Parse("#B9B7AA")),
                StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 0, 0)
            };
            var text = new StackPanel { Spacing = 1 };
            text.Children.Add(new TextBlock
            {
                Text = title, FontSize = 11, FontWeight = FontWeight.Bold,
                Foreground = ThemeManager.BrushFor("#1B1B16")
            });
            text.Children.Add(new TextBlock
            {
                Text = supported ? description : Loc.T("Capability.Unsupported"),
                FontSize = 11, TextWrapping = TextWrapping.Wrap,
                Foreground = ThemeManager.BrushFor("#5A5A4E")
            });
            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("20,*"), ColumnSpacing = 8,
                Opacity = supported ? 1 : 0.48
            };
            row.Children.Add(icon);
            Grid.SetColumn(text, 1);
            row.Children.Add(text);
            panel.Children.Add(row);
        }

        foreach (var capability in CapabilityDefinitions)
        {
            var color = CapabilityColors.TryGetValue(capability.Key, out var accent) ? accent : CapabilityColors["generic"];
            AddRow(capability.Title, Loc.T(capability.Description), capability.GeometryKey, color, available.Contains(capability.Key));
        }
        var known = CapabilityDefinitions.Select(definition => definition.Key).Append("completion").ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var extra in available.Where(key => !known.Contains(key)).OrderBy(key => key, StringComparer.OrdinalIgnoreCase))
            AddRow(extra.ToUpperInvariant(), Loc.T("Capability.Extra", extra), "IconCapGeneric",
                CapabilityColors["generic"], true);
        return panel;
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
        var hasFolder = HasValidFolder(_activeChat);
        ToolsToggle.IsEnabled = supportsTools && hasFolder;
        ToolsLabel.Foreground = ThemeManager.BrushFor(supportsTools && hasFolder ? "#1B1B16" : "#B3B1A2");
        ToolTip.SetTip(ToolsToggle, !supportsTools
            ? Loc.T("Options.ToolsUnsupported")
            : !hasFolder
                ? Loc.T("Options.NeedFolder")
                : Loc.T("Options.FolderToolsReady"));

        ToolTip.SetTip(ThinkingToggle, supportsThinking
            ? Loc.T("Options.ThinkingReady")
            : Loc.T("Options.ThinkingUnsupported"));
        ToolTip.SetTip(WebSearchToggle, supportsTools
            ? Loc.T("Options.WebSearchReady")
            : Loc.T("Options.WebSearchUnsupported"));
    }

    private Control CreateCapabilityBadge((string Key, string GeometryKey, string Title, string Description) capability, bool supported)
    {
        var registeredColor = CapabilityColors.TryGetValue(capability.Key, out var accent) ? accent : CapabilityColors["generic"];
        var accentColor = Color.Parse(registeredColor);
        var iconBrush = supported
            ? new SolidColorBrush(accentColor)
            : new SolidColorBrush(Color.Parse("#B9B7AA"));
        var icon = new Avalonia.Controls.Shapes.Path
        {
            Stretch = Stretch.None,
            Fill = Brushes.Transparent,
            Stroke = iconBrush,
            StrokeThickness = 2.5,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
            Opacity = supported ? 1 : 0.45
        };
        if (TryGetGeometry(capability.GeometryKey) is { } geometry) icon.Data = geometry;
        var viewport = new Canvas { Width = 24, Height = 24 };
        viewport.Children.Add(icon);
        var viewbox = new Viewbox { Width = 13, Height = 13, Stretch = Stretch.Uniform, Child = viewport };
        var circle = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            Background = supported ? new SolidColorBrush(Color.FromArgb(38, accentColor.R, accentColor.G, accentColor.B)) : Brushes.Transparent,
            BorderBrush = supported
                ? new SolidColorBrush(Color.FromArgb(150, accentColor.R, accentColor.G, accentColor.B))
                : ThemeManager.BrushFor("#DEDCCF"),
            Child = viewbox,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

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
            Text = supported ? Loc.T(capability.Description) : Loc.T("Capability.Unsupported"),
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            Foreground = ThemeManager.BrushFor("#5A5A4E")
        });
        ToolTip.SetTip(circle, tip);
        var badge = new Border
        {
            Width = 22,
            Height = 36,
            Background = Brushes.Transparent,
            Child = circle,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        return badge;
    }

    private void UpdateContextRing()
    {
        if (ContextRingProgress is null || ContextRingHost is null) return;
        var choice = ModelPicker.SelectedChoice;
        int? limit = null;
        if (choice is not null && Guid.TryParseExact(choice.ProfileId, "N", out var profileId))
        {
            limit = _settings.ResolveModelOptions(profileId, choice.Model).NumCtx ??
                    (_contextLengths.TryGetValue(choice.Key, out var contextLength) ? contextLength : null);
        }
        long used = 0;
        var lastPromptTokens = _activeChat.Messages.LastOrDefault(message => message.Role == "assistant")?.Stats?.PromptTokens;
        if (lastPromptTokens is { } actual) used = actual;
        else if (_activeChat.Messages.Count > 0)
        {
            var chars = _activeChat.Messages.Sum(message => (long)(message.Content?.Length ?? 0) + (message.DisplayContent?.Length ?? 0));
            used = chars / 4;
        }
        var fraction = limit is > 0 ? Math.Clamp((double)used / limit.Value, 0, 1) : 0;
        var color = fraction >= 0.9 ? "#B04637" : fraction >= 0.7 ? "#C08A2E" : "#5E8C2C";
        ContextRingProgress.Stroke = ThemeManager.BrushFor(color);
        ContextRingProgress.IsVisible = fraction > 0.001;
        const double ringCenter = 9;
        const double ringRadius = 7.75;
        var clamped = Math.Min(0.999, fraction);
        var angle = Math.Max(0.02, 2 * Math.PI * clamped);
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var start = new Point(ringCenter, ringCenter - ringRadius);
            var end = new Point(ringCenter + ringRadius * Math.Sin(angle), ringCenter - ringRadius * Math.Cos(angle));
            context.BeginFigure(start, false);
            context.ArcTo(end, new Size(ringRadius, ringRadius), 0, clamped > 0.5, SweepDirection.Clockwise);
        }
        ContextRingProgress.Data = geometry;
        if (ContextUsageText is not null) ContextUsageText.Text = $"{used:N0} tok";
        var summary = limit is > 0
            ? Loc.T("Chat.ContextSummaryKnown", used, limit.Value, fraction)
            : Loc.T("Chat.ContextSummaryUnknown", used);
        ToolTip.SetTip(ContextRingHost, Loc.T("Chat.ContextSummaryLine", summary));
    }

    private Geometry? TryGetGeometry(string key)
        => Resources.TryGetResource(key, null, out var value) && value is Geometry geometry ? geometry : null;

    private static bool HasValidFolder(ChatSession chat) =>
        !string.IsNullOrWhiteSpace(chat.FolderPath) && Directory.Exists(chat.FolderPath);

    private static void RegisterRagAttachments(ChatSession chat, IEnumerable<SelectedAttachment> attachments)
    {
        chat.RagAttachments ??= [];
        foreach (var attachment in attachments)
        {
            if (attachment.IsImage) continue;
            if (chat.RagAttachments.Any(existing => string.Equals(existing.Path, attachment.Path, StringComparison.OrdinalIgnoreCase))) continue;
            chat.RagAttachments.Add(attachment);
        }
    }

    private void RefreshToolsAvailability()
    {
        var key = ModelPicker.SelectedKey;
        var supportsTools = !string.IsNullOrWhiteSpace(key) &&
                            _capabilitiesByModel.TryGetValue(key, out var capabilities) &&
                            capabilities.Contains("tools");
        var hasFolder = HasValidFolder(_activeChat);
        ToolsToggle.IsEnabled = supportsTools && hasFolder;
        ToolsLabel.Foreground = ThemeManager.BrushFor(supportsTools && hasFolder ? "#1B1B16" : "#B3B1A2");
        ToolTip.SetTip(ToolsToggle, !supportsTools
            ? Loc.T("Options.ToolsUnsupported")
            : !hasFolder
                ? Loc.T("Options.NeedFolder")
                : Loc.T("Options.FolderToolsReady"));
    }

    private void UpdateFolderUi()
    {
        _updatingFolderUi = true;
        try
        {
            var folder = _activeChat.FolderPath;
            var hasPath = !string.IsNullOrWhiteSpace(folder);
            FolderBar.IsVisible = hasPath;
            if (hasPath)
            {
                var valid = HasValidFolder(_activeChat);
                FolderPathText.Text = valid ? folder : folder + Loc.T("Folder.MissingSuffix");
                ToolTip.SetTip(FolderPathText, folder);
                ToolTip.SetTip(FolderPathButton, valid ? Loc.T("Folder.OpenExplorerWithPath", folder) : Loc.T("Folder.Missing"));
                var isFull = string.Equals(_activeChat.FolderAccess, "full", StringComparison.OrdinalIgnoreCase);
                AccessModeToggle.IsChecked = isFull;
                AccessModeToggle.IsEnabled = valid;
                AccessModeToggle.Classes.Set("danger", isFull);
                AccessModeLabel.Classes.Set("danger", isFull);
                AccessModeLabel.Text = isFull ? Loc.T("Folder.Full") : Loc.T("Folder.Restricted");
                RagToggle.IsChecked = _activeChat.RagEnabled;
                RagToggle.IsEnabled = valid;
            }
            ToolsToggle.IsChecked = _activeChat.ToolsEnabled && HasValidFolder(_activeChat);
            _updatingFolderUi = false;
            RefreshToolsAvailability();
        }
        finally
        {
            _updatingFolderUi = false;
        }
        UpdateQueueUi();
        UpdateMessagesBottomPadding();
    }

    private async void OpenFolderInExplorer_Click(object? sender, RoutedEventArgs e)
    {
        var folder = _activeChat.FolderPath;
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            await DialogService.ShowAsync(this, Loc.T("Folder.MissingWithPath", folder), Loc.T("Composer.OpenFolder"));
            return;
        }
        try
        {
            PlatformServices.OpenFolder(folder);
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, Loc.T("Folder.OpenFailed", exception.Message), Loc.T("Composer.OpenFolder"));
        }
    }

    private async void OpenFolder_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = Loc.T("Folder.PickTitle"),
                AllowMultiple = false
            });
            var path = folders.FirstOrDefault()?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            var choice = await DialogService.ChooseAsync(
                this,
                Loc.T("Folder.AccessDialogTitle"),
                Loc.T("Folder.AccessDialogMessage", path),
                Loc.T("Folder.Full"),
                Loc.T("Folder.Restricted"));
            if (choice is null) return;

            _activeChat.FolderPath = Path.GetFullPath(path);
            _activeChat.FolderAccess = choice == "primary" ? "full" : "restricted";
            _activeChat.ToolsEnabled = true;
            _activeChat.RagEnabled = true;
            _activeChat.UpdatedAt = DateTimeOffset.Now;
            UpdateFolderUi();
            if (!_isPrivateMode) await SaveChatsAsync();
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, exception.Message, Loc.T("Folder.Title"));
        }
    }

    private void OnAccessModeToggleChanged()
    {
        if (_updatingFolderUi) return;
        if (!HasValidFolder(_activeChat))
        {
            _updatingFolderUi = true;
            AccessModeToggle.IsChecked = false;
            _updatingFolderUi = false;
            return;
        }
        _activeChat.FolderAccess = AccessModeToggle.IsChecked == true ? "full" : "restricted";
        _activeChat.UpdatedAt = DateTimeOffset.Now;
        UpdateFolderUi();
        if (!_isPrivateMode) _ = SaveChatsAsync();
    }

    private void OnToolsToggleChanged()
    {
        if (_updatingFolderUi) return;
        if (!HasValidFolder(_activeChat))
        {
            _updatingFolderUi = true;
            ToolsToggle.IsChecked = false;
            _updatingFolderUi = false;
            return;
        }
        _activeChat.ToolsEnabled = ToolsToggle.IsChecked == true;
    }

    private void OnRagToggleChanged()
    {
        if (_updatingFolderUi) return;
        if (!HasValidFolder(_activeChat))
        {
            _updatingFolderUi = true;
            RagToggle.IsChecked = false;
            _updatingFolderUi = false;
            return;
        }
        _activeChat.RagEnabled = RagToggle.IsChecked == true;
    }

    private List<QueuedPrompt> QueueFor(ChatSession chat)
    {
        if (!_queuedPrompts.TryGetValue(chat.Id, out var queue))
        {
            queue = [];
            _queuedPrompts[chat.Id] = queue;
        }
        return queue;
    }

    private void RefreshAttachmentLabel()
    {
        AttachmentLabel.Text = _attachments.Count == 0
            ? string.Empty
            : _attachments.Count == 1
                ? _attachments[0].Name
                : Loc.T("Attachments.Count", _attachments.Count, string.Join(", ", _attachments.Select(file => file.Name)));
        AttachmentLabel.IsVisible = _attachments.Count > 0;
    }

    private void EnqueueCurrentInput()
    {
        var text = (MessageInput.Text ?? string.Empty).Trim();
        var attachments = _attachments.ToList();
        if (text.Length == 0 && attachments.Count == 0) return;
        QueueFor(_activeChat).Add(new QueuedPrompt(text, attachments));
        MessageInput.Clear();
        _attachments.Clear();
        RefreshAttachmentLabel();
        UpdateQueueUi();
    }

    private Button CreateQueueIconButton(Avalonia.Controls.Shapes.Path icon, string tip)
    {
        var button = new Button { Content = icon, Width = 26, Height = 24, Padding = new Thickness(0) };
        button.Classes.Add("composerAction");
        ToolTip.SetTip(button, tip);
        return button;
    }

    private void UpdateQueueUi()
    {
        QueuePanel.Children.Clear();
        var queue = _queuedPrompts.GetValueOrDefault(_activeChat.Id);
        if (queue is null || queue.Count == 0)
        {
            QueuePanel.IsVisible = false;
            _queueExpanded = true;
            UpdateMessagesBottomPadding();
            return;
        }

        QueuePanel.IsVisible = true;
        if (!_queueExpanded)
        {
            // Zwinięta kolejka: trzecia pływająca pigułka z licznikiem.
            var pill = new Button
            {
                Content = Loc.T("Queue.Collapsed", queue.Count), FontSize = 11.5, FontWeight = FontWeight.SemiBold,
                Foreground = ThemeManager.BrushFor("#1B1B16"), Background = ThemeManager.BrushFor("#F2F1EA"),
                BorderBrush = ThemeManager.BrushFor("#DEDCCF"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12), Padding = new Thickness(8, 3),
                HorizontalAlignment = HorizontalAlignment.Right, Opacity = 0.94
            };
            ToolTip.SetTip(pill, Loc.T("Queue.Expand"));
            pill.Click += (_, _) => { _queueExpanded = true; UpdateQueueUi(); };
            QueuePanel.Children.Add(pill);
            UpdateMessagesBottomPadding();
            return;
        }

        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(new TextBlock
        {
            Text = Loc.T("Queue.Title", queue.Count), FontSize = 12, FontWeight = FontWeight.Bold,
            Foreground = ThemeManager.BrushFor("#5E8C2C"), VerticalAlignment = VerticalAlignment.Center
        });
        if (_queuePaused)
        {
            var resume = new Button { Content = Loc.T("Queue.Send"), FontSize = 12, Padding = new Thickness(8, 3) };
            resume.Classes.Add("ghost");
            resume.Click += async (_, _) =>
            {
                _queuePaused = false;
                UpdateQueueUi();
                await TryProcessNextQueuedAsync();
            };
            title.Children.Add(resume);
        }
        header.Children.Add(title);
        var collapse = new Button { Content = Loc.T("Queue.Collapse"), FontSize = 11, Padding = new Thickness(8, 3) };
        collapse.Classes.Add("composerAction");
        ToolTip.SetTip(collapse, Loc.T("Queue.CollapseTooltip"));
        collapse.Click += (_, _) => { _queueExpanded = false; UpdateQueueUi(); };
        Grid.SetColumn(collapse, 1);
        header.Children.Add(collapse);
        QueuePanel.Children.Add(header);

        for (var index = 0; index < queue.Count; index++)
        {
            var itemIndex = index;
            var item = queue[index];
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
            var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
            textStack.Children.Add(new TextBlock
            {
                Text = item.Text, FontSize = 12, Foreground = ThemeManager.BrushFor("#3A3A33"),
                TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, VerticalAlignment = VerticalAlignment.Center
            });
            if (item.Attachments.Count > 0)
            {
                textStack.Children.Add(new TextBlock
                {
                    Text = Loc.T("Attachments.QueueLabel", item.Attachments.Count, string.Join(", ", item.Attachments.Select(file => file.Name))),
                    FontSize = 11, Foreground = ThemeManager.BrushFor("#7A7A6E"), TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1
                });
            }
            row.Children.Add(textStack);

            var editIcon = new Avalonia.Controls.Shapes.Path
            {
                Width = 13, Height = 13, Stretch = Stretch.Uniform, Stroke = ThemeManager.BrushFor("#5A5A4E"),
                StrokeThickness = 1.6, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, Data = TryGetGeometry("IconCapInsert")
            };
            var edit = CreateQueueIconButton(editIcon, Loc.T("Queue.EditTooltip"));
            edit.Click += async (_, _) =>
            {
                var edited = await DialogService.PromptAsync(this, Loc.T("Queue.EditTitle"), item.Text);
                if (edited is null) return;
                edited = edited.Trim();
                if (edited.Length == 0 && item.Attachments.Count == 0) return;
                if (itemIndex < queue.Count) queue[itemIndex] = item with { Text = edited };
                UpdateQueueUi();
            };
            Grid.SetColumn(edit, 1);
            row.Children.Add(edit);

            var deleteIcon = new Avalonia.Controls.Shapes.Path
            {
                Width = 13, Height = 13, Stretch = Stretch.Uniform, Stroke = ThemeManager.BrushFor("#5A5A4E"),
                StrokeThickness = 1.6, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, Data = TryGetGeometry("IconClose")
            };
            var remove = CreateQueueIconButton(deleteIcon, Loc.T("Queue.RemoveTooltip"));
            remove.Click += (_, _) =>
            {
                if (itemIndex < queue.Count) queue.RemoveAt(itemIndex);
                UpdateQueueUi();
            };
            Grid.SetColumn(remove, 2);
            row.Children.Add(remove);

            QueuePanel.Children.Add(new Border
            {
                Background = ThemeManager.BrushFor("#F2F1EA"), BorderBrush = ThemeManager.BrushFor("#DEDCCF"),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
                Padding = new Thickness(9, 5), Opacity = 0.95, Child = row
            });
        }
        UpdateMessagesBottomPadding();
    }

    private async Task TryProcessNextQueuedAsync()
    {
        if (_isBusy || _queuePaused) return;
        var chat = _activeChat;
        if (!_queuedPrompts.TryGetValue(chat.Id, out var queue) || queue.Count == 0) return;
        if (string.Equals(chat.FolderAccess, "restricted", StringComparison.OrdinalIgnoreCase) && HasValidFolder(chat))
        {
            var attachmentNote = queue[0].Attachments.Count > 0
                ? Loc.T("Queue.AttachmentNote", string.Join(", ", queue[0].Attachments.Select(file => file.Name))) : string.Empty;
            var proceed = await DialogService.ConfirmAsync(this, Loc.T("Queue.SendConfirm", queue[0].Text, attachmentNote), Loc.T("Queue.SendConfirmTitle"));
            if (!proceed)
            {
                _queuePaused = true;
                UpdateQueueUi();
                return;
            }
        }
        var next = queue[0];
        queue.RemoveAt(0);
        UpdateQueueUi();
        if (!IsActiveChat(chat)) return;
        MessageInput.Text = next.Text;
        _attachments.Clear();
        _attachments.AddRange(next.Attachments);
        RefreshAttachmentLabel();
        await SendCurrentMessageAsync();
    }

    private async void MessageInput_PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            e.Handled = true;
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && _isBusy)
            {
                EnqueueCurrentInput();
                return;
            }
            await SendCurrentMessageAsync();
        }
    }

    private async Task SendCurrentMessageAsync(ChatMessage? resendMessage = null)
    {
        if (_isBusy)
        {
            return;
        }

        _queuePaused = false;
        var chat = _activeChat;
        var privateMode = _isPrivateMode;
        var text = resendMessage is null
            ? (MessageInput.Text ?? string.Empty).Trim()
            : (resendMessage.DisplayContent ?? resendMessage.Content).Trim();
        if (resendMessage is null && string.IsNullOrWhiteSpace(text) && _attachments.Count == 0)
        {
            MessageInput.Focus();
            return;
        }

        var modelChoice = ModelPicker.SelectedChoice;
        if (modelChoice is null || string.IsNullOrWhiteSpace(modelChoice.Model) ||
            !Guid.TryParseExact(modelChoice.ProfileId, "N", out var modelProfileId) ||
            _settings.FindProfile(modelProfileId) is not { } modelProfile)
        {
            WelcomeDescription.Text = Loc.T("Welcome.NoModel");
            ModelPicker.FocusTrigger();
            return;
        }
        var model = modelChoice.Model;
        var modelKey = modelChoice.Key;

        Uri endpoint;
        try
        {
            endpoint = GetBaseAddressFor(modelProfile);
        }
        catch (Exception exception)
        {
            ShowConnectionError(exception);
            return;
        }
        var client = ClientFor(modelProfile);

        chat.LastModel = model;
        chat.LastProfileId = modelProfile.Id;
        var attachments = resendMessage is null ? _attachments.ToArray() : Array.Empty<SelectedAttachment>();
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
        ChatStats? responseStats = null;
        var responseCompleted = false;
        var token = generation.Token;
        var visibleText = string.IsNullOrWhiteSpace(text) ? Loc.T("Attachments.ReadFilesPrompt") : text;

        try
        {
            if (IsActiveChat(chat)) SetConnectionState(ConnectionState.Connecting, Loc.T("Connection.Preparing"));

            await RefreshSelectedModelCapabilitiesAsync(token);
            token.ThrowIfCancellationRequested();
            _capabilitiesByModel.TryGetValue(modelKey, out var selectedCapabilities);
            if (thinkingEnabled && (_unsupportedThinkingModels.Contains(modelKey) || selectedCapabilities?.Contains("thinking") != true))
            {
                await DialogService.ShowAsync(this, Loc.T("ThinkingUnavailable.Message", model), Loc.T("ThinkingUnavailable.Title"));
                return;
            }

            if (webSearchEnabled && selectedCapabilities?.Contains("tools") != true)
            {
                await DialogService.ShowAsync(this, Loc.T("WebSearchUnavailable.Message", model), Loc.T("WebSearchUnavailable.Title"));
                return;
            }

            var imageAttachments = attachments.Where(attachment => attachment.IsImage).ToArray();
            if (imageAttachments.Length > 0 || resendMessage?.Images is { Count: > 0 })
            {
                if (selectedCapabilities?.Contains("vision") != true)
                {
                    await DialogService.ShowAsync(this, Loc.T("VisionUnavailable.Message", model), Loc.T("VisionUnavailable.Title"));
                    if (IsActiveChat(chat)) SetConnectionState(ConnectionState.Connected, Loc.T("VisionUnavailable.Title"));
                    return;
                }
            }

            var folderToolsAvailable = HasValidFolder(chat) && _activeChat.ToolsEnabled;
            if (_activeChat.ToolsEnabled && selectedCapabilities?.Contains("tools") != true)
            {
                await DialogService.ShowAsync(this, Loc.T("ToolsUnavailable.Message", model), Loc.T("ToolsUnavailable.Title"));
                return;
            }

            var images = resendMessage?.Images?.ToList() ?? [];
            var prompt = visibleText;
            var hasValidFolder = HasValidFolder(chat);
            var ragActiveForRequest = hasValidFolder && chat.RagEnabled && !string.IsNullOrWhiteSpace(visibleText);
            if (hasValidFolder && resendMessage is null && attachments.Length > 0)
                RegisterRagAttachments(chat, attachments);
            if (resendMessage is null)
            {
                foreach (var attachment in attachments)
                {
                    token.ThrowIfCancellationRequested();
                    if (attachment.IsImage)
                    {
                        var bytes = await File.ReadAllBytesAsync(attachment.Path, token);
                        images.Add(Convert.ToBase64String(bytes));
                    }
                    else if (ragActiveForRequest)
                    {
                        // Dokument jest przekazywany do modelu przez RAG (wspólnie z folderem), bez duplikowania pełnej treści.
                        continue;
                    }
                    else if (attachment.IsPdf)
                    {
                        var fileContent = await ExtractPdfTextAsync(attachment.Path, token);
                        if (string.IsNullOrWhiteSpace(fileContent))
                        {
                            throw new InvalidOperationException(Loc.T("Attachments.ReadFailed", attachment.Name));
                        }
                        prompt += "\n\n" + Loc.T("Attachments.PdfMarker", attachment.Name) + "\n" + fileContent + "\n" + Loc.T("Attachments.PdfEnd");
                    }
                    else
                    {
                        var fileContent = await File.ReadAllTextAsync(attachment.Path, token);
                        prompt += "\n\n" + Loc.T("Attachments.TextMarker", attachment.Name) + "\n" + fileContent + "\n" + Loc.T("Attachments.TextEnd");
                    }
                }
            }
            else
            {
                prompt = resendMessage.Content;
            }

            var displayText = resendMessage is not null
                ? resendMessage.DisplayContent ?? visibleText
                : attachments.Length == 0
                    ? visibleText
                    : visibleText + "\n\n" + Loc.T("Attachments.SummaryPrefix", string.Join(", ", attachments.Select(attachment => attachment.Name)));
            var userMessage = resendMessage is null
                ? new ChatMessage("user", prompt, images, displayText, DateTimeOffset.Now)
                : resendMessage with { Content = prompt, Images = images.Count > 0 ? images : null, DisplayContent = displayText, CreatedAt = DateTimeOffset.Now };
            if (!privateMode) EnsureChatInHistory(chat);
            chat.Messages.Add(userMessage);
            userMessageAdded = true;
            var requestMessages = chat.Messages.ToArray();
            chat.UpdatedAt = DateTimeOffset.Now;
            if (!privateMode) await SaveChatsAsync();

            responseMessageIndex = chat.Messages.Count;
            var initialUpdate = new ChatStreamUpdate(string.Empty, string.Empty, ChatStreamPhase.Waiting, Loc.T("Connection.Waiting"));
            _streamingResponses[chat.Id] = initialUpdate;
            chat.Messages.Add(new ChatMessage("assistant", string.Empty));
            streamTimer.Start();

            if (IsActiveChat(chat))
            {
                        RenderChatMessages(chat);
                MessageInput.Clear();
                _attachments.Clear();
                RefreshAttachmentLabel();
                if (!privateMode) ChatHistoryList.SelectedItem = chat;
                await Dispatcher.UIThread.InvokeAsync(() => MessagesScroll.ScrollToEnd(), DispatcherPriority.Background);
                SetConnectionState(ConnectionState.Connecting, Loc.T("Connection.WaitingModel"));
            }

            var extraContext = string.Empty;
            if (chat.RagEnabled && hasValidFolder && !string.IsNullOrWhiteSpace(visibleText))
            {
                if (IsActiveChat(chat)) SetConnectionState(ConnectionState.Connecting, Loc.T("Connection.SearchingRag"));
                var embeddingChoice = _availableModels.FirstOrDefault(choice =>
                    string.Equals(choice.ProfileId, modelProfile.Id.ToString("N"), StringComparison.OrdinalIgnoreCase) &&
                    _capabilitiesByModel.TryGetValue(choice.Key, out var embeddingCapabilities) &&
                    embeddingCapabilities.Contains("embedding"));
                var embeddingModel = embeddingChoice?.Model;
                Func<IReadOnlyList<string>, Task<IReadOnlyList<float[]>>>? embed = string.IsNullOrWhiteSpace(embeddingModel)
                    ? null
                    : inputs => client.EmbedAsync(endpoint, embeddingModel, inputs, token);
                var ragAttachments = (chat.RagAttachments ?? []).ToArray();
                extraContext = await RagService.BuildContextAsync(chat.FolderPath, ragAttachments, visibleText, token, embed, embeddingModel);
            }

            // Zarządzanie kontekstem: gdy historia przekracza budżet, streszczamy/przycinamy najstarsze wiadomości.
            var resolvedOptions = _settings.ResolveModelOptions(modelProfile.Id, model);
            var effectiveLimit = resolvedOptions.NumCtx ?? (_contextLengths.TryGetValue(modelKey, out var modelContextLength) ? modelContextLength : null);
            var summaryContext = string.Empty;
            if (effectiveLimit is > 0 && requestMessages.Length > 4)
            {
                var budget = Math.Max(256, (int)(effectiveLimit.Value * 0.75));
                long estimate = requestMessages.Sum(message => (message.Content?.Length ?? 0) / 4L + (message.Images?.Count ?? 0) * 256L);
                if (estimate > budget)
                {
                    var keep = Math.Min(6, requestMessages.Length - 1);
                    var olderCount = requestMessages.Length - keep;
                    var summary = chat.SummarizedMessageCount == olderCount ? chat.ContextSummary : null;
                    if (string.IsNullOrWhiteSpace(summary))
                    {
                        var raw = string.Join("\n\n", chat.Messages.Take(olderCount).Select(message =>
                            $"{(message.Role == "user" ? UserDisplayName : Loc.T("Message.Assistant"))}: {message.Content}"));
                        if (raw.Length > 12000) raw = raw[^12000..];
                        try
                        {
                            summary = (await client.ChatAsync(
                                endpoint,
                                model,
                                [new ChatMessage("user", Loc.T("Message.SummaryPrompt", raw))],
                                false, false, false, null, null, token,
                                options: _settings.BuildOllamaOptions(modelProfile.Id, model))).Trim();
                        }
                        catch (OperationCanceledException) { throw; }
                        catch { summary = null; }
                    }
                    chat.ContextSummary = string.IsNullOrWhiteSpace(summary) ? null : summary;
                    chat.SummarizedMessageCount = olderCount;
                    if (!string.IsNullOrWhiteSpace(summary)) summaryContext = Loc.T("Message.ContextSummary", summary);
                    requestMessages = requestMessages.Skip(olderCount).ToArray();
                }
            }
            if (!string.IsNullOrWhiteSpace(summaryContext))
                extraContext = string.IsNullOrWhiteSpace(extraContext) ? summaryContext : extraContext + "\n\n" + summaryContext;

            FolderToolService? folderTools = null;
            if (folderToolsAvailable && HasValidFolder(chat))
            {
                folderTools = new FolderToolService(
                    chat.FolderPath!,
                    string.Equals(chat.FolderAccess, "full", StringComparison.OrdinalIgnoreCase),
                    (title, message) => DialogService.ConfirmAsync(this, message, title));
            }

            var response = await client.ChatAsync(
                endpoint,
                model,
                requestMessages,
                thinkingEnabled,
                webSearchEnabled,
                folderTools is not null,
                folderTools is null ? null : (name, arguments, ct) => folderTools.ExecuteAsync(name, arguments, ct),
                extraContext,
                token,
                update =>
                {
                    _streamingResponses[chat.Id] = update;
                    chat.Messages[responseMessageIndex] = new ChatMessage("assistant", update.MessageText);
                },
                stats => responseStats = stats,
                _settings.BuildOllamaOptions(modelProfile.Id, model));
            streamTimer.Stop();
            _streamingResponses.Remove(chat.Id);
            chat.Messages[responseMessageIndex] = new ChatMessage("assistant", response, null, null, DateTimeOffset.Now, responseStats);
            responseCompleted = true;
            chat.UpdatedAt = DateTimeOffset.Now;
            if (IsActiveChat(chat))
            {
                RenderChatMessages(chat);
            }
            if (firstMessage && !privateMode)
                await GenerateChatTitleAsync(chat, client, endpoint, model, text, attachments, token);
            if (!privateMode) await SaveChatsAsync();
            if (IsActiveChat(chat))
            {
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
                    ? Loc.T("Message.GeneratingStopped") : partial + Loc.T("Message.GenerationInterrupted"), null, null, DateTimeOffset.Now);
                if (IsActiveChat(chat)) RenderChatMessages(chat);
                if (!privateMode) await SaveChatsAsync();
            }
            if (IsActiveChat(chat)) SetConnectionState(ConnectionState.Connected, Loc.T("Connection.StoppedByUser"));
        }
        catch (Exception exception)
        {
            var error = responseMessageIndex >= 0
                ? Loc.T("Message.ResponseFailed", exception.Message)
                : Loc.T("Message.PrepareFailed", exception.Message);
            if (responseMessageIndex >= 0)
            {
                var partial = _streamingResponses.GetValueOrDefault(chat.Id)?.MessageText
                    ?? (responseCompleted ? chat.Messages[responseMessageIndex].Content : null);
                _streamingResponses.Remove(chat.Id);
                chat.Messages[responseMessageIndex] = new ChatMessage("assistant", string.IsNullOrWhiteSpace(partial) ? error : partial + "\n\n" + error, null, null, DateTimeOffset.Now);
            }
            else
            {
                chat.Messages.Add(new ChatMessage("assistant", error, null, null, DateTimeOffset.Now));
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
                UpdateQueueUi();
                MessageInput.Focus();
            }
            Dispatcher.UIThread.Post(() => _ = TryProcessNextQueuedAsync());
        }
    }

    private static Task<string> ExtractPdfTextAsync(string path, CancellationToken token)
        => PdfAttachmentService.ExtractPdfTextAsync(path, token);

    private string BuildConversationMarkdown(ChatSession chat)
    {
        var lines = new List<string> { $"# {chat.Title}", string.Empty };
        foreach (var message in chat.Messages)
        {
            var isUser = message.Role == "user";
            var author = isUser ? UserDisplayName : "PromptLama";
            var content = isUser ? message.DisplayContent ?? message.Content : message.Content;
            lines.Add($"## {author}");
            lines.Add(string.Empty);
            lines.Add(content);
            lines.Add(string.Empty);
            lines.Add("---");
            lines.Add(string.Empty);
        }
        return string.Join("\n", lines);
    }

    private async Task ExportChatAsync(ChatSession chat)
    {
        if (chat.Messages.Count == 0)
        {
            await DialogService.ShowAsync(this, Loc.T("History.NoMessagesExport"), Loc.T("History.ExportChatTitle"));
            return;
        }

        var format = await DialogService.ChooseAsync(
            this,
            Loc.T("History.ExportChatTitle"),
            Loc.T("History.ExportChatDescription", chat.Title),
            "PDF",
            "Markdown");
        if (format is null) return;
        var isPdf = format == "primary";
        var extension = isPdf ? "pdf" : "md";
        var safeName = string.Join("_", chat.Title.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Trim();
        if (string.IsNullOrWhiteSpace(safeName)) safeName = Loc.T("History.FallbackFileName");
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Loc.T("History.ExportChatDialogTitle"),
                SuggestedFileName = $"{safeName}.{extension}",
                DefaultExtension = extension,
                FileTypeChoices = [isPdf
                    ? new FilePickerFileType("PDF (*.pdf)") { Patterns = ["*.pdf"] }
                    : new FilePickerFileType("Markdown (*.md)") { Patterns = ["*.md"] }]
            });
            var path = file?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path)) return;
            var markdown = BuildConversationMarkdown(chat);
            if (isPdf) PdfExportService.ExportMarkdownToPdf(markdown, path);
            else await File.WriteAllTextAsync(path, markdown);
            await DialogService.ShowAsync(this, Loc.T("History.ExportChatSaved", path), Loc.T("History.ExportChatTitle"));
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, Loc.T("History.ExportChatFailed", exception.Message), Loc.T("History.ExportChatTitle"));
        }
    }

    private async Task RegenerateResponseAsync(int assistantIndex)
    {
        if (_isBusy) return;
        var chat = _activeChat;
        if (assistantIndex < 0 || assistantIndex >= chat.Messages.Count || chat.Messages[assistantIndex].Role != "assistant") return;
        var userIndex = assistantIndex - 1;
        while (userIndex >= 0 && chat.Messages[userIndex].Role != "user") userIndex--;
        if (userIndex < 0) return;
        var userMessage = chat.Messages[userIndex];
        chat.Messages.RemoveRange(userIndex, chat.Messages.Count - userIndex);
        if (chat.SummarizedMessageCount > chat.Messages.Count)
        {
            chat.SummarizedMessageCount = 0;
            chat.ContextSummary = null;
        }
        RenderChatMessages(chat);
        await SendCurrentMessageAsync(userMessage);
    }

    private async Task EditAndResendAsync(int userIndex)
    {
        if (_isBusy) return;
        var chat = _activeChat;
        if (userIndex < 0 || userIndex >= chat.Messages.Count || chat.Messages[userIndex].Role != "user") return;
        var user = chat.Messages[userIndex];
        var edited = await DialogService.PromptAsync(this, Loc.T("Message.EditPrompt"), user.DisplayContent ?? user.Content, multiline: true);
        if (edited is null || string.IsNullOrWhiteSpace(edited)) return;
        var content = user.Content;
        var contentMarker = content.IndexOf("\n\n--- ", StringComparison.Ordinal);
        var contentSuffix = contentMarker >= 0 ? content[contentMarker..] : string.Empty;
        var displaySuffix = string.Empty;
        if (user.DisplayContent is { } display)
        {
            var displayMarker = display.IndexOf("\n\nZałączniki:", StringComparison.Ordinal);
            if (displayMarker >= 0) displaySuffix = display[displayMarker..];
        }
        var updated = user with
        {
            Content = edited.Trim() + contentSuffix,
            DisplayContent = edited.Trim() + displaySuffix,
            CreatedAt = DateTimeOffset.Now
        };
        chat.Messages.RemoveRange(userIndex, chat.Messages.Count - userIndex);
        if (chat.SummarizedMessageCount > chat.Messages.Count)
        {
            chat.SummarizedMessageCount = 0;
            chat.ContextSummary = null;
        }
        RenderChatMessages(chat);
        await SendCurrentMessageAsync(updated);
    }

    private bool IsActiveChat(ChatSession chat) => _activeChat.Id == chat.Id;

    private void RenderChatMessages(ChatSession chat)
    {
        _conversation.Clear();
        _conversation.AddRange(chat.Messages);
        ChatTitle.Text = chat.Title;
        MessageList.Children.Clear();
        if (!string.IsNullOrWhiteSpace(chat.ContextSummary))
        {
            var summaryText = CreateSelectableText(chat.ContextSummary, _isPrivateMode);
            summaryText.FontSize = 12;
            var summaryExpander = new Expander
            {
                Header = Loc.T("History.SummaryHeader", chat.SummarizedMessageCount),
                Content = summaryText, FontSize = 12, Margin = new Thickness(0, 0, 0, 12),
                Foreground = ThemeManager.BrushFor("#7A7A6E")
            };
            MessageList.Children.Add(summaryExpander);
        }
        string? lastUserPrompt = null;
        for (var messageIndex = 0; messageIndex < chat.Messages.Count; messageIndex++)
        {
            var message = chat.Messages[messageIndex];
            var isUser = message.Role == "user";
            if (isUser) lastUserPrompt = message.DisplayContent ?? message.Content;
            var fileCreation = !isUser && IsFileCreationRequest(lastUserPrompt);
            var card = CreateMessageCard(isUser ? UserDisplayName : "PROMPTLAMA", message.DisplayContent ?? message.Content, isUser, _isPrivateMode, fileCreation, lastUserPrompt, message.CreatedAt, message.Stats, messageIndex, chat);
            if (referenceLast(chat, messageIndex) && !isUser && _streamingResponses.TryGetValue(chat.Id, out var update))
                UpdateStreamingMessageCard(card, update, _isPrivateMode);
            MessageList.Children.Add(card);
        }
        bool referenceLast(ChatSession session, int index) => index == session.Messages.Count - 1;

        var hasMessages = chat.Messages.Count > 0;
        MessageList.IsVisible = hasMessages;
        WelcomePanel.IsVisible = !hasMessages;
        SetComposerMode(hasMessages);
        UpdateFolderUi();
        UpdateContextRing();
    }

    private void UpdateBusyState()
    {
        var isBusy = _isBusy;
        MessageInput.IsEnabled = true;
        AttachFileButton.IsEnabled = true;
        SendButton.IsEnabled = true;
        SendIcon.IsVisible = !isBusy;
        StopIcon.IsVisible = isBusy;
        ToolTip.SetTip(SendButton, isBusy ? Loc.T("Composer.Stop") : Loc.T("Composer.Send"));
        ModelPicker.IsEnabled = !isBusy && !_isLoadingModels;
        NewChatButton.IsEnabled = true;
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
                foreach (var chat in loaded) chat.RagAttachments ??= [];
                _chats.Clear();
                _chats.AddRange(loaded.Where(chat => chat.Messages.Count > 0).OrderByDescending(chat => chat.UpdatedAt));
                RefreshHistoryList();
            }
        }
        catch (Exception exception)
        {
            await DialogService.ShowAsync(this, Loc.T("History.LoadFailed", exception.Message), Loc.T("Settings.Category.History"));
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
            await DialogService.ShowAsync(this, Loc.T("History.SaveFailed", exception.Message), Loc.T("Settings.Category.History"));
        }
        finally
        {
            _historySaveLock.Release();
        }
    }

    private async Task GenerateChatTitleAsync(ChatSession chat, OllamaClient client, Uri endpoint, string model, string prompt, IReadOnlyList<SelectedAttachment> attachments, CancellationToken cancellationToken)
    {
        if (chat.IsManuallyNamed) return;
        var fallback = CreateFallbackTitle(prompt, attachments);
        var candidate = fallback;
        try
        {
            var title = await client.GenerateTitleAsync(endpoint, model, string.IsNullOrWhiteSpace(prompt) ? fallback : prompt, cancellationToken);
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
            ? Loc.T("History.FallbackTitleAnalysis", string.Join(" ", attachments.Select(file => Path.GetFileNameWithoutExtension(file.Name))))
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
        _changingChatSelection = true;
        ChatHistoryList.SelectedItem = chat;
        _changingChatSelection = false;

        _activeChat = chat;
        RenderChatMessages(chat);
        UpdateBusyState();
        _ = ApplyModelForCurrentChatAsync();
        MessageInput.Clear();
        _attachments.Clear();
        AttachmentLabel.Text = string.Empty;
        AttachmentLabel.IsVisible = false;
        _ = Dispatcher.UIThread.InvokeAsync(() => MessagesScroll.ScrollToEnd(), DispatcherPriority.Background);
    }

    private void ChatHistoryMenu_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ChatSession chat)
            OpenChatHistoryMenu(chat, button);
        e.Handled = true;
    }

    private void OpenChatHistoryMenu(ChatSession chat, Control anchor)
    {
        var menu = new ContextMenu();
        var export = new MenuItem { Header = Loc.T("History.ExportMenu") };
        export.Click += async (_, _) => await ExportChatAsync(chat);
        var rename = new MenuItem { Header = Loc.T("History.RenameMenu") };
        rename.Click += (_, _) => RenameChat(chat);
        var delete = new MenuItem { Header = Loc.T("History.DeleteMenu") };
        delete.Click += async (_, _) => await DeleteChatAsync(chat);
        menu.Items.Add(export);
        menu.Items.Add(rename);
        menu.Items.Add(delete);
        anchor.ContextMenu = menu;
        menu.Open(anchor);
    }

    private void ChatHistoryList_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Pointer.Type == PointerType.Mouse) return;
        var item = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true) as ListBoxItem;
        if (item?.DataContext is not ChatSession chat) return;
        CancelHistoryHold();
        _historyHoldItem = item;
        _historyHoldChat = chat;
        _historyHoldTimer.Start();
    }

    private void CancelHistoryHold()
    {
        _historyHoldTimer.Stop();
        _historyHoldItem = null;
        _historyHoldChat = null;
    }

    private async void RenameChat(ChatSession chat)
    {
        var name = await DialogService.PromptAsync(this, Loc.T("History.RenamePrompt"), chat.Title);
        if (string.IsNullOrWhiteSpace(name)) return;
        chat.Title = Regex.Replace(name, @"\s+", " ").Trim();
        chat.IsManuallyNamed = true;
        if (IsActiveChat(chat)) ChatTitle.Text = chat.Title;
        await SaveChatsAsync();
    }

    private async Task DeleteChatAsync(ChatSession chat)
    {
        if (!await DialogService.ConfirmAsync(this, Loc.T("History.DeleteConfirm", chat.Title), Loc.T("History.DeleteTitle")))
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
            ChatStreamPhase.Thinking => Loc.T("Connection.Thinking"),
            ChatStreamPhase.Answering => Loc.T("Connection.Answering"),
            ChatStreamPhase.Searching => Loc.T("Connection.SearchingWeb"),
            ChatStreamPhase.AnalyzingResults => Loc.T("Connection.Analyzing"),
            _ => Loc.T("Connection.Waiting")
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
        var hasContent = !string.IsNullOrEmpty(update.Content) || !string.IsNullOrEmpty(update.Thinking);
        if (content.Children[0] is Control header) header.IsVisible = hasContent;
        card.Padding = hasContent ? new Thickness(16, 12, 16, 12) : new Thickness(13, 8, 13, 8);
        card.MinWidth = hasContent ? 520 : 0;
        view.Update(update);
        card.Tag = update.MessageText;
    }

    private sealed class StreamingMessageView : StackPanel
    {
        private readonly TextBlock _status;
        private readonly GeneratingDotsView _dots;
        private readonly SelectableTextBlock _thinking;
        private readonly Expander _thinkingSection;
        private readonly SelectableTextBlock _answer;

        public StreamingMessageView(bool privateMode)
        {
            _status = new TextBlock
            {
                FontSize = 12, Foreground = ThemeManager.BrushFor("#8E8E82"),
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8), IsVisible = false
            };
            _dots = new GeneratingDotsView();
            _thinking = CreateSelectableText(string.Empty, privateMode);
            _thinking.FontSize = 12;
            _thinkingSection = new Expander
            {
                Header = Loc.T("Message.ThinkingHeader"), Content = _thinking, IsVisible = false,
                Foreground = ThemeManager.BrushFor("#8E8E82"), FontSize = 12, Margin = new Thickness(0, 0, 0, 10)
            };
            _answer = CreateSelectableText(string.Empty, privateMode);
            Children.Add(_dots);
            Children.Add(_status);
            Children.Add(_thinkingSection);
            Children.Add(_answer);
        }

        public void Update(ChatStreamUpdate update)
        {
            _status.Text = update.Status;
            var hasContent = !string.IsNullOrEmpty(update.Content) || !string.IsNullOrEmpty(update.Thinking);
            _dots.IsVisible = !hasContent;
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

    /// <summary>Trzy animowane kropki wskaźnika trwającego generowania (bez własnego tła/ramki).</summary>
    private sealed class GeneratingDotsView : Border
    {
        private readonly Avalonia.Threading.DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(110) };
        private readonly Avalonia.Controls.Shapes.Ellipse[] _dots = new Avalonia.Controls.Shapes.Ellipse[3];
        private int _tick;

        public GeneratingDotsView()
        {
            Background = Brushes.Transparent;
            BorderThickness = new Thickness(0);
            Padding = new Thickness(0);
            HorizontalAlignment = HorizontalAlignment.Left;
            VerticalAlignment = VerticalAlignment.Center;
            Margin = new Thickness(0, 0, 0, 2);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Height = 18, VerticalAlignment = VerticalAlignment.Center };
            for (var index = 0; index < _dots.Length; index++)
            {
                var dot = new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 7, Height = 7, Fill = ThemeManager.BrushFor("#5E8C2C"),
                    VerticalAlignment = VerticalAlignment.Center,
                    RenderTransform = new Avalonia.Media.TranslateTransform()
                };
                _dots[index] = dot;
                row.Children.Add(dot);
            }
            Child = row;
            _timer.Tick += (_, _) =>
            {
                _tick++;
                for (var index = 0; index < _dots.Length; index++)
                {
                    var phase = (_tick + index * 2) % 6;
                    var offset = phase switch { 1 => -4, 2 => -7, 3 => -4, _ => 0 };
                    if (_dots[index].RenderTransform is Avalonia.Media.TranslateTransform transform) transform.Y = offset;
                }
            };
        }

        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _timer.Start();
        }

        protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            _timer.Stop();
            base.OnDetachedFromVisualTree(e);
        }
    }

    private Border CreateMessageCard(string author, string message, bool isUser, bool privateMode = false, bool fileCreation = false, string? sourcePrompt = null, DateTimeOffset? createdAt = null, ChatStats? stats = null, int messageIndex = -1, ChatSession? chat = null)
    {
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*"), Margin = new Thickness(0, 0, 0, 5) };
        header.Children.Add(new TextBlock
        {
            Text = author, FontSize = 11, FontWeight = FontWeight.Bold, LetterSpacing = 1, VerticalAlignment = VerticalAlignment.Center,
            Foreground = ThemeManager.BrushFor(isUser ? "#6F6F63" : "#5E8C2C")
        });
        var content = new StackPanel();
        content.Children.Add(header);
        var body = BuildMessageBody(message, !isUser, privateMode, fileCreation, sourcePrompt);
        content.Children.Add(new ContentControl { Content = body, HorizontalContentAlignment = HorizontalAlignment.Stretch });
        var footer = BuildMessageFooter(isUser, createdAt, stats);
        if (footer is not null) content.Children.Add(footer);

        var card = new Border
        {
            Background = ThemeManager.BrushFor(isUser ? "#EFF5E4" : "#F2F1EA"),
            BorderBrush = ThemeManager.BrushFor(isUser ? "#CBE59B" : "#DEDCCF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 12, 16, 12),
            Child = content,
            Tag = message,
            MaxWidth = isUser ? 660 : 820,
            MinWidth = isUser ? 0 : 520,
            HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Margin = new Thickness(isUser ? 44 : 0, 0, isUser ? 0 : 44, 18)
        };
        var copyItem = new MenuItem { Header = Loc.T("Message.Copy") };
        copyItem.Click += async (_, _) => await SetClipboardAsync(card.Tag as string ?? string.Empty);
        var menu = new ContextMenu { Items = { copyItem } };
        if (chat is not null && messageIndex >= 0)
        {
            if (isUser)
            {
                var editItem = new MenuItem { Header = Loc.T("Message.Edit") };
                var index = messageIndex;
                editItem.Click += async (_, _) => await EditAndResendAsync(index);
                menu.Items.Add(editItem);
            }
            else if (messageIndex == chat.Messages.Count - 1)
            {
                var regenerateItem = new MenuItem { Header = Loc.T("Message.Regenerate") };
                var index = messageIndex;
                regenerateItem.Click += async (_, _) => await RegenerateResponseAsync(index);
                menu.Items.Add(regenerateItem);
            }
        }
        card.ContextMenu = menu;
        return card;
    }

    private Control? BuildMessageFooter(bool isUser, DateTimeOffset? createdAt, ChatStats? stats)
    {
        var showTime = _settings.ShowMessageTime && createdAt is not null;
        var showStats = _settings.ShowMessageStats && !isUser && stats is not null;
        if (!showTime && !showStats) return null;
        var parts = new List<string>();
        if (showTime && createdAt is { } when)
        {
            var local = when.ToLocalTime();
            parts.Add(local.Date == DateTimeOffset.Now.Date
                ? local.ToString("HH:mm")
                : local.Date == DateTimeOffset.Now.Date.AddDays(-1)
                    ? Loc.T("Message.Yesterday", local.ToString("HH:mm"))
                    : $"{local:dd.MM} {local:HH:mm}");
        }
        if (showStats && stats is { } messageStats)
        {
            if (messageStats.ResponseTokens is { } tokens) parts.Add($"{tokens} tok");
            if (messageStats.TokensPerSecond is { } speed) parts.Add($"{speed:0.0} tok/s");
        }
        if (parts.Count == 0) return null;
        var text = new TextBlock
        {
            Text = string.Join(" · ", parts), FontSize = 10.5,
            Foreground = ThemeManager.BrushFor("#8E8E82"), HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 4, 0, 0)
        };
        if (stats is not null && _settings.ShowMessageStatsTooltip)
        {
            var tip = new List<string>();
            if (stats.PromptTokens is { } promptTokens) tip.Add(Loc.T("Message.StatPromptTokens", promptTokens));
            if (stats.ResponseTokens is { } responseTokens) tip.Add(Loc.T("Message.StatResponseTokens", responseTokens));
            if (stats.TokensPerSecond is { } tokensPerSecond) tip.Add(Loc.T("Message.StatSpeed", tokensPerSecond.ToString("0.0", CultureInfo.InvariantCulture)));
            if (stats.LoadSeconds is { } load) tip.Add(Loc.T("Message.StatLoad", load.ToString("0.00", CultureInfo.InvariantCulture)));
            if (stats.PromptSeconds is { } prompt) tip.Add(Loc.T("Message.StatPromptTime", prompt.ToString("0.00", CultureInfo.InvariantCulture)));
            if (stats.EvalSeconds is { } eval) tip.Add(Loc.T("Message.StatEval", eval.ToString("0.00", CultureInfo.InvariantCulture)));
            if (stats.TotalSeconds is { } total) tip.Add(Loc.T("Message.StatTotal", total.ToString("0.00", CultureInfo.InvariantCulture)));
            if (!string.IsNullOrWhiteSpace(stats.DoneReason)) tip.Add(Loc.T("Message.StatDoneReason", stats.DoneReason));
            ToolTip.SetTip(text, string.Join(Environment.NewLine, tip));
        }
        return text;
    }

    private Control BuildMessageBody(string message, bool isAssistant, bool privateMode, bool fileCreation = false, string? sourcePrompt = null)
    {
        if (!isAssistant) return CreateSelectableText(message, privateMode);
        var blockIndex = 0;
        return MarkdownMessageRenderer.Create(message, privateMode, (language, code) =>
        {
            var fileName = fileCreation ? RequestedFileName(sourcePrompt, language, blockIndex++) : null;
            return CreateCodeBlock(language, code, fileCreation, fileName);
        });
    }

    private static bool IsFileCreationRequest(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt)) return false;
        var text = prompt.ToLowerInvariant();
        var showCode = text.Contains("pokaż kod") || text.Contains("pokaz kod") || text.Contains("wyświetl kod") || text.Contains("show code");
        if (showCode) return false;
        return text.Contains("utwórz plik") || text.Contains("stworz plik") || text.Contains("stwórz plik") ||
               text.Contains("zapisz plik") || text.Contains("zapisz do pliku") || text.Contains("utwórz plik") ||
               text.Contains("wygeneruj plik") || text.Contains("create file") || text.Contains("write file") ||
               text.Contains("save file") || text.Contains("make a file");
    }

    private static string RequestedFileName(string? prompt, string language, int index)
    {
        var extension = ExtensionForLanguage(language);
        if (!string.IsNullOrWhiteSpace(prompt))
        {
            var match = Regex.Match(prompt, @"([A-Za-z0-9_\-]+\.(?:cs|txt|md|json|xml|html|css|js|ts|py|sql|yaml|yml|xaml|sh))");
            if (match.Success) return match.Groups[1].Value;
        }
        return index == 0 ? Loc.T("Message.FilePrefix") + "." + extension : Loc.T("Message.FilePrefix") + (index + 1) + "." + extension;
    }

    private static string ExtensionForLanguage(string language) => language.Trim().ToLowerInvariant() switch
    {
        "html" or "htm" => "html", "css" => "css", "cs" or "c#" or "csharp" => "cs", "xaml" => "xaml",
        "js" or "javascript" => "js", "ts" or "typescript" => "ts", "json" => "json", "xml" => "xml",
        "py" or "python" => "py", "sql" => "sql", "yaml" or "yml" => "yaml", "sh" or "bash" => "sh", _ => "txt"
    };

    private static SelectableTextBlock CreateSelectableText(string text, bool privateMode = false) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = ThemeManager.BrushFor("#2A2A24"),
        FontFamily = new FontFamily(ThemeManager.IsModern ? "Segoe UI" : "Cascadia Mono,Consolas,DejaVu Sans Mono,monospace"),
        FontSize = 14, LineHeight = 22, HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private Border CreateCodeBlock(string language, string code, bool collapsedAsFile = false, string? fileName = null)
    {
        var extension = ExtensionForLanguage(language);
        var suggestedName = string.IsNullOrWhiteSpace(fileName) ? Loc.T("Message.FilePrefix") + "." + extension : fileName;
        var editor = CreateCodeEditor(code);
        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto") };
        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(collapsedAsFile ? "*,Auto,Auto" : "*,Auto,Auto"),
            Background = ThemeManager.BrushFor("#32322A"), Margin = new Thickness(0), MinHeight = 36
        };

        var copy = CreateCodeActionButton(Loc.T("Message.CodeCopy"), "IconCopy", code);
        copy.Click += CopyText_Click;
        Grid.SetColumn(copy, 1);
        header.Children.Add(copy);

        var download = CreateCodeActionButton(Loc.T("Message.CodeDownload"), "IconDownload");
        download.Click += async (_, _) => await DownloadCodeAsync(code, language, suggestedName);
        Grid.SetColumn(download, 2);
        header.Children.Add(download);

        if (collapsedAsFile)
        {
            editor.IsVisible = false;
            var toggle = new Button
            {
                Content = $"▶  {suggestedName}", HorizontalAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(10, 6),
                Foreground = ThemeManager.BrushFor("#D8D6C8"), FontSize = 12
            };
            ToolTip.SetTip(toggle, Loc.T("Message.CodeToggleTooltip"));
            toggle.Click += (_, _) =>
            {
                editor.IsVisible = !editor.IsVisible;
                toggle.Content = $"{(editor.IsVisible ? "▼" : "▶")}  {suggestedName}";
            };
            Grid.SetColumn(toggle, 0);
            header.Children.Add(toggle);
            layout.Children.Add(header);
            Grid.SetRow(editor, 1);
            layout.Children.Add(editor);
            return new Border { Child = layout, CornerRadius = new CornerRadius(8), ClipToBounds = true, Margin = new Thickness(0, 8, 0, 12), HorizontalAlignment = HorizontalAlignment.Stretch };
        }

        header.Children.Insert(0, new TextBlock { Text = string.IsNullOrWhiteSpace(language) ? Loc.T("Message.CodeDefaultLanguage") : language, Foreground = ThemeManager.BrushFor("#D8D6C8"), FontSize = 11, Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center });
        layout.Children.Add(header);
        Grid.SetRow(editor, 1);
        layout.Children.Add(editor);
        return new Border { Child = layout, CornerRadius = new CornerRadius(8), ClipToBounds = true, Margin = new Thickness(0, 8, 0, 12), HorizontalAlignment = HorizontalAlignment.Stretch };
    }

    private Button CreateCodeActionButton(string text, string geometryKey, string? tag = null)
    {
        var icon = new Avalonia.Controls.Shapes.Path
        {
            Width = 13, Height = 13, Stretch = Stretch.Uniform,
            Stroke = ThemeManager.BrushFor("#D8D6C8"), StrokeThickness = 1.7,
            StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center
        };
        if (TryGetGeometry(geometryKey) is { } geometry) icon.Data = geometry;
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        content.Children.Add(icon);
        content.Children.Add(new TextBlock { Text = text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        var button = new Button { Content = content, Tag = tag };
        button.Classes.Add("codeAction");
        return button;
    }

    private static TextEditor CreateCodeEditor(string code)
    {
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
        return editor;
    }

    private async void CopyText_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string text }) await SetClipboardAsync(text);
    }

    private async Task SetClipboardAsync(string text)
    {
        try { if (Clipboard is { } clipboard) await clipboard.SetTextAsync(text); }
        catch (Exception exception) { await DialogService.ShowAsync(this, exception.Message, Loc.T("Dialog.Clipboard")); }
    }

    private async Task DownloadCodeAsync(string code, string language, string? suggestedName = null)
    {
        var extension = ExtensionForLanguage(language);
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Loc.T("Dialog.SaveCode"), SuggestedFileName = suggestedName ?? Loc.T("Message.FilePrefix") + "." + extension, DefaultExtension = extension,
                FileTypeChoices = [new FilePickerFileType(Loc.T("Dialog.FileType", extension)) { Patterns = ["*." + extension] }, FilePickerFileTypes.All]
            });
            if (file is null) return;
            await using var stream = await file.OpenWriteAsync();
            stream.SetLength(0);
            await using var writer = new StreamWriter(stream);
            await writer.WriteAsync(code);
        }
        catch (Exception exception) { await DialogService.ShowAsync(this, exception.Message, Loc.T("Dialog.SaveCodeTitle")); }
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

internal sealed record QueuedPrompt(string Text, List<SelectedAttachment> Attachments);

internal sealed class ChatSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = Loc.T("Chat.NewTitle");
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.Now;
    public bool IsManuallyNamed { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
    public string? FolderPath { get; set; }
    public string FolderAccess { get; set; } = "restricted";
    public bool ToolsEnabled { get; set; }
    public bool RagEnabled { get; set; }
    /// <summary>Dokumenty tekstowe/PDF dołączone w trybie folderu — wchodzą do korpusu RAG w kolejnych pytaniach.</summary>
    public List<SelectedAttachment> RagAttachments { get; set; } = [];
    public string? LastModel { get; set; }
    public Guid? LastProfileId { get; set; }
    public string? ContextSummary { get; set; }
    public int SummarizedMessageCount { get; set; }
    public string Preview
    {
        get
        {
            var text = Messages.LastOrDefault()?.DisplayContent ?? Messages.LastOrDefault()?.Content ?? Loc.T("Chat.NewTitle");
            return Regex.Replace(text[..Math.Min(text.Length, 240)], @"\s+", " ").Trim();
        }
    }
}
