using System.Collections.Generic;
using ImagePimper.Core.Operations;

namespace ImagePimper.Core.Processing
{
    public sealed class BatchJob
    {
        public List<string> Files { get; } = new List<string>();
        /// <summary>Pixel operations in execution order.</summary>
        public List<IImageOperation> Operations { get; } = new List<IImageOperation>();
        public OutputOptions Output { get; set; } = new OutputOptions();
    }
}
