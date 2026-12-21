namespace DoenaSoft.FileTransferManager;

public sealed class FileFilterPreview
{
    public static readonly FileFilterPreview Unavailable;

    public bool IsAvailable { get; }

    public int FileCount { get; }

    public long Bytes { get; }

    public string Text
    {
        get
        {
            string text;
            if (!this.IsAvailable)
            {
                text = "Preview not available.";
            }
            else if (this.FileCount == 0)
            {
                text = "No matching files found.";
            }
            else
            {
                var noun = this.FileCount == 1
                    ? "file"
                    : "files";

                text = $"{this.FileCount} {noun}, {Helper.FormatBytes(this.Bytes)}";
            }

            return text;
        }
    }

    static FileFilterPreview()
    {
        Unavailable = new FileFilterPreview(false
            , 0
            , 0);
    }

    public FileFilterPreview(int fileCount
        , long bytes)
        : this(true, fileCount, bytes)
    {
    }

    private FileFilterPreview(bool isAvailable
        , int fileCount
        , long bytes)
    {
        this.IsAvailable = isAvailable;
        this.FileCount = fileCount;
        this.Bytes = bytes;
    }
}
