using System.ComponentModel;
using System.Diagnostics;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed record LaunchResult(bool Ok, string Message, string? Warning = null);

public static class LaunchService
{
    public static LaunchResult Launch(AppEntry app)
    {
        try
        {
            if (app.LaunchKind.Equals("appsfolder", StringComparison.OrdinalIgnoreCase))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"shell:AppsFolder\\{app.LaunchTarget}\"",
                    UseShellExecute = true,
                };
                Process.Start(psi);
                return new LaunchResult(true, $"正在启动 {app.Name}");
            }

            if (app.LaunchKind.Equals("steam", StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo(app.LaunchTarget) { UseShellExecute = true });
                return new LaunchResult(true, $"正在启动 {app.Name}");
            }

            if (app.LaunchKind.Equals("shell", StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo(app.LaunchTarget) { UseShellExecute = true });
                return new LaunchResult(true, $"正在启动 {app.Name}");
            }

            if (!PathUtil.FileExists(app.LaunchTarget))
            {
                return new LaunchResult(false, "找不到程序文件，它可能已经被卸载或移动。");
            }

            var working = PathUtil.DirectoryExists(app.WorkingDirectory)
                ? app.WorkingDirectory
                : PathUtil.DirectoryOf(app.LaunchTarget);
            var startInfo = new ProcessStartInfo
            {
                FileName = app.LaunchTarget,
                Arguments = app.Arguments ?? "",
                WorkingDirectory = working,
                UseShellExecute = true,
            };
            Process.Start(startInfo);
            return new LaunchResult(true, $"正在启动 {app.Name}");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return new LaunchResult(false, "已取消管理员授权，应用没有启动。");
        }
        catch (Win32Exception ex)
        {
            return new LaunchResult(false, $"启动失败：{ex.Message}");
        }
        catch (Exception ex)
        {
            return new LaunchResult(false, $"启动失败：{ex.Message}");
        }
    }

    public static LaunchResult OpenFolder(AppEntry app)
    {
        try
        {
            if (PathUtil.DirectoryExists(app.FolderPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{app.FolderPath}\"",
                    UseShellExecute = true,
                });
                return new LaunchResult(true, "已打开安装目录");
            }

            if (PathUtil.FileExists(app.ExePath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{app.ExePath}\"",
                    UseShellExecute = true,
                });
                return new LaunchResult(true, "已在资源管理器中定位程序");
            }

            if (PathUtil.DirectoryExists(app.InstallPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{app.InstallPath}\"",
                    UseShellExecute = true,
                });
                return new LaunchResult(true, "已打开安装目录");
            }

            return new LaunchResult(false, "该应用由 Microsoft Store 管理，安装目录受系统保护，无法直接打开。");
        }
        catch (Exception ex)
        {
            return new LaunchResult(false, $"无法打开目录：{ex.Message}");
        }
    }
}
