using System.Diagnostics;
using System.IO.Compression;

namespace MouseButtons;

internal static class AppUpdate
{
    public static async Task DownloadAsync(string url, string destination, IProgress<int> progress, CancellationToken cancellationToken)
    {
        using var response = await UpdateCheck.Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength;
        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var output = File.Create(destination);
        var buffer = new byte[81920];
        long readTotal = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            readTotal += read;
            if (total is > 0)
                progress.Report((int)Math.Clamp(readTotal * 100 / total.Value, 0, 100));
        }

        progress.Report(100);
    }

    public static void StartApplyAndExit(string zipPath, string installDir)
    {
        var work = Path.Combine(Path.GetTempPath(), "mousebuttons-apply-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        var extract = Path.Combine(work, "extract");
        ZipFile.ExtractToDirectory(zipPath, extract);
        var packageDir = FindPackageRoot(extract);
        var script = Path.Combine(work, "apply-update.ps1");
        var exe = Path.Combine(installDir, "MouseButtons.exe");
        File.WriteAllText(script, """
            param(
              [int]$ProcessId,
              [string]$SourceDir,
              [string]$InstallDir,
              [string]$ExePath
            )
            try { Wait-Process -Id $ProcessId -Timeout 30 } catch {}
            Start-Sleep -Milliseconds 400
            Copy-Item -Path (Join-Path $SourceDir '*') -Destination $InstallDir -Recurse -Force
            Start-Process -FilePath $ExePath
            """);

        Process.Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -ProcessId " + Environment.ProcessId
                + " -SourceDir \"" + packageDir + "\" -InstallDir \"" + installDir + "\" -ExePath \"" + exe + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
        });
    }

    private static string FindPackageRoot(string extractDir)
    {
        if (File.Exists(Path.Combine(extractDir, "MouseButtons.exe")))
            return extractDir;

        foreach (var directory in Directory.GetDirectories(extractDir))
        {
            if (File.Exists(Path.Combine(directory, "MouseButtons.exe")))
                return directory;
        }

        return extractDir;
    }
}
