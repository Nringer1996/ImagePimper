using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using ImageMagick;
using ImagePimper.Core.Formats;
using ImagePimper.Core.Info;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Naming;
using ImagePimper.Core.Operations;

namespace ImagePimper.Core.Processing
{
    /// <summary>Runs a <see cref="BatchJob"/> file by file and reports a <see cref="FileResult"/> for each.</summary>
    public sealed class BatchProcessor
    {
        /// <summary>Raised after each file (on the worker thread).</summary>
        public event EventHandler<FileResult> FileProcessed;

        /// <summary>Asked when a target exists. Arguments: target path, target is the source file itself.</summary>
        public Func<string, bool, OverwriteDecision> ConfirmOverwrite { get; set; }

        public List<FileResult> Run(BatchJob job, CancellationToken token)
        {
            var results = new List<FileResult>();
            var produced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var batchTime = DateTime.Now;
            bool? overwriteAll = job.Output.OverwriteWithoutAsking ? true : (bool?)null;
            bool cancelled = false;

            if (string.IsNullOrWhiteSpace(job.Output.TargetDirectory))
                throw new InvalidOperationException(Loc.T("Msg.NoTargetDir"));
            Directory.CreateDirectory(job.Output.TargetDirectory);

            for (int i = 0; i < job.Files.Count; i++)
            {
                var r = new FileResult { Index = i, Source = job.Files[i] };
                var sw = Stopwatch.StartNew();
                if (cancelled || token.IsCancellationRequested)
                {
                    r.Status = ResultStatus.Cancelled;
                    r.Message = Loc.T("Msg.Cancelled");
                }
                else
                {
                    try
                    {
                        ProcessFile(job, i, batchTime, produced, ref overwriteAll, ref cancelled, r, token);
                    }
                    catch (OperationCanceledException)
                    {
                        r.Status = ResultStatus.Cancelled;
                        r.Message = Loc.T("Msg.Cancelled");
                        cancelled = true;
                    }
                    catch (Exception ex)
                    {
                        r.Status = ResultStatus.Error;
                        r.Message = Loc.T("Msg.Error", ex.Message);
                    }
                }
                r.Duration = sw.Elapsed;
                results.Add(r);
                FileProcessed?.Invoke(this, r);
            }
            return results;
        }

