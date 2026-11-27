using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SoftIndex.Models;

namespace SoftIndex.Services;

public static class IconService
{
    private const int IconSize = 256;

    private static readonly string[] Palette =
    {
        "#6D5EF8", "#3B82F6", "#0EA5E9", "#14B8A6", "#22C55E", "#EAB308",
        "#F97316", "#EF4444", "#EC4899", "#A855F7", "#8B5CF6", "#64748B",
    };

    public static void EnsureIcons(List<AppEntry> apps, string iconsDirectory,
        IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(iconsDirectory);
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                _ = CoInitializeEx(IntPtr.Zero, 0x2);
                var total = Math.Max(apps.Count, 1);
                for (var i = 0; i < apps.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var app = apps[i];
                    var source = Environment.ExpandEnvironmentVariables(app.IconSource ?? "");
                    var sourceStamp = 0L;
                    try
                    {
                        if (PathUtil.FileExists(source))
                        {
                            sourceStamp = File.GetLastWriteTimeUtc(source).Ticks;
                        }
                    }
                    catch
                    {
                        // Timestamp is only a cache hint.
                    }

                    var cacheKey = PathUtil.ShortHash($"{source}|{sourceStamp}|{IconSize}", 10);
                    var fileName = $"{app.Id}_{cacheKey}.png";
                    var output = Path.Combine(iconsDirectory, fileName);

                    if (!File.Exists(output) || new FileInfo(output).Length < 256)
                    {
                        var success = false;
                        if (!string.IsNullOrWhiteSpace(source))
                        {
                            success = TrySaveShellIcon(source, output);
                            if (!success && PathUtil.FileExists(source))
                            {
                                success = TrySaveDecodedImage(source, output);
                            }
                        }

                        if (!success)
                        {
                            CreateLetterIcon(app.Name, app.Id, output);
                        }
                    }

                    app.IconFile = fileName;
                    if (i % 4 == 0 || i == apps.Count - 1)
                    {
                        var percent = 58 + (int)(36.0 * (i + 1) / total);
                        progress?.Report(new ScanProgress("icons", new($"正在提取应用图标… {i + 1}/{apps.Count}", $"Extracting app icons… {i + 1}/{apps.Count}"), percent));
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation while closing.
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                CoUninitialize();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            progress?.Report(new ScanProgress("icons", new("部分图标未能读取，已使用占位图标。", "Some icons could not be read and were replaced with placeholders."), 94));
        }
    }

    private static bool TrySaveShellIcon(string source, string output)
    {
        try
        {
            var factory = CreateShellItem(source);
            if (factory is null)
            {
                return false;
            }

            var hr = factory.GetImage(new SIZE(IconSize, IconSize),
                SIIGBF.IconOnly | SIIGBF.BiggerSizeOk | SIIGBF.ScaleUp, out var hBitmap);
            if (hr != 0 || hBitmap == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                var bitmap = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap, IntPtr.Zero, Int32Rect.Empty,
                    BitmapSizeOptions.FromWidthAndHeight(IconSize, IconSize));
                bitmap.Freeze();
                SavePng(bitmap, output);
                return new FileInfo(output).Length > 256;
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }
        catch
        {
            return false;
        }
    }

    private static IShellItemImageFactory? CreateShellItem(string source)
    {
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            SHCreateItemFromParsingName(source, IntPtr.Zero, iid, out var factory);
            return factory;
        }
        catch
        {
            return null;
        }
    }

    private static bool TrySaveDecodedImage(string source, string output)
    {
        try
        {
            using var stream = File.OpenRead(source);
            BitmapDecoder? decoder = Path.GetExtension(source).ToLowerInvariant() switch
            {
                ".ico" => new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad),
                ".png" => new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad),
                ".jpg" or ".jpeg" => new JpegBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad),
                ".bmp" => new BmpBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad),
                _ => null,
            };

            if (decoder is null || decoder.Frames.Count == 0)
            {
                return false;
            }

            var frame = decoder.Frames.OrderByDescending(f => f.PixelWidth * f.PixelHeight).First();
            var scaled = ScaleToSquare(frame, IconSize);
            scaled.Freeze();
            SavePng(scaled, output);
            return new FileInfo(output).Length > 256;
        }
        catch
        {
            return false;
        }
    }

    private static BitmapSource ScaleToSquare(BitmapSource source, int size)
    {
        var scale = Math.Min((double)size / source.PixelWidth, (double)size / source.PixelHeight);
        var width = Math.Max(1, (int)Math.Round(source.PixelWidth * scale));
        var height = Math.Max(1, (int)Math.Round(source.PixelHeight * scale));
        var transformed = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        if (width == size && height == size)
        {
            return transformed;
        }

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(transformed, new Rect((size - width) / 2.0, (size - height) / 2.0, width, height));
        }

        var target = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        return target;
    }

    private static void SavePng(BitmapSource bitmap, string output)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(output);
        encoder.Save(file);
    }

    private static void CreateLetterIcon(string name, string id, string output)
    {
        try
        {
            var hash = PathUtil.ShortHash(id, 8);
            var colorIndex = Convert.ToInt32(hash[..2], 16) % Palette.Length;
            var color2Index = (colorIndex + 3) % Palette.Length;
            var color1 = (Color)ColorConverter.ConvertFromString(Palette[colorIndex]);
            var color2 = (Color)ColorConverter.ConvertFromString(Palette[color2Index]);

            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                var brush = new LinearGradientBrush(color1, color2, new Point(0, 0), new Point(1, 1));
                dc.DrawRoundedRectangle(brush, null, new Rect(0, 0, IconSize, IconSize), 54, 54);

                var letter = NameCleaner.FirstLetter(name);
                var typeface = new Typeface(
                    new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
                var formatted = new FormattedText(
                    letter,
                    CultureInfo.GetCultureInfo("zh-CN"),
                    FlowDirection.LeftToRight,
                    typeface,
                    116,
                    Brushes.White,
                    1.0);
                dc.DrawText(formatted,
                    new Point((IconSize - formatted.Width) / 2.0, (IconSize - formatted.Height) / 2.0));

                var dotBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
                dc.DrawEllipse(dotBrush, null, new Point(204, 52), 14, 14);
            }

            var target = new RenderTargetBitmap(IconSize, IconSize, 96, 96, PixelFormats.Pbgra32);
            target.Render(visual);
            target.Freeze();
            SavePng(target, output);
        }
        catch
        {
            // A missing icon is handled by the UI's letter fallback.
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE
    {
        public int cx;
        public int cy;

        public SIZE(int cx, int cy)
        {
            this.cx = cx;
            this.cy = cy;
        }
    }

    [Flags]
    private enum SIIGBF
    {
        ResizeToFit = 0x00,
        BiggerSizeOk = 0x01,
        MemoryOnly = 0x02,
        IconOnly = 0x04,
        ThumbnailOnly = 0x08,
        InCacheOnly = 0x10,
        CropToSquare = 0x20,
        WideThumbnails = 0x40,
        IconBackground = 0x80,
        ScaleUp = 0x100,
    }

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(SIZE size, SIIGBF flags, out IntPtr phbm);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(
        [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
        IntPtr pbc,
        [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("ole32.dll")]
    private static extern int CoInitializeEx(IntPtr pvReserved, uint dwCoInit);

    [DllImport("ole32.dll")]
    private static extern void CoUninitialize();
}
