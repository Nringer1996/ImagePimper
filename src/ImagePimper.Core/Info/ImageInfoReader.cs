using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using ImageMagick;
using ImagePimper.Core.Formats;

namespace ImagePimper.Core.Info
{
    /// <summary>Collects every piece of information that can be determined about an image file.</summary>
    public static class ImageInfoReader
    {
        public static List<ImageInfoEntry> Read(string path, double svgDensity = 96)
        {
            var list = new List<ImageInfoEntry>();
            var fi = new FileInfo(path);
            var c = CultureInfo.CurrentCulture;

            void F(string key, object v) => list.Add(new ImageInfoEntry("File", key, Convert.ToString(v, c), true));
            void I(string key, object v) => list.Add(new ImageInfoEntry("Image", key, Convert.ToString(v, c), true));

            F("Info.FileName", fi.Name);
            F("Info.Folder", fi.DirectoryName);
            F("Info.FileSize", $"{FormatBytes(fi.Length)} ({fi.Length.ToString("N0", c)} Bytes)");
            F("Info.Created", fi.CreationTime);
            F("Info.Modified", fi.LastWriteTime);
            F("Info.Accessed", fi.LastAccessTime);
            F("Info.Attributes", fi.Attributes);

            using (var image = ImageLoader.Load(path, svgDensity))
            {
                var fmt = FormatRegistry.FromPath(path);
                I("Info.Format", $"{image.Format} – {MagickFormatInfo.Create(image.Format)?.Description}");
                if (fmt != null) I("Info.FormatGroup", fmt.DisplayName);
                I("Info.Width", $"{image.Width} px");
                I("Info.Height", $"{image.Height} px");
                I("Info.Megapixel", (image.Width * (double)image.Height / 1_000_000d).ToString("0.00", c));
                I("Info.BitDepth", $"{image.Depth} Bit");
                I("Info.Channels", image.ChannelCount);
                I("Info.BitsPerPixel", image.Depth * image.ChannelCount);
                I("Info.ColorSpace", image.ColorSpace);
                I("Info.ColorType", image.ColorType);
                I("Info.HasAlpha", image.HasAlpha);
                I("Info.DpiX", $"{image.Density.X.ToString("0.##", c)} ({image.Density.Units})");
                I("Info.DpiY", $"{image.Density.Y.ToString("0.##", c)} ({image.Density.Units})");
                if (image.Density.X > 0 && image.Density.Units != DensityUnit.Undefined)
                {
                    var dpi = image.Density.Units == DensityUnit.PixelsPerCentimeter ? image.Density.X * 2.54 : image.Density.X;
                    if (dpi > 0)
                        I("Info.PrintSize", $"{(image.Width / dpi * 2.54).ToString("0.0", c)} × {(image.Height / dpi * 2.54).ToString("0.0", c)} cm");
                }
                I("Info.Compression", image.Compression);
                I("Info.Quality", image.Quality);
                I("Info.Orientation", image.Orientation);
                I("Info.Interlace", image.Interlace);
                I("Info.Gamma", image.Gamma.ToString("0.####", c));
                try { I("Info.Colors", image.TotalColors.ToString("N0", c)); } catch { /* ignore */ }
                try
                {
                    using (var col = new MagickImageCollection())
                    {
                        col.Ping(path, ImageLoader.ReadSettings(path, svgDensity));
                        I("Info.Frames", col.Count);
                    }
                }
                catch { /* ignore */ }

                AddExif(image, list);
                AddIptc(image, list);
                AddXmp(image, list);
                AddIcc(image, list);
            }
            return list;
        }

        private static void AddExif(IMagickImage<ushort> image, List<ImageInfoEntry> list)
        {
            var exif = image.GetExifProfile();
            if (exif == null) return;
            foreach (var v in exif.Values.OrderBy(v => v.Tag.ToString()))
            {
                string name = v.Tag.ToString();
                string group = name.StartsWith("GPS", StringComparison.Ordinal) ? "GPS" : "EXIF";
                list.Add(new ImageInfoEntry(group, name, FormatExifValue(v.GetValue())));
            }
            var lat = ToDecimalDegrees(exif.GetValue(ExifTag.GPSLatitude)?.Value, exif.GetValue(ExifTag.GPSLatitudeRef)?.Value);
            var lon = ToDecimalDegrees(exif.GetValue(ExifTag.GPSLongitude)?.Value, exif.GetValue(ExifTag.GPSLongitudeRef)?.Value);
            if (lat.HasValue && lon.HasValue)
                list.Add(new ImageInfoEntry("GPS", "Info.GpsDecimal",
                    string.Format(CultureInfo.InvariantCulture, "{0:0.000000}, {1:0.000000}", lat, lon), true));
        }

        private static double? ToDecimalDegrees(Rational[] parts, string reference)
        {
            if (parts == null || parts.Length < 3) return null;
            double d = parts[0].ToDouble() + parts[1].ToDouble() / 60 + parts[2].ToDouble() / 3600;
            if (reference == "S" || reference == "W") d = -d;
            return d;
        }

        internal static string FormatExifValue(object value)
        {
            switch (value)
            {
                case null: return string.Empty;
                case string s: return s.Trim('\0', ' ');
                case byte[] b:
                    if (b.Length <= 64 && b.All(x => x == 0 || (x >= 32 && x < 127)))
                        return Encoding.ASCII.GetString(b).Trim('\0', ' ');
                    return $"[{b.Length} Bytes]";
                case Rational r: return FormatRational(r.Numerator, r.Denominator);
                case SignedRational sr: return FormatRational(sr.Numerator, sr.Denominator);
                case Array a:
                    var items = a.Cast<object>().Take(16).Select(FormatExifValue).ToList();
                    if (a.Length > 16) items.Add("…");
                    return string.Join(", ", items);
                default: return Convert.ToString(value, CultureInfo.CurrentCulture);
            }
        }

        private static string FormatRational(double num, double den)
        {
            if (den == 0) return num.ToString(CultureInfo.CurrentCulture);
            if (num == 0) return "0";
            double v = num / den;
            if (Math.Abs(v) < 1 && num == 1) return $"1/{den}";
            return v.ToString("0.####", CultureInfo.CurrentCulture);
        }

        private static void AddIptc(IMagickImage<ushort> image, List<ImageInfoEntry> list)
        {
            var iptc = image.GetIptcProfile();
            if (iptc == null) return;
            foreach (var v in iptc.Values)
                list.Add(new ImageInfoEntry("IPTC", v.Tag.ToString(), v.Value));
        }

        private static void AddXmp(IMagickImage<ushort> image, List<ImageInfoEntry> list)
        {
            var xmp = image.GetXmpProfile();
            if (xmp == null) return;
            try
            {
                var doc = XDocument.Parse(Encoding.UTF8.GetString(xmp.ToByteArray()).Trim('\0', '﻿'));
                XNamespace rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
                foreach (var desc in doc.Descendants(rdf + "Description"))
                {
                    foreach (var a in desc.Attributes().Where(a => !a.IsNamespaceDeclaration && a.Name.Namespace != rdf))
                        list.Add(new ImageInfoEntry("XMP", Prefixed(desc, a.Name), a.Value));
                    foreach (var e in desc.Elements())
                    {
                        var leafs = e.DescendantsAndSelf().Where(x => !x.HasElements && !string.IsNullOrWhiteSpace(x.Value));
                        var val = string.Join("; ", leafs.Select(x => x.Value.Trim()));
                        if (!string.IsNullOrEmpty(val))
                            list.Add(new ImageInfoEntry("XMP", Prefixed(e, e.Name), val));
                    }
                }
            }
            catch
            {
                list.Add(new ImageInfoEntry("XMP", "XMP", $"[{xmp.ToByteArray().Length} Bytes]"));
            }
        }

        private static string Prefixed(XElement context, XName name)
        {
            var prefix = context.GetPrefixOfNamespace(name.Namespace);
            return string.IsNullOrEmpty(prefix) ? name.LocalName : prefix + ":" + name.LocalName;
        }

        private static void AddIcc(IMagickImage<ushort> image, List<ImageInfoEntry> list)
        {
            var icc = image.GetColorProfile();
            if (icc == null) return;
            if (!string.IsNullOrEmpty(icc.Description)) list.Add(new ImageInfoEntry("ICC", "Description", icc.Description));
            if (!string.IsNullOrEmpty(icc.Manufacturer)) list.Add(new ImageInfoEntry("ICC", "Manufacturer", icc.Manufacturer));
            if (!string.IsNullOrEmpty(icc.Model)) list.Add(new ImageInfoEntry("ICC", "Model", icc.Model));
            if (!string.IsNullOrEmpty(icc.Copyright)) list.Add(new ImageInfoEntry("ICC", "Copyright", icc.Copyright));
            list.Add(new ImageInfoEntry("ICC", "ColorSpace", icc.ColorSpace.ToString()));
        }

        public static string FormatBytes(long bytes)
        {
            var c = CultureInfo.CurrentCulture;
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024d).ToString("0.0", c) + " KB";
            return (bytes / 1024d / 1024d).ToString("0.00", c) + " MB";
        }
    }
}
