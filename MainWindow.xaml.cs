using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using SoftIndex.Models;
using SoftIndex.Services;

namespace SoftIndex;

public partial class MainWindow : Window
{
    private const int WmNcLButtonDown = 0xA1;
    private const int HtCaption = 2;
    private const int DwmwaWindowCornerPreference = 33;
    private const string UiPage = "https://softindex.local/index.html";

    private readonly AppRepository _repository = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly CancellationTokenSource _cancellation = new();
    private bool _navigationReady;
    private bool _scanInProgress;
    private bool _closing;
    private bool _customMaximized;
    private Rect _normalBounds;

    public MainWindow()
    {
        InitializeComponent();
        UpdateWindowLanguage();
        LoadingMessage.Text = Text("正在准备本机应用库…", "Preparing your app library…");

        var logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.png");
        if (File.Exists(logoPath))
        {
            var logo = new BitmapImage(new Uri(logoPath));
            logo.Freeze();
            LogoImage.Source = logo;
            Icon = logo;
        }

        Loaded += async (_, _) => await InitializeWebViewAsync();
    }

    private string Text(string chinese, string english) =>
        _repository.Language == "en-US" ? english : chinese;

    private void UpdateWindowLanguage() => Title = LoadingTitle.Text = Text("软件索引", "SoftwareIndex");

    private async Task InitializeWebViewAsync()
    {
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: _repository.WebViewDataDirectory);

            await WebView.EnsureCoreWebView2Async(environment);
            WebView.DefaultBackgroundColor = System.Drawing.Color.FromArgb(0x0B, 0x0D, 0x12);

            var settings = WebView.CoreWebView2.Settings;
            settings.IsStatusBarEnabled = false;
            settings.AreDefaultContextMenusEnabled = false;
            settings.IsZoomControlEnabled = false;
            settings.AreDevToolsEnabled = Environment.GetEnvironmentVariable("SOFTINDEX_DEV") == "1";
            settings.IsSwipeNavigationEnabled = false;
            settings.AreHostObjectsAllowed = false;
            settings.IsGeneralAutofillEnabled = false;
            settings.IsPasswordAutosaveEnabled = false;

            var webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            if (!Directory.Exists(webRoot))
            {
                throw new DirectoryNotFoundException(Text("找不到界面资源目录：", "UI files were not found at ") + webRoot);
            }

            WebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "softindex.local", webRoot, CoreWebView2HostResourceAccessKind.DenyCors);
            WebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "icons.softindex.local", _repository.IconsDirectory, CoreWebView2HostResourceAccessKind.DenyCors);

            WebView.CoreWebView2.NavigationStarting += (_, e) => e.Cancel = !IsTrustedUiPage(e.Uri);
            WebView.CoreWebView2.FrameNavigationStarting += (_, e) => e.Cancel = true;
            WebView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
            WebView.CoreWebView2.NavigationCompleted += OnNavigationCompleted;
            WebView.CoreWebView2.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                if (e.IsUserInitiated && IsTrustedUiPage(WebView.CoreWebView2.Source) &&
                    Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                }
            };
            WebView.CoreWebView2.ProcessFailed += OnProcessFailed;

            WebView.CoreWebView2.Navigate(UiPage);
        }
        catch (Exception ex)
        {
            LoadingLayer.Visibility = Visibility.Collapsed;
            MessageBox.Show(
                Text("无法启动界面组件。\n\n请确认电脑已安装 Microsoft Edge WebView2 Runtime。\n\n",
                    "The interface could not start.\n\nMake sure Microsoft Edge WebView2 Runtime is installed.\n\n") + ex.Message,
                Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    internal static bool IsTrustedUiPage(string? source) =>
        string.Equals(source, UiPage, StringComparison.Ordinal);

    private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled)
        {
            return;
        }

        if (!e.IsSuccess || !IsTrustedUiPage(WebView.CoreWebView2.Source))
        {
            LoadingLayer.Visibility = Visibility.Collapsed;
            MessageBox.Show(Text("界面加载失败，请重新启动软件索引。", "The interface did not load. Restart SoftwareIndex."), Title,
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _navigationReady = true;
        LoadingLayer.Visibility = Visibility.Collapsed;
        SendState();
        _ = StartScanAsync();
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!_navigationReady || _closing || !IsTrustedUiPage(e.Source) ||
            !IsTrustedUiPage(WebView.CoreWebView2.Source))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            var action = GetString(root, "action");

            switch (action)
            {
                case "ready":
                case "getState":
                    SendState();
                    break;

                case "launch":
                    HandleLaunch(GetString(root, "id"));
                    break;

                case "openFolder":
                    HandleOpenFolder(GetString(root, "id"));
                    break;

                case "favorite":
                    HandleFavorite(GetString(root, "id"), GetBool(root, "favorite"));
                    break;

                case "setCategory":
                    HandleSetCategory(GetString(root, "id"), GetString(root, "category"));
                    break;

                case "setLanguage":
                    var saved = _repository.SetLanguage(GetString(root, "language"));
                    UpdateWindowLanguage();
                    SendState();
                    if (!saved)
                    {
                        Post(new { type = "toast", error = true,
                            message = Text("无法保存语言设置。", "Could not save the language preference.") });
                    }
                    break;

                case "rescan":
                    if (_scanInProgress)
                    {
                        Post(new { type = "toast", message = Text("正在扫描，请稍等片刻。", "A scan is already running.") });
                    }
                    else
                    {
                        _ = StartScanAsync();
                    }
                    break;

                case "window":
                    HandleWindowCommand(GetString(root, "cmd"));
                    break;

                case "openDataFolder":
                    OpenDataFolder();
                    break;

                case "copyText":
                    try
                    {
                        Clipboard.SetText(GetString(root, "text"));
                        Post(new { type = "toast", message = Text("已复制到剪贴板", "Copied to the clipboard.") });
                    }
                    catch
                    {
                        Post(new { type = "toast", message = Text("复制失败", "Could not copy to the clipboard.") });
                    }
                    break;
            }
        }
        catch
        {
            // Ignore malformed messages from the local UI.
        }
    }

    private void HandleLaunch(string id)
    {
        var result = _repository.Launch(id);
        Post(new
        {
            type = "launchResult",
            ok = result.Ok,
            message = result.Message.For(_repository.Language),
            warning = result.Warning?.For(_repository.Language),
            id,
            recent = _repository.Settings.Recent,
        });
    }

    private void HandleOpenFolder(string id)
    {
        var result = _repository.OpenFolder(id);
        Post(new { type = "folderResult", ok = result.Ok, message = result.Message.For(_repository.Language), id });
    }

    private void HandleFavorite(string id, bool favorite)
    {
        if (_repository.ToggleFavorite(id, favorite))
        {
            Post(new { type = "favoriteChanged", id, favorite });
        }
        else
        {
            Post(new { type = "toast", error = true, message = Text("未能保存收藏。请检查设置文件后重试。", "Could not save favorites. Check the settings file and retry.") });
        }
    }

    private void HandleSetCategory(string id, string category)
    {
        var app = _repository.SetCategory(id, category);
        if (app is not null)
        {
            Post(new
            {
                type = "appUpdated",
                app,
                categoryOverride = _repository.Settings.CategoryOverrides.GetValueOrDefault(id),
            });
        }
        else
        {
            SendState();
            Post(new { type = "toast", error = true, message = Text("未能保存分类。请检查设置文件后重试。", "Could not save the category. Check the settings file and retry.") });
        }
    }

    private async Task StartScanAsync()
    {
        if (_scanInProgress || _closing)
        {
            return;
        }

        _scanInProgress = true;
        Post(new { type = "scanStarted" });
        var progress = new Progress<ScanProgress>(p =>
        {
            if (_scanInProgress && !_closing)
            {
                Post(new { type = "progress", phase = p.Phase, message = p.Message, percent = p.Percent });
            }
        });

        try
        {
            await _repository.RefreshAsync(progress, _cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Closing.
        }
        finally
        {
            _scanInProgress = false;
        }

        if (_closing)
        {
            return;
        }

        SendState();
    }

    private void SendState()
    {
        if (_closing)
        {
            return;
        }
        Post(_repository.BuildState());
    }

    private void Post(object payload)
    {
        try
        {
            if (_closing || !IsTrustedUiPage(WebView.CoreWebView2?.Source))
            {
                return;
            }
            var json = JsonSerializer.Serialize(payload, _jsonOptions);
            WebView.CoreWebView2!.PostWebMessageAsJson(json);
        }
        catch
        {
            // The window may be closing.
        }
    }

    private void HandleWindowCommand(string command)
    {
        switch (command)
        {
            case "minimize":
                WindowState = WindowState.Minimized;
                break;
            case "maximize":
                ToggleMaximize();
                break;
            case "close":
                Close();
                break;
            case "drag":
                if (_customMaximized)
                {
                    RestoreWindow();
                }
                ReleaseCapture();
                SendMessage(new System.Windows.Interop.WindowInteropHelper(this).Handle,
                    WmNcLButtonDown, (IntPtr)HtCaption, IntPtr.Zero);
                break;
        }
    }

    private void ToggleMaximize()
    {
        if (_customMaximized)
        {
            RestoreWindow();
            return;
        }

        _normalBounds = new Rect(Left, Top, Width, Height);
        WindowState = WindowState.Normal;
        var area = SystemParameters.WorkArea;
        Left = area.Left;
        Top = area.Top;
        Width = area.Width;
        Height = area.Height;
        _customMaximized = true;
        Post(new { type = "windowState", maximized = true });
    }

    private void RestoreWindow()
    {
        if (!_customMaximized)
        {
            return;
        }

        _customMaximized = false;
        Left = _normalBounds.Left;
        Top = _normalBounds.Top;
        Width = _normalBounds.Width;
        Height = _normalBounds.Height;
        Post(new { type = "windowState", maximized = false });
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
            ToggleMaximize();
        }
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            var preference = 2;
            _ = DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref preference, sizeof(int));
        }
        catch
        {
            // Rounded corners are a nice-to-have on Windows 11.
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _closing = true;
        _cancellation.Cancel();
        try
        {
            WebView.Dispose();
        }
        catch
        {
            // Ignore disposal races while closing.
        }
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited && !_closing)
        {
            Post(new { type = "toast", message = Text("界面进程已退出，请重新打开软件索引。", "The interface process closed. Reopen SoftwareIndex.") });
        }
    }

    private void OpenDataFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{_repository.DataPath}\"",
                UseShellExecute = true,
            });
        }
        catch
        {
            // Not critical.
        }
    }

    private static string GetString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
    }

    private static bool GetBool(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return false;
        }
        return value.ValueKind == JsonValueKind.True ||
               (value.ValueKind == JsonValueKind.String &&
                bool.TryParse(value.GetString(), out var result) && result);
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
