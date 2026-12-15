using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImageMagick;

namespace ImagePimper.Core.Formats
{
    /// <summary>Central list of supported formats. Read/write capabilities are detected at runtime.</summary>
    public static class FormatRegistry
    {
        private static readonly List<ImageFileFormat> _all = Build();

        private static List<ImageFileFormat> Build()
        {
            var list = new List<ImageFileFormat>
            {
                new ImageFileFormat("BMP", "BMP – Windows Bitmap", MagickFormat.Bmp, true, false, "bmp", "dib") { MinBitDepth = 1, MaxBitDepth = 8 },
                new ImageFileFormat("JPG", "JPEG", MagickFormat.Jpeg, false, true, "jpg", "jpeg", "jpe", "jfif"),
                new ImageFileFormat("TIF", "TIFF", MagickFormat.Tiff, true, false, "tif", "tiff") { MinBitDepth = 1, MaxBitDepth = 16 },
                new ImageFileFormat("SVG", "SVG – Scalable Vector Graphics", MagickFormat.Svg, true, false, "svg"),
                new ImageFileFormat("PNG", "PNG", MagickFormat.Png, true, false, "png") { MinBitDepth = 1, MaxBitDepth = 16 },
                new ImageFileFormat("HEIC", "HEIC / HEIF", MagickFormat.Heic, true, true, "heic", "heif"),
                new ImageFileFormat("GIF", "GIF", MagickFormat.Gif, true, false, "gif") { MinBitDepth = 1 },
                new ImageFileFormat("WEBP", "WebP", MagickFormat.WebP, true, true, "webp"),
                new ImageFileFormat("AVIF", "AVIF", MagickFormat.Avif, true, true, "avif"),
                new ImageFileFormat("JXL", "JPEG XL", MagickFormat.Jxl, true, true, "jxl") { MaxBitDepth = 16 },
                new ImageFileFormat("JP2", "JPEG 2000", MagickFormat.Jp2, true, true, "jp2", "j2k") { MaxBitDepth = 16 },
                new ImageFileFormat("ICO", "ICO – Windows Icon", MagickFormat.Ico, true, false, "ico") { MaxDimension = 256 },
                new ImageFileFormat("TGA", "TGA – Targa", MagickFormat.Tga, true, false, "tga"),
                new ImageFileFormat("PSD", "PSD – Photoshop", MagickFormat.Psd, true, false, "psd") { MaxBitDepth = 16 },
                new ImageFileFormat("PCX", "PCX", MagickFormat.Pcx, false, false, "pcx") { MinBitDepth = 1 },
                new ImageFileFormat("QOI", "QOI", MagickFormat.Qoi, true, false, "qoi"),
            };

            var supported = MagickNET.SupportedFormats.ToDictionary(f => f.Format, f => f);
            foreach (var f in list)
            {
                if (supported.TryGetValue(f.MagickFormat, out var info))
                {
                    f.CanRead = info.SupportsReading;
                    f.CanWrite = info.SupportsWriting;
                }
                // SVG output is produced by our own writer (raster image embedded in SVG).
                if (f.Id == "SVG") f.CanWrite = true;
            }
            return list.Where(f => f.CanRead || f.CanWrite).ToList();
        }

        public static IReadOnlyList<ImageFileFormat> All => _all;
        public static IEnumerable<ImageFileFormat> Readable => _all.Where(f => f.CanRead);
        public static IEnumerable<ImageFileFormat> Writable => _all.Where(f => f.CanWrite);

        public static ImageFileFormat Get(string id) =>
            _all.FirstOrDefault(f => string.Equals(f.Id, id, StringComparison.OrdinalIgnoreCase));

        public static ImageFileFormat FromPath(string path) =>
            FromExtension(Path.GetExtension(path));

        public static ImageFileFormat FromExtension(string ext) =>
            _all.FirstOrDefault(f => f.HasExtension(ext));

        public static bool IsSupportedInput(string path)
        {
            var f = FromPath(path);
            return f != null && f.CanRead;
        }

        /// <summary>Filter string for OpenFileDialog.</summary>
        public static string OpenFileFilter(string allImagesText, string allFilesText)
        {
            var readable = Readable.ToList();
            var all = string.Join(";", readable.SelectMany(f => f.Extensions).Select(e => "*" + e));
            var parts = new List<string> { $"{allImagesText}|{all}" };
            parts.AddRange(readable.Select(f =>
            {
                var exts = string.Join(";", f.Extensions.Select(e => "*" + e));
                return $"{f.DisplayName} ({exts})|{exts}";
            }));
            parts.Add($"{allFilesText} (*.*)|*.*");
            return string.Join("|", parts);
        }
    }
}
