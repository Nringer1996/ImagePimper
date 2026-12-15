using System;
using System.Collections.Generic;
using System.Linq;
using ImagePimper.Core.Operations;
using ImagePimper.Settings;

namespace ImagePimper.Operations
{
    /// <summary>Describes one conversion method as shown in the UI.</summary>
    public sealed class OperationDescriptor
    {
        public string Id { get; set; }
        /// <summary>Localization key of the title.</summary>
        public string TitleKey { get; set; }
        /// <summary>Localization key of the description.</summary>
        public string DescriptionKey { get; set; }
        /// <summary>Applied when writing the file (format, name) instead of in the pixel pipeline; fixed position at the end.</summary>
        public bool IsOutputStage { get; set; }
        public Func<OperationEditor> CreateEditor { get; set; }
        /// <summary>Creates the pipeline operation (null for output stage methods).</summary>
        public Func<AppSettings, IImageOperation> CreateOperation { get; set; }
    }

    /// <summary>
    /// List of all conversion methods. NEW METHODS: add a descriptor here
    /// (plus an IImageOperation in Core and an OperationEditor) – the UI picks it up automatically.
    /// </summary>
    public static class OperationRegistry
    {
        public static readonly IReadOnlyList<OperationDescriptor> All = new List<OperationDescriptor>
        {
            new OperationDescriptor
            {
                Id = "Resize", TitleKey = "Op.Resize", DescriptionKey = "Op.Resize.Desc",
                CreateEditor = () => new ResizeEditor(),
                CreateOperation = s => s.Resize,
            },
            new OperationDescriptor
            {
                Id = "Background", TitleKey = "Op.Background", DescriptionKey = "Op.Background.Desc",
                CreateEditor = () => new BackgroundEditor(),
                CreateOperation = s => s.Background,
            },
            new OperationDescriptor
            {
                Id = "Grayscale", TitleKey = "Op.Grayscale", DescriptionKey = "Op.Grayscale.Desc",
                CreateEditor = () => new GrayscaleEditor(),
                CreateOperation = s => s.Grayscale,
            },
            new OperationDescriptor
            {
                Id = "Format", TitleKey = "Op.Format", DescriptionKey = "Op.Format.Desc", IsOutputStage = true,
                CreateEditor = () => new FormatEditor(),
            },
            new OperationDescriptor
            {
                Id = "Rename", TitleKey = "Op.Rename", DescriptionKey = "Op.Rename.Desc", IsOutputStage = true,
                CreateEditor = () => new RenameEditor(),
            },
        };

        public static OperationDescriptor Get(string id) => All.FirstOrDefault(d => d.Id == id);

        /// <summary>Returns all descriptors in the user's order; output stage methods always last.</summary>
        public static List<OperationDescriptor> Ordered(IList<string> order)
        {
            var result = new List<OperationDescriptor>();
            if (order != null)
                foreach (var id in order)
                {
                    var d = Get(id);
                    if (d != null && !result.Contains(d)) result.Add(d);
                }
            foreach (var d in All)
                if (!result.Contains(d)) result.Add(d);
            return result.Where(d => !d.IsOutputStage).Concat(result.Where(d => d.IsOutputStage)).ToList();
        }
    }
}
