using Aldren.Contracts;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Aldren.App.Setup;

/// <summary>
/// First-run setup (Phase 10): welcome, your name and ALDREN's tone, the model folder, the downloads, voice, the text
/// hotkey and startup, then the optional extras. Opens while settings say setup hasn't finished; Settings > About runs it
/// again. Every step saves as you leave it, so closing the window part-way loses nothing.
/// </summary>
public sealed partial class SetupWindow : Window
{
    private static readonly string[] Personalities = ["friendly", "professional", "concise", "detailed", "serious", "sarcastic"];
    private static readonly string[] VoiceAssets = ["parakeet", "supertonic", "silero"];

    private readonly List<(Action Build, Func<Task<bool>> Leave)> _steps = [];
    private readonly DispatcherQueueTimer _poll;
    private int _step;
    private bool _busy;
    private SetupInfo _info = null!;
    private AldrenSettings _settings = AldrenSettings.Default;
    private StartupState _startup = StartupState.Off;
    private string _folder = "";
    private string _coreFolder = "";
    private bool _downloaded;
    private InfoBar? _note;

    // The controls of the step on screen, read when you leave it.
    private TextBox _nameBox = null!;
    private ComboBox _toneBox = null!;
    private TextBlock _folderText = null!;
    private TextBlock _freeText = null!;
    private ProgressBar _bar = null!;
    private TextBlock _status = null!;
    private Button _download = null!;
    private Button _stop = null!;
    private TextBox _pttBox = null!;
    private ToggleSwitch _speakToggle = null!;
    private TextBox _hotkeyBox = null!;
    private ToggleSwitch _startupToggle = null!;
    private ToggleSwitch _updatesToggle = null!;

    public SetupWindow()
    {
        InitializeComponent();
        WindowChrome.Apply(this, Root, TitleBar);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsMaximizable = false;
        }

        WindowChrome.CentreOn(this, WindowChrome.CurrentMonitor(), 760, 660);
        _poll = DispatcherQueue.CreateTimer();
        _poll.Interval = TimeSpan.FromMilliseconds(400);
        _poll.Tick += async (_, _) => await PollAsync();
        Closed += (_, _) => _poll.Stop();

