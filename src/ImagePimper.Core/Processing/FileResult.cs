using System;

namespace ImagePimper.Core.Processing
{
    public enum ResultStatus { Success, Warning, Error, Skipped, Cancelled }

    public enum OverwriteDecision { Yes, YesToAll, No, NoToAll, Cancel }

    /// <summary>Protocol entry for one processed file.</summary>
    public sealed class FileResult
    {
        public int Index { get; set; }
        public string Source { get; set; }
        public string Target { get; set; }
        public ResultStatus Status { get; set; }
        public string Message { get; set; }
        public TimeSpan Duration { get; set; }
        public bool IsSuccess => Status == ResultStatus.Success || Status == ResultStatus.Warning;
    }
}
