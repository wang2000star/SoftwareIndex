using System.Globalization;

namespace SoftIndex.Models;

public static class AppLanguage
{
    public static string Resolve(string? preference, CultureInfo? systemLanguage = null) => preference switch
    {
        "zh-CN" => "zh-CN",
        "en-US" => "en-US",
        _ => (systemLanguage ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == "zh"
            ? "zh-CN" : "en-US",
    };

    public static bool IsPreference(string? value) => value is "system" or "zh-CN" or "en-US";
}

public sealed record LocalizedText(string Chinese, string English)
{
    public string For(string language) => language == "en-US" ? English : Chinese;
}
