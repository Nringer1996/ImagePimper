using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using ImageMagick;
using ImagePimper.Core.Formats;

namespace ImagePimper.Core.Info
{
    /// <summary>Loads images with format specific read settings (e.g. SVG rasterisation density).</summary>
    public static class ImageLoader
    {
        /// <summary>Formats GDI+ decodes natively; these take the fast display path.</summary>
        private static readonly string[] GdiExtensions = { ".jpg", ".jpeg", ".jpe", ".jfif", ".png", ".bmp", ".dib", ".gif", ".tif", ".tiff" };

        private const int ExifOrientationTag = 0x0112;

        public static MagickReadSettings ReadSettings(string path, double svgDensity)
        {
            var fmt = FormatRegistry.FromPath(path);
            var settings = new MagickReadSettings();
            if (fmt?.Id == "SVG")
            {
                settings.Density = new Density(svgDensity <= 0 ? 96 : svgDensity);
                settings.BackgroundColor = MagickColors.Transparent;
            }
            return settings;
        }

        /// <summary>Loads the first frame/page of an image.</summary>
        public static MagickImage Load(string path, double svgDensity = 96)
        {
            var image = new MagickImage();
            image.Read(path, ReadSettings(path, svgDensity));
            return image;
        }

        /// <summary>
        /// Loads an image into a System.Drawing bitmap for display purposes (32bpp ARGB, EXIF orientation applied).
        /// Common formats are decoded by GDI+ directly; everything else (or anything GDI+ rejects) goes through Magick.NET.
        /// </summary>
        public static Bitmap LoadBitmap(string path, double svgDensity = 96, int maxEdge = 0)
        {
            var ext = Path.GetExtension(path)?.ToLowerInvariant();
            if (GdiExtensions.Contains(ext))
            {
                var bmp = TryLoadWithGdi(path, maxEdge);
                if (bmp != null) return bmp;
            }
            return LoadWithMagick(path, svgDensity, maxEdge);
        }

        /// <summary>Fast path: GDI+ decode. Returns null if GDI+ cannot read the file.</summary>
        internal static Bitmap TryLoadWithGdi(string path, int maxEdge)
        {
            try
            {
                var bytes = File.ReadAllBytes(path);
                if (PngHasExifChunk(bytes)) return null; // GDI+ ignores PNG eXIf (orientation) -> Magick.NET
                using (var ms = new MemoryStream(bytes))
                using (var src = Image.FromStream(ms, useEmbeddedColorManagement: true, validateImageData: true))
                {
                    var flip = OrientationToRotateFlip(src);
                    if (flip != RotateFlipType.RotateNoneFlipNone) src.RotateFlip(flip);

                    int w = src.Width, h = src.Height;
                    if (maxEdge > 0 && Math.Max(w, h) > maxEdge)
                    {
                        double s = (double)maxEdge / Math.Max(w, h);
                        w = Math.Max(1, (int)Math.Round(w * s));
                        h = Math.Max(1, (int)Math.Round(h * s));
                    }

                    // Always copy into a stream-independent 32bpp ARGB bitmap.
                    var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(dst))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        if (w == src.Width && h == src.Height)
                        {
                            // 1:1 copy. No ImageAttributes here: they force GDI+ onto a ~4x slower path.
                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                            g.DrawImage(src, 0, 0, w, h);
                        }
                        else
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            using (var attr = new ImageAttributes())
                            {
                                attr.SetWrapMode(WrapMode.TileFlipXY); // avoids dark seams at the edges when scaling
                                g.DrawImage(src, new Rectangle(0, 0, w, h), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attr);
                            }
                        }
                    }
                    return dst;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException || ex is ExternalException)
            {
                return null; // e.g. CMYK/odd TIFF variants, damaged files -> Magick.NET fallback
            }
        }

        /// <summary>True for a PNG that carries an eXIf chunk before its image data.</summary>
        internal static bool PngHasExifChunk(byte[] b)
        {
            if (b.Length < 8 || b[0] != 0x89 || b[1] != (byte)'P' || b[2] != (byte)'N' || b[3] != (byte)'G') return false;
            int pos = 8;
            while (pos + 8 <= b.Length)
            {
                int len = (b[pos] << 24) | (b[pos + 1] << 16) | (b[pos + 2] << 8) | b[pos + 3];
                string type = System.Text.Encoding.ASCII.GetString(b, pos + 4, 4);
                if (type == "eXIf") return true;
                if (type == "IDAT" || type == "IEND" || len < 0) return false;
                pos += 12 + len;
            }
            return false;
        }

        private static RotateFlipType OrientationToRotateFlip(Image img)
        {
            if (!img.PropertyIdList.Contains(ExifOrientationTag)) return RotateFlipType.RotateNoneFlipNone;
            var item = img.GetPropertyItem(ExifOrientationTag);
            if (item?.Value == null || item.Value.Length < 2) return RotateFlipType.RotateNoneFlipNone;
            int o = BitConverter.ToUInt16(item.Value, 0);
            switch (o)
            {
                case 2: return RotateFlipType.RotateNoneFlipX;
                case 3: return RotateFlipType.Rotate180FlipNone;
                case 4: return RotateFlipType.RotateNoneFlipY;
                case 5: return RotateFlipType.Rotate90FlipX;
                case 6: return RotateFlipType.Rotate90FlipNone;
                case 7: return RotateFlipType.Rotate270FlipX;
                case 8: return RotateFlipType.Rotate270FlipNone;
                default: return RotateFlipType.RotateNoneFlipNone;
            }
        }

        /// <summary>Magick.NET path: decode, then copy raw BGRA pixels straight into the bitmap (no PNG round trip).</summary>
        internal static Bitmap LoadWithMagick(string path, double svgDensity, int maxEdge)
        {
            using (var image = Load(path, svgDensity))
            {
                image.AutoOrient();
                if (maxEdge > 0 && Math.Max(image.Width, image.Height) > maxEdge)
                    image.Thumbnail(new MagickGeometry((uint)maxEdge, (uint)maxEdge)); // faster than Resize for big reductions

                image.ColorSpace = ColorSpace.sRGB;
                image.Depth = 8;
                int w = (int)image.Width, h = (int)image.Height;
                byte[] pixels;
                using (var raw = image.GetPixels())
                    pixels = raw.ToByteArray(0, 0, (uint)w, (uint)h, PixelMapping.BGRA);
                if (pixels == null) throw new InvalidOperationException("No pixel data: " + path);

                var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try
                {
                    int rowBytes = w * 4;
                    for (int y = 0; y < h; y++)
                        Marshal.Copy(pixels, y * rowBytes, IntPtr.Add(data.Scan0, y * data.Stride), rowBytes);
                }
                finally { bmp.UnlockBits(data); }
                return bmp;
            }
        }
    }
}
