using System;
using System.Text;
using ImageMagick;
using ImagePimper.Core.Formats;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Operations;

namespace ImagePimper.Core.Processing
{
    /// <summary>Converts an in-memory image into the bytes of the target format.</summary>
    public static class ImageEncoder
    {
        public const int MinQuality = 30;

        /// <summary>Adjusts the image to restrictions of the target format (alpha, size, depth).</summary>
        public static void PrepareForFormat(MagickImage image, ImageFileFormat fmt, ProcessingContext ctx)
        {
            if (!fmt.SupportsAlpha && image.HasAlpha)
            {
                bool transparent = !image.IsOpaque;
                image.BackgroundColor = MagickColors.White;
                image.Alpha(AlphaAction.Remove);
                image.Alpha(AlphaAction.Off);
                if (transparent) ctx?.Warnings.Add(Loc.T("Msg.AlphaFlattened", fmt.Id));
            }
            if (fmt.MaxDimension > 0 && Math.Max(image.Width, image.Height) > fmt.MaxDimension)
            {
                image.FilterType = FilterType.Lanczos;
                image.Resize(new MagickGeometry((uint)fmt.MaxDimension, (uint)fmt.MaxDimension));
                ctx?.Warnings.Add(Loc.T("Msg.MaxDimension", fmt.Id, fmt.MaxDimension));
            }
            if (image.Depth > fmt.MaxBitDepth) image.Depth = (uint)fmt.MaxBitDepth;
        }

        public static byte[] Encode(MagickImage image, ImageFileFormat fmt, int quality)
        {
            if (fmt.Id == "SVG") return EncodeSvg(image);
            if (fmt.IsLossy) image.Quality = (uint)Math.Max(1, Math.Min(100, quality));
            if (fmt.Id == "TIF") image.Settings.Compression = CompressionMethod.LZW;
            if (fmt.Id == "BMP" && image.HasAlpha) image.Settings.SetDefine(MagickFormat.Bmp, "format", "bmp4");
            return image.ToByteArray(fmt.MagickFormat);
        }

        /// <summary>
        /// Writes a valid SVG document that embeds the raster image as PNG.
        /// (True vectorisation of photos is not possible.)
        /// </summary>
        public static byte[] EncodeSvg(MagickImage image)
        {
            string png = Convert.ToBase64String(image.ToByteArray(MagickFormat.Png));
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<!-- Created by ImagePimper -->");
            sb.AppendFormat("<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{0}\" height=\"{1}\" viewBox=\"0 0 {0} {1}\">", image.Width, image.Height).AppendLine();
            sb.AppendFormat("  <image width=\"{0}\" height=\"{1}\" href=\"data:image/png;base64,{2}\" xlink:href=\"data:image/png;base64,{2}\"/>", image.Width, image.Height, png).AppendLine();
            sb.AppendLine("</svg>");
            return new UTF8Encoding(false).GetBytes(sb.ToString());
        }

        /// <summary>
        /// Encodes and makes sure the result does not exceed <paramref name="maxBytes"/>:
        /// first the quality is lowered (lossy formats), then the image is scaled down.
        /// </summary>
        public static byte[] EncodeWithLimit(MagickImage image, ImageFileFormat fmt, int quality, long maxBytes,
            ResizeFilter filter, ProcessingContext ctx)
        {
            byte[] bytes = Encode(image, fmt, quality);
            if (maxBytes <= 0 || bytes.Length <= maxBytes) return bytes;

            if (fmt.IsLossy)
            {
                int lo = MinQuality, hi = quality - 1, bestQ = -1;
                byte[] best = null;
                while (lo <= hi)
                {
                    ctx?.Token.ThrowIfCancellationRequested();
                    int mid = (lo + hi) / 2;
                    var b = Encode(image, fmt, mid);
                    if (b.Length <= maxBytes) { best = b; bestQ = mid; lo = mid + 1; }
                    else hi = mid - 1;
                }
                if (best != null)
                {
                    ctx?.Warnings.Add(Loc.T("Msg.QualityReduced", bestQ));
                    return best;
                }
            }

            int q = fmt.IsLossy ? Math.Max(MinQuality, (quality + MinQuality) / 2) : quality;
            for (int i = 0; i < 25 && bytes.Length > maxBytes; i++)
            {
                ctx?.Token.ThrowIfCancellationRequested();
                double factor = Math.Sqrt((double)maxBytes / bytes.Length) * 0.95;
                factor = Math.Max(0.5, Math.Min(0.95, factor));
                uint w = (uint)Math.Max(1, Math.Round(image.Width * factor));
                uint h = (uint)Math.Max(1, Math.Round(image.Height * factor));
                if (w < 8 || h < 8) break;
                ResizeOperation.Resize(image, w, h, filter);
                bytes = Encode(image, fmt, q);
            }
            if (bytes.Length > maxBytes)
                ctx?.Warnings.Add(Loc.T("Msg.SizeNotReached", maxBytes / 1024));
            else
                ctx?.Warnings.Add(Loc.T("Msg.ScaledForSize", image.Width, image.Height));
            return bytes;
        }
    }
}
