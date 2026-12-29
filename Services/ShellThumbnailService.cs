using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace WellPaper.Services
{
    public static class ShellThumbnailService
    {
        private static readonly Guid ShellItemImageFactoryGuid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");

        public static Task<string?> SaveThumbnailAsync(string wallpaperId, BitmapSource image, string thumbnailsDirectory)
        {
            return Task.Run(() =>
            {
                if (string.IsNullOrWhiteSpace(wallpaperId))
                {
                    return (string?)null;
                }

                try
                {
                    Directory.CreateDirectory(thumbnailsDirectory);
                    string targetPath = Path.Combine(thumbnailsDirectory, $"{wallpaperId}.png");
                    string tempPath = targetPath + ".tmp";
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(image));
                    using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        encoder.Save(stream);
                    }

                    File.Move(tempPath, targetPath, overwrite: true);
                    return targetPath;
                }
                catch
                {
                    return (string?)null;
                }
            });
        }

        public static Task<(BitmapSource? Image, string? SavedPath)> GetOrCreateThumbnailAsync(
            string wallpaperId,
            string filePath,
            string thumbnailsDirectory,
            string? existingThumbnailPath = null,
            int width = 480,
            int height = 270)
        {
            return Task.Run(() =>
            {
                if (!string.IsNullOrWhiteSpace(existingThumbnailPath) && File.Exists(existingThumbnailPath))
                {
                    BitmapSource? cached = LoadImageFromFile(existingThumbnailPath);
                    if (cached != null)
                    {
                        return (cached, existingThumbnailPath);
                    }
                }

                if (string.IsNullOrWhiteSpace(wallpaperId))
                {
                    return ((BitmapSource?)null, (string?)null);
                }

                string targetPath = Path.Combine(thumbnailsDirectory, $"{wallpaperId}.png");
                if (File.Exists(targetPath))
                {
                    BitmapSource? cached = LoadImageFromFile(targetPath);
                    if (cached != null)
                    {
                        return (cached, targetPath);
                    }
                }

                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                BitmapSource? extracted = (ext is ".jpg" or ".jpeg" or ".png" or ".webp")
                    ? LoadResizedImageFromFile(filePath, width) ?? ExtractThumbnail(filePath, width, height)
                    : ExtractThumbnail(filePath, width, height);

                if (extracted == null)
                {
                    return ((BitmapSource?)null, (string?)null);
                }

                try
                {
                    Directory.CreateDirectory(thumbnailsDirectory);
                    string tempPath = targetPath + ".tmp";
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(extracted));
                    using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        encoder.Save(stream);
                    }

                    File.Move(tempPath, targetPath, overwrite: true);
                    return (extracted, targetPath);
                }
                catch
                {
                    return (extracted, (string?)null);
                }
            });
        }

        public static void DeleteThumbnail(string? thumbnailPath)
        {
            if (string.IsNullOrWhiteSpace(thumbnailPath))
            {
                return;
            }

            try
            {
                if (File.Exists(thumbnailPath))
                {
                    File.Delete(thumbnailPath);
                }
            }
            catch
            {
                // Ignore delete errors if the thumbnail is already removed or locked.
            }
        }

        private static BitmapSource? LoadResizedImageFromFile(string path, int decodeWidth)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bitmap.DecodePixelWidth = decodeWidth;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private static BitmapSource? LoadImageFromFile(string path, int decodeWidth = 360)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bitmap.DecodePixelWidth = decodeWidth;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private static BitmapSource? ExtractThumbnail(string filePath, int width, int height)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return null;
            }

            NativeMethods.IShellItemImageFactory? factory = null;
            IntPtr hBitmap = IntPtr.Zero;

            try
            {
                Guid iid = ShellItemImageFactoryGuid;
                int hr = NativeMethods.SHCreateItemFromParsingName(filePath, IntPtr.Zero, ref iid, out factory);
                if (hr != 0 || factory == null)
                {
                    return null;
                }

                var size = new NativeMethods.SIZE(width, height);
                hr = factory.GetImage(
                    size,
                    NativeMethods.SIIGBF.SIIGBF_BIGGERSIZEOK | NativeMethods.SIIGBF.SIIGBF_THUMBNAILONLY,
                    out hBitmap);

                if (hr != 0 || hBitmap == IntPtr.Zero)
                {
                    hr = factory.GetImage(
                        size,
                        NativeMethods.SIIGBF.SIIGBF_RESIZETOFIT | NativeMethods.SIIGBF.SIIGBF_BIGGERSIZEOK,
                        out hBitmap);
                }

                if (hr != 0 || hBitmap == IntPtr.Zero)
                {
                    return null;
                }

                BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hBitmap != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(hBitmap);
                }

                if (factory != null && Marshal.IsComObject(factory))
                {
                    Marshal.ReleaseComObject(factory);
                }
            }
        }
    }
}
