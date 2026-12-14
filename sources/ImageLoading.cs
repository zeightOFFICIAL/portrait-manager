/*
    Zeight Portrait Manager
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.
    GPL-2.0 license terms are listed in LICENSE file.
*/

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Media = System.Windows.Media;
using MediaImaging = System.Windows.Media.Imaging;

namespace PortraitManager.sources
{
    // Loads every picture the app opens: slot sources, gallery sets and portrait packs.
    // - GDI+ reads PNG, JPEG, BMP and GIF. Anything else goes through Windows Imaging Component,
    //   which reads whatever codecs Windows has: WebP and TIFF out of the box on Windows 10/11,
    //   HEIC and AVIF once their Microsoft Store extensions are installed.
    // - WebPDecoder reads WebP where no codec does: some Windows editions, and Wine.
    // - The EXIF orientation is applied, so phone photos stand upright.
    // - Downloads run off the UI thread, can be cancelled, and stop at MaxDownloadBytes.
    internal static class ImageLoading
    {
        public const int MaxDownloadBytes = 50 * 1024 * 1024;
        private const int ExifOrientation = 0x0112;

        public static readonly string[] Extensions =
            { ".png", ".jpg", ".jpeg", ".jfif", ".bmp", ".gif", ".webp", ".tif", ".tiff", ".heic", ".heif", ".avif" };

        public static string OpenFileFilter => Properties.TextVariables.PICKER_FILTER_IMAGES + "|" + string.Join(";", Extensions.Select(e => "*" + e));

        // Plain string checks: a name inside an archive may hold characters Path refuses.
        public static bool IsImageFile(string name) =>
            name != null && Extensions.Any(e => name.EndsWith(e, StringComparison.OrdinalIgnoreCase));

        // Whether the bytes are PNG, whatever the file is called. Pictures saved from the web are
        // often WebP or JPEG under a .png name, which the games cannot read.
        public static bool IsPng(byte[] data) =>
            data != null && data.Length > 8 && data[0] == 0x89 && data[1] == 'P' && data[2] == 'N' && data[3] == 'G';

        public static Bitmap FromFile(string path) => FromBytes(File.ReadAllBytes(path));

