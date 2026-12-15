namespace ImagePimper.Core.Info
{
    /// <summary>One row in the image information dialog.</summary>
    public sealed class ImageInfoEntry
    {
        public ImageInfoEntry(string group, string name, string value, bool localizeName = false)
        {
            Group = group; Name = name; Value = value; LocalizeName = localizeName;
        }
        /// <summary>Group key: File, Image, EXIF, GPS, IPTC, XMP, ICC.</summary>
        public string Group { get; }
        /// <summary>Field name (localization key if <see cref="LocalizeName"/> is set).</summary>
        public string Name { get; }
        public string Value { get; }
        public bool LocalizeName { get; }
    }
}
