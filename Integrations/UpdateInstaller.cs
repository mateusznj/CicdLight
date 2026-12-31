using System.Diagnostics;

namespace CicdLight;

public static class UpdateInstaller
{
    public static async Task DownloadAndStartAsync(string installerUrl, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(installerUrl, UriKind.Absolute, out var uri) ||
            !UpdateAssetSelector.IsTrustedInstallerUrl(installerUrl, Path.GetFileName(uri.AbsolutePath)) ||
            !Path.GetFileName(uri.AbsolutePath).EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(Strings.Get("Update_InvalidInstallerUrl"));
        }

        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"CicdLight/{UpdateChecker.GetCurrentVersion()}");
        using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var directory = Path.Combine(Path.GetTempPath(), "CicdLight", "Updates", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var installerPath = Path.Combine(directory, Path.GetFileName(uri.AbsolutePath));
        await using (var destination = File.Create(installerPath))
        await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
        {
            await source.CopyToAsync(destination, cancellationToken);
        }

        if (new FileInfo(installerPath).Length == 0)
        {
            throw new InvalidDataException(Strings.Get("Update_EmptyInstaller"));
        }

        var startInfo = new ProcessStartInfo("msiexec.exe")
        {
            UseShellExecute = true
        };
        startInfo.ArgumentList.Add("/i");
        startInfo.ArgumentList.Add(installerPath);

        var installerProcess = Process.Start(startInfo);
        if (installerProcess == null)
        {
            throw new InvalidOperationException(Strings.Get("Update_InstallerStartFailed"));
        }
        installerProcess.Dispose();
    }
}
