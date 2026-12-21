using System;

namespace DoenaSoft.FileTransferManager;

public sealed class CopyProgress
{
    public long Bytes { get; }

    /// <summary>
    /// The scaled progress value, never greater than <see cref="Maximum"/>.
    /// </summary>
    public int Value { get; }

    /// <summary>
    /// The scaled maximum; shrinks when files are skipped.
    /// </summary>
    public int Maximum { get; }

    public DateTime Start { get; }

    public CopyProgress(long bytes
        , int value
        , int maximum
        , DateTime start)
    {
        this.Bytes = bytes;
        this.Value = value;
        this.Maximum = maximum;
        this.Start = start;
    }
}
