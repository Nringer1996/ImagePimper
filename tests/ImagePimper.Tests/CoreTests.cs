using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using ImageMagick;
using ImagePimper.Core.Formats;
using ImagePimper.Core.Info;
using ImagePimper.Core.Naming;
using ImagePimper.Core.Operations;
using ImagePimper.Core.Processing;
using Xunit;
using Xunit.Abstractions;

namespace ImagePimper.Tests
{
    public class CoreTests
    {
        private readonly ITestOutputHelper _out;
        public CoreTests(ITestOutputHelper output) { _out = output; }

        private static BatchJob Job(string dir, params string[] files)
        {
            var job = new BatchJob { Output = new OutputOptions { TargetDirectory = dir, OverwriteWithoutAsking = true } };
            job.Files.AddRange(files);
            return job;
        }

        private static FileResult RunOne(BatchJob job) => new BatchProcessor().Run(job, CancellationToken.None).Single();

        [Theory]
        [InlineData("BMP")] [InlineData("JPG")] [InlineData("TIF")] [InlineData("SVG")] [InlineData("PNG")] [InlineData("HEIC")]
        public void MandatoryFormatsAreReadable(string id)
        {
            var f = FormatRegistry.Get(id);
            Assert.NotNull(f);
            Assert.True(f.CanRead, id + " must be readable");
        }

        [Fact]
        public void ReportCapabilities()
        {
            foreach (var f in FormatRegistry.All)
                _out.WriteLine($"{f.Id,-5} read={f.CanRead} write={f.CanWrite} ext={string.Join(",", f.Extensions)}");
        }

        [Theory]
        [InlineData("[N]", "IMG", 0, "IMG")]
        [InlineData("[N]_[C]", "IMG", 0, "IMG_001")]
        [InlineData("[N]_[C]", "IMG", 4, "IMG_005")]
        [InlineData("Foto-[YMD]-[hms]", "x", 0, "Foto-20241231-235958")]
        [InlineData("[c]", "x", 2, "005")]   // tokens are case-insensitive, start 1 step 2 -> 1+2*2
        [InlineData("a/b:[N]", "x", 0, "a_b_x")]
        public void RenamePattern(string pattern, string old, int index, string expected)
        {
            var s = new RenameSettings { Pattern = pattern, CounterStart = 1, CounterStep = pattern == "[c]" ? 2 : 1, CounterDigits = 3 };
            Assert.Equal(expected, s.BuildName(old, new DateTime(2024, 12, 31, 23, 59, 58), index));
        }

        [Fact]
        public void RenameCaseAndCounter()
        {
            var s = new RenameSettings { Pattern = "Urlaub_[C]", CounterStart = 10, CounterStep = 5, CounterDigits = 4, Case = CaseMode.Upper };
            Assert.Equal("URLAUB_0020", s.BuildName("x", DateTime.Now, 2));
            Assert.Equal(".JPG", RenameSettings.ApplyCase(".jpg", CaseMode.Upper));
        }

        [Fact]
        public void ResizeScale()
        {
            var r = new ResizeOperation { UseMaxWidth = true, MaxWidth = 320, UseMaxHeight = true, MaxHeight = 320 };
            Assert.Equal(0.5, r.ComputeScale(640, 480), 6);
            r = new ResizeOperation { UseMaxWidth = true, MaxWidth = 200, WidthUnit = SizeUnit.Percent, UseMaxHeight = false };
            Assert.Equal(2.0, r.ComputeScale(640, 480), 6);
            r.AllowUpscale = false;
            Assert.Equal(1.0, r.ComputeScale(640, 480), 6);
        }

