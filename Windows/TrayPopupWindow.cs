using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;

namespace CicdLight;

/// <summary>Okno-popup nad zasobnikiem (styl OneDrive): ostatnie buildy, PR-y i menu pod kołem zębatym.</summary>
public sealed class TrayPopupWindow : Window
{
    private const int BaseWidth = 400;
    private const int BaseHeight = 540;
    private const int MaxBuilds = 5;
    private const int CollapsedPrs = 3;

    private readonly StackPanel _list = new() { Spacing = 2, Padding = new Thickness(8, 0, 8, 8) };
    private readonly TextBlock _status = new() { FontSize = 12, Opacity = 0.7 };
    private readonly Func<IReadOnlyList<IntegrationConnection>> _getConnections;
    private readonly Action _exit;
    private readonly Action<string?> _openUrl;
    private readonly Action<IReadOnlyCollection<string>> _setAuthorFilter;
    private readonly IntPtr _hwnd;
    private Snapshot? _lastSnapshot;
    private bool _myPrsExpanded;
    private bool _otherPrsExpanded;
    private readonly Button _viewOnline = CreateFooterButton(AppIcon.Online, Strings.Get("Popup_ViewOnline"));

    public bool IsVisible { get; private set; }
    public DateTime HiddenAtUtc { get; private set; } = DateTime.MinValue;

    public TrayPopupWindow(Action refresh, Action settings, Action openDashboard,
        Func<IReadOnlyList<IntegrationConnection>> getConnections, Action exit, Action<string?> openUrl,
        Action<IReadOnlyCollection<string>> setAuthorFilter)
    {
        _getConnections = getConnections;
        _exit = exit;
        _openUrl = openUrl;
        _setAuthorFilter = setAuthorFilter;
        _hwnd = WindowNative.GetWindowHandle(this);

        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(true, false);
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;
        SystemBackdrop = new DesktopAcrylicBackdrop();

        var subtle = (Style)Application.Current.Resources["SubtleButtonStyle"];

        var refreshBtn = new Button { Content = new FontIcon { Glyph = Icons.GetGlyph(AppIcon.Refresh), FontSize = 16 }, Style = subtle };
        ToolTipService.SetToolTip(refreshBtn, Strings.Get("Popup_Refresh"));
        refreshBtn.Click += (_, _) =>
        {
            _status.Text = Strings.Get("Popup_Refreshing");
            refresh();
        };

        var gear = new Button { Content = new FontIcon { Glyph = Icons.GetGlyph(AppIcon.Settings), FontSize = 16 }, Style = subtle };
        var flyout = new MenuFlyout();
        flyout.Items.Add(MenuItem(Strings.Get("Menu_Settings"), AppIcon.Settings, () => { Hide(); settings(); }));
        flyout.Opening += (_, _) => PopulateGearMenu(flyout);
        gear.Flyout = flyout;

        var title = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children = { new TextBlock { Text = "CicdLight", FontWeight = FontWeights.SemiBold, FontSize = 16 }, _status }
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Children = { refreshBtn, gear } };
        var header = new Grid { Padding = new Thickness(16, 12, 8, 8) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(title);
        Grid.SetColumn(buttons, 1);
        header.Children.Add(buttons);

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.Children.Add(header);
        // Without this the rows are measured with unlimited width, so long titles push the comments icon out of view.
        var scroll = new ScrollViewer
        {
            Content = _list,
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        }.WithWheelFallback();
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);

        var viewOnlineFlyout = new MenuFlyout { Placement = FlyoutPlacementMode.Top };
        viewOnlineFlyout.Opening += (_, _) => PopulateViewOnlineMenu(viewOnlineFlyout);
        _viewOnline.Flyout = viewOnlineFlyout;
        var openWindow = CreateFooterButton(AppIcon.OpenWindow, Strings.Get("Popup_OpenWindow"));
        openWindow.Click += (_, _) => { Hide(); openDashboard(); };
        var footer = new Grid { ColumnSpacing = 8, Padding = new Thickness(8, 4, 8, 8) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.Children.Add(openWindow);
        Grid.SetColumn(_viewOnline, 1);
        footer.Children.Add(_viewOnline);
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);
        Content = root;

