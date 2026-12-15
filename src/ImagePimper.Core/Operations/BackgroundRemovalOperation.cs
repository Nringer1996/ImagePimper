using System;
using System.Linq;
using System.Drawing;
using ImageMagick;
using OpenCvSharp;

namespace ImagePimper.Core.Operations
{
    /// <summary>
    /// Keeps the central object and replaces the surrounding with a color (or transparency).
    /// Segmentation uses OpenCV GrabCut, initialised with a rectangle that leaves a margin at the border.
    /// </summary>
    public sealed class BackgroundRemovalOperation : IImageOperation
    {
        public string Id => "Background";

        [System.Xml.Serialization.XmlIgnore]
        public Color BackgroundColor { get; set; } = Color.White;

        /// <summary>Serialisable form of <see cref="BackgroundColor"/> (#RRGGBB).</summary>
        public string BackgroundColorHtml
        {
            get => ColorTranslator.ToHtml(Color.FromArgb(BackgroundColor.R, BackgroundColor.G, BackgroundColor.B));
            set { try { BackgroundColor = ColorTranslator.FromHtml(value); } catch { BackgroundColor = Color.White; } }
        }

        /// <summary>Make background transparent instead of filling (only for formats with alpha).</summary>
        public bool Transparent { get; set; }

        /// <summary>Border in percent of the image size that is assumed to be background.</summary>
        public int MarginPercent { get; set; } = 5;

        /// <summary>GrabCut iterations (quality vs. speed).</summary>
        public int Iterations { get; set; } = 5;

        /// <summary>Soft edge radius in pixels (0 = hard edge).</summary>
        public int EdgeSoftness { get; set; } = 2;

        /// <summary>
        /// Assume a central object: only an ellipse inside the rectangle starts as "probably object",
        /// the corners of the rectangle start as "probably background".
        /// </summary>
        public bool CenterPrior { get; set; } = true;

        /// <summary>Segmentation works on a downscaled copy of at most this edge length.</summary>
        public int WorkSize { get; set; } = 800;

        public void Apply(MagickImage image, ProcessingContext context)
        {
            int w = (int)image.Width, h = (int)image.Height;
            byte[] mask = ComputeMask(image, context);

            using (var alpha = new MagickImage())
            {
                alpha.Read(mask, new MagickReadSettings { Width = (uint)w, Height = (uint)h, Format = MagickFormat.Gray, Depth = 8 });
                if (image.HasAlpha)
                {
                    // keep transparency that already exists in the source
                    foreach (var existing in image.Separate(Channels.Alpha))
                        using (existing) { alpha.Composite(existing, CompositeOperator.Multiply); break; }
                }
                image.Alpha(AlphaAction.Set);
                image.Composite(alpha, CompositeOperator.CopyAlpha);
            }

            bool keepTransparent = Transparent && (context.TargetFormat?.SupportsAlpha ?? true);
            if (!keepTransparent)
            {
                image.BackgroundColor = MagickColor.FromRgb(BackgroundColor.R, BackgroundColor.G, BackgroundColor.B);
                image.Alpha(AlphaAction.Remove);
                image.Alpha(AlphaAction.Off);
            }
        }