        _steps.Add((BuildWelcome, () => Task.FromResult(true)));
        _steps.Add((BuildYou, LeaveYouAsync));
        _steps.Add((BuildFolder, LeaveFolderAsync));
        _steps.Add((BuildDownload, LeaveDownloadAsync));
        _steps.Add((BuildVoice, LeaveVoiceAsync));
        _steps.Add((BuildTyping, LeaveTypingAsync));
        _steps.Add((BuildExtras, FinishAsync));
        foreach (var _ in _steps)
        {
            Dots.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = (Brush)Application.Current.Resources["AldrenBrandBrush"] });
        }

        Root.Loaded += async (_, _) => await LoadAsync();
    }

    private static IAldrenCore Core => ShellApp.Instance.Core
        ?? throw new InvalidOperationException("ALDREN's background service isn't connected. It's starting up; try again in a moment.");

    private async Task LoadAsync()
    {
        NextButton.IsEnabled = false;
        try
        {
            _info = await Core.GetSetupInfoAsync(null, CancellationToken.None);
            _settings = await Core.GetSettingsAsync(CancellationToken.None);
            _startup = (await Core.GetStatusAsync(CancellationToken.None)).StartWithWindows;
            _coreFolder = _info.ModelFolder;
            // Keep a folder that's chosen or already holds models; otherwise suggest one with room.
            _folder = _settings.Setup.ModelFolder ?? (_info.Assets.Any(a => a.Present) ? _info.ModelFolder : _info.SuggestedFolder);
            Show(0);
        }
        catch (Exception ex)
        {
            Page.Children.Clear();
            Heading("Setup can't start yet");
            Text(ex.Message);
        }
        finally
        {
            NextButton.IsEnabled = true;
        }
    }

    private void Show(int step)
    {
        _step = step;
        _note = null;
        Page.Children.Clear();
        SkipButton.Visibility = Visibility.Collapsed;
        NextButton.IsEnabled = true;
        _steps[step].Build();
        BackButton.IsEnabled = step > 0;
        BackButton.Visibility = step > 0 ? Visibility.Visible : Visibility.Collapsed;
        NextButton.Content = step == 0 ? "Get started" : step == _steps.Count - 1 ? "Finish" : "Next";
        for (var i = 0; i < Dots.Children.Count; i++)
        {
            ((Ellipse)Dots.Children[i]).Opacity = i == step ? 1 : i < step ? 0.55 : 0.2;
        }

        Scroll.ChangeView(null, 0, null, disableAnimation: true);
    }

    private async void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        NextButton.IsEnabled = false;
        BackButton.IsEnabled = false;
        try
        {
            if (await _steps[_step].Leave() && _step < _steps.Count - 1)
            {
                Show(_step + 1);
            }
        }
        catch (Exception ex)
        {
            Note(ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            _busy = false;
            NextButton.IsEnabled = !(_step == 3 && Missing() > 0 && !_downloaded);
            BackButton.IsEnabled = _step > 0;
        }
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (!_busy && _step > 0)
        {
            Show(_step - 1);
        }
    }

    /// <summary>"Later" on the download step: go on without the models; ALDREN says what's missing until you run setup again.</summary>
    private void OnSkipClick(object sender, RoutedEventArgs e)
    {
        if (!_busy)
        {
            Show(_step + 1);
        }
    }

    // Step 1: what ALDREN is.
    private void BuildWelcome()
    {
        var mark = new Grid { Width = 60, Height = 60, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 6) };
        mark.Children.Add(new Ellipse { Width = 54, Height = 54, Stroke = Brand, StrokeThickness = 8 });
        mark.Children.Add(new Ellipse { Width = 15, Height = 15, Fill = Brand });
        Page.Children.Add(mark);
        Heading("Welcome to ALDREN");
        Text("A personal assistant that runs on this PC. Talk to it or type: it answers, opens and arranges your apps, keeps your reminders and tasks, and helps you focus.");
        var download = Missing();
        Card(Points(
            ("", "Private by design", "Your voice, files, memories and screen stay on this PC. ALDREN goes online only when you ask it to look something up."),
            ("", "You stay in charge", "Anything risky asks you first, and Settings > Permissions decides what ALDREN may do at all."),
            ("", "A few minutes", download > 0
                ? $"A few questions, then the models download (about {Size(download)})."
                : "A few questions; the models are already on this PC.")));
    }

    // Step 2: your name and ALDREN's tone.
    private void BuildYou()
    {
        Heading("About you");
        Text("ALDREN calls you \"boss\" until it knows your name. Your name is kept as a memory on this PC; Settings > Memory shows it.");
        _nameBox = new TextBox { Header = "What should ALDREN call you?", PlaceholderText = "Your first name", MaxLength = 60, Text = _nameBox?.Text ?? "" };
        _toneBox = new ComboBox
        {
            Header = "How ALDREN talks",
            ItemsSource = new[] { "Friendly", "Professional", "Concise", "Detailed", "Serious", "Sarcastic" },
            SelectedIndex = Math.Max(0, Array.IndexOf(Personalities, _settings.General.Personality)),
            MinWidth = 220,
        };
        Card(new StackPanel { Spacing = 16, Children = { _nameBox, _toneBox } });
        Text("You can switch any time: say \"switch to concise mode\", or use Settings > Modes.", 0.6);
    }

    private async Task<bool> LeaveYouAsync()
    {
        if (_nameBox.Text.Trim() is { Length: > 0 } name)
        {
            try
            {
                await Core.SetUserNameAsync(name, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Note(Reason(ex), InfoBarSeverity.Warning);
                return false;
            }
        }

        var tone = Personalities[Math.Max(0, _toneBox.SelectedIndex)];
        return await SaveAsync(s => s with { General = s.General with { Personality = tone } });
    }

    // Step 3: the model folder.
    private void BuildFolder()
    {
        Heading("Where ALDREN keeps its models");
        var missing = Missing();
        Text(missing > 0
            ? $"The language and voice models need about {Size(missing)}, plus room to unpack. Choose a drive with space to spare: they stay there until you delete them."
            : "The models are already in this folder.");
        _folderText = new TextBlock { Text = _folder, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        _freeText = Secondary("");
        var change = new Button { Content = "Change…", VerticalAlignment = VerticalAlignment.Center };
        change.Click += async (_, _) => await PickFolderAsync();
        var row = new Grid { ColumnSpacing = 12 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(new StackPanel { Spacing = 3, Children = { _folderText, _freeText } });
        Grid.SetColumn(change, 1);
        row.Children.Add(change);
        Card(row);
        Card(Points(("", _info.Tier == "gpu" ? "This PC: graphics card" : "This PC: processor", _info.TierReason)));
        _ = RefreshFolderAsync();
    }

    private async Task PickFolderAsync()
    {
        var picker = new Windows.Storage.Pickers.FolderPicker { SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.ComputerFolder };
        picker.FileTypeFilter.Add("*");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        if (await picker.PickSingleFolderAsync() is not { } picked)
        {
            return;
        }

        // A whole drive gets its own folder rather than models loose in its root.
        _folder = System.IO.Path.GetPathRoot(picked.Path) == picked.Path ? System.IO.Path.Combine(picked.Path, "AldrenData") : picked.Path;
        _folderText.Text = _folder;
        await RefreshFolderAsync();
    }

    private async Task RefreshFolderAsync()
    {
        try
        {
            _info = await Core.GetSetupInfoAsync(_folder, CancellationToken.None);
            var missing = Missing();
            _freeText.Text = _info.FreeBytes < 0
                ? "Free space unknown."
                : _info.FreeBytes < missing * 13 / 10
                    ? $"Only {Size(_info.FreeBytes)} free on that drive: not enough. Choose another."
                    : $"{Size(_info.FreeBytes)} free on that drive.";
        }
        catch (Exception ex)
        {
            _freeText.Text = Reason(ex);
        }
    }

    private async Task<bool> LeaveFolderAsync()
    {
        await RefreshFolderAsync();
        if (_info.FreeBytes >= 0 && _info.FreeBytes < Missing() * 13 / 10)
        {
            Note("That drive doesn't have room for the models. Choose a folder on another drive.", InfoBarSeverity.Warning);
            return false;
        }

        return true;
    }

    // Step 4: the downloads.
    private void BuildDownload()
    {
        Heading("Download the models");
        Text($"From their publishers on GitHub and Hugging Face, each checked against its published checksum before it's unpacked, into {_folder}.");
        var list = new StackPanel { Spacing = 8 };
        foreach (var asset in _info.Assets)
        {
            var line = new Grid { ColumnSpacing = 12 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.Children.Add(new TextBlock { Text = asset.Title, TextWrapping = TextWrapping.Wrap });
            var size = Secondary(asset.Present ? "already here" : Size(asset.Bytes));
            Grid.SetColumn(size, 1);
            line.Children.Add(size);
            list.Children.Add(line);
        }

        Card(list);
        var missing = Missing();
        _bar = new ProgressBar { Minimum = 0, Maximum = 1000, Visibility = Visibility.Collapsed };
        _status = Secondary(missing > 0 ? "Nothing is downloaded until you click Download." : "Everything is here already.");
        _download = new Button { Content = $"Download {Size(missing)}", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        _download.Click += async (_, _) => await StartDownloadAsync();
        _stop = new Button { Content = "Stop", Visibility = Visibility.Collapsed };
        _stop.Click += async (_, _) => await Core.CancelModelDownloadAsync(CancellationToken.None);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { _download, _stop } };
        buttons.Visibility = missing > 0 ? Visibility.Visible : Visibility.Collapsed;
        Page.Children.Add(new StackPanel { Spacing = 8, Margin = new Thickness(0, 4, 0, 0), Children = { _bar, _status, buttons } });
        if (missing > 0 && !_downloaded)
        {
            NextButton.IsEnabled = false;
            SkipButton.Visibility = Visibility.Visible;
            Text("Later skips this for now: ALDREN then handles quick commands only, and says what's missing until you run setup again (Settings > About).", 0.6);
        }

        _ = ResumeIfRunningAsync();
    }

    private async Task ResumeIfRunningAsync()
    {
        if ((await Core.GetDownloadProgressAsync(CancellationToken.None)).Running)
        {
            Downloading(true);
            _poll.Start();
        }
    }

    private async Task StartDownloadAsync()
    {
        try
        {
            await Core.StartModelDownloadAsync(_folder, _info.Tier, CancellationToken.None);
            Downloading(true);
            _poll.Start();
        }
        catch (Exception ex)
        {
            Note(Reason(ex), InfoBarSeverity.Error);
        }
    }

    private void Downloading(bool on)
    {
        _bar.Visibility = Visibility.Visible;
        _download.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        _stop.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        SkipButton.IsEnabled = !on;
        BackButton.IsEnabled = !on;
    }

    private async Task PollAsync()
    {
        DownloadProgress progress;
        try
        {
            progress = await Core.GetDownloadProgressAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            return;
        }

        if (_step != 3)
        {
            if (!progress.Running)
            {
                _poll.Stop();
            }

            return;
        }

        _bar.Value = progress.Total > 0 ? progress.Received * 1000.0 / progress.Total : 0;
        _status.Text = progress.Running
            ? $"{progress.Current}  ·  file {progress.Index} of {progress.Count}  ·  {Size(progress.Received)} of {Size(progress.Total)}"
            : progress.Error ?? "Everything is downloaded and checked.";
        if (progress.Running)
        {
            return;
        }

        _poll.Stop();
        Downloading(false);
        if (progress.Done)
        {
            _downloaded = true;
            _info = await Core.GetSetupInfoAsync(_folder, CancellationToken.None);
            Show(3);
            _status.Text = "Everything is downloaded and checked.";
        }
        else
        {
            _download.Content = "Try again";
            Note(progress.Error ?? "The download stopped.", InfoBarSeverity.Warning);
        }
    }

    private async Task<bool> LeaveDownloadAsync()
    {
        if (_folder != _coreFolder && !_downloaded)
        {
            // Everything was already in the new folder: this saves the folder and fetches nothing.
            await Core.StartModelDownloadAsync(_folder, _info.Tier, CancellationToken.None);
        }

        if (_downloaded || _folder != _coreFolder)
        {
            _status.Text = "Loading the models…";
            _bar.IsIndeterminate = true;
            _bar.Visibility = Visibility.Visible;
            if (!await RestartCoreAsync())
            {
                Note("ALDREN's background service is taking a while to come back. Setup goes on; the models load when it does.", InfoBarSeverity.Warning);
            }

            _coreFolder = _folder;
            _downloaded = false;
            _info = await Core.GetSetupInfoAsync(_folder, CancellationToken.None);
        }

        return true;
    }

    /// <summary>Core restarts to use the new folder and models; the App stays and reconnects.</summary>
    private static async Task<bool> RestartCoreAsync()
    {
        var reconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnConnected() => reconnected.TrySetResult();
        ShellApp.Instance.CoreConnected += OnConnected;
        try
        {
            try
            {
                await Core.RestartAsync(CancellationToken.None);
            }
            catch (Exception)
            {
                // The connection may close before the reply arrives: that's the restart happening.
            }

            return await Task.WhenAny(reconnected.Task, Task.Delay(TimeSpan.FromSeconds(90))) == reconnected.Task;
        }
        finally
        {
            ShellApp.Instance.CoreConnected -= OnConnected;
        }
    }

    // Step 5: voice.
    private void BuildVoice()
    {
        Heading("Talking to ALDREN");
        Text("Press the push-to-talk hotkey, speak, and stop talking: ALDREN answers, then listens a few seconds more for a follow-up. Press it again, or Esc, to cut it off.");
        _pttBox = new TextBox { Header = "Push-to-talk hotkey", Text = _settings.Voice.PushToTalkHotkey, MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
        _speakToggle = new ToggleSwitch { Header = "Speak replies out loud", IsOn = _settings.Voice.SpeakReplies };
        var ready = _info.Assets.Where(a => VoiceAssets.Contains(a.Id)).All(a => a.Present);
        var tryIt = new Button { Content = "Try it now", IsEnabled = ready };
        tryIt.Click += async (_, _) => await Core.PushToTalkAsync(CancellationToken.None);
        Card(new StackPanel { Spacing = 16, Children = { _pttBox, _speakToggle, tryIt } });
        if (!ready)
        {
            Text("Voice needs the models from the download step; until then, typing works.", 0.6);
        }

        Text(_info.WakeWordAvailable
            ? "ALDREN uses Windows' default microphone. The wake word (\"ALDREN\") can be switched on in Settings > Voice."
            : "ALDREN uses Windows' default microphone. Saying \"ALDREN\" to wake it isn't part of this download; push-to-talk works everywhere.", 0.6);
    }

    private Task<bool> LeaveVoiceAsync()
    {
        var hotkey = _pttBox.Text.Trim();
        var speak = _speakToggle.IsOn;
        return SaveAsync(s => s with { Voice = s.Voice with { PushToTalkHotkey = hotkey, SpeakReplies = speak } });
    }

    // Step 6: the text hotkey, startup and updates.
    private void BuildTyping()
    {
        Heading("Typing to ALDREN");
        Text("The text hotkey opens a box at the top of the screen wherever you are. Enter sends, ↑ recalls what you sent before, Ctrl+Enter opens the conversation, Esc closes.");
        _hotkeyBox = new TextBox { Header = "Text hotkey", Text = _settings.General.Hotkey, MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
        _startupToggle = new ToggleSwitch { Header = "Start ALDREN when I sign in to Windows", IsOn = _startup == StartupState.On };
        _updatesToggle = new ToggleSwitch
        {
            Header = "Check for updates when ALDREN starts",
            IsOn = _settings.Setup.CheckForUpdates,
            Visibility = _info.Installed ? Visibility.Visible : Visibility.Collapsed,
        };
        Card(new StackPanel { Spacing = 16, Children = { _hotkeyBox, _startupToggle, _updatesToggle } });
        Text("Hotkeys: Ctrl and/or Alt, optionally Shift, plus a letter, a digit, F1–F24, Space, or the keypad's / and *.", 0.6);
    }

    private async Task<bool> LeaveTypingAsync()
    {
        var hotkey = _hotkeyBox.Text.Trim();
        var updates = _updatesToggle.IsOn;
        if (!await SaveAsync(s => s with { General = s.General with { Hotkey = hotkey }, Setup = s.Setup with { CheckForUpdates = updates } }))
        {
            return false;
        }

        if (_startupToggle.IsOn != (_startup == StartupState.On))
        {
            await Core.SetStartWithWindowsAsync(_startupToggle.IsOn, CancellationToken.None);
            _startup = _startupToggle.IsOn ? StartupState.On : StartupState.Off;
            await ShellApp.Instance.RefreshTrayAsync();
        }

        return true;
    }

    // Step 7: the optional extras.
    private void BuildExtras()
    {
        Heading("Optional extras");
        Text("Each needs a little setup of its own, and they're all in Settings whenever you want them.");
        Card(Extra("", "Browser companion", "Lets ALDREN read pages, click, fill in and download in Chrome or Edge.", "Browser"));
        Card(Extra("", "Google account", "Your calendar and Drive, through your own Google Cloud client.", "Google"));
        Card(Extra("", "Online research", "Answers with sources from the web, through a gateway on this PC and your own free API keys.", "Cloud"));
    }

    private async Task<bool> FinishAsync()
    {
        if (!await SaveAsync(s => s with { Setup = s.Setup with { Completed = true } }))
        {
            return false;
        }

        Close();
        ShellApp.Instance.ShowTour();
        return true;
    }

    private async Task<bool> SaveAsync(Func<AldrenSettings, AldrenSettings> change)
    {
        var updated = change(await Core.GetSettingsAsync(CancellationToken.None));
        var result = await Core.UpdateSettingsAsync(updated, CancellationToken.None);
        if (!result.Saved)
        {
            Note(string.Join(" ", result.Errors), InfoBarSeverity.Warning);
            return false;
        }

        _settings = updated;
        ShellApp.Instance.ApplySettings(updated);
        return true;
    }

    private long Missing() => _info?.Assets.Where(a => !a.Present).Sum(a => a.Bytes) ?? 0;

    private static Brush Brand => (Brush)Application.Current.Resources["AldrenBrandBrush"];

    private void Heading(string text) => Page.Children.Add(new TextBlock
    {
        Text = text,
        Style = (Style)Application.Current.Resources["TitleTextBlockStyle"],
        Margin = new Thickness(0, 6, 0, 2),
    });

    private TextBlock Text(string text, double opacity = 0.8)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Opacity = opacity, LineHeight = 21 };
        Page.Children.Add(block);
        return block;
    }

    private static TextBlock Secondary(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Opacity = 0.7,
        Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
    };

    private void Card(UIElement content) =>
        Page.Children.Add(new Border { Style = (Style)Application.Current.Resources["AldrenCardStyle"], Child = content });

    private static StackPanel Points(params (string Glyph, string Title, string Text)[] points)
    {
        var panel = new StackPanel { Spacing = 14 };
        foreach (var (glyph, title, text) in points)
        {
            panel.Children.Add(Point(glyph, title, text));
        }

        return panel;
    }

    private static Grid Point(string glyph, string title, string text)
    {
        var row = new Grid { ColumnSpacing = 14 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new FontIcon { Glyph = glyph, FontSize = 20, Foreground = Brand, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 0, 0) });
        var words = new StackPanel { Spacing = 2 };
        words.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"] });
        words.Children.Add(Secondary(text));
        Grid.SetColumn(words, 1);
        row.Children.Add(words);
        return row;
    }

    private static Grid Extra(string glyph, string title, string text, string page)
    {
        var row = Point(glyph, title, text);
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var open = new Button { Content = "Open", VerticalAlignment = VerticalAlignment.Center };
        open.Click += (_, _) => ShellApp.Instance.ShowSettings(page);
        Grid.SetColumn(open, 2);
        row.Children.Add(open);
        return row;
    }

    private void Note(string message, InfoBarSeverity severity)
    {
        if (_note is null || !Page.Children.Contains(_note))
        {
            _note = new InfoBar { IsClosable = true, Margin = new Thickness(0, 0, 0, 4) };
            Page.Children.Insert(Math.Min(1, Page.Children.Count), _note);
        }

        _note.Message = message;
        _note.Severity = severity;
        _note.IsOpen = true;
    }

    /// <summary>The useful part of an error from Core (StreamJsonRpc wraps it).</summary>
    private static string Reason(Exception ex) => ex.Message.Length > 0 ? ex.Message : "Something went wrong.";

    private static string Size(long bytes) => bytes >= 1_000_000_000 ? $"{bytes / 1e9:0.0} GB" : $"{Math.Max(1, bytes / 1_000_000):N0} MB";
}