        // Throws UnsupportedImageException when neither GDI+ nor any installed codec can read it.
        public static Bitmap FromBytes(byte[] data)
        {
            if (data == null || data.Length == 0) throw new UnsupportedImageException(null);
            try
            {
                using (var ms = new MemoryStream(data))
                using (Image image = Image.FromStream(ms, true, true))
                {
                    var copy = new Bitmap(image);
                    ApplyOrientation(copy, ReadOrientation(image));
                    return copy;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException || ex is ExternalException)
            {
                // GDI+ reports an unknown format as one of these; try the Windows codecs.
            }
            try
            {
                return FromWic(data);
            }
            catch (Exception ex)
            {
                if (!WebPDecoder.IsWebP(data)) throw new UnsupportedImageException(ex);
            }
            try
            {
                Bitmap bitmap = WebPDecoder.Decode(data, out int orientation);
                ApplyOrientation(bitmap, orientation);
                return bitmap;
            }
            catch (Exception ex)
            {
                throw new UnsupportedImageException(ex);
            }
        }

        // The message for a failed load, in the user's language. failedFormat takes the
        // exception's own message for anything without a dedicated text.
        public static string Describe(Exception ex, string failedFormat)
        {
            if (ex is UnsupportedImageException)
                return LinuxSupport.IsWine ? Properties.TextVariables.MESG_IMAGE_FORMAT_UNSUPPORTED_LINUX : Properties.TextVariables.MESG_IMAGE_FORMAT_UNSUPPORTED;
            if (ex is DownloadException download)
            {
                switch (download.Failure)
                {
                    case DownloadFailure.NotImage: return Properties.TextVariables.WEBDIALOG_ERR_NOT_IMAGE;
                    case DownloadFailure.TooLarge: return string.Format(Properties.TextVariables.MESG_IMAGE_TOO_LARGE, MaxDownloadBytes / (1024 * 1024));
                    default: return Properties.TextVariables.WEBDIALOG_ERR_NO_DATA;
                }
            }
            return string.Format(failedFormat, ex.Message);
        }

        private static int ReadOrientation(Image image)
        {
            try
            {
                if (Array.IndexOf(image.PropertyIdList, ExifOrientation) < 0) return 1;
                byte[] value = image.GetPropertyItem(ExifOrientation).Value;
                return value != null && value.Length >= 2 ? BitConverter.ToUInt16(value, 0) : 1;
            }
            catch (Exception ex) { AppLog.Swallowed(ex); return 1; }
        }

        // EXIF orientations 2-8: how the stored pixels must be turned to stand upright.
        private static void ApplyOrientation(Bitmap bitmap, int orientation)
        {
            RotateFlipType turn;
            switch (orientation)
            {
                case 2: turn = RotateFlipType.RotateNoneFlipX; break;
                case 3: turn = RotateFlipType.Rotate180FlipNone; break;
                case 4: turn = RotateFlipType.Rotate180FlipX; break;
                case 5: turn = RotateFlipType.Rotate90FlipX; break;
                case 6: turn = RotateFlipType.Rotate90FlipNone; break;
                case 7: turn = RotateFlipType.Rotate270FlipX; break;
                case 8: turn = RotateFlipType.Rotate270FlipNone; break;
                default: return;
            }
            bitmap.RotateFlip(turn);
        }

        private static Bitmap FromWic(byte[] data)
        {
            using (var ms = new MemoryStream(data))
            {
                var decoder = MediaImaging.BitmapDecoder.Create(ms,
                    MediaImaging.BitmapCreateOptions.IgnoreColorProfile, MediaImaging.BitmapCacheOption.OnLoad);
                MediaImaging.BitmapSource frame = decoder.Frames[0];
                int orientation = 1;
                try
                {
                    if (frame.Metadata is MediaImaging.BitmapMetadata metadata &&
                        metadata.GetQuery("System.Photo.Orientation") is ushort value)
                        orientation = value;
                }
                catch (Exception ex) when (ex is NotSupportedException || ex is InvalidOperationException || ex is ArgumentException)
                {
                    // No metadata reader for this format; keep the pixels as stored.
                }

                var bgra = new MediaImaging.FormatConvertedBitmap(frame, Media.PixelFormats.Bgra32, null, 0);
                int width = bgra.PixelWidth, height = bgra.PixelHeight;
                var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                BitmapData target = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try
                {
                    bgra.CopyPixels(System.Windows.Int32Rect.Empty, target.Scan0, target.Stride * height, target.Stride);
                }
                finally { bitmap.UnlockBits(target); }
                ApplyOrientation(bitmap, orientation);
                return bitmap;
            }
        }

        // Follows up to 10 redirects. Throws DownloadException for a page that is not an
        // image, an empty answer or a file over MaxDownloadBytes; WebException for network errors.
        public static Task<byte[]> DownloadAsync(string url, CancellationToken cancel) =>
            Task.Run(() => Download(url, cancel), cancel);

        private static byte[] Download(string url, CancellationToken cancel)
        {
            string current = url;
            for (int redirects = 0; redirects < 10; redirects++)
            {
                cancel.ThrowIfCancellationRequested();
                var request = (HttpWebRequest)WebRequest.Create(current);
                request.Timeout = 15000;
                request.ReadWriteTimeout = 15000;
                request.AllowAutoRedirect = false;
                request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";
                // Wine has no AVIF codec, so do not ask a site for it there.
                request.Accept = (LinuxSupport.IsWine ? "" : "image/avif,") + "image/webp,image/png,image/*;q=0.8,*/*;q=0.5";
                using (cancel.Register(request.Abort))
                {
                    HttpWebResponse response;
                    try { response = (HttpWebResponse)request.GetResponse(); }
                    catch (WebException) when (cancel.IsCancellationRequested) { throw new OperationCanceledException(cancel); }
                    using (response)
                    {
                        int code = (int)response.StatusCode;
                        if (code >= 300 && code < 400 && code != 304)
                        {
                            string location = response.Headers["Location"];
                            if (string.IsNullOrWhiteSpace(location)) throw new DownloadException(DownloadFailure.NoData);
                            current = new Uri(new Uri(current), location).AbsoluteUri;
                            continue;
                        }

                        string type = response.ContentType ?? "";
                        if (type.Length > 0 &&
                            !type.StartsWith("image/", StringComparison.OrdinalIgnoreCase) &&
                            !type.StartsWith("application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
                            type.IndexOf("binary", StringComparison.OrdinalIgnoreCase) < 0)
                            throw new DownloadException(DownloadFailure.NotImage);
                        if (response.ContentLength > MaxDownloadBytes) throw new DownloadException(DownloadFailure.TooLarge);

                        using (var stream = response.GetResponseStream())
                        using (var ms = new MemoryStream())
                        {
                            var buffer = new byte[81920];
                            int read;
                            try
                            {
                                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                                {
                                    if (ms.Length + read > MaxDownloadBytes) throw new DownloadException(DownloadFailure.TooLarge);
                                    ms.Write(buffer, 0, read);
                                }
                            }
                            catch (IOException) when (cancel.IsCancellationRequested) { throw new OperationCanceledException(cancel); }
                            if (ms.Length == 0) throw new DownloadException(DownloadFailure.NoData);
                            return ms.ToArray();
                        }
                    }
                }
            }
            throw new DownloadException(DownloadFailure.NoData);   // redirect loop
        }
    }

    internal enum DownloadFailure { NotImage, NoData, TooLarge }

    internal sealed class DownloadException : Exception
    {
        public DownloadFailure Failure { get; }
        public DownloadException(DownloadFailure failure) : base(failure.ToString()) { Failure = failure; }
    }

    internal sealed class UnsupportedImageException : Exception
    {
        public UnsupportedImageException(Exception inner) : base("Unsupported image format", inner) { }
    }
}
