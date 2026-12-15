using System.Windows.Interop;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Halloagen.Core;
using System.Linq;

namespace Halloagen.Windows;

public sealed record CapturedImage(byte[] Bytes, string MediaType, int Width, int Height)
{
    public ImageAttachment ToAttachment() => new() { MediaType = MediaType, Data = Bytes, Width = Width, Height = Height };
    public long SizeBytes => Bytes.Length;
}

/// <summary>
/// On-demand screen/window capture via GDI (BitBlt / PrintWindow). Captures happen only when a tool
/// requests one; nothing is captured continuously. Images are downscaled and compressed before
/// they are ever handed to an AI provider, which keeps requests small on slow connections.
/// </summary>
public sealed class ScreenCaptureService
{
    public CapturedImage? CapturePrimaryScreen(int maxWidth, ScreenshotFormat format, int jpegQuality)
    {
        var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        if (width <= 0 || height <= 0) return null;

        var source = NativeMethods.GetDC(IntPtr.Zero);
        if (source == IntPtr.Zero) return null;
        try
        {
            return CaptureFromDc(source, width, height, maxWidth, format, jpegQuality);
        }
        finally
        {
            NativeMethods.ReleaseDC(IntPtr.Zero, source);
        }
    }

    public CapturedImage? CaptureWindow(IntPtr hwnd, int maxWidth, ScreenshotFormat format, int jpegQuality)
    {
        if (hwnd == IntPtr.Zero || NativeMethods.IsIconic(hwnd)) return null;

        if (!NativeMethods.GetWindowRect(hwnd, out var rect)) return null;
        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        if (width <= 0 || height <= 0) return null;

        var windowDc = NativeMethods.GetWindowDC(hwnd);
        if (windowDc == IntPtr.Zero) return null;
        try
        {
            return CaptureFromDc(windowDc, width, height, maxWidth, format, jpegQuality, hwnd);
        }
        finally
        {
            NativeMethods.ReleaseDC(hwnd, windowDc);
        }
    }

    private static CapturedImage? CaptureFromDc(IntPtr sourceDc, int width, int height, int maxWidth, ScreenshotFormat format, int jpegQuality, IntPtr? hwnd = null)
    {
        var memDc = NativeMethods.CreateCompatibleDC(sourceDc);
        var bitmap = NativeMethods.CreateCompatibleBitmap(sourceDc, width, height);
        var old = NativeMethods.SelectObject(memDc, bitmap);
        try
        {
            // PrintWindow(PW_RENDERFULLCONTENT) captures layered/accelerated window content; BitBlt is the fallback.
            var printed = hwnd is not null && NativeMethods.PrintWindow(hwnd.Value, memDc, NativeMethods.PW_RENDERFULLCONTENT);
            if (!printed)
                NativeMethods.BitBlt(memDc, 0, 0, width, height, sourceDc, 0, 0, NativeMethods.SRCCOPY);

            var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            return Encode(source, maxWidth, format, jpegQuality);
        }
        finally
        {
            NativeMethods.SelectObject(memDc, old);
            NativeMethods.DeleteObject(bitmap);
            NativeMethods.DeleteDC(memDc);
        }
    }

    /// <summary>Downscales to maxWidth and encodes as JPEG/PNG bytes.</summary>
    public static CapturedImage Encode(BitmapSource source, int maxWidth, ScreenshotFormat format, int jpegQuality)
    {
        source.Freeze();
        var scale = ImageMath.ScaleTo(source.PixelWidth, maxWidth);
        BitmapSource sized = scale >= 1.0
            ? source
            : new TransformedBitmap(source, new ScaleTransform(scale, scale));
        sized.Freeze();

        BitmapEncoder encoder = format switch
        {
            ScreenshotFormat.Jpeg => new JpegBitmapEncoder { QualityLevel = Math.Clamp(jpegQuality, 10, 100) },
            _ => new PngBitmapEncoder(),
        };
        using var ms = new MemoryStream();
        encoder.Frames.Add(BitmapFrame.Create(sized));
        encoder.Save(ms);
        return new CapturedImage(
            ms.ToArray(),
            format == ScreenshotFormat.Jpeg ? "image/jpeg" : "image/png",
            sized.PixelWidth,
            sized.PixelHeight);
    }
}

/// <summary>Pure scaling math, unit-testable on any OS.</summary>
public static class ImageMath
{
    /// <summary>Scale factor to fit a width into maxWidth; 1.0 keeps the original size.</summary>
    public static double ScaleTo(int sourceWidth, int maxWidth)
    {
        if (sourceWidth <= 0 || maxWidth <= 0 || sourceWidth <= maxWidth) return 1.0;
        return (double)maxWidth / sourceWidth;
    }
}
