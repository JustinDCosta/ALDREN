using Aldren.Contracts;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Aldren.App.Setup;

/// <summary>
/// The how-tos after first-run setup (Phase 10): six short cards with Back, Next and Skip tour. Seen or skipped once, they
/// stay away; Settings > About shows them again.
/// </summary>
public sealed partial class TourWindow : Window
{
    private readonly (string Glyph, string Title, string Text, string Say)[] _cards;
    private int _card;
    private bool _saved;

    public TourWindow(AldrenSettings settings)
    {
        InitializeComponent();
        WindowChrome.Apply(this, Root, TitleBar);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }

        WindowChrome.CentreOn(this, WindowChrome.CurrentMonitor(), 640, 520);
        var text = Readable(settings.General.Hotkey);
        var talk = Readable(settings.Voice.PushToTalkHotkey);
        _cards =
        [
            ("", "Summon ALDREN", $"Press {text} anywhere and a box opens at the top of the screen. Type, press Enter, and the answer appears right under it. Esc closes it.", "What's the time in Tokyo?"),
            ("", "Talk to it", $"Press {talk}, say what you want, and stop talking. ALDREN answers and listens a few seconds more for a follow-up. Press it again, or Esc, to cut it off.", "Open Spotify and play some lofi."),
            ("", "The conversation window", "Ctrl+Enter in the box, or a click on the tray icon, opens everything you and ALDREN said this session, docked to the side of the screen.", "Summarise what we just talked about."),
            ("", "Reminders and tasks", "Reminders and your to-do list are kept on this PC, and a reminder missed while ALDREN was off shows when it starts. Settings > Reminders & tasks lists them.", "Remind me to call Sam at 5 pm."),
            ("", "Focus mode", "ALDREN keeps distracting apps and sites away for as long as you say. Settings > Focus mode starts one too, and \"emergency exit\" ends it at once.", "Focus for 50 minutes on maths."),
            ("", "You stay in charge", "Anything risky asks first, right in the box: Yes, No, or let it time out. Settings > Permissions decides what ALDREN may do, and Activity history shows everything it did.", "What can you do?"),
        ];
        foreach (var _ in _cards)
        {
            Dots.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = (Brush)Application.Current.Resources["AldrenBrandBrush"] });
        }

        // Closing the window counts as having seen it, like Skip.
        Closed += async (_, _) => await MarkShownAsync();
        Show(0);
    }

    private void Show(int card)
    {
        _card = card;
        var (glyph, title, text, say) = _cards[card];
        CardGlyph.Glyph = glyph;
        CardCount.Text = $"{card + 1} of {_cards.Length}";
        CardTitle.Text = title;
        CardText.Text = text;
        SayText.Text = $"Try: \"{say}\"";
        BackButton.Visibility = card > 0 ? Visibility.Visible : Visibility.Collapsed;
        NextButton.Content = card == _cards.Length - 1 ? "Done" : "Next";
        SkipButton.Visibility = card == _cards.Length - 1 ? Visibility.Collapsed : Visibility.Visible;
        for (var i = 0; i < Dots.Children.Count; i++)
        {
            ((Ellipse)Dots.Children[i]).Opacity = i == card ? 1 : 0.25;
        }
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (_card < _cards.Length - 1)
        {
            Show(_card + 1);
        }
        else
        {
            Close();
        }
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (_card > 0)
        {
            Show(_card - 1);
        }
    }

    private void OnSkipClick(object sender, RoutedEventArgs e) => Close();

    private async Task MarkShownAsync()
    {
        if (_saved || ShellApp.Instance.Core is not { } core)
        {
            return;
        }

        _saved = true;
        try
        {
            var settings = await core.GetSettingsAsync(CancellationToken.None);
            if (!settings.Setup.TourShown)
            {
                await core.UpdateSettingsAsync(settings with { Setup = settings.Setup with { TourShown = true } }, CancellationToken.None);
            }
        }
        catch (Exception)
        {
            // Not saved: the tour shows again next time, which is harmless.
        }
    }

    /// <summary>"Ctrl+/" as people see it on the keyboard: Ctrl + keypad /.</summary>
    private static string Readable(string hotkey) => hotkey.Replace("+", " + ").Replace("+ /", "+ keypad /").Replace("+ *", "+ keypad *");
}
