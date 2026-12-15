using System.Collections.Generic;
using System.Threading;
using ImageMagick;
using ImagePimper.Core.Formats;

namespace ImagePimper.Core.Operations
{
    /// <summary>
    /// A pixel operation in the processing pipeline. To add a new conversion method implement this
    /// interface, add an editor panel in the UI project and register both in OperationRegistry.
    /// </summary>
    public interface IImageOperation
    {
        /// <summary>Stable id, also used as localization key prefix (e.g. "Resize").</summary>
        string Id { get; }

        /// <summary>Applies the operation in place.</summary>
        void Apply(MagickImage image, ProcessingContext context);
    }

    public sealed class ProcessingContext
    {
        public ProcessingContext(string sourcePath, ImageFileFormat targetFormat, CancellationToken token)
        {
            SourcePath = sourcePath; TargetFormat = targetFormat; Token = token;
        }
        public string SourcePath { get; }
        public ImageFileFormat TargetFormat { get; }
        public CancellationToken Token { get; }
        /// <summary>Non fatal hints that end up in the protocol (already localized).</summary>
        public List<string> Warnings { get; } = new List<string>();
    }
}
