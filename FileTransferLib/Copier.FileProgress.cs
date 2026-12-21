using System;

namespace DoenaSoft.FileTransferManager;

partial class Copier
{
    /// <summary>
    /// Receives the bytes copied so far for the current file synchronously on the copying thread and forwards them throttled.
    /// </summary>
    private sealed class FileProgress : IProgress<long>
    {
        private readonly Copier _copier;

        private readonly long _bytesBeforeFile;

        private DateTime _lastReport;

        public FileProgress(Copier copier
            , long bytesBeforeFile)
        {
            _copier = copier;
            _bytesBeforeFile = bytesBeforeFile;
            _lastReport = DateTime.UtcNow;
        }

        public void Report(long value)
        {
            _copier._bytes = _bytesBeforeFile + value;

            var now = DateTime.UtcNow;

            if (now - _lastReport >= ProgressInterval)
            {
                _lastReport = now;

                _copier.ReportProgress();
            }
        }
    }
}
