namespace CicdLight;

public record Snapshot(
    IReadOnlyList<BuildInfo> Builds,
    IReadOnlyList<PullRequestInfo> PullRequests,
    string? Error,
    IReadOnlyList<ReleaseInfo>? ReleaseList = null,
    IReadOnlyList<string>? ProjectList = null,
    bool AlertMyPrComments = true,
    bool AlertOtherPrComments = false,
    bool ShowBuildEta = true,
    IReadOnlyList<RepositoryInfo>? RepositoryList = null,
    IReadOnlyList<string>? OtherPrAuthorList = null)
{
    public IReadOnlyList<ReleaseInfo> Releases => ReleaseList ?? [];
    public IReadOnlyList<string> OtherPrAuthors => OtherPrAuthorList ?? [];
    public IEnumerable<PullRequestInfo> OtherPullRequests => PullRequests.Where(p => !p.IsMine && !p.NeedsMyReview);
    public IEnumerable<PullRequestInfo> VisibleOtherPullRequests => OtherPullRequests.Where(p => !IsHiddenByAuthorFilter(p));
    public int MyPullRequestsToRevise => PullRequests.Count(p => p.IsMine && p.HasUnresolvedComments);
    public int OtherPullRequestsToRevise => PullRequests.Count(p => !p.IsMine && p.HasUnresolvedComments && !IsHiddenByAuthorFilter(p));

    // The author filter only narrows the "other pull requests" group; empty filter = all authors.
    public bool IsHiddenByAuthorFilter(PullRequestInfo pullRequest) =>
        !pullRequest.IsMine && !pullRequest.NeedsMyReview && OtherPrAuthors.Count > 0 &&
        !OtherPrAuthors.Contains(pullRequest.Author, StringComparer.OrdinalIgnoreCase);

    // Only the PR groups the user chose to be alerted about.
    public int PullRequestsToRevise =>
        (AlertMyPrComments ? MyPullRequestsToRevise : 0) + (AlertOtherPrComments ? OtherPullRequestsToRevise : 0);

    public static Snapshot Empty(string? error = null) => new([], [], error);

    // Empty watched set = show everything.
    public Snapshot Filter(ICollection<string> watched) => watched.Count == 0 ? this : this with
    {
        Builds = Builds.Where(b => watched.Contains(b.Key)).ToList(),
        ReleaseList = Releases.Where(r => watched.Contains(r.Key)).ToList()
    };

    public Health Health =>
        Error != null ? Health.Unknown :
        Builds.Any(b => b.IsFailed && !b.IsRunning) || Releases.Any(r => r.IsFailed && !r.IsRunning) ? Health.Failed :
        Builds.Any(b => b.IsRunning) || Releases.Any(r => r.IsRunning) ? Health.Running :
        Builds.Any(b => b.IsWarning) || Releases.Any(r => r.IsWarning) || PullRequests.Any(p => p.NeedsMyReview) || PullRequestsToRevise > 0 ? Health.Warning :
        Health.Ok;
}
