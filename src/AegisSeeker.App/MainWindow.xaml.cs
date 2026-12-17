using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AegisSeeker.Core;
using Application = System.Windows.Application;
using Forms = System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;

namespace AegisSeeker.App;

public partial class MainWindow : Window
{
    private readonly StartupTimelineService _timelineService;
    private readonly StartupTimelineRepository _timelineRepository;
    private readonly AlertHistoryRepository _alertHistoryRepository;
    private readonly AegisSeekerSettingsStore _settingsStore;
    private readonly AegisThemePreferenceService _themePreferenceService;
    private readonly string _settingsPath;
    private readonly CurrentUserStartupRegistration _startupRegistration = new();
    private readonly IPerformanceSnapshotReader _performanceReader;
    private readonly WindowsProcessPerformanceReader _processPerformanceReader = new();
    private readonly OllamaLocalAssistantClient _localAssistantClient;
    private readonly DispatcherTimer _performanceTimer;
    private readonly string _databasePath;
    private readonly ObservableCollection<LocalChatMessage> _localChatMessages = [];
    private Forms.NotifyIcon? _trayIcon;
    private System.Drawing.Icon? _trayIconAsset;
    private readonly List<LocalAssistantTurn> _localAssistantConversation = [];
    private AegisSeekerSettings _settings;
    private PerformanceSnapshot? _latestPerformanceSnapshot;
    private SecurityInventorySnapshot? _latestSecuritySnapshot;
    private CancellationTokenSource? _localAssistantCancellation;
    private bool _isReadingPerformance;
    private bool _isCheckingLocalAssistant;
    private bool _isClosing;
    private bool _isHiddenToTray;
    private bool _isLoadingSettingsControls;
    private long _chatGeneration;

    public MainWindow()
    {
        InitializeComponent();

        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AegisSeeker");
        _databasePath = Path.Combine(dataDirectory, "inventory.db");
        _settingsPath = Path.Combine(dataDirectory, "settings.json");
        _settingsStore = new AegisSeekerSettingsStore(_settingsPath);
        _themePreferenceService = new AegisThemePreferenceService(_settingsStore);
        _settings = LoadSettings();
        AegisThemeManager.Apply(_settings.Theme, Application.Current.Resources);
        _timelineRepository = new StartupTimelineRepository(_databasePath);
        _timelineRepository.PruneEventsOlderThan(_settings.TimelineRetentionDays);
        _alertHistoryRepository = new AlertHistoryRepository(_databasePath);
        _alertHistoryRepository.PruneOlderThan(_settings.TimelineRetentionDays);
        _timelineService = new StartupTimelineService(
            new StartupRegistryReader(),
            _timelineRepository);
        _performanceReader = new WindowsPerformanceSnapshotReader();
        _localAssistantClient = new OllamaLocalAssistantClient();
        _performanceTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _performanceTimer.Tick += PerformanceTimer_Tick;
        Loaded += MainWindow_Loaded;
        StateChanged += MainWindow_StateChanged;
        Closed += (_, _) =>
        {
            _isClosing = true;
            _performanceTimer.Stop();
            _localAssistantCancellation?.Cancel();
            if (_trayIcon is not null)
            {
                _trayIcon.Visible = false;
                _trayIcon.ContextMenuStrip?.Dispose();
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _trayIconAsset?.Dispose();
            _trayIconAsset = null;
            if (_localAssistantCancellation is null)
            {
                _localAssistantClient.Dispose();
            }
        };

        LoadSettingsControls();
        UpdateTrayIcon();
        LocalChatHistory.ItemsSource = _localChatMessages;
        ConnectionsGrid.ItemsSource = Array.Empty<ProcessConnection>();
        ProcessPerformanceGrid.ItemsSource = Array.Empty<ProcessPerformanceReading>();
        SecurityPostureItems.ItemsSource = Array.Empty<SecurityPostureItem>();
        UpdateLocalAssistantControls();
        RefreshTimeline();
        StatusText.Text = $"Local database: {_databasePath}";
    }

    private void MainNavigation_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!SystemParameters.ClientAreaAnimation ||
            !ReferenceEquals(e.OriginalSource, MainNavigation) ||
            sender is not System.Windows.Controls.TabControl navigation ||
            navigation.SelectedContent is not UIElement page)
        {
            return;
        }

