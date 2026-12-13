using System.Diagnostics;
using System.Text;
using System.Text.Json;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed record InventoryResult(List<ShortcutInfo>? Shortcuts, List<StartAppInfo>? StartApps);

public static class WindowsInventoryScanner
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private const string Script = """
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$shortcuts = $null
$startApps = $null
try {
  $shell = New-Object -ComObject WScript.Shell
  $roots = @([Environment]::GetFolderPath('CommonPrograms'), [Environment]::GetFolderPath('Programs'))
  $shortcuts = @(foreach ($root in $roots) {
    if ($root -and (Test-Path -LiteralPath $root -PathType Container)) {
      Get-ChildItem -LiteralPath $root -Filter *.lnk -Recurse -File | ForEach-Object {
        try {
          $shortcut = $shell.CreateShortcut($_.FullName)
          [pscustomobject]@{
            name = $_.BaseName
            targetPath = [string]$shortcut.TargetPath
            arguments = [string]$shortcut.Arguments
            workingDirectory = [string]$shortcut.WorkingDirectory
            iconLocation = [string]$shortcut.IconLocation
            shortcutPath = $_.FullName
          }
        } catch {
          # One unreadable shortcut should not hide all shortcuts in the Start menu.
        }
      }
    }
  })
} catch {}
try {
  $gameFamilies = @{}
  $packageVersions = @{}
  try {
    Get-AppxPackage -PackageTypeFilter Main | ForEach-Object {
      $familyName = $_.PackageFamilyName
      if ($familyName -and $_.Version -and
          (!$packageVersions.ContainsKey($familyName) -or [version]$_.Version -gt $packageVersions[$familyName])) {
        $packageVersions[$familyName] = [version]$_.Version
      }
      if ($_.InstallLocation -and $_.PackageFamilyName -and
          [IO.File]::Exists([IO.Path]::Combine($_.InstallLocation, 'MicrosoftGame.config'))) {
        $gameFamilies[$_.PackageFamilyName] = $true
      }
    }
  } catch {}
  $startApps = @(Get-StartApps | ForEach-Object {
    $identity = ([string]$_.AppID).Split('!', 2)
    $version = ''
    if ($identity.Length -eq 2 -and $identity[0] -notmatch '^[a-z0-9.-]+\.[a-z]{2,}-[a-f0-9]{8}_') {
      $version = [string]$packageVersions[$identity[0]]
    }
    [pscustomobject]@{
      name = [string]$_.Name
      version = $version
      aumid = [string]$_.AppID
      isUwp = $identity.Length -eq 2
      isGameHint = $identity.Length -eq 2 -and $gameFamilies.ContainsKey($identity[0])
    }
  })
} catch {}
[pscustomobject]@{ shortcuts = $shortcuts; startApps = $startApps } | ConvertTo-Json -Depth 5 -Compress
""";

    public static async Task<InventoryResult> ScanAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
            "WindowsPowerShell", "v1.0", "powershell.exe");
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(Script));
        var startInfo = new ProcessStartInfo
        {
            FileName = powershell,
            Arguments = "-NoLogo -NoProfile -NonInteractive -EncodedCommand " + encoded,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new InventoryResult(null, null);
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = process.StandardError.ReadToEndAsync(timeout.Token);
            try
            {
                await Task.WhenAll(process.WaitForExitAsync(timeout.Token), output, error).ConfigureAwait(false);
                return process.ExitCode == 0
                    ? ParseOutput(await output.ConfigureAwait(false))
                    : new InventoryResult(null, null);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
                cancellationToken.ThrowIfCancellationRequested();
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
        {
            // Windows PowerShell could not be started or its output could not be read.
        }

        return new InventoryResult(null, null);
    }

    internal static InventoryResult ParseOutput(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                return new InventoryResult(
                    ReadItems<ShortcutInfo>(root, "shortcuts", item =>
                        item.Name is not null && item.TargetPath is not null),
                    ReadItems<StartAppInfo>(root, "startApps", item =>
                        item.Name is not null && !string.IsNullOrWhiteSpace(item.Aumid)));
            }
        }
        catch (JsonException)
        {
            // A corrupt response cannot be used as a snapshot of either source.
        }

        return new InventoryResult(null, null);
    }

    private static List<T>? ReadItems<T>(JsonElement root, string property, Func<T, bool> isValid) where T : class
    {
        if (!root.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        try
        {
            var items = value.Deserialize<List<T>>(JsonOptions);
            return items is not null && items.All(item => item is not null && isValid(item)) ? items : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
