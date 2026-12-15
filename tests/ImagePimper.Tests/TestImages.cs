using System;
using System.IO;
using ImageMagick;
using ImageMagick.Drawing;

namespace ImagePimper.Tests
{
    /// <summary>Creates synthetic test images.</summary>
    internal static class TestImages
    {
        public static string NewTempDir()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ImagePimperTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>Colorful 640x480 photo-like image with EXIF data.</summary>
        public static MagickImage Photo(uint w = 640, uint h = 480)
        {
            var img = new MagickImage("gradient:#3b82f6-#f59e0b", w, h);
            new Drawables()
                .FillColor(new MagickColor("#16a34a")).Rectangle(0, h * 0.7, w, h)
                .FillColor(new MagickColor("#fde047")).Circle(w * 0.8, h * 0.2, w * 0.8 + 30, h * 0.2)
                .Draw(img);
            var exif = new ExifProfile();
            exif.SetValue(ExifTag.Make, "TestCam");
            exif.SetValue(ExifTag.Model, "Pimp 3000");
            exif.SetValue(ExifTag.DateTimeOriginal, "2024:07:15 13:45:10");
            img.SetProfile(exif);
            img.Density = new Density(300, 300, DensityUnit.PixelsPerInch);
            return img;
        }

        /// <summary>Red disc in the center on a noisy green/brown background.</summary>
        public static MagickImage CentralObject(uint size = 400)
        {
            var img = new MagickImage("plasma:#2f6f2f-#8a6d3b", size, size);
            new Drawables()
                .FillColor(new MagickColor("#e11d48")).StrokeColor(new MagickColor("#9f1239")).StrokeWidth(4)
                .Circle(size / 2.0, size / 2.0, size / 2.0 + size * 0.22, size / 2.0)
                .Draw(img);
            return img;
        }

        public const string Svg =
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"200\" height=\"120\" viewBox=\"0 0 200 120\">" +
            "<rect width=\"200\" height=\"120\" fill=\"#7c3aed\"/><circle cx=\"100\" cy=\"60\" r=\"40\" fill=\"#facc15\"/></svg>";

        public static string Save(MagickImage img, string dir, string name, MagickFormat fmt)
        {
            var path = Path.Combine(dir, name);
            img.Write(path, fmt);
            return path;
        }
    }
}
