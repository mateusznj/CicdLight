namespace CicdLight;

public record ReleaseInfo(
    string Project, string Definition, string ReleaseName, bool IsFailed, bool IsRunning, string Url, string ConnectionId = "", bool IsWarning = false,
    DateTimeOffset? LastDeployTime = null, IReadOnlyList<ReleaseEnvironmentInfo>? EnvironmentList = null)
{
    public bool IsSucceeded => !IsFailed && !IsWarning && !IsRunning;
    public IReadOnlyList<ReleaseEnvironmentInfo> Environments => EnvironmentList ?? [];
    public string Key => string.IsNullOrEmpty(ConnectionId)
        ? $"R:{Project}/{Definition}"
        : $"R:{ConnectionId}:{Project}/{Definition}";
}
