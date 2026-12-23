using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

namespace CicdLight;

/// <summary>Zwykłe okno z pełną listą builddów, releasów i PR-ów (bez limitów popupu).</summary>
public sealed class DashboardWindow : Window
{
    private readonly StackPanel _list = new() { Spacing = 2, Padding = new Thickness(16, 0, 16, 16) };
    private readonly TextBlock _status = new() { FontSize = 14, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
    private readonly Action<string?> _openUrl;
    private readonly Action<IReadOnlyCollection<string>> _setAuthorFilter;

    public DashboardWindow(Action<string?> openUrl, Action refresh, Action settings,
        Action<IReadOnlyCollection<string>> setAuthorFilter)
    {
        _openUrl = openUrl;
        _setAuthorFilter = setAuthorFilter;
        Title = Strings.Get("Dashboard_Title");
        WindowIcon.Apply(this);
        AppWindow.Resize(new SizeInt32(720, 800));
        SystemBackdrop = new MicaBackdrop();

        var subtle = (Style)Application.Current.Resources["SubtleButtonStyle"];
        var refreshButton = new Button { Content = new FontIcon { Glyph = Icons.GetGlyph(AppIcon.Refresh), FontSize = 16 }, Style = subtle };
        ToolTipService.SetToolTip(refreshButton, Strings.Get("Popup_Refresh"));
        refreshButton.Click += (_, _) =>
        {
            _status.Text = Strings.Get("Popup_Refreshing");
            refresh();
        };
        var settingsButton = new Button { Content = new FontIcon { Glyph = Icons.GetGlyph(AppIcon.Settings), FontSize = 16 }, Style = subtle };
        ToolTipService.SetToolTip(settingsButton, Strings.Get("Menu_Settings"));
        settingsButton.Click += (_, _) => settings();

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Children = { refreshButton, settingsButton } };
        var header = new Grid { Padding = new Thickness(24, 12, 16, 8) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(_status);
        Grid.SetColumn(buttons, 1);
        header.Children.Add(buttons);
        var scroll = new ScrollViewer
        {
            Content = _list,
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        }.WithWheelFallback();

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(header);
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);
        Content = root;
    }

    public void Render(Snapshot s)
    {
        var failed = s.Builds.Count(b => b.IsFailed && !b.IsRunning);
        var reviews = s.PullRequests.Count(p => p.NeedsMyReview);
        _status.Text = s.Error == null
            ? Strings.Format("Status_Summary", failed, reviews, s.PullRequestsToRevise)
            : Strings.Get("Tray_ConnectionErrorShort");

        _list.Children.Clear();

        AddSection(Strings.Get("Section_Pipelines"), s.Builds.OrderByDescending(b => b.Time ?? DateTimeOffset.MinValue).ToList(),
            b => AddRow(SnapshotRows.BuildGlyph(b), b.Definition, $"{b.Branch} · {b.RequestedFor}",
                SnapshotRows.BuildTimeText(s, b), b.Url, SnapshotRows.BuildRowTooltip(s, b)));

        AddSection(Strings.Get("Section_Releases"),
            s.Releases.OrderByDescending(r => r.IsFailed).ThenByDescending(r => r.IsRunning).ToList(),
            r => AddRow(SnapshotRows.ReleaseGlyph(r), r.Definition, r.ReleaseName, SnapshotRows.Ago(r.LastDeployTime), r.Url, r.Project,
                            environments: r.Environments));

        AddSection(Strings.Get("Section_Review"), s.PullRequests.Where(p => p.NeedsMyReview).ToList(),
            p => AddRow(AppIcon.Review, $"#{p.Id} {p.Title}", $"{p.Repository} · {p.Author}", "", p.Url, p.Project, p.UnresolvedCommentCount));

        AddSection(Strings.Get("Section_MyPrs"), s.PullRequests.Where(p => p.IsMine).ToList(),
            p => AddRow(AppIcon.PullRequest, $"#{p.Id} {p.Title}", p.Repository, "", p.Url, p.Project, p.UnresolvedCommentCount));

        AddOtherPrs(s);

        if (_list.Children.Count == 0)
        {
            _list.Children.Add(new TextBlock { Text = s.Error ?? Strings.Get("Popup_Nothing"), Margin = new Thickness(8), TextWrapping = TextWrapping.Wrap, Opacity = 0.7 });
        }
    }

    private void AddOtherPrs(Snapshot s)
    {
        var all = s.OtherPullRequests.ToList();
        if (all.Count == 0)
        {
            return;
        }

        var visible = s.VisibleOtherPullRequests.ToList();
        _list.Children.Add(SnapshotRows.CreateOtherPrsHeader(all.Select(p => p.Author), s.OtherPrAuthors, visible.Count, _setAuthorFilter));
        foreach (var p in visible)
        {
            AddRow(AppIcon.PullRequest, $"#{p.Id} {p.Title}", $"{p.Repository} · {p.Author}", "", p.Url, p.Project, p.UnresolvedCommentCount);
        }
    }

    private void AddSection<T>(string title, IReadOnlyList<T> items, Action<T> addRow)
    {
        if (items.Count == 0)
        {
            return;
        }

        _list.Children.Add(SnapshotRows.CreateHeader(title, items.Count.ToString()));
        foreach (var item in items)
        {
            addRow(item);
        }
    }

    private void AddRow(AppIcon icon, string title, string subtitle, string time, string url, string tooltip, int unresolvedCommentCount = 0,
        IReadOnlyList<ReleaseEnvironmentInfo>? environments = null) =>
        _list.Children.Add(SnapshotRows.CreateRow(icon, title, subtitle, time, tooltip, unresolvedCommentCount, () => _openUrl(url), environments));
}
