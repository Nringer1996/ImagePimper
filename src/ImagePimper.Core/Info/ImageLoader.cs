using System;
using System.Linq;
using ImageMagick;
using ImagePimper.Core.Formats;

namespace ImagePimper.Core.Info
{
    /// <summary>Loads images with format specific read settings (e.g. SVG rasterisation density).</summary>
    public static class ImageLoader
    {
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

        /// <summary>Loads an image into a System.Drawing bitmap for display purposes.</summary>
        public static System.Drawing.Bitmap LoadBitmap(string path, double svgDensity = 96, int maxEdge = 0)
        {
            using (var image = Load(path, svgDensity))
            {
                image.AutoOrient();
                if (maxEdge > 0 && Math.Max(image.Width, image.Height) > maxEdge)
                    image.Resize(new MagickGeometry((uint)maxEdge, (uint)maxEdge));
                var bytes = image.ToByteArray(MagickFormat.Png32);
                using (var ms = new System.IO.MemoryStream(bytes))
                using (var tmp = new System.Drawing.Bitmap(ms))
                    return new System.Drawing.Bitmap(tmp);
            }
        }
    }
}
