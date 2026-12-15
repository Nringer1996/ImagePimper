using System;
using System.Linq;
using ImageMagick;

namespace ImagePimper.Core.Formats
{
    /// <summary>Describes one image file format known to ImagePimper.</summary>
    public sealed class ImageFileFormat
    {
        public ImageFileFormat(string id, string displayName, MagickFormat magickFormat,
            bool supportsAlpha, bool isLossy, params string[] extensions)
        {
            Id = id;
            DisplayName = displayName;
            MagickFormat = magickFormat;
            SupportsAlpha = supportsAlpha;
            IsLossy = isLossy;
            Extensions = extensions.Select(e => e.StartsWith(".") ? e.ToLowerInvariant() : "." + e.ToLowerInvariant()).ToArray();
        }

        /// <summary>Short unique id, e.g. "JPG".</summary>
        public string Id { get; }
        public string DisplayName { get; }
        public MagickFormat MagickFormat { get; }
        public string[] Extensions { get; }
        public string DefaultExtension => Extensions[0];
        public bool SupportsAlpha { get; }
        public bool IsLossy { get; }
        public bool CanRead { get; internal set; }
        public bool CanWrite { get; internal set; }

        /// <summary>Minimum/maximum bit depth per channel the encoder can store.</summary>
        public int MinBitDepth { get; internal set; } = 8;
        public int MaxBitDepth { get; internal set; } = 8;

        /// <summary>Maximum edge length in pixels (0 = unlimited).</summary>
        public int MaxDimension { get; internal set; }

        public bool HasExtension(string ext) =>
            ext != null && Extensions.Contains(ext.ToLowerInvariant());

        public override string ToString() => DisplayName;
    }
}
