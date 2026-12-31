using System.Runtime.InteropServices;
using System.Text.Json;

namespace CicdLight;

public static class UpdateAssetSelector
{
    public static string? FindDownloadUrl(JsonElement assets, string releaseTag, Architecture architecture)
    {
        if (architecture is not Architecture.X64 and not Architecture.Arm64)
        {
            return null;
        }

        var architectureName = architecture == Architecture.Arm64 ? "arm64" : "x64";
        var assetName = $"CicdLight-{releaseTag.TrimStart('v', 'V')}-{architectureName}.msi";
        var asset = assets.EnumerateArray()
            .FirstOrDefault(candidate => string.Equals(
                candidate.GetProperty("name").GetString(), assetName, StringComparison.OrdinalIgnoreCase));
        if (asset.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }

        var downloadUrl = asset.GetProperty("browser_download_url").GetString();
        return IsTrustedInstallerUrl(downloadUrl, assetName) ? downloadUrl : null;
    }

    internal static bool IsTrustedInstallerUrl(string? value, string assetName) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) &&
        uri.AbsolutePath.StartsWith("/mateusznj/CicdLight/releases/download/", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Path.GetFileName(uri.AbsolutePath), assetName, StringComparison.OrdinalIgnoreCase);
}
