using ImagePimper.Core.Naming;

namespace ImagePimper.Core.Processing
{
    /// <summary>Settings that apply to the written file (format, name, location).</summary>
    public sealed class OutputOptions
    {
        public string TargetDirectory { get; set; }

        /// <summary>Target format id (FormatRegistry) or null to keep the source format.</summary>
        public string TargetFormatId { get; set; }

        /// <summary>Copy EXIF/IPTC/XMP/ICC metadata from the original.</summary>
        public bool KeepMetadata { get; set; } = true;

        /// <summary>Overwrite existing target files without asking.</summary>
        public bool OverwriteWithoutAsking { get; set; }

        /// <summary>Rotate according to EXIF orientation before processing.</summary>
        public bool AutoOrient { get; set; } = true;

        /// <summary>Quality 1..100 for lossy formats (JPEG, WebP, HEIC, AVIF …).</summary>
        public int Quality { get; set; } = 90;

        /// <summary>Rasterisation resolution for SVG input.</summary>
        public double SvgDensity { get; set; } = 96;

        /// <summary>Null = keep the old name.</summary>
        public RenameSettings Rename { get; set; }
    }
}
