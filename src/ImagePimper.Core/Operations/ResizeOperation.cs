using System;
using ImageMagick;
using ImagePimper.Core.Localization;

namespace ImagePimper.Core.Operations
{
    public enum SizeUnit { Pixel, Percent }

    public enum ResizeFilter { Lanczos, Mitchell, Bicubic, Bilinear, NearestNeighbor }

    /// <summary>Scales an image to fit into max width/height (pixel or percent). The file size limit is applied when encoding.</summary>
    public sealed class ResizeOperation : IImageOperation
    {
        public string Id => "Resize";

        public bool UseMaxWidth { get; set; } = true;
        public double MaxWidth { get; set; } = 1920;
        public SizeUnit WidthUnit { get; set; } = SizeUnit.Pixel;

        public bool UseMaxHeight { get; set; } = true;
        public double MaxHeight { get; set; } = 1080;
        public SizeUnit HeightUnit { get; set; } = SizeUnit.Pixel;

        /// <summary>Allow enlarging when the requested size is bigger than the image (interpolated).</summary>
        public bool AllowUpscale { get; set; } = true;

        public bool UseMaxFileSize { get; set; }
        public int MaxFileSizeKB { get; set; } = 500;

        public ResizeFilter Filter { get; set; } = ResizeFilter.Lanczos;

        public double ComputeScale(uint width, uint height)
        {
            double scale = double.PositiveInfinity;
            if (UseMaxWidth && MaxWidth > 0)
                scale = Math.Min(scale, WidthUnit == SizeUnit.Percent ? MaxWidth / 100d : MaxWidth / width);
            if (UseMaxHeight && MaxHeight > 0)
                scale = Math.Min(scale, HeightUnit == SizeUnit.Percent ? MaxHeight / 100d : MaxHeight / height);
            if (double.IsInfinity(scale)) return 1;
            if (scale > 1 && !AllowUpscale) return 1;
            return scale;
        }

        public void Apply(MagickImage image, ProcessingContext context)
        {
            double scale = ComputeScale(image.Width, image.Height);
            if (Math.Abs(scale - 1) < 1e-9) return;
            uint w = (uint)Math.Max(1, Math.Round(image.Width * scale));
            uint h = (uint)Math.Max(1, Math.Round(image.Height * scale));
            Resize(image, w, h, Filter);
            if (scale > 1)
                context.Warnings.Add(Loc.T("Msg.Upscaled", scale * 100));
        }

        internal static void Resize(MagickImage image, uint w, uint h, ResizeFilter filter)
        {
            image.FilterType = ToFilter(filter);
            image.Resize(new MagickGeometry(w, h) { IgnoreAspectRatio = true });
        }

        public static FilterType ToFilter(ResizeFilter f)
        {
            switch (f)
            {
                case ResizeFilter.Mitchell: return FilterType.Mitchell;
                case ResizeFilter.Bicubic: return FilterType.Catrom;
                case ResizeFilter.Bilinear: return FilterType.Triangle;
                case ResizeFilter.NearestNeighbor: return FilterType.Point;
                default: return FilterType.Lanczos;
            }
        }
    }
}
