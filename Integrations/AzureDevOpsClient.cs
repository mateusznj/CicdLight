using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CicdLight;

public sealed class AzureDevOpsClient : IIntegrationClient
{
    private const string Api = "api-version=7.1";
    private readonly HttpClient _http;
    private readonly AppSettings _s;
    private readonly IntegrationConnection _connection;
    private string? _userId;

    public AzureDevOpsClient(AppSettings settings, IntegrationConnection connection)
    {
        _s = settings;
        _connection = connection;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes(":" + connection.Credential)));
    }

    public async Task<Snapshot> FetchAsync(CancellationToken ct)
    {
        try
        {
            _userId ??= (await GetAsync($"{_connection.OrganizationUrl}/_apis/connectionData", ct))
                .GetProperty("authenticatedUser").GetProperty("id").GetString();

            var projects = string.IsNullOrWhiteSpace(_connection.Project)
                ? await GetProjectsAsync(ct)
                : [_connection.Project];

            var buildTasks = projects.Select(p => GetBuildsAsync(p, ct)).ToList();
            var releaseTasks = projects.Select(p => GetReleasesAsync(p, ct)).ToList();
            var prTasks = projects.Where(ShowPullRequestsFor).Select(p => GetPullRequestsAsync(p, ct)).ToList();
            var repositoryTasks = projects.Select(p => GetRepositoriesAsync(p, ct)).ToList();
            await Task.WhenAll(buildTasks.Cast<Task>().Concat(releaseTasks).Concat(prTasks).Concat(repositoryTasks));

            return new Snapshot(buildTasks.SelectMany(t => t.Result).ToList(), prTasks.SelectMany(t => t.Result).ToList(), null,
                releaseTasks.SelectMany(t => t.Result).ToList(), projects,
                RepositoryList: repositoryTasks.SelectMany(t => t.Result).ToList());
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            return Snapshot.Empty(ex.Message);
        }
    }

    private async Task<string[]> GetProjectsAsync(CancellationToken ct)
    {
        var json = await GetAsync($"{_connection.OrganizationUrl}/_apis/projects?$top=100&{Api}", ct);
        return json.GetProperty("value").EnumerateArray().Select(p => p.GetProperty("name").GetString()!).ToArray();
    }

    private static DateTimeOffset? ParseTime(System.Text.Json.JsonElement b)
    {
        foreach (var name in new[] { "finishTime", "startTime", "queueTime" })
        {
            var time = ParseTimeProperty(b, name);
            if (time.HasValue)
            {
                return time;
            }
        }

        return null;
    }

    private static DateTimeOffset? ParseTimeProperty(System.Text.Json.JsonElement b, string name) =>
        b.TryGetProperty(name, out var p) && p.ValueKind == System.Text.Json.JsonValueKind.String
        && DateTimeOffset.TryParse(p.GetString(), out var t)
            ? t
            : null;

    // Latest build per definition+branch, newest first.
    private async Task<List<BuildInfo>> GetBuildsAsync(string project, CancellationToken ct)
    {
        var url = $"{_connection.OrganizationUrl}/{Uri.EscapeDataString(project)}/_apis/build/builds" +
                  $"?$top=100&queryOrder=queueTimeDescending&{Api}";
        if (_s.OnlyMyBuilds)
        {
            url += $"&requestedFor={_userId}";
        }

        var json = await GetAsync(url, ct);
        var builds = json.GetProperty("value").EnumerateArray()
            .Select(b => new BuildInfo(
                b.GetProperty("id").GetInt32(),
                project,
                b.GetProperty("definition").GetProperty("name").GetString() ?? "?",
                (b.GetProperty("sourceBranch").GetString() ?? "").Replace("refs/heads/", ""),
                b.GetProperty("buildNumber").GetString() ?? "",
                b.GetProperty("status").GetString() ?? "",
                b.TryGetProperty("result", out var r) ? r.GetString() : null,
                b.TryGetProperty("requestedFor", out var rf) ? rf.GetProperty("displayName").GetString() ?? "" : "",
                b.GetProperty("_links").GetProperty("web").GetProperty("href").GetString() ?? "",
                ParseTime(b), _connection.Id,
                ParseTimeProperty(b, "startTime"), ParseTimeProperty(b, "finishTime")))
            .ToList();

        return BuildEtaEstimator.Annotate(builds)
            .GroupBy(b => b.Key)
            .Select(g => g.First())
            .ToList();
    }

    // Latest deployment per release definition + environment, aggregated per definition.
    private async Task<List<ReleaseInfo>> GetReleasesAsync(string project, CancellationToken ct)
    {
        try
        {
            var vsrm = _connection.OrganizationUrl.Replace("https://dev.azure.com", "https://vsrm.dev.azure.com", StringComparison.OrdinalIgnoreCase);
            var projectUrl = $"{vsrm}/{Uri.EscapeDataString(project)}/_apis/release";

            // A single project-wide query with $top would hide definitions that have no recent deployments.
            var definitions = await GetAsync($"{projectUrl}/definitions?$expand=environments&{Api}", ct);
            var definitionIds = definitions.GetProperty("value").EnumerateArray()
                .Select(d => d.GetProperty("id").GetInt32())
                .ToList();
            var definitionEnvironments = definitions.GetProperty("value").EnumerateArray()
                .ToDictionary(d => d.GetProperty("id").GetInt32(), GetEnvironmentNames);

            var deploymentTasks = definitionIds.Select(id =>
                GetAsync($"{projectUrl}/deployments?definitionId={id}&$top=50&queryOrder=descending&{Api}", ct));
            var deployments = await Task.WhenAll(deploymentTasks);

            var latest = deployments
                .SelectMany(json => json.GetProperty("value").EnumerateArray())
                .Select(d => new
                {
                    DefinitionId = d.GetProperty("releaseDefinition").GetProperty("id").GetInt32(),
                    Definition = d.GetProperty("releaseDefinition").GetProperty("name").GetString() ?? "?",
                    Env = d.GetProperty("releaseEnvironment").GetProperty("name").GetString() ?? "",
                    Release = d.GetProperty("release").GetProperty("name").GetString() ?? "",
                    ReleaseId = d.GetProperty("release").GetProperty("id").GetInt32(),
                    Status = d.GetProperty("deploymentStatus").GetString() ?? "",
                    Time = ParseDeploymentTime(d)
                })
                .GroupBy(d => (d.Definition, d.Env))
                .Select(g => g.First());

            return latest.GroupBy(d => d.Definition).Select(g =>
            {
                var top = g.OrderByDescending(d => d.ReleaseId).First();
                var failed = g.Any(d => d.Status == "failed");
                var warning = !failed && g.Any(d => d.Status == "partiallySucceeded");
                var running = g.Any(d => d.Status == "inProgress");
                var url = $"{_connection.OrganizationUrl}/{Uri.EscapeDataString(project)}/_releaseProgress?releaseId={top.ReleaseId}&_a=release-pipeline-progress";
                var healthByEnvironment = g.ToDictionary(d => d.Env, d => ToHealth(d.Status));
                var environmentNames = definitionEnvironments.TryGetValue(top.DefinitionId, out var names) && names.Count > 0
                    ? names
                    : healthByEnvironment.Keys.ToList();
                var environments = environmentNames
                    .Select(name => new ReleaseEnvironmentInfo(name, healthByEnvironment.GetValueOrDefault(name, Health.Unknown)))
                    .ToList();
                var lastDeployTime = g.Max(d => d.Time);
                return new ReleaseInfo(project, g.Key, top.Release, failed, running, url, _connection.Id, warning, lastDeployTime, environments);
            }).ToList();
        }
        catch (HttpRequestException) { return []; }   // project without Releases
    }

    private static List<string> GetEnvironmentNames(JsonElement definition) =>
        definition.TryGetProperty("environments", out var environments) && environments.ValueKind == JsonValueKind.Array
            ? environments.EnumerateArray()
                .OrderBy(e => e.TryGetProperty("rank", out var rank) && rank.ValueKind == JsonValueKind.Number ? rank.GetInt32() : int.MaxValue)
                .Select(e => e.GetProperty("name").GetString() ?? "")
                .Where(name => name.Length > 0)
                .ToList()
            : [];

    private static Health ToHealth(string deploymentStatus) => deploymentStatus switch
    {
        "succeeded" => Health.Ok,
        "partiallySucceeded" => Health.Warning,
        "failed" => Health.Failed,
        "inProgress" => Health.Running,
        _ => Health.Unknown
    };

    // In-progress deployments report completedOn as 0001-01-01, so values before 2000 are treated as missing.
    private static DateTimeOffset? ParseDeploymentTime(JsonElement deployment)
    {
        foreach (var name in new[] { "completedOn", "startedOn", "queuedOn" })
        {
            if (ParseTimeProperty(deployment, name) is { } time && time.Year >= 2000)
            {
                return time;
            }
        }

        return null;
    }

    private ProjectNotificationSettings? GetProjectSettings(string project) =>
        _s.ProjectNotifications.FirstOrDefault(entry =>
            string.Equals(entry.Key, project, StringComparison.OrdinalIgnoreCase)).Value;

    private bool ShowPullRequestsFor(string project) => GetProjectSettings(project)?.ShowPullRequests ?? true;

    private async Task<List<RepositoryInfo>> GetRepositoriesAsync(string project, CancellationToken ct)
    {
        try
        {
            var json = await GetAsync($"{_connection.OrganizationUrl}/{Uri.EscapeDataString(project)}/_apis/git/repositories?{Api}", ct);
            return json.GetProperty("value").EnumerateArray()
                .Select(r => new RepositoryInfo(project, r.GetProperty("name").GetString() ?? "", _connection.Id))
                .Where(r => r.Name.Length > 0)
                .ToList();
        }
        catch (HttpRequestException) { return []; }   // project without Repos
    }

    private async Task<List<PullRequestInfo>> GetPullRequestsAsync(string project, CancellationToken ct)
    {
        var baseUrl = $"{_connection.OrganizationUrl}/{Uri.EscapeDataString(project)}/_apis/git/pullrequests?searchCriteria.status=active&$top=100&{Api}";
        var allTask = GetAsync(baseUrl, ct);
        var mineTask = GetAsync($"{baseUrl}&searchCriteria.creatorId={_userId}", ct);
        var reviewTask = GetAsync($"{baseUrl}&searchCriteria.reviewerId={_userId}", ct);
        await Task.WhenAll(allTask, mineTask, reviewTask);

        var result = new Dictionary<int, PullRequestInfo>();
        foreach (var pr in allTask.Result.GetProperty("value").EnumerateArray())
        {
            var info = ToPr(pr, isMine: false);
            result[info.Id] = info;
        }

        foreach (var pr in reviewTask.Result.GetProperty("value").EnumerateArray())
        {
            var info = ToPr(pr, isMine: false);
            var myVote = pr.GetProperty("reviewers").EnumerateArray()
                .Where(r => r.GetProperty("id").GetString() == _userId)
                .Select(r => r.GetProperty("vote").GetInt32())
                .FirstOrDefault();
            result[info.Id] = info with { NeedsMyReview = myVote == 0 };
        }

        foreach (var pr in mineTask.Result.GetProperty("value").EnumerateArray())
        {
            var info = ToPr(pr, isMine: true);
            result[info.Id] = info with { IsMine = true, NeedsMyReview = false };
        }

        var settings = GetProjectSettings(project);
        var pullRequests = result.Values
            .Where(p => settings == null || !settings.IsRepositoryHidden(p.Repository))
            .OrderByDescending(p => p.Id).ToList();
        var visiblePullRequests = pullRequests.Where(p => p.NeedsMyReview).Take(5)
            .Concat(pullRequests.Where(p => p.IsMine).Take(3))
            .Concat(pullRequests.Where(p => !p.IsMine && !p.NeedsMyReview).Take(5))
            .DistinctBy(p => p.Id)
            .ToList();
        var commentChecks = visiblePullRequests.Select(async p =>
            (p.Id, Count: await CountUnresolvedCommentsAsync(p, ct))).ToList();
        await Task.WhenAll(commentChecks);

        var commentCounts = commentChecks.ToDictionary(t => t.Result.Id, t => t.Result.Count);
        return pullRequests.Select(p => commentCounts.TryGetValue(p.Id, out var count)
            ? p with { UnresolvedCommentCount = count }
            : p).ToList();
    }

    private async Task<int> CountUnresolvedCommentsAsync(PullRequestInfo pullRequest, CancellationToken ct)
    {
        var url = $"{_connection.OrganizationUrl}/{Uri.EscapeDataString(pullRequest.Project)}/_apis/git/repositories/" +
                  $"{Uri.EscapeDataString(pullRequest.RepositoryId)}/pullRequests/{pullRequest.Id}/threads?{Api}";
        try
        {
            var json = await GetAsync(url, ct);
            return json.GetProperty("value").EnumerateArray().Count(thread =>
                thread.TryGetProperty("status", out var status) && status.GetString() == "active" &&
                thread.TryGetProperty("comments", out var comments) && comments.EnumerateArray().Any(comment =>
                    (!comment.TryGetProperty("isDeleted", out var deleted) || !deleted.GetBoolean()) &&
                    (!comment.TryGetProperty("commentType", out var type) || type.GetString() != "system")));
        }
        catch (HttpRequestException) { return 0; }
        catch (InvalidOperationException) { return 0; }
    }

    private PullRequestInfo ToPr(JsonElement pr, bool isMine)
    {
        var repo = pr.GetProperty("repository");
        var repoId = repo.GetProperty("id").GetString() ?? "";
        var project = repo.GetProperty("project").GetProperty("name").GetString() ?? "";
        var repoName = repo.GetProperty("name").GetString() ?? "";
        var id = pr.GetProperty("pullRequestId").GetInt32();
        var url = $"{_connection.OrganizationUrl}/{Uri.EscapeDataString(project)}/_git/{Uri.EscapeDataString(repoName)}/pullrequest/{id}";
        return new PullRequestInfo(id, project, repoName, pr.GetProperty("title").GetString() ?? "",
            pr.GetProperty("createdBy").GetProperty("displayName").GetString() ?? "", isMine, false, url, repoId, 0, _connection.Id);
    }

    private async Task<JsonElement> GetAsync(string url, CancellationToken ct)
    {
        using var resp = await _http.GetAsync(url, ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
                throw new InvalidOperationException(Strings.Get("Error_Auth"));
        }
        resp.EnsureSuccessStatusCode();
        var text = await resp.Content.ReadAsStringAsync(ct);
        if (text.TrimStart().StartsWith('<'))
        {
                throw new InvalidOperationException(Strings.Get("Error_Html"));
        }
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    public void Dispose() => _http.Dispose();
}
