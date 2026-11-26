using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace SoftIndex.Services;

public static class PathUtil
{
    private static readonly ConcurrentDictionary<string, (string ProductName, string FileDescription, string CompanyName)> VersionCache =
        new(StringComparer.OrdinalIgnoreCase);

    public static string Unquote(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "";
        }

        var value = Environment.ExpandEnvironmentVariables(raw.Trim());
        if (value.StartsWith('"'))
        {
            var end = value.IndexOf('"', 1);
            if (end > 0)
            {
                return value[1..end].Trim();
            }
        }

        return value.Trim().Trim('"');
    }

    public static string CleanIconPath(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "";
        }

        var value = Environment.ExpandEnvironmentVariables(raw.Trim());
        var quoted = Regex.Match(value, @"^""([^""]+)""(?:,\s*-?\d+)?$");
        if (quoted.Success)
        {
            return quoted.Groups[1].Value.Trim();
        }

        value = Regex.Replace(value, @",\s*-?\d+$", "").Trim();
        return value.Trim('"');
    }

    public static string NormalizeTarget(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "";
        }

        try
        {
            var full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim().Trim('"')));
            return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToLowerInvariant();
        }
        catch
        {
            return path.Trim().Trim('"').ToLowerInvariant();
        }
    }

    public static bool FileExists(string? path)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(path) && File.Exists(path);
        }
        catch
        {
            return false;
        }
    }

    public static bool DirectoryExists(string? path)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(path) && Directory.Exists(path);
        }
        catch
        {
            return false;
        }
    }

    public static string DirectoryOf(string? path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "";
            }
            return Path.GetDirectoryName(path) ?? "";
        }
        catch
        {
            return "";
        }
    }

    public static long FileSize(string? path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return 0;
            }
            return new FileInfo(path).Length;
        }
        catch
        {
            return 0;
        }
    }

    public static string ShortHash(string input, int length = 12)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant()[..length];
    }

    public static string AppId(string launchKind, string target, string arguments)
    {
        return "a" + ShortHash($"{launchKind}|{NormalizeTarget(target)}|{arguments.Trim().ToLowerInvariant()}");
    }

    public static (string ProductName, string FileDescription, string CompanyName) GetVersionInfo(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return ("", "", "");
        }

        if (VersionCache.TryGetValue(path, out var cached))
        {
            return cached;
        }

        try
        {
            if (!File.Exists(path))
            {
                return ("", "", "");
            }

            var info = FileVersionInfo.GetVersionInfo(path);
            var value = (info.ProductName?.Trim() ?? "", info.FileDescription?.Trim() ?? "", info.CompanyName?.Trim() ?? "");
            VersionCache[path] = value;
            return value;
        }
        catch
        {
            return ("", "", "");
        }
    }
}