        private void ProcessFile(BatchJob job, int index, DateTime batchTime, HashSet<string> produced,
            ref bool? overwriteAll, ref bool cancelled, FileResult r, CancellationToken token)
        {
            var o = job.Output;
            string src = r.Source;
            if (!File.Exists(src)) throw new FileNotFoundException(Loc.T("Msg.SourceMissing"), src);

            var srcFmt = FormatRegistry.FromPath(src);
            if (srcFmt == null || !srcFmt.CanRead)
                throw new NotSupportedException(Loc.T("Msg.CannotRead", Path.GetExtension(src)));

            var dstFmt = string.IsNullOrEmpty(o.TargetFormatId) ? srcFmt : FormatRegistry.Get(o.TargetFormatId);
            if (dstFmt == null || !dstFmt.CanWrite)
                throw new NotSupportedException(Loc.T("Msg.CannotWrite", dstFmt?.Id ?? o.TargetFormatId));

            var resize = job.Operations.OfType<ResizeOperation>().FirstOrDefault();
            long maxBytes = resize != null && resize.UseMaxFileSize ? resize.MaxFileSizeKB * 1024L : 0;
            bool sameFormat = dstFmt == srcFmt;
            bool pureCopy = sameFormat && job.Operations.Count == 0 && o.KeepMetadata;
            bool copyWithSizeCheck = pureCopy && maxBytes > 0 && new FileInfo(src).Length > maxBytes;
            if (copyWithSizeCheck) pureCopy = false;

            var ctx = new ProcessingContext(src, dstFmt, token);
            MagickImage image = null;
            try
            {
                // ---- target name ----
                string oldName = Path.GetFileNameWithoutExtension(src);
                string ext = sameFormat ? Path.GetExtension(src) : dstFmt.DefaultExtension;
                string name = oldName;
                if (o.Rename != null)
                {
                    DateTime ts = batchTime;
                    if (o.Rename.DateSource == DateSource.FileModified) ts = File.GetLastWriteTime(src);
                    else if (o.Rename.DateSource == DateSource.CaptureDate) ts = GetCaptureDate(src, o.SvgDensity);
                    name = o.Rename.BuildName(oldName, ts, index);
                    ext = RenameSettings.ApplyCase(ext, o.Rename.Case);
                }
                string target = Path.Combine(o.TargetDirectory, name + ext);

                // two sources resulting in the same name within one batch
                if (produced.Contains(target))
                {
                    int n = 2;
                    string candidate;
                    do { candidate = Path.Combine(o.TargetDirectory, $"{name}_{n++}{ext}"); } while (produced.Contains(candidate));
                    ctx.Warnings.Add(Loc.T("Msg.NameClash", Path.GetFileName(candidate)));
                    target = candidate;
                }
                r.Target = target;
                bool targetIsSource = string.Equals(Path.GetFullPath(target), Path.GetFullPath(src), StringComparison.OrdinalIgnoreCase);

                if (pureCopy && targetIsSource)
                {
                    produced.Add(target);
                    r.Status = ResultStatus.Success;
                    r.Message = Loc.T("Msg.Unchanged");
                    return;
                }

                // ---- overwrite check ----
                if (File.Exists(target))
                {
                    bool allowed;
                    if (overwriteAll.HasValue) allowed = overwriteAll.Value;
                    else
                    {
                        var d = ConfirmOverwrite?.Invoke(target, targetIsSource) ?? OverwriteDecision.No;
                        switch (d)
                        {
                            case OverwriteDecision.YesToAll: overwriteAll = true; allowed = true; break;
                            case OverwriteDecision.NoToAll: overwriteAll = false; allowed = false; break;
                            case OverwriteDecision.Cancel: cancelled = true; throw new OperationCanceledException();
                            default: allowed = d == OverwriteDecision.Yes; break;
                        }
                    }
                    if (!allowed)
                    {
                        r.Status = ResultStatus.Skipped;
                        r.Message = Loc.T("Msg.Skipped");
                        return;
                    }
                }

                // ---- lossless copy when only renaming ----
                if (pureCopy)
                {
                    File.Copy(src, target, true);
                    produced.Add(target);
                    r.Status = ResultStatus.Success;
                    r.Message = Loc.T("Msg.Copied", ImageInfoReader.FormatBytes(new FileInfo(target).Length));
                    return;
                }

                // ---- image pipeline ----
                token.ThrowIfCancellationRequested();
                image = ImageLoader.Load(src, o.SvgDensity);
                uint w0 = image.Width, h0 = image.Height;
                if (o.AutoOrient) image.AutoOrient();

                foreach (var op in job.Operations)
                {
                    token.ThrowIfCancellationRequested();
                    op.Apply(image, ctx);
                }

                if (!o.KeepMetadata) image.Strip();
                ImageEncoder.PrepareForFormat(image, dstFmt, ctx);
                if (!o.KeepMetadata) image.Strip();

                byte[] data = ImageEncoder.EncodeWithLimit(image, dstFmt, o.Quality, maxBytes,
                    resize?.Filter ?? ResizeFilter.Lanczos, ctx);

                if (o.KeepMetadata && dstFmt.Id == "SVG" && image.GetExifProfile() != null)
                    ctx.Warnings.Add(Loc.T("Msg.NoMetaSvg"));

                WriteAtomic(target, data);
                produced.Add(target);

                r.Status = ctx.Warnings.Count > 0 ? ResultStatus.Warning : ResultStatus.Success;
                string summary = Loc.T("Msg.Done", w0, h0, image.Width, image.Height, ImageInfoReader.FormatBytes(data.Length));
                r.Message = ctx.Warnings.Count > 0 ? summary + " – " + string.Join(" ", ctx.Warnings) : summary;
            }
            finally
            {
                image?.Dispose();
            }
        }

        private static void WriteAtomic(string target, byte[] data)
        {
            string tmp = target + ".ip~tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(target)) File.Delete(target);
            File.Move(tmp, target);
        }

        /// <summary>EXIF DateTimeOriginal, else file modification time.</summary>
        public static DateTime GetCaptureDate(string path, double svgDensity)
        {
            try
            {
                using (var img = new MagickImage())
                {
                    img.Ping(path, ImageLoader.ReadSettings(path, svgDensity));
                    var exif = img.GetExifProfile();
                    var v = exif?.GetValue(ExifTag.DateTimeOriginal)?.Value ?? exif?.GetValue(ExifTag.DateTime)?.Value;
                    if (!string.IsNullOrEmpty(v) &&
                        DateTime.TryParseExact(v.Trim('\0', ' '), "yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                        return d;
                }
            }
            catch { /* fall back */ }
            return File.GetLastWriteTime(path);
        }
    }
}