        [Fact]
        public void ResizeUpscaleAndMetadataKept()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.Photo()) src = TestImages.Save(img, dir, "photo.jpg", MagickFormat.Jpeg);
            var job = Job(Path.Combine(dir, "out"), src);
            job.Operations.Add(new ResizeOperation { UseMaxWidth = true, MaxWidth = 1280, UseMaxHeight = false });
            var r = RunOne(job);
            Assert.True(r.IsSuccess, r.Message);
            using (var res = new MagickImage(r.Target))
            {
                Assert.Equal(1280u, res.Width);
                Assert.Equal(960u, res.Height);
                Assert.Equal("TestCam", res.GetExifProfile()?.GetValue(ExifTag.Make)?.Value);
            }
        }

        [Fact]
        public void MetadataCanBeStripped()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.Photo()) src = TestImages.Save(img, dir, "photo.jpg", MagickFormat.Jpeg);
            var job = Job(Path.Combine(dir, "out"), src);
            job.Output.KeepMetadata = false;
            job.Output.TargetFormatId = "PNG";
            var r = RunOne(job);
            Assert.True(r.IsSuccess, r.Message);
            using (var res = new MagickImage(r.Target)) Assert.Null(res.GetExifProfile());
        }

        [Fact]
        public void MaxFileSizeIsRespected()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.Photo(2400, 1800)) { img.AddNoise(NoiseType.Gaussian); src = TestImages.Save(img, dir, "big.png", MagickFormat.Png); }
            foreach (var fmt in new[] { "JPG", "PNG" })
            {
                var job = Job(Path.Combine(dir, fmt), src);
                job.Output.TargetFormatId = fmt;
                job.Operations.Add(new ResizeOperation { UseMaxWidth = false, UseMaxHeight = false, UseMaxFileSize = true, MaxFileSizeKB = 150 });
                var r = RunOne(job);
                _out.WriteLine($"{fmt}: {r.Message}");
                Assert.True(r.IsSuccess, r.Message);
                Assert.True(new FileInfo(r.Target).Length <= 150 * 1024, fmt + " too large");
            }
        }

        [Theory]
        [InlineData(1)] [InlineData(2)] [InlineData(4)] [InlineData(8)] [InlineData(16)]
        public void GrayscaleDepths(int bits)
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.Photo()) src = TestImages.Save(img, dir, "p.png", MagickFormat.Png);
            var job = Job(Path.Combine(dir, "out"), src);
            job.Operations.Add(new GrayscaleOperation { BitDepth = bits, Method = GrayMethod.Rec601Luma });
            var r = RunOne(job);
            Assert.True(r.IsSuccess, r.Message);
            using (var res = new MagickImage(r.Target))
            {
                _out.WriteLine($"{bits} bit -> depth {res.Depth}, colors {res.TotalColors}, type {res.ColorType}");
                Assert.True(res.IsOpaque);
                Assert.Equal((uint)bits, res.Depth);
                if (bits < 8) Assert.True(res.TotalColors <= (1 << bits));
                Assert.True(res.ColorType == ColorType.Grayscale || res.ColorType == ColorType.Bilevel);
            }
        }

        [Fact]
        public void BackgroundRemovalKeepsCentralObject()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.CentralObject()) src = TestImages.Save(img, dir, "obj.png", MagickFormat.Png);
            var job = Job(Path.Combine(dir, "out"), src);
            job.Operations.Add(new BackgroundRemovalOperation { BackgroundColor = System.Drawing.Color.FromArgb(0, 0, 255), EdgeSoftness = 0 });
            var r = RunOne(job);
            Assert.True(r.IsSuccess, r.Message);
            using (var res = new MagickImage(r.Target))
            using (var px = res.GetPixels())
            {
                var corner = px.GetPixel(20, 20).ToColor();
                var center = px.GetPixel(200, 200).ToColor();
                var edgeBg = px.GetPixel(200, 40).ToColor();  // outside the disc (radius 88)
                _out.WriteLine($"corner {corner} edge {edgeBg} center {center}");
                Assert.Equal("#0000FF", Hex(corner));
                Assert.Equal("#0000FF", Hex(edgeBg));
                Assert.Equal("#E11D48", Hex(center));
            }
        }

        private static string Hex(IMagickColor<ushort> c) => $"#{c.R / 257:X2}{c.G / 257:X2}{c.B / 257:X2}";

        [Fact]
        public void TransparentBackgroundForPng()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.CentralObject()) src = TestImages.Save(img, dir, "obj.jpg", MagickFormat.Jpeg);
            var job = Job(Path.Combine(dir, "out"), src);
            job.Output.TargetFormatId = "PNG";
            job.Operations.Add(new BackgroundRemovalOperation { Transparent = true });
            var r = RunOne(job);
            Assert.True(r.IsSuccess, r.Message);
            using (var res = new MagickImage(r.Target))
            {
                Assert.True(res.HasAlpha);
                using (var px = res.GetPixels())
                {
                    Assert.Equal(0, px.GetPixel(10, 10).ToColor().A);
                    Assert.Equal(Quantum.Max, px.GetPixel(200, 200).ToColor().A);
                }
            }
        }

        [Fact]
        public void RenameOnlyCopiesLosslessAndKeepsExtensionCase()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.Photo()) src = TestImages.Save(img, dir, "IMG_1.JPG", MagickFormat.Jpeg);
            var job = Job(Path.Combine(dir, "out"), src);
            job.Output.Rename = new RenameSettings { Pattern = "[YMD]_[N]", DateSource = DateSource.CaptureDate, Case = CaseMode.Lower };
            var r = RunOne(job);
            Assert.True(r.IsSuccess, r.Message);
            Assert.Equal("20240715_img_1.jpg", Path.GetFileName(r.Target));
            Assert.Equal(File.ReadAllBytes(src), File.ReadAllBytes(r.Target));
        }

        [Fact]
        public void ExistingFileAsksAndSkips()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.Photo()) src = TestImages.Save(img, dir, "a.png", MagickFormat.Png);
            var job = Job(dir, src);              // target dir = source dir -> original would be overwritten
            job.Output.OverwriteWithoutAsking = false;
            job.Operations.Add(new GrayscaleOperation());
            int asked = 0; bool wasSource = false;
            var p = new BatchProcessor { ConfirmOverwrite = (path, isSrc) => { asked++; wasSource = isSrc; return OverwriteDecision.No; } };
            var r = p.Run(job, CancellationToken.None).Single();
            Assert.Equal(1, asked);
            Assert.True(wasSource);
            Assert.Equal(ResultStatus.Skipped, r.Status);
        }

        [Fact]
        public void DuplicateTargetNamesGetSuffix()
        {
            var dir = TestImages.NewTempDir();
            Directory.CreateDirectory(Path.Combine(dir, "a")); Directory.CreateDirectory(Path.Combine(dir, "b"));
            string s1, s2;
            using (var img = TestImages.Photo()) { s1 = TestImages.Save(img, Path.Combine(dir, "a"), "x.png", MagickFormat.Png); s2 = TestImages.Save(img, Path.Combine(dir, "b"), "x.png", MagickFormat.Png); }
            var job = Job(Path.Combine(dir, "out"), s1, s2);
            job.Output.TargetFormatId = "JPG";
            var res = new BatchProcessor().Run(job, CancellationToken.None);
            Assert.Equal("x.jpg", Path.GetFileName(res[0].Target));
            Assert.Equal("x_2.jpg", Path.GetFileName(res[1].Target));
            Assert.Equal(ResultStatus.Warning, res[1].Status);
        }

        [Fact]
        public void ImageInfoContainsExif()
        {
            var dir = TestImages.NewTempDir();
            string src;
            using (var img = TestImages.Photo()) src = TestImages.Save(img, dir, "p.jpg", MagickFormat.Jpeg);
            var info = ImageInfoReader.Read(src);
            Assert.Contains(info, e => e.Name == "Make" && e.Value == "TestCam");
            Assert.Contains(info, e => e.Name == "Info.Width" && e.Value.StartsWith("640"));
            Assert.Contains(info, e => e.Name == "Info.DpiX" && e.Value.StartsWith("300"));
        }

        /// <summary>Converts a sample of every readable format into every writable format and writes a matrix (used for the manual).</summary>
        [Fact]
        public void FormatMatrix()
        {
            var dir = TestImages.NewTempDir();
            var sources = new List<string>();
            using (var img = TestImages.Photo(320, 240))
            {
                img.Alpha(AlphaAction.Set);
                foreach (var f in FormatRegistry.All.Where(f => f.CanRead && f.Id != "SVG"))
                {
                    try
                    {
                        if (f.CanWrite) { var c = (MagickImage)img.Clone(); if (f.Id == "ICO") c.Resize(64, 64); sources.Add(TestImages.Save(c, dir, "src_" + f.Id + f.DefaultExtension, f.MagickFormat)); }
                    }
                    catch (Exception ex) { _out.WriteLine($"cannot create sample {f.Id}: {ex.Message}"); }
                }
            }
            var svg = Path.Combine(dir, "src_SVG.svg");
            File.WriteAllText(svg, TestImages.Svg);
            sources.Add(svg);

            var targets = FormatRegistry.Writable.ToList();
            var sb = new StringBuilder();
            sb.AppendLine("| Quelle \\ Ziel | " + string.Join(" | ", targets.Select(t => t.Id)) + " |");
            sb.AppendLine("|---|" + string.Concat(targets.Select(t => ":-:|")));
            var failures = new List<string>();
            foreach (var src in sources)
            {
                var srcId = Path.GetFileNameWithoutExtension(src).Substring(4);
                var row = new List<string>();
                foreach (var t in targets)
                {
                    var job = Job(Path.Combine(dir, "out_" + t.Id), src);
                    job.Output.TargetFormatId = t.Id;
                    var r = RunOne(job);
                    bool ok = r.IsSuccess;
                    if (ok) { try { using (var check = new MagickImage(r.Target)) ok = check.Width > 0; } catch { ok = t.Id == "SVG"; } }
                    row.Add(ok ? "✔" : "✖");
                    if (!ok) failures.Add($"{srcId}->{t.Id}: {r.Message}");
                }
                sb.AppendLine($"| **{srcId}** | " + string.Join(" | ", row) + " |");
            }
            _out.WriteLine(sb.ToString());
            foreach (var f in failures) _out.WriteLine("FAIL " + f);
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "ImagePimper_FormatMatrix.md"), sb + "\n" + string.Join("\n", failures));
            Assert.Empty(failures);
        }
    
        // ---- Display loading (viewer / preview) ----

        private static MagickImage RedTopBlueBottom()
        {
            // 40x20 landscape: left half red, right half blue.
            var img = new MagickImage(MagickColors.Red, 40, 20);
            img.Draw(new ImageMagick.Drawing.DrawableFillColor(MagickColors.Blue), new ImageMagick.Drawing.DrawableRectangle(20, 0, 39, 19));
            return img;
        }

        [Theory]
        [InlineData(MagickFormat.Jpeg, "jpg")]   // GDI+ fast path
        [InlineData(MagickFormat.Png, "png")]    // GDI+ fast path
        [InlineData(MagickFormat.WebP, "webp")]  // Magick.NET path
        public void LoadBitmapAppliesExifOrientation(MagickFormat fmt, string ext)
        {
            var dir = TestImages.NewTempDir();
            using (var img = RedTopBlueBottom())
            {
                var exif = new ExifProfile();
                exif.SetValue(ExifTag.Orientation, (ushort)6); // display = rotate 90 deg clockwise
                img.SetProfile(exif);
                img.Orientation = Orientation.RightTop;
                img.Quality = 95;
                var path = Path.Combine(dir, "o." + ext);
                img.Write(path, fmt);
                using (var check = new MagickImage(path))
                    Assert.Equal(Orientation.RightTop, check.Orientation); // sample really carries the tag
                using (var bmp = ImageLoader.LoadBitmap(path))
                {
                    Assert.Equal(20, bmp.Width);
                    Assert.Equal(40, bmp.Height);
                    var top = bmp.GetPixel(10, 3); var bottom = bmp.GetPixel(10, 36);
                    _out.WriteLine($"{ext}: top {top} bottom {bottom}");
                    Assert.True(top.R > 200 && top.B < 60, "top must be red");
                    Assert.True(bottom.B > 200 && bottom.R < 60, "bottom must be blue");
                }
            }
        }

        [Theory]
        [InlineData("png")]   // GDI+
        [InlineData("webp")]  // Magick.NET
        [InlineData("qoi")]   // Magick.NET
        public void LoadBitmapKeepsAlphaAndScales(string ext)
        {
            var dir = TestImages.NewTempDir();
            using (var img = new MagickImage(MagickColor.FromRgba(0, 128, 255, 128), 300, 200))
            {
                var path = Path.Combine(dir, "a." + ext);
                if (ext == "webp") img.Settings.SetDefine(MagickFormat.WebP, "lossless", true);
                img.Write(path);
                using (var bmp = ImageLoader.LoadBitmap(path, 96, 150))
                {
                    Assert.Equal(150, bmp.Width);
                    Assert.Equal(100, bmp.Height);
                    var c = bmp.GetPixel(75, 50);
                    _out.WriteLine($"{ext}: {c}");
                    Assert.InRange(c.A, 120, 136);
                    Assert.InRange(c.G, 120, 136);
                    Assert.InRange(c.B, 245, 255);
                    Assert.InRange(c.R, 0, 8);
                }
            }
        }

        [Fact]
        public void LoadBitmapFallsBackForCmykTiff()
        {
            var dir = TestImages.NewTempDir();
            using (var img = new MagickImage(MagickColors.Red, 64, 64))
            {
                img.ColorSpace = ColorSpace.CMYK;
                var path = Path.Combine(dir, "cmyk.tif");
                img.Write(path, MagickFormat.Tiff);
                using (var bmp = ImageLoader.LoadBitmap(path))
                {
                    var c = bmp.GetPixel(32, 32);
                    _out.WriteLine(c.ToString());
                    Assert.True(c.R > 200 && c.G < 60 && c.B < 60, "CMYK red must display as red: " + c);
                }
            }
        }
    }
}
