namespace CicdLight.Tests;

public sealed class SnapshotAuthorFilterTests
{
    private static PullRequestInfo Pr(int id, string author, bool isMine = false, bool needsMyReview = false, int comments = 1) =>
        new(id, "P", "R", "T", author, isMine, needsMyReview, "", UnresolvedCommentCount: comments);

    [Fact]
    public void EmptyFilter_ShowsAllOtherPullRequests()
    {
        var snapshot = new Snapshot([], [Pr(1, "Ann"), Pr(2, "Bob")], null);

        Assert.Equal(2, snapshot.VisibleOtherPullRequests.Count());
        Assert.Equal(2, snapshot.OtherPullRequestsToRevise);
    }

    [Fact]
    public void Filter_NarrowsOtherPullRequestsAndCounters()
    {
        var snapshot = new Snapshot([], [Pr(1, "Ann"), Pr(2, "Bob")], null, OtherPrAuthorList: ["bob"]);

        Assert.Equal([2], snapshot.VisibleOtherPullRequests.Select(p => p.Id));
        Assert.Equal(1, snapshot.OtherPullRequestsToRevise);
    }

    [Fact]
    public void Filter_DoesNotAffectMineOrReviewRequested()
    {
        var snapshot = new Snapshot([], [Pr(1, "Ann", isMine: true), Pr(2, "Ann", needsMyReview: true)], null,
            OtherPrAuthorList: ["Bob"]);

        Assert.False(snapshot.IsHiddenByAuthorFilter(snapshot.PullRequests[0]));
        Assert.False(snapshot.IsHiddenByAuthorFilter(snapshot.PullRequests[1]));
        Assert.Equal(1, snapshot.OtherPullRequestsToRevise);
    }
}
