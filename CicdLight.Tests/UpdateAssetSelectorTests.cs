using System.Runtime.InteropServices;
using System.Text.Json;

namespace CicdLight.Tests;

public sealed class UpdateAssetSelectorTests
{
    [Theory]
    [InlineData(Architecture.X64, "CicdLight-1.5.0-x64.msi")]
    [InlineData(Architecture.Arm64, "CicdLight-1.5.0-arm64.msi")]
    public void FindsInstallerForReleaseAndArchitecture(Architecture architecture, string expectedAsset)
    {
        using var assets = JsonDocument.Parse(
            """
            [
              { "name": "CicdLight-1.5.0-x64.msi", "browser_download_url": "https://github.com/mateusznj/CicdLight/releases/download/v1.5.0/CicdLight-1.5.0-x64.msi" },
              { "name": "CicdLight-1.5.0-arm64.msi", "browser_download_url": "https://github.com/mateusznj/CicdLight/releases/download/v1.5.0/CicdLight-1.5.0-arm64.msi" }
            ]
            """);

        var url = UpdateAssetSelector.FindDownloadUrl(assets.RootElement, "v1.5.0", architecture);

        Assert.EndsWith(expectedAsset, url);
    }

    [Fact]
    public void ReturnsNullWhenExpectedInstallerIsMissing()
    {
        using var assets = JsonDocument.Parse(
            """[{ "name": "CicdLight-1.5.0-x64.msi", "browser_download_url": "https://github.com/mateusznj/CicdLight/releases/download/v1.5.0/CicdLight-1.5.0-x64.msi" }]""");

        var url = UpdateAssetSelector.FindDownloadUrl(assets.RootElement, "v1.5.0", Architecture.Arm64);

        Assert.Null(url);
    }

    [Fact]
    public void RejectsInstallerHostedOutsideOfficialRelease()
    {
        using var assets = JsonDocument.Parse(
            """[{ "name": "CicdLight-1.5.0-x64.msi", "browser_download_url": "https://example.com/CicdLight-1.5.0-x64.msi" }]""");

        var url = UpdateAssetSelector.FindDownloadUrl(assets.RootElement, "v1.5.0", Architecture.X64);

        Assert.Null(url);
    }
}