        Activated += (_, e) =>
        {
            if (e.WindowActivationState == WindowActivationState.Deactivated)
            {
                Hide();
            }
        };
    }

    public void Show(Snapshot snapshot)
    {
        Render(snapshot);

        GetCursorPos(out var cursor);
        var dpi = GetDpiForWindow(_hwnd);
        if (dpi == 0)
        {
            dpi = 96;
        }
        var w = BaseWidth * (int)dpi / 96;
        var h = BaseHeight * (int)dpi / 96;
        var margin = 8 * (int)dpi / 96;

        var area = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest).WorkArea;
        h = Math.Min(h, area.Height - 2 * margin);
        var x = Math.Clamp(cursor.X - w / 2, area.X + margin, area.X + area.Width - w - margin);
        var y = cursor.Y < area.Y + area.Height / 2 ? area.Y + margin : area.Y + area.Height - h - margin;

        AppWindow.MoveAndResize(new RectInt32(x, y, w, h));
        AppWindow.Show();
        Activate();
        SetForegroundWindow(_hwnd);
        IsVisible = true;
    }

    public void Hide()
    {
        if (!IsVisible)
        {
            return;
        }
        IsVisible = false;
        HiddenAtUtc = DateTime.UtcNow;
        AppWindow.Hide();
    }

    public void Render(Snapshot s)
    {
        _lastSnapshot = s;
        _viewOnline.IsEnabled = _getConnections().Count > 0;
        var failed = s.Builds.Count(b => b.IsFailed && !b.IsRunning);
        var reviews = s.PullRequests.Count(p => p.NeedsMyReview);
        _status.Text = s.Error == null
            ? Strings.Format("Status_Summary", failed, reviews, s.PullRequestsToRevise)
            : Strings.Get("Tray_ConnectionErrorShort");

        _list.Children.Clear();

        var builds = s.Builds.OrderByDescending(b => b.Time ?? DateTimeOffset.MinValue).Take(MaxBuilds).ToList();
        AddHeader(Strings.Get("Section_Pipelines"), builds.Count == 0 ? null : Strings.Format("Section_Latest", builds.Count));
        foreach (var b in builds)
        {
            AddRow(SnapshotRows.BuildGlyph(b), b.Definition, $"{b.Branch} · {b.RequestedFor}",
                SnapshotRows.BuildTimeText(s, b), b.Url, SnapshotRows.BuildRowTooltip(s, b));
        }

        var releases = s.Releases.OrderByDescending(r => r.IsFailed).ThenByDescending(r => r.IsRunning).Take(3).ToList();
        if (releases.Count > 0)
        {
            AddHeader(Strings.Get("Section_Releases"), null);
        }
        foreach (var r in releases)
        {
                AddRow(SnapshotRows.ReleaseGlyph(r), r.Definition, r.ReleaseName, SnapshotRows.Ago(r.LastDeployTime), r.Url, r.Project,
                                environments: r.Environments);
        }

        var review = s.PullRequests.Where(p => p.NeedsMyReview).Take(5).ToList();
        if (review.Count > 0)
        {
            AddHeader(Strings.Get("Section_Review"), $"{reviews}");
        }
        foreach (var p in review)
        {
                AddRow(AppIcon.Review, $"#{p.Id} {p.Title}", $"{p.Repository} · {p.Author}", "", p.Url, p.Project, p.UnresolvedCommentCount);
        }

        var mine = s.PullRequests.Where(p => p.IsMine).OrderByDescending(p => p.UnresolvedCommentCount).ToList();
        if (mine.Count > 0)
        {
            AddHeader(Strings.Get("Section_MyPrs"), mine.Count.ToString());
        }
        var visibleMine = _myPrsExpanded ? mine : mine.Take(CollapsedPrs).ToList();
        foreach (var p in visibleMine)
        {
                AddRow(AppIcon.PullRequest, $"#{p.Id} {p.Title}", p.Repository, "", p.Url, p.Project, p.UnresolvedCommentCount);
        }
        if (mine.Count > CollapsedPrs)
        {
            AddExpandToggle(mine.Count, _myPrsExpanded, () => _myPrsExpanded = !_myPrsExpanded);
        }

        var allOthers = s.OtherPullRequests.ToList();
        var filteredOthers = s.VisibleOtherPullRequests.OrderByDescending(p => p.UnresolvedCommentCount).ToList();
        var others = _otherPrsExpanded ? filteredOthers : filteredOthers.Take(CollapsedPrs).ToList();
        if (allOthers.Count > 0)
        {
            _list.Children.Add(SnapshotRows.CreateOtherPrsHeader(
                allOthers.Select(p => p.Author), s.OtherPrAuthors, filteredOthers.Count, _setAuthorFilter));
        }
        foreach (var p in others)
        {
                AddRow(AppIcon.PullRequest, $"#{p.Id} {p.Title}", $"{p.Repository} · {p.Author}", "", p.Url, p.Project, p.UnresolvedCommentCount);
        }
        if (filteredOthers.Count > CollapsedPrs)
        {
            AddExpandToggle(filteredOthers.Count, _otherPrsExpanded, () => _otherPrsExpanded = !_otherPrsExpanded);
        }

        if (_list.Children.Count == 0)
        {
                _list.Children.Add(new TextBlock { Text = s.Error ?? Strings.Get("Popup_Nothing"), Margin = new Thickness(8), TextWrapping = TextWrapping.Wrap, Opacity = 0.7 });
        }
    }

    private void AddExpandToggle(int total, bool expanded, Action toggleExpanded)
    {
        var toggle = new Button
        {
            Content = new TextBlock
            {
                Text = expanded ? Strings.Get("Popup_ShowLess") : Strings.Format("Popup_ShowAll", total),
                FontSize = 12
            },
            Style = (Style)Application.Current.Resources["SubtleButtonStyle"],
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(8, 4, 8, 4)
        };
        toggle.Click += (_, _) =>
        {
            toggleExpanded();
            if (_lastSnapshot != null)
            {
                Render(_lastSnapshot);
            }
        };
        _list.Children.Add(toggle);
    }

    private void AddHeader(string text, string? note)
    {
        _list.Children.Add(SnapshotRows.CreateHeader(text, note));
    }

    private void AddRow(AppIcon icon, string title, string subtitle, string time, string url, string tooltip, int unresolvedCommentCount = 0,
        IReadOnlyList<ReleaseEnvironmentInfo>? environments = null)
    {
        _list.Children.Add(SnapshotRows.CreateRow(icon, title, subtitle, time, tooltip, unresolvedCommentCount,
            () => { Hide(); _openUrl(url); }, environments));
    }

    private static Button CreateFooterButton(AppIcon icon, string text) => new()
    {
        Style = (Style)Application.Current.Resources["SubtleButtonStyle"],
        HorizontalAlignment = HorizontalAlignment.Stretch,
        Padding = new Thickness(8, 5, 8, 5),
        Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                new FontIcon { Glyph = Icons.GetGlyph(icon), FontSize = 16, VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center }
            }
        }
    };

    private static MenuFlyoutItem MenuItem(string text, AppIcon glyph, Action onClick)
    {
        var item = new MenuFlyoutItem { Text = text, Icon = new FontIcon { Glyph = Icons.GetGlyph(glyph) } };
        item.Click += (_, _) => onClick();
        return item;
    }

    private void PopulateGearMenu(MenuFlyout flyout)
    {
        while (flyout.Items.Count > 1)
        {
            flyout.Items.RemoveAt(1);
        }

        AddOnlineMenus(flyout);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(MenuItem(Strings.Get("Menu_Exit"), AppIcon.Exit, _exit));
    }

    private void PopulateViewOnlineMenu(MenuFlyout flyout)
    {
        flyout.Items.Clear();
        AddOnlineMenus(flyout);
    }

    private void AddOnlineMenus(MenuFlyout flyout)
    {
        var connections = _getConnections();
        AddConnectionMenu(flyout, Strings.Get("Menu_OpenAzureDevOps"), AppIcon.AzureDevOps,
            connections.Where(connection => connection.Provider == IntegrationProvider.AzureDevOps),
            connection => string.IsNullOrWhiteSpace(connection.Project)
                ? connection.OrganizationUrl
                : $"{connection.OrganizationUrl}/{Uri.EscapeDataString(connection.Project)}");
        AddConnectionMenu(flyout, Strings.Get("Menu_OpenGitHub"), AppIcon.GitHub,
            connections.Where(connection => connection.Provider == IntegrationProvider.GitHub),
            connection => GitHubActionsClient.GetRepositoryUrl(connection.Repository));
    }

    private void AddConnectionMenu(MenuFlyout flyout, string title, AppIcon glyph,
        IEnumerable<IntegrationConnection> connections, Func<IntegrationConnection, string> getUrl)
    {
        var items = connections.ToList();
        if (items.Count == 0)
        {
            return;
        }

        var providerMenu = new MenuFlyoutSubItem
        {
            Text = title,
            Icon = new FontIcon { Glyph = Icons.GetGlyph(glyph) }
        };
        foreach (var connection in items)
        {
            var item = new MenuFlyoutItem { Text = connection.DisplayName };
            item.Click += (_, _) => { Hide(); _openUrl(getUrl(connection)); };
            providerMenu.Items.Add(item);
        }
        flyout.Items.Add(providerMenu);
    }

    /// <summary>Wysuwa okno na wierzch (okna aplikacji z zasobnika bywają otwierane „pod spodem”).</summary>
    public static void BringToFront(Window window)
    {
        var hwnd = WindowNative.GetWindowHandle(window);
        window.Activate();
        SetForegroundWindow(hwnd);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hWnd);
}
