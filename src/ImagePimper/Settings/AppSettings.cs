using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Naming;
using ImagePimper.Core.Operations;

namespace ImagePimper.Settings
{
    /// <summary>User settings, stored as XML in %APPDATA%\ImagePimper\settings.xml.</summary>
    public sealed class AppSettings
    {
        public AppLanguage Language { get; set; } = AppLanguage.German;
        public string TargetDirectory { get; set; }
        public string LastSourceDirectory { get; set; }
        public bool IncludeSubfolders { get; set; } = true;

        public string ExternalViewerPath { get; set; }
        public string ExternalViewerArguments { get; set; } = "\"{0}\"";

        public bool KeepMetadata { get; set; } = true;
        public bool OverwriteWithoutAsking { get; set; }
        public bool AutoOrient { get; set; } = true;
        public int Quality { get; set; } = 90;
        public double SvgDensity { get; set; } = 96;

        /// <summary>Order of the methods in the method list (ids).</summary>
        public List<string> OperationOrder { get; set; } = new List<string>();
        /// <summary>Enabled (checked) methods.</summary>
        public List<string> EnabledOperations { get; set; } = new List<string>();

        public string TargetFormatId { get; set; } = "JPG";
        public ResizeOperation Resize { get; set; } = new ResizeOperation();
        public GrayscaleOperation Grayscale { get; set; } = new GrayscaleOperation();
        public BackgroundRemovalOperation Background { get; set; } = new BackgroundRemovalOperation();
        public RenameSettings Rename { get; set; } = new RenameSettings();

        public int WindowX { get; set; } = -1;
        public int WindowY { get; set; } = -1;
        public int WindowWidth { get; set; } = 1200;
        public int WindowHeight { get; set; } = 780;
        public bool WindowMaximized { get; set; }

        [XmlIgnore]
        public static string FilePath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ImagePimper", "settings.xml");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    using (var fs = File.OpenRead(FilePath))
                        return (AppSettings)new XmlSerializer(typeof(AppSettings)).Deserialize(fs) ?? new AppSettings();
            }
            catch { /* corrupt settings -> defaults */ }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                using (var fs = File.Create(FilePath))
                    new XmlSerializer(typeof(AppSettings)).Serialize(fs, this);
            }
            catch { /* not critical */ }
        }
    }
}
