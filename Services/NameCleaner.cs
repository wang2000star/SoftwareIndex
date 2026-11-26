using System.Text.RegularExpressions;

namespace SoftIndex.Services;

public static class NameCleaner
{
    public static string Clean(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "";
        }

        var value = name.Trim();
        value = Regex.Replace(value, @"\s*[（(](?:x64|x86|64-bit|32-bit)[)）]\s*$", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s+版本\s+\d+(?:\.\d+)*\s*$", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s+version\s+\d+(?:\.\d+)*\s*$", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s+-\s+zh-cn\s*$", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s+\(new\)\s*$", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"\s+File\s+Manager$", "", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"^Run\s+(?=\p{Lu})", "", RegexOptions.IgnoreCase);
        var versionMatch = Regex.Match(value, @"^(.*?)\s+v?\d+(?:\.\d+){1,3}.*$", RegexOptions.IgnoreCase);
        if (versionMatch.Success)
        {
            var baseName = versionMatch.Groups[1].Value.Trim();
            if (!Regex.IsMatch(baseName, @"^(python|visual\s*studio|ubuntu|qt|vmware|wolfram|microsoft\s*office|office)$",
                    RegexOptions.IgnoreCase))
            {
                value = baseName;
            }
        }
        value = value.Replace("  ", " ").Trim();

        return value switch
        {
            "7-Zip File Manager" => "7-Zip",
            "7-Zip" => "7-Zip",
            "Microsoft Edge" => "Microsoft Edge",
            _ => value,
        };
    }

    public static string CleanShortcut(string? name)
    {
        var value = Clean(name);
        if (value.StartsWith("Uninstall ", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("卸载", StringComparison.OrdinalIgnoreCase))
        {
            return "";
        }
        return value;
    }

    public static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "";
        }

        return KnowledgeBase.NormalizeForSearch(name);
    }

    public static string FirstLetter(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }

        var element = System.Globalization.StringInfo.GetNextTextElement(name.Trim());
        return string.IsNullOrWhiteSpace(element) ? "?" : element.ToUpperInvariant();
    }
}
