using ImageMagick;
using ImagePimper.Core.Localization;

namespace ImagePimper.Core.Operations
{
    /// <summary>Gray conversion methods (luminance formulas).</summary>
    public enum GrayMethod { Rec709Luma, Rec601Luma, Average, Lightness, Brightness, RootMeanSquare }

    public sealed class GrayscaleOperation : IImageOperation
    {
        public string Id => "Grayscale";

        public GrayMethod Method { get; set; } = GrayMethod.Rec709Luma;

        /// <summary>Bits per pixel: 1, 2, 4, 8 or 16.</summary>
        public int BitDepth { get; set; } = 8;

        /// <summary>Use Floyd-Steinberg dithering when reducing to less than 8 bit.</summary>
        public bool Dither { get; set; } = true;

        public static readonly int[] SupportedDepths = { 1, 2, 4, 8, 16 };

        public void Apply(MagickImage image, ProcessingContext context)
        {
            bool hadAlpha = image.HasAlpha && !image.IsOpaque;
            image.Grayscale(ToIntensity(Method));
            if (!hadAlpha) image.Alpha(AlphaAction.Off);

            if (BitDepth < 8)
            {
                int levels = 1 << BitDepth;
                image.Posterize(levels, Dither ? DitherMethod.FloydSteinberg : DitherMethod.No);
            }

            image.Depth = (uint)BitDepth;
            if (!hadAlpha)
                image.ColorType = BitDepth == 1 ? ColorType.Bilevel : ColorType.Grayscale;
            // make the PNG encoder write a pure gray image with the requested depth
            image.Settings.SetDefine(MagickFormat.Png, "bit-depth", BitDepth.ToString());
            image.Settings.SetDefine(MagickFormat.Png, "color-type", hadAlpha ? "4" : "0");

            var fmt = context.TargetFormat;
            if (fmt != null && (BitDepth < fmt.MinBitDepth || BitDepth > fmt.MaxBitDepth))
                context.Warnings.Add(Loc.T("Msg.DepthNotSupported", fmt.Id, BitDepth,
                    BitDepth < fmt.MinBitDepth ? fmt.MinBitDepth : fmt.MaxBitDepth));
        }

        public static PixelIntensityMethod ToIntensity(GrayMethod m)
        {
            switch (m)
            {
                case GrayMethod.Rec601Luma: return PixelIntensityMethod.Rec601Luma;
                case GrayMethod.Average: return PixelIntensityMethod.Average;
                case GrayMethod.Lightness: return PixelIntensityMethod.Lightness;
                case GrayMethod.Brightness: return PixelIntensityMethod.Brightness;
                case GrayMethod.RootMeanSquare: return PixelIntensityMethod.RMS;
                default: return PixelIntensityMethod.Rec709Luma;
            }
        }
    }
}