        var transform = new TranslateTransform(0, 7);
        page.RenderTransform = transform;
        page.Opacity = 0.88;

        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fadeIn = new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = easing
        };
        fadeIn.Completed += (_, _) =>
        {
            page.BeginAnimation(OpacityProperty, null);
            transform.BeginAnimation(TranslateTransform.YProperty, null);
            page.Opacity = 1;
            page.RenderTransform = Transform.Identity;
        };

        page.BeginAnimation(OpacityProperty, fadeIn);
        transform.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(7, 0, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = easing
            });
    }

    private void AlertDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { DataContext: AegisAlert alert })
        {
            return;
        }

        DetailsDialog.Show(
            this,
            alert.Title,
            $"Source: {alert.Source}\nLast observed: {alert.ObservedAt.ToLocalTime():f}\n{alert.HistorySummary}\n\nWhat was observed\n{alert.Observation}\n\nWhy it may matter\n{alert.WhatItMayMean}\n\nWhat this does not tell us\n{alert.Limitations}\n\nA safe next step\n{alert.SuggestedNextStep}");
    }

    private void ShowDismissedAlertsCheckBox_Click(object sender, RoutedEventArgs e) =>
        UpdateAlertHub();

    private void ToggleAlertDismissed_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { DataContext: AegisAlert alert })
        {
            return;
        }

        try
        {
            _alertHistoryRepository.SetDismissed(alert.Fingerprint, !alert.IsDismissed);
            UpdateAlertHub();
        }
        catch (Microsoft.Data.Sqlite.SqliteException exception)
        {
            AlertHubStatusText.Text = $"Could not update this alert: {exception.Message}";
        }
    }

    private void PerformanceFindingDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { DataContext: PerformanceFinding finding })
        {
            return;
        }

        DetailsDialog.Show(
            this,
            finding.Headline,
            $"What was observed\n{finding.Observation}\n\nWhy it may matter\nThis reading can be one factor in a slowdown, especially if it stays high while you notice a problem.\n\nWhat this does not tell us\nA short system-wide sample cannot identify the cause or which app is responsible.\n\nA safe next step\n{finding.ManualGuidance}");
    }

    private void ProcessPerformanceDetails_Click(object sender, RoutedEventArgs e) =>
        DetailsDialog.Show(
            this,
            "About per-process activity",
            "CPU is estimated from CPU time between samples. Memory is the process working set; I/O values are cumulative read/write bytes since each process started, not current disk speed.\n\nWindows may withhold details for protected or short-lived processes. An unavailable value is not zero, and this snapshot cannot identify whether activity is expected for your workload.");

    private void SecurityPostureDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: SecurityPostureItem item })
        {
            return;
        }

        var nextStep = item.State switch
        {
            SecurityPostureState.Unknown => "Check the relevant Windows Security page or your security app. An unavailable reading does not mean protection is off.",
            SecurityPostureState.Disabled => "Check the relevant Windows Security page or your security app to confirm this matches your setup. Aegis Seeker will not change it.",
            _ => "Keep using your usual security tools; this check is only one part of the picture."
        };
        DetailsDialog.Show(
            this,
            item.Name,
            $"Source: {item.Source}\nLast checked: {_latestSecuritySnapshot?.CapturedAt.ToLocalTime().ToString("f", CultureInfo.CurrentCulture) ?? "not available"}\n\nWhat was observed\n{item.Evidence}\n\nWhy it may matter\n{item.Explanation}\n\nWhat this does not tell us\nThis selected check does not show whether every protection feature is active or whether the PC is safe.\n\nA safe next step\n{nextStep}");
    }

    private void OpenWindowsSecurity_Click(object sender, RoutedEventArgs e) =>
        OpenWindowsPage("windowsdefender:", "Windows Security");

    private void OpenWindowsUpdateSettings_Click(object sender, RoutedEventArgs e) =>
        OpenWindowsPage("ms-settings:windowsupdate", "Windows Update settings");

    private void OpenWindowsPage(string uri, string pageName)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri)
            {
                UseShellExecute = true
            });
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            SettingsStatusText.Text = $"Could not open {pageName}: {exception.Message}";
        }
        catch (InvalidOperationException exception)
        {
            SettingsStatusText.Text = $"Could not open {pageName}: {exception.Message}";
        }
    }

    private void SecurityLimitsDetails_Click(object sender, RoutedEventArgs e) =>
        DetailsDialog.Show(
            this,
            "What this security snapshot covers",
            "Aegis Seeker complements antivirus and firewall tools; it does not replace them.\n\nIt reads selected Windows-reported security settings and, when requested, a point-in-time IPv4 connection table. It records endpoint and process metadata only, never network traffic contents.\n\nAn unavailable status does not mean protection is off. A familiar or unfamiliar process or endpoint alone cannot show whether activity is harmful. This snapshot cannot prove a device is safe or catch every threat.\n\nIf a setting is unclear, check Windows Security or the security product you use. Aegis Seeker does not change Windows settings.");

    private void ConnectionDetails_Click(object sender, RoutedEventArgs e) =>
        DetailsDialog.Show(
            this,
            "About connection details",
            "This view shows a point-in-time list of IPv4 TCP/UDP endpoints and associated process IDs, plus process path, start time, and file-company metadata when Windows allows access. File-company information comes from version metadata and is not a verified digital signature. It does not record network traffic or show what data was sent.\n\nA listening port does not prove a remote computer connected. Established TCP direction may be unclear, and UDP does not provide a remote endpoint in this snapshot. Short-lived connections may be missed.\n\nAn unfamiliar process or address is not proof of harmful activity. Check details with a trusted source before drawing conclusions.");

    private void StartupTimelineDetails_Click(object sender, RoutedEventArgs e) =>
        DetailsDialog.Show(
            this,
            "About startup changes",
            "When you capture an inventory, Aegis Seeker compares selected Run and RunOnce registry entries with the previous capture and notes changes.\n\nThis is not a complete list of everything that can start with Windows. A newly seen entry is an observation, not proof that it is unsafe.\n\nIf you do not recognize an entry, check its publisher and file location before taking action. Aegis Seeker does not remove or disable startup items.");

    private void AssistantDetails_Click(object sender, RoutedEventArgs e) =>
        DetailsDialog.Show(
            this,
            "About the local assistant",
            "The assistant uses Ollama on this computer and can refer to the latest readings, security snapshot, and startup history available to Aegis Seeker. Requests are not sent to a cloud model.\n\nAI answers can be incomplete or wrong. Verify important advice with a trusted source, and do not treat an unfamiliar process as malicious based on a chat reply. The assistant cannot change your PC.");

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        UpdatePerformanceTimer();
        if (_performanceTimer.IsEnabled)
        {
            _ = RefreshPerformanceAsync();
        }
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && _settings.MinimizeToTray)
        {
            UpdatePerformanceTimer();
            _trayIcon ??= CreateTrayIcon();
            _trayIcon.Visible = true;
            _isHiddenToTray = true;
            Hide();
            return;
        }

        UpdatePerformanceTimer();
        if (WindowState != WindowState.Minimized)
        {
            _ = RefreshPerformanceAsync();
        }
    }

    private void PerformanceTimer_Tick(object? sender, EventArgs e) =>
        _ = RefreshPerformanceAsync();

    private async Task RefreshPerformanceAsync()
    {
        if (_isReadingPerformance ||
            (_settings.PauseMonitoringWhenMinimized && WindowState == WindowState.Minimized))
        {
            return;
        }

        _isReadingPerformance = true;
        try
        {
            var snapshot = await Task.Run(_performanceReader.ReadSnapshot);
            _latestPerformanceSnapshot = snapshot;
            UpdatePerformanceView(snapshot);
            await RefreshProcessPerformanceAsync();
            StatusText.Text = $"Read-only monitoring - Local database: {_databasePath}";
        }
        catch (UnauthorizedAccessException exception)
        {
            ShowPerformanceError(exception);
        }
        catch (IOException exception)
        {
            ShowPerformanceError(exception);
        }
        catch (InvalidOperationException exception)
        {
            ShowPerformanceError(exception);
        }
        catch (Win32Exception exception)
        {
            ShowPerformanceError(exception);
        }
        finally
        {
            _isReadingPerformance = false;
        }
    }

    private async Task RefreshProcessPerformanceAsync()
    {
        try
        {
            var readings = await Task.Run(_processPerformanceReader.ReadSnapshot);
            ProcessPerformanceGrid.ItemsSource = readings;
            ProcessPerformanceNote.Text =
                $"{readings.Count} process(es) sampled at {DateTimeOffset.Now:t}. Protected process details may be unavailable.";
        }
        catch (UnauthorizedAccessException)
        {
            ProcessPerformanceNote.Text = "Some process metrics are unavailable due to Windows access limits.";
        }
        catch (Win32Exception)
        {
            ProcessPerformanceNote.Text = "Windows could not read process metrics this time.";
        }
        catch (InvalidOperationException)
        {
            ProcessPerformanceNote.Text = "Process metrics are temporarily unavailable.";
        }
    }

    private void UpdatePerformanceView(PerformanceSnapshot snapshot)
    {
        if (snapshot.CpuUsagePercent is { } cpuPercent)
        {
            CpuValueText.Text = $"{cpuPercent:F0}%";
            CpuUsageBar.Value = cpuPercent;
            CpuDetailsText.Text = "Total processor use between samples.";
        }
        else
        {
            CpuValueText.Text = "--";
            CpuUsageBar.Value = 0;
            CpuDetailsText.Text = "Collecting the first CPU sample...";
        }

        MemoryValueText.Text = $"{snapshot.MemoryUsagePercent:F0}%";
        MemoryUsageBar.Value = snapshot.MemoryUsagePercent;
        MemoryDetailsText.Text =
            $"{FormatBytes(snapshot.MemoryUsedBytes)} used of {FormatBytes(snapshot.MemoryTotalBytes)} physical memory.";

        if (snapshot.SystemDriveFreePercent is { } freePercent)
        {
            var usedPercent = Math.Max(0, 100 - freePercent);
            StorageValueText.Text = $"{usedPercent:F0}% used";
            StorageUsageBar.Value = usedPercent;
            StorageDetailsText.Text =
                $"{snapshot.SystemDrive} - {FormatBytes(snapshot.SystemDriveFreeBytes)} free of {FormatBytes(snapshot.SystemDriveTotalBytes)}.";
        }
        else
        {
            StorageValueText.Text = "Unavailable";
            StorageUsageBar.Value = 0;
            StorageDetailsText.Text = "System drive capacity could not be read.";
        }

        var findings = _settings.ShowInAppPerformanceAlerts
            ? PerformanceAdvisor.Analyze(snapshot)
            : Array.Empty<PerformanceFinding>();
        GuidanceItems.ItemsSource = findings;
        GuidanceEmptyText.Text = _settings.ShowInAppPerformanceAlerts
            ? "No common high-use indicators in this snapshot. Check again during a slowdown; readings can change quickly."
            : "In-app performance alerts are turned off in Settings. Current readings are still available above.";
        GuidanceEmptyText.Visibility = findings.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
        var refreshSeconds = PerformanceSamplingPolicy.GetRefreshIntervalSeconds(_settings);
        var mode = _settings.GameModeEnabled ? "Game Mode" : "Standard";
        PerformanceSampleText.Text =
            $"Updated {snapshot.CapturedAt.ToLocalTime():h:mm:ss tt} · {mode}, every {refreshSeconds}s";
        UpdateAlertHub();
    }

    private AegisSeekerSettings LoadSettings()
    {
        try
        {
            return _settingsStore.Load();
        }
        catch (InvalidDataException exception)
        {
            SettingsStatusText.Text = $"Could not load preferences; using defaults. {exception.Message}";
        }
        catch (IOException exception)
        {
            SettingsStatusText.Text = $"Could not load preferences; using defaults. {exception.Message}";
        }
        catch (UnauthorizedAccessException exception)
        {
            SettingsStatusText.Text = $"Could not load preferences; using defaults. {exception.Message}";
        }

        return new AegisSeekerSettings();
    }

    private void LoadSettingsControls()
    {
        _isLoadingSettingsControls = true;
        try
        {
            SelectComboBoxItem(ThemeComboBox, _settings.Theme);
            SelectComboBoxItem(RetentionDaysComboBox, _settings.TimelineRetentionDays);
            SelectComboBoxItem(RefreshIntervalComboBox, _settings.PerformanceRefreshIntervalSeconds);
            PauseWhenMinimizedCheckBox.IsChecked = _settings.PauseMonitoringWhenMinimized;
            GameModeCheckBox.IsChecked = _settings.GameModeEnabled;
            LaunchOnStartupCheckBox.IsChecked = _settings.LaunchOnStartup;
            MinimizeToTrayCheckBox.IsChecked = _settings.MinimizeToTray;
            ShowAlertsCheckBox.IsChecked = _settings.ShowInAppPerformanceAlerts;
            ShowSecurityAlertsCheckBox.IsChecked = _settings.ShowInAppSecurityAlerts;
            LocalAssistantEnabledCheckBox.IsChecked = _settings.LocalAssistantEnabled;
            LocalAssistantModelTextBox.Text = _settings.LocalAssistantModel;
        }
        finally
        {
            _isLoadingSettingsControls = false;
        }
    }

    private void ThemeComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isLoadingSettingsControls || e.OriginalSource != ThemeComboBox)
        {
            return;
        }

        try
        {
            var selectedTheme = ReadComboBoxText(ThemeComboBox);
            if (string.Equals(selectedTheme, _settings.Theme, StringComparison.Ordinal))
            {
                return;
            }

            _settings = _themePreferenceService.SaveSelection(_settings, selectedTheme);
            AegisThemeManager.Apply(_settings.Theme, Application.Current.Resources);
            SettingsStatusText.Text = $"{_settings.Theme} theme applied and saved.";
        }
        catch (ArgumentException exception)
        {
            SettingsStatusText.Text = $"Theme not changed: {exception.Message}";
            SelectComboBoxItem(ThemeComboBox, _settings.Theme);
        }
        catch (IOException exception)
        {
            SettingsStatusText.Text = $"Could not save theme: {exception.Message}";
            SelectComboBoxItem(ThemeComboBox, _settings.Theme);
        }
        catch (UnauthorizedAccessException exception)
        {
            SettingsStatusText.Text = $"Could not save theme: {exception.Message}";
            SelectComboBoxItem(ThemeComboBox, _settings.Theme);
        }
    }

    private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var updatedSettings = new AegisSeekerSettings
            {
                Theme = ReadComboBoxText(ThemeComboBox),
                TimelineRetentionDays = ReadComboBoxValue(RetentionDaysComboBox),
                PerformanceRefreshIntervalSeconds = ReadComboBoxValue(RefreshIntervalComboBox),
                PauseMonitoringWhenMinimized = PauseWhenMinimizedCheckBox.IsChecked == true,
                GameModeEnabled = GameModeCheckBox.IsChecked == true,
                LaunchOnStartup = LaunchOnStartupCheckBox.IsChecked == true,
                MinimizeToTray = MinimizeToTrayCheckBox.IsChecked == true,
                ShowInAppPerformanceAlerts = ShowAlertsCheckBox.IsChecked == true,
                ShowInAppSecurityAlerts = ShowSecurityAlertsCheckBox.IsChecked == true,
                LocalAssistantEnabled = LocalAssistantEnabledCheckBox.IsChecked == true,
                LocalAssistantModel = LocalAssistantModelTextBox.Text.Trim()
            };
            updatedSettings.Validate();
            var startupRegistrationChanged = updatedSettings.LaunchOnStartup != _settings.LaunchOnStartup;
            if (startupRegistrationChanged)
            {
                _startupRegistration.SetEnabled(updatedSettings.LaunchOnStartup);
            }

            try
            {
                _settingsStore.Save(updatedSettings);
            }
            catch
            {
                if (startupRegistrationChanged)
                {
                    _startupRegistration.SetEnabled(_settings.LaunchOnStartup);
                }

                throw;
            }

            _settings = updatedSettings;
            AegisThemeManager.Apply(_settings.Theme, Application.Current.Resources);
            UpdateTrayIcon();
            UpdatePerformanceTimer();
            LocalAssistantStatusText.Text = _settings.LocalAssistantEnabled
                ? "Local assistant enabled. Check that Ollama and the selected model are running on this PC."
                : "Local assistant is disabled in Settings. No model requests will be made.";
            if (_latestPerformanceSnapshot is not null)
            {
                UpdatePerformanceView(_latestPerformanceSnapshot);
            }
            UpdateAlertHub();
            if (!_settings.LocalAssistantEnabled)
            {
                _localAssistantCancellation?.Cancel();
            }
            UpdateLocalAssistantControls();

            var deletedEvents = _timelineRepository.PruneEventsOlderThan(_settings.TimelineRetentionDays);
            var deletedAlerts = _alertHistoryRepository.PruneOlderThan(_settings.TimelineRetentionDays);
            RefreshTimeline();
            SettingsStatusText.Text = deletedEvents == 0 && deletedAlerts == 0
                ? "Preferences saved on this device."
                : $"Preferences saved. Removed {deletedEvents} expired timeline event(s) and {deletedAlerts} alert-history record(s).";
        }
        catch (ArgumentException exception)
        {
            SettingsStatusText.Text = $"Preferences not saved: {exception.Message}";
        }
        catch (IOException exception)
        {
            SettingsStatusText.Text = $"Could not save preferences: {exception.Message}";
        }
        catch (UnauthorizedAccessException exception)
        {
            SettingsStatusText.Text = $"Could not save preferences: {exception.Message}";
        }
        catch (System.Security.SecurityException exception)
        {
            SettingsStatusText.Text = $"Could not update the current-user startup preference: {exception.Message}";
        }
        catch (InvalidOperationException exception)
        {
            SettingsStatusText.Text = $"Could not update the current-user startup preference: {exception.Message}";
        }
        catch (Microsoft.Data.Sqlite.SqliteException exception)
        {
            SettingsStatusText.Text = $"Preferences were saved, but timeline retention could not be applied: {exception.Message}";
        }
    }

    private async void CheckLocalAssistantButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_settings.LocalAssistantEnabled || _isCheckingLocalAssistant || _localAssistantCancellation is not null)
        {
            return;
        }

        _isCheckingLocalAssistant = true;
        var cancellation = new CancellationTokenSource();
        _localAssistantCancellation = cancellation;
        UpdateLocalAssistantControls();
        LocalAssistantStatusText.Text = "Checking Ollama and the configured model on this PC...";
        try
        {
            var availability = await _localAssistantClient.CheckAvailabilityAsync(
                _settings.LocalAssistantModel,
                cancellation.Token);
            LocalAssistantStatusText.Text = availability.Message;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            LocalAssistantStatusText.Text = "Local model check cancelled.";
        }
        catch (ArgumentException exception)
        {
            LocalAssistantStatusText.Text = $"Local model setting is invalid: {exception.Message}";
        }
        finally
        {
            cancellation.Dispose();
            _localAssistantCancellation = null;
            _isCheckingLocalAssistant = false;
            if (_isClosing)
            {
                _localAssistantClient.Dispose();
            }
            UpdateLocalAssistantControls();
        }
    }

    private async void AskLocalAssistantButton_Click(object sender, RoutedEventArgs e)
    {
        var question = LocalAssistantQuestionTextBox.Text.Trim();
        if (!_settings.LocalAssistantEnabled)
        {
            LocalAssistantStatusText.Text = "Local chat is disabled in Settings.";
            return;
        }

        if (_isCheckingLocalAssistant || _localAssistantCancellation is not null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(question))
        {
            LocalAssistantStatusText.Text = "Enter a question first.";
            return;
        }

        if (!string.Equals(
                LocalAssistantModelTextBox.Text.Trim(),
                _settings.LocalAssistantModel,
                StringComparison.Ordinal))
        {
            LocalAssistantStatusText.Text = "Save the model name in Settings before asking.";
            return;
        }

        IReadOnlyList<TimelineEvent> recentEvents;
        try
        {
            recentEvents = _timelineRepository.GetRecentEvents(10);
        }
        catch (Microsoft.Data.Sqlite.SqliteException exception)
        {
            LocalAssistantStatusText.Text = $"Could not read the local timeline: {exception.Message}";
            return;
        }

        var cancellation = new CancellationTokenSource();
        _localAssistantCancellation = cancellation;
        var chatGeneration = _chatGeneration;
        _localChatMessages.Add(new LocalChatMessage("You", question));
        LocalAssistantQuestionTextBox.Clear();
        LocalAssistantStatusText.Text = "Generating a reply with the local model...";
        UpdateLocalAssistantControls();
        ScrollChatToEnd();

        try
        {
            var reply = await _localAssistantClient.AskAsync(
                _settings.LocalAssistantModel,
                question,
                _latestPerformanceSnapshot,
                recentEvents,
                _localAssistantConversation,
                cancellation.Token,
                _latestSecuritySnapshot);

            if (chatGeneration != _chatGeneration)
            {
                return;
            }

            LocalAssistantStatusText.Text = reply.Message;
            if (reply.Succeeded && reply.Answer is not null)
            {
                _localChatMessages.Add(new LocalChatMessage("Aegis Seeker", reply.Answer));
                _localAssistantConversation.Add(new LocalAssistantTurn("user", question));
                _localAssistantConversation.Add(new LocalAssistantTurn("assistant", reply.Answer));
                if (_localAssistantConversation.Count > 8)
                {
                    _localAssistantConversation.RemoveRange(
                        0,
                        _localAssistantConversation.Count - 8);
                }
            }
            else
            {
                _localChatMessages.Add(new LocalChatMessage("Aegis Seeker", reply.Message));
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            if (chatGeneration != _chatGeneration)
            {
                return;
            }

            LocalAssistantStatusText.Text = "Local model request cancelled.";
            _localChatMessages.Add(new LocalChatMessage("Aegis Seeker", "Request cancelled."));
        }
        catch (ArgumentException exception)
        {
            LocalAssistantStatusText.Text = $"Could not prepare the local request: {exception.Message}";
        }
        finally
        {
            cancellation.Dispose();
            _localAssistantCancellation = null;
            if (_isClosing)
            {
                _localAssistantClient.Dispose();
            }
            UpdateLocalAssistantControls();
            ScrollChatToEnd();
        }
    }

    private void CancelLocalAssistantButton_Click(object sender, RoutedEventArgs e) =>
        _localAssistantCancellation?.Cancel();

    private void ClearLocalChatButton_Click(object sender, RoutedEventArgs e)
    {
        _localChatMessages.Clear();
        _localAssistantConversation.Clear();
        LocalAssistantStatusText.Text = _settings.LocalAssistantEnabled
            ? "Conversation cleared from this app session."
            : "Local chat is disabled in Settings.";
    }

    private void UpdateLocalAssistantControls()
    {
        var isBusy = _isCheckingLocalAssistant || _localAssistantCancellation is not null;
        CheckLocalAssistantButton.IsEnabled = _settings.LocalAssistantEnabled && !isBusy;
        AskLocalAssistantButton.IsEnabled = _settings.LocalAssistantEnabled && !isBusy;
        CancelLocalAssistantButton.IsEnabled = _localAssistantCancellation is not null;
        ClearLocalChatButton.IsEnabled = !isBusy;
        LocalAssistantQuestionTextBox.IsEnabled = _settings.LocalAssistantEnabled && !isBusy;
        if (!_settings.LocalAssistantEnabled)
        {
            LocalAssistantStatusText.Text = "Local assistant is disabled in Settings. No model requests will be made.";
        }
    }

    private void ScrollChatToEnd() =>
        LocalChatScrollViewer.ScrollToEnd();

    private async void RefreshSecurityButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshSecurityButton.IsEnabled = false;
        RefreshSecurityButton.Content = "Collecting local snapshot...";
        SecuritySampleText.Text = "Reading selected Windows security settings and IPv4 endpoints locally.";
        try
        {
            var snapshot = await Task.Run(
                () => new WindowsSecurityInventoryReader().ReadSnapshot());
            _latestSecuritySnapshot = snapshot;
            SecurityPostureItems.ItemsSource = snapshot.Posture;
            ConnectionsGrid.ItemsSource = snapshot.Connections;
            ConnectionCollectionNote.Text = snapshot.Connections.Count == 0
                ? $"{snapshot.ConnectionCollectionNote} No IPv4 endpoint rows were returned at capture time; brief connections may not appear."
                : snapshot.ConnectionCollectionNote;
            SecuritySampleText.Text =
                $"Captured {snapshot.CapturedAt.ToLocalTime():h:mm:ss tt}. This is a point-in-time inventory, not continuous monitoring.";
            UpdateAlertHub();
        }
        catch (Exception exception) when (
            exception is UnauthorizedAccessException or
            IOException or
            InvalidOperationException or
            Win32Exception or
            ManagementException or
            COMException)
        {
            ShowSecurityError(exception);
        }
        finally
        {
            RefreshSecurityButton.IsEnabled = true;
            RefreshSecurityButton.Content = "Refresh security overview";
        }
    }

    private void ShowSecurityError(Exception exception)
    {
        SecuritySampleText.Text = $"Security inventory failed: {exception.Message}";
        ConnectionCollectionNote.Text =
            "The previous snapshot is retained in this view; refresh to try again. A failed query is not evidence that the PC is unsafe.";
    }

    private void UpdatePerformanceTimer()
    {
        _performanceTimer.Stop();
        _performanceTimer.Interval = TimeSpan.FromSeconds(
            PerformanceSamplingPolicy.GetRefreshIntervalSeconds(_settings));

        if (IsLoaded &&
            !(_settings.PauseMonitoringWhenMinimized && WindowState == WindowState.Minimized))
        {
            _performanceTimer.Start();
        }
    }

    private static void SelectComboBoxItem(System.Windows.Controls.ComboBox comboBox, int value)
    {
        comboBox.SelectedItem = comboBox.Items
            .OfType<System.Windows.Controls.ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(
                item.Tag?.ToString(),
                value.ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal));
    }

    private static void SelectComboBoxItem(System.Windows.Controls.ComboBox comboBox, string value)
    {
        comboBox.SelectedItem = comboBox.Items
            .OfType<System.Windows.Controls.ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), value, StringComparison.Ordinal));
    }

    private static string ReadComboBoxText(System.Windows.Controls.ComboBox comboBox)
    {
        if (comboBox.SelectedItem is not System.Windows.Controls.ComboBoxItem selectedItem ||
            string.IsNullOrWhiteSpace(selectedItem.Tag?.ToString()))
        {
            throw new ArgumentException("Select a value from each settings list.");
        }

        return selectedItem.Tag.ToString()!;
    }

    private void UpdateAlertHub()
    {
        try
        {
            var newObservations = AlertHubBuilder.Build(
                _latestPerformanceSnapshot,
                _latestSecuritySnapshot,
                _settings.ShowInAppPerformanceAlerts,
                _settings.ShowInAppSecurityAlerts);
            _alertHistoryRepository.RecordObservations(newObservations);
            var history = _alertHistoryRepository.GetHistory(
                ShowDismissedAlertsCheckBox.IsChecked == true);
            AlertHubItems.ItemsSource = history;
            AlertHubEmptyText.Text = ShowDismissedAlertsCheckBox.IsChecked == true
                ? "No observations have been recorded yet."
                : "No active observations. Turn on “Show dismissed observations” to review dismissed items.";
            AlertHubEmptyText.Visibility = history.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            AlertHubStatusText.Text =
                $"{history.Count} alert-history record(s) shown. Records are stored locally using the timeline retention period.";
        }
        catch (Exception exception) when (
            exception is Microsoft.Data.Sqlite.SqliteException or FormatException)
        {
            AlertHubItems.ItemsSource = Array.Empty<AegisAlert>();
            AlertHubEmptyText.Text = "Alert history is unavailable.";
            AlertHubEmptyText.Visibility = Visibility.Visible;
            AlertHubStatusText.Text = $"Could not read or save alert history: {exception.Message}";
        }
    }

    private void UpdateTrayIcon()
    {
        if (!_settings.MinimizeToTray)
        {
            if (_isHiddenToTray)
            {
                RestoreFromTray();
            }

            if (_trayIcon is not null)
            {
                _trayIcon.Visible = false;
                _trayIcon.ContextMenuStrip?.Dispose();
                _trayIcon.Dispose();
                _trayIcon = null;
            }

            _trayIconAsset?.Dispose();
            _trayIconAsset = null;
            return;
        }

        _trayIcon ??= CreateTrayIcon();
    }

    private Forms.NotifyIcon CreateTrayIcon()
    {
        var resource = Application.GetResourceStream(
            new Uri("pack://application:,,,/AegisSeeker.App;component/Assets/aegis-seeker-icon.ico"));
        if (resource is null)
        {
            throw new InvalidOperationException("The Aegis Seeker tray icon resource could not be loaded.");
        }

        using (resource.Stream)
        {
            _trayIconAsset = new System.Drawing.Icon(resource.Stream);
        }

        var menu = new Forms.ContextMenuStrip();
        var openItem = new Forms.ToolStripMenuItem("Open Aegis Seeker");
        openItem.Click += (_, _) => RestoreFromTray();
        var exitItem = new Forms.ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => Close();
        menu.Items.Add(openItem);
        menu.Items.Add(exitItem);

        var trayIcon = new Forms.NotifyIcon
        {
            Icon = _trayIconAsset,
            Text = "Aegis Seeker",
            ContextMenuStrip = menu
        };
        trayIcon.DoubleClick += (_, _) => RestoreFromTray();
        return trayIcon;
    }

    private void RestoreFromTray()
    {
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
        }

        _isHiddenToTray = false;
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ClearApplicationDataButton_Click(object sender, RoutedEventArgs e)
    {
        var confirmation = $"""
            This will clear only Aegis Seeker data:

            • Saved startup inventory and timeline records in { _databasePath }
              (including Alert Hub history and dismissal choices)
              (the empty database file and schema will remain for reuse)
            • Aegis Seeker preferences in { _settingsPath } (preferences return to defaults)
            • The current in-memory chat and security snapshot
            • Only the Aegis Seeker value at {CurrentUserStartupRegistration.RegistryValuePath}

            Other files, registry values, Ollama models, and Windows settings will not be changed.

            Continue?
            """;
        if (MessageBox.Show(
                this,
                confirmation,
                "Clear Aegis Seeker data",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            _startupRegistration.SetEnabled(false);
            _timelineRepository.ClearAllData();
            if (File.Exists(_settingsPath))
            {
                File.Delete(_settingsPath);
            }

            _localAssistantCancellation?.Cancel();
            _chatGeneration++;
            _localChatMessages.Clear();
            _localAssistantConversation.Clear();
            _latestSecuritySnapshot = null;
            SecurityPostureItems.ItemsSource = Array.Empty<SecurityPostureItem>();
            ConnectionsGrid.ItemsSource = Array.Empty<ProcessConnection>();
            ConnectionCollectionNote.Text = "Security snapshot cleared. Refresh to capture a new local snapshot.";
            _settings = new AegisSeekerSettings();
            AegisThemeManager.Apply(_settings.Theme, Application.Current.Resources);
            LoadSettingsControls();
            UpdateTrayIcon();
            UpdatePerformanceTimer();
            if (_latestPerformanceSnapshot is not null)
            {
                UpdatePerformanceView(_latestPerformanceSnapshot);
            }

            UpdateLocalAssistantControls();
            RefreshTimeline();
            AlertHubItems.ItemsSource = Array.Empty<AegisAlert>();
            AlertHubEmptyText.Text = "No observations have been recorded yet.";
            AlertHubEmptyText.Visibility = Visibility.Visible;
            AlertHubStatusText.Text = "Alert history cleared.";
            SettingsStatusText.Text = "Aegis Seeker data cleared. Preferences are reset to defaults; unrelated data was left untouched.";
        }
        catch (Exception exception) when (
            exception is IOException or
            UnauthorizedAccessException or
            System.Security.SecurityException or
            Microsoft.Data.Sqlite.SqliteException)
        {
            SettingsStatusText.Text = $"Could not clear all Aegis Seeker data: {exception.Message}";
        }
    }

    private static int ReadComboBoxValue(System.Windows.Controls.ComboBox comboBox)
    {
        if (comboBox.SelectedItem is not System.Windows.Controls.ComboBoxItem selectedItem ||
            !int.TryParse(selectedItem.Tag?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            throw new ArgumentException("Select a value from each settings list.");
        }

        return value;
    }

    private void ShowPerformanceError(Exception exception)
    {
        PerformanceSampleText.Text = "Live readings unavailable";
        StatusText.Text = $"Performance sample failed: {exception.Message}";
    }

    private static string FormatBytes(ulong bytes)
    {
        var value = (double)bytes;
        var unit = 0;
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:F1} {units[unit]}";
    }

    private void CaptureButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var recordedEvents = _timelineService.CaptureStartupInventory();
            _timelineRepository.PruneEventsOlderThan(_settings.TimelineRetentionDays);
            RefreshTimeline();
            StatusText.Text = recordedEvents[0].ChangeType switch
            {
                "Baseline" => "Initial inventory saved. Future captures will show observed changes.",
                "No changes" => recordedEvents[0].Details,
                _ => $"Recorded {recordedEvents.Count} startup inventory change(s)."
            };
        }
        catch (UnauthorizedAccessException exception)
        {
            ShowCaptureError(exception);
        }
        catch (IOException exception)
        {
            ShowCaptureError(exception);
        }
        catch (Microsoft.Data.Sqlite.SqliteException exception)
        {
            ShowCaptureError(exception);
        }
        catch (System.Security.SecurityException exception)
        {
            ShowCaptureError(exception);
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            ShowCaptureError(exception);
        }
    }

    private void RefreshTimeline() =>
        TimelineGrid.ItemsSource = _timelineService.GetRecentEvents();

    private void ShowCaptureError(Exception exception)
    {
        StatusText.Text = $"Capture failed: {exception.Message}";
        MessageBox.Show(this, exception.Message, "Startup inventory failed", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}