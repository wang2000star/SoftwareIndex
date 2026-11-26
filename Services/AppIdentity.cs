using SoftIndex.Models;

namespace SoftIndex.Services;

public static class AppIdentity
{
    public static string CreateId(AppEntry app)
    {
        return PathUtil.AppId(app.LaunchKind, app.LaunchTarget, app.Arguments);
    }

    public static string Key(AppEntry app)
    {
        return $"{app.LaunchKind}|{PathUtil.NormalizeTarget(app.LaunchTarget)}|{app.Arguments.Trim().ToLowerInvariant()}";
    }
}
