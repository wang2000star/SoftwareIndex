using System.Diagnostics;
using System.Text;
using System.Text.Json;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed class InventoryResult
{
    public List<ShortcutInfo> Shortcuts { get; } = new();
    public List<StartAppInfo> StartApps { get; } = new();
}

public static class WindowsInventoryScanner
{
    private const string Script = """
$ErrorActionPreference='SilentlyContinue'
$ProgressPreference='SilentlyContinue'
[Console]::OutputEncoding=[Text.Encoding]::UTF8
$sh = New-Object -ComObject WScript.Shell
$roots = @("$env:ProgramData\Microsoft\Windows\Start Menu\Programs", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs")
$shortcuts = @()
foreach($root in $roots){
  if(Test-Path -LiteralPath $root){
    Get-ChildItem -LiteralPath $root -Filter *.lnk -Recurse -File | ForEach-Object {
      try {
        $s=$sh.CreateShortcut($_.FullName)
        $shortcuts += [pscustomobject]@{ name=$_.BaseName; target=[string]$s.TargetPath; arguments=[string]$s.Arguments; workingDirectory=[string]$s.WorkingDirectory; iconLocation=[string]$s.IconLocation; path=$_.FullName }
      } catch {}
    }
  }
}
$startApps = @(Get-StartApps | ForEach-Object { [pscustomobject]@{name=[string]$_.Name; aumid=[string]$_.AppID} })
[pscustomobject]@{ shortcuts=$shortcuts; startApps=$startApps } | ConvertTo-Json -Depth 5 -Compress
""";

    public static InventoryResult Scan()
    {
        var result = new InventoryResult();
        var json = RunPowerShell();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("shortcuts", out var shortcuts))
            {
                foreach (var item in EnumerateArray(shortcuts))
                {
                    result.Shortcuts.Add(new ShortcutInfo
                    {
                        Name = GetString(item, "name"),
                        TargetPath = GetString(item, "target"),
                        Arguments = GetString(item, "arguments"),
                        WorkingDirectory = GetString(item, "workingDirectory"),
                        IconLocation = GetString(item, "iconLocation"),
                        ShortcutPath = GetString(item, "path"),
                    });
                }
            }

            if (root.TryGetProperty("startApps", out var startApps))
            {
                foreach (var item in EnumerateArray(startApps))
                {
                    var aumid = GetString(item, "aumid");
                    result.StartApps.Add(new StartAppInfo
                    {
                        Name = GetString(item, "name"),
                        Aumid = aumid,
                        IsUwp = aumid.Contains('!'),
                    });
                }
            }
        }
        catch
        {
            // If PowerShell returned malformed JSON, allow the registry scan to carry on.
        }

        return result;
    }

    private static IEnumerable<JsonElement> EnumerateArray(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                yield return item;
            }
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            yield return element;
        }
    }

    private static string GetString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return "";
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? "",
            JsonValueKind.Number => value.ToString(),
            _ => "",
        };
    }

    private static string RunPowerShell()
    {
        try
        {
            var powershell = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                "WindowsPowerShell", "v1.0", "powershell.exe");
            if (!File.Exists(powershell))
            {
                powershell = "powershell.exe";
            }

            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(Script));
            var psi = new ProcessStartInfo
            {
                FileName = powershell,
                Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            using var process = Process.Start(psi);
            if (process is null)
            {
                return "";
            }

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(30000))
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                return "";
            }

            var output = outputTask.GetAwaiter().GetResult();
            _ = errorTask.GetAwaiter().GetResult();
            return process.ExitCode == 0 ? output.Trim() : "";
        }
        catch
        {
            return "";
        }
    }
}
