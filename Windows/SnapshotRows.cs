using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace CicdLight;

/// <summary>Wspólne elementy listy builddów, releasów i PR-ów używane w popupie oraz w oknie dashboardu.</summary>
internal static class SnapshotRows
{
    public static TextBlock CreateHeader(string text, string? note) => new()
    {
        Text = note == null ? text : $"{text} ({note})",
        FontWeight = FontWeights.SemiBold,
        Opacity = 0.7,
        Margin = new Thickness(8, 10, 8, 2)
    };

    public static Button CreateRow(AppIcon icon, string title, string subtitle, string time, string tooltip,
        int unresolvedCommentCount, Action onClick, IReadOnlyList<ReleaseEnvironmentInfo>? environments = null)
    {
        var grid = new Grid { ColumnSpacing = 10, HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var glyph = new FontIcon
        {
            Glyph = Icons.GetGlyph(icon),
            FontSize = 20,
            Foreground = new SolidColorBrush(Icons.GetColor(icon)),
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(glyph);

        var texts = new StackPanel
        {
            Children =
            {
                new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = subtitle, FontSize = 12, Opacity = 0.7, TextTrimming = TextTrimming.CharacterEllipsis }
            }
        };
        if (environments is { Count: > 0 })
        {
            texts.Children.Add(CreateEnvironmentBar(environments));
        }

        Grid.SetColumn(texts, 1);
        grid.Children.Add(texts);

        if (unresolvedCommentCount > 0)
        {
            var comments = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new FontIcon
                    {
                        Glyph = Icons.GetGlyph(AppIcon.Comments),
                        FontSize = 16,
                        Foreground = new SolidColorBrush(Icons.GetColor(AppIcon.Comments)),
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    new TextBlock
                    {
                        Text = unresolvedCommentCount.ToString(),
                        FontSize = 12,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            };
            ToolTipService.SetToolTip(comments, Strings.Format("Popup_UnresolvedCommentsCount", unresolvedCommentCount));
            Grid.SetColumn(comments, 2);
            grid.Children.Add(comments);
        }
        else
        {
            var timeText = new TextBlock { Text = time, FontSize = 12, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(timeText, 2);
            grid.Children.Add(timeText);
        }

        var button = new Button
        {
            Content = grid,
            Style = (Style)Application.Current.Resources["SubtleButtonStyle"],
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(8, 8, 8, 8)
        };
        ToolTipService.SetToolTip(button, tooltip);
        button.Click += (_, _) => onClick();
        return button;
    }

    /// <summary>Segmentowy pasek postępu: jeden segment na środowisko release'u, kolorowany wg stanu ostatniego deploymentu.</summary>
    private static Grid CreateEnvironmentBar(IReadOnlyList<ReleaseEnvironmentInfo> environments)
    {
        var bar = new Grid { ColumnSpacing = 3, Margin = new Thickness(0, 4, 0, 0) };
        for (var index = 0; index < environments.Count; index++)
        {
            var environment = environments[index];
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var segment = new Border
            {
                Height = 5,
                CornerRadius = new CornerRadius(2),
                Background = new SolidColorBrush(Icons.GetColor(EnvironmentGlyph(environment.Health))),
                Opacity = environment.Health == Health.Unknown ? 0.35 : 1
            };
            ToolTipService.SetToolTip(segment, environment.Name);
            Grid.SetColumn(segment, index);
            bar.Children.Add(segment);
        }

        return bar;
    }

    private static AppIcon EnvironmentGlyph(Health health) => health switch
    {
        Health.Ok => AppIcon.Ok,
        Health.Running => AppIcon.Running,
        Health.Warning => AppIcon.Warning,
        Health.Failed => AppIcon.Failed,
        _ => AppIcon.Other
    };

    /// <summary>Nagłówek sekcji „Other pull requests” z licznikiem i przyciskiem filtra autorów.</summary>
    public static Grid CreateOtherPrsHeader(IEnumerable<string> prAuthors, IReadOnlyCollection<string> selectedAuthors,
        int count, Action<IReadOnlyCollection<string>> onFilterChanged)
    {
        var filterIcon = new FontIcon { Glyph = Icons.GetGlyph(AppIcon.Filter), FontSize = 14 };
        // Assigning a null Foreground would make the icon invisible, so keep the inherited brush when inactive.
        if (selectedAuthors.Count > 0)
        {
            filterIcon.Foreground = new SolidColorBrush(Icons.GetColor(AppIcon.Filter));
        }

        var filterButton = new Button
        {
            Content = filterIcon,
            Style = (Style)Application.Current.Resources["SubtleButtonStyle"],
            Padding = new Thickness(6, 2, 6, 2),
            Flyout = CreateAuthorFilterFlyout(prAuthors, selectedAuthors, onFilterChanged)
        };
        ToolTipService.SetToolTip(filterButton, Strings.Get("Popup_FilterByAuthor"));

        var header = new Grid { Margin = new Thickness(0, 4, 4, 0) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(new TextBlock
        {
            Text = $"{Strings.Get("Section_OtherPrs")} ({count})",
            FontWeight = FontWeights.SemiBold,
            Opacity = 0.7,
            Margin = new Thickness(8, 6, 8, 2),
            VerticalAlignment = VerticalAlignment.Center
        });
        Grid.SetColumn(filterButton, 1);
        header.Children.Add(filterButton);
        return header;
    }

    private static MenuFlyout CreateAuthorFilterFlyout(IEnumerable<string> prAuthors,
        IReadOnlyCollection<string> selectedAuthors, Action<IReadOnlyCollection<string>> onFilterChanged)
    {
        var flyout = new MenuFlyout();
        // Selected authors without PRs stay listed so the filter can always be cleared.
        var authors = prAuthors.Concat(selectedAuthors)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(author => author, StringComparer.CurrentCultureIgnoreCase);
        foreach (var author in authors)
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = author,
                IsChecked = selectedAuthors.Contains(author, StringComparer.OrdinalIgnoreCase)
            };
            item.Click += (_, _) =>
            {
                var updated = selectedAuthors.Where(a => !string.Equals(a, author, StringComparison.OrdinalIgnoreCase)).ToList();
                if (item.IsChecked)
                {
                    updated.Add(author);
                }
                onFilterChanged(updated);
            };
            flyout.Items.Add(item);
        }

        flyout.Items.Add(new MenuFlyoutSeparator());
        var showAll = new MenuFlyoutItem { Text = Strings.Get("Popup_ShowAllAuthors"), IsEnabled = selectedAuthors.Count > 0 };
        showAll.Click += (_, _) => onFilterChanged([]);
        flyout.Items.Add(showAll);
        return flyout;
    }

    public static AppIcon BuildGlyph(BuildInfo b) =>
        b.IsRunning ? AppIcon.Running : b.IsFailed ? AppIcon.Failed : b.IsWarning ? AppIcon.Warning : b.IsSucceeded ? AppIcon.Ok : AppIcon.Other;

    public static AppIcon ReleaseGlyph(ReleaseInfo r) =>
        r.IsRunning ? AppIcon.Running : r.IsFailed ? AppIcon.Failed : r.IsWarning ? AppIcon.Warning : AppIcon.Ok;

    public static string? BuildEtaText(BuildInfo build)
    {
        var now = DateTimeOffset.Now;
        if (build.Elapsed(now) is not { } elapsed)
        {
            return null;
        }

        if (build.Remaining(now) is not { } remaining)
        {
            return Strings.Format("Eta_Running", FormatSpan(elapsed));
        }

        if (remaining <= TimeSpan.Zero)
        {
            return Strings.Get("Eta_Overdue");
        }

        return remaining < TimeSpan.FromMinutes(1)
            ? Strings.Get("Eta_LessThanMinute")
            : Strings.Format("Eta_Left", FormatSpan(remaining));
    }

    public static string BuildTooltip(BuildInfo build)
    {
        var title = $"{build.Project} #{build.BuildNumber}";
        if (!build.IsRunning || build.StartTime == null)
        {
            return title;
        }

        return build.TypicalDuration is { } typical
            ? Strings.Format("Eta_Tooltip", title, Ago(build.StartTime), FormatSpan(typical), build.DurationSamples)
            : Strings.Format("Eta_TooltipNoHistory", title, Ago(build.StartTime));
    }

    public static string BuildTimeText(Snapshot s, BuildInfo b) =>
        (s.ShowBuildEta ? BuildEtaText(b) : null) ?? Ago(b.Time);

    public static string BuildRowTooltip(Snapshot s, BuildInfo b) =>
        s.ShowBuildEta ? BuildTooltip(b) : $"{b.Project} #{b.BuildNumber}";

    public static string Ago(DateTimeOffset? t)
    {
        if (t == null)
        {
            return "";
        }
        var age = DateTimeOffset.Now - t.Value;
        if (age < TimeSpan.FromMinutes(1))
        {
            return Strings.Get("Ago_Now");
        }
        if (age < TimeSpan.FromHours(1))
        {
            return Strings.Format("Ago_Min", (int)age.TotalMinutes);
        }
        if (age < TimeSpan.FromDays(1))
        {
            return Strings.Format("Ago_Hour", (int)age.TotalHours);
        }
        return Strings.Format("Ago_Day", (int)age.TotalDays);
    }

    private static string FormatSpan(TimeSpan span)
    {
        var minutes = Math.Max(1, (int)Math.Round(span.TotalMinutes));
        return minutes < 60
            ? Strings.Format("Duration_Min", minutes)
            : Strings.Format("Duration_HourMin", minutes / 60, minutes % 60);
    }
}