        /// <summary>Returns an 8 bit mask (255 = object) in the size of the image.</summary>
        public byte[] ComputeMask(MagickImage image, ProcessingContext context)
        {
            int w = (int)image.Width, h = (int)image.Height;
            byte[] bgr;
            using (var flat = (MagickImage)image.Clone())
            {
                if (flat.HasAlpha)
                {
                    flat.BackgroundColor = MagickColors.White;
                    flat.Alpha(AlphaAction.Remove);
                }
                flat.Depth = 8;
                using (var pixels = flat.GetPixels())
                    bgr = pixels.ToByteArray(PixelMapping.BGR);
            }

            using (var src = Mat.FromPixelData(h, w, MatType.CV_8UC3, bgr))
            {
                double scale = Math.Min(1.0, (double)WorkSize / Math.Max(w, h));
                using (var work = new Mat())
                {
                    if (scale < 1) Cv2.Resize(src, work, new OpenCvSharp.Size(Math.Max(1, (int)(w * scale)), Math.Max(1, (int)(h * scale))), 0, 0, InterpolationFlags.Area);
                    else src.CopyTo(work);

                    int mx = Math.Max(1, work.Width * MarginPercent / 100);
                    int my = Math.Max(1, work.Height * MarginPercent / 100);
                    var rect = new Rect(mx, my, Math.Max(1, work.Width - 2 * mx), Math.Max(1, work.Height - 2 * my));

                    using (var gcMask = new Mat(work.Size(), MatType.CV_8UC1, Scalar.All(0)))
                    using (var bgModel = new Mat())
                    using (var fgModel = new Mat())
                    {
                        context?.Token.ThrowIfCancellationRequested();
                        if (CenterPrior)
                        {
                            gcMask.Rectangle(rect, new Scalar((int)GrabCutClasses.PR_BGD), -1);
                            var center = new OpenCvSharp.Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
                            var axes = new OpenCvSharp.Size(rect.Width / 2, rect.Height / 2);
                            gcMask.Ellipse(center, axes, 0, 0, 360, new Scalar((int)GrabCutClasses.PR_FGD), -1);
                            Cv2.GrabCut(work, gcMask, rect, bgModel, fgModel, Math.Max(1, Iterations), GrabCutModes.InitWithMask);
                        }
                        else
                        {
                            Cv2.GrabCut(work, gcMask, rect, bgModel, fgModel, Math.Max(1, Iterations), GrabCutModes.InitWithRect);
                        }

                        using (var fg = new Mat())
                        using (var pfg = new Mat())
                        using (var bin = new Mat())
                        {
                            Cv2.Compare(gcMask, new Scalar((int)GrabCutClasses.FGD), fg, CmpTypes.EQ);
                            Cv2.Compare(gcMask, new Scalar((int)GrabCutClasses.PR_FGD), pfg, CmpTypes.EQ);
                            Cv2.BitwiseOr(fg, pfg, bin);
                            CleanUp(bin);

                            using (var full = new Mat())
                            {
                                if (scale < 1) Cv2.Resize(bin, full, new OpenCvSharp.Size(w, h), 0, 0, InterpolationFlags.Linear);
                                else bin.CopyTo(full);
                                if (EdgeSoftness > 0)
                                {
                                    int k = EdgeSoftness * 2 + 1;
                                    Cv2.GaussianBlur(full, full, new OpenCvSharp.Size(k, k), 0);
                                }
                                else Cv2.Threshold(full, full, 127, 255, ThresholdTypes.Binary);

                                var result = new byte[w * h];
                                full.GetArray(out byte[] data);
                                Buffer.BlockCopy(data, 0, result, 0, Math.Min(result.Length, data.Length));
                                return result;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Removes speckles, closes small holes and keeps the dominant connected objects.</summary>
        private static void CleanUp(Mat bin)
        {
            using (var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(5, 5)))
            {
                Cv2.MorphologyEx(bin, bin, MorphTypes.Open, kernel);
                Cv2.MorphologyEx(bin, bin, MorphTypes.Close, kernel);
            }
            using (var labels = new Mat())
            using (var stats = new Mat())
            using (var centroids = new Mat())
            {
                int n = Cv2.ConnectedComponentsWithStats(bin, labels, stats, centroids);
                if (n <= 2) return;
                int largest = 0, largestIdx = 0;
                for (int i = 1; i < n; i++)
                {
                    int area = stats.At<int>(i, (int)ConnectedComponentsTypes.Area);
                    if (area > largest) { largest = area; largestIdx = i; }
                }
                for (int i = 1; i < n; i++)
                {
                    int area = stats.At<int>(i, (int)ConnectedComponentsTypes.Area);
                    if (i != largestIdx && area < largest * 0.15)
                    {
                        using (var m = new Mat())
                        {
                            Cv2.Compare(labels, new Scalar(i), m, CmpTypes.EQ);
                            bin.SetTo(Scalar.All(0), m);
                        }
                    }
                }
            }
        }
    }
}
