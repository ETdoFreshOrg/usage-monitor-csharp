using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace UsageMonitor;

// Small dialog behind the tray menu's Rename items. The result is the new name, "" to go back to the
// default name, or null when cancelled. Only the display name changes; the account's id and key never do.
public sealed class RenameAccountWindow : Window
{
    private readonly TaskCompletionSource<string?> _result = new();
    private readonly TextBox _name;

    public RenameAccountWindow(string defaultName, string? email, string? currentName)
    {
        Title = "Rename Account";
        Width = 340;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        Topmost = true;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brush.Parse("#1E1E1E");

        _name = new TextBox { Text = currentName ?? "", Watermark = defaultName, FontSize = 13 };
        var save = new Button { Content = "Save", IsDefault = true };
        var reset = new Button { Content = "Use Default Name", IsEnabled = !string.IsNullOrWhiteSpace(currentName) };
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        save.Click += (_, _) => Finish(_name.Text?.Trim() ?? "");
        reset.Click += (_, _) => Finish("");
        cancel.Click += (_, _) => Finish(null);
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Finish(null); };

        var subtitle = defaultName + (string.IsNullOrWhiteSpace(email) ? "" : " — " + email);
        Content = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Display name for " + subtitle, Foreground = Brush.Parse("#DDDDDD"), TextWrapping = TextWrapping.Wrap },
                _name,
                new TextBlock { Text = "Leave empty for the default name. The account itself is not changed.",
                    FontSize = 11, Foreground = Brush.Parse("#888888"), TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { reset, cancel, save },
                },
            },
        };
        // Opened from the tray menu, the dialog belongs to an app that is not in front; bring it forward so
        // typing goes into the name box, and hand the keyboard back to the previous app afterwards.
        var previousApp = Services.MacWindowPresenter.GetFrontmostApplicationProcessId();
        Opened += (_, _) =>
        {
            Services.MacWindowPresenter.ActivateSelf();
            Activate();
            _name.Focus();
            _name.SelectAll();
        };
        Closed += (_, _) =>
        {
            _result.TrySetResult(null);
            Services.MacWindowPresenter.ActivateApplication(previousApp);
        };
    }

    public Task<string?> Result => _result.Task;

    private void Finish(string? value)
    {
        _result.TrySetResult(value);
        Close();
    }
}
