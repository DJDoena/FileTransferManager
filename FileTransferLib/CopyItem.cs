using System;
using System.Collections.Generic;
using DoenaSoft.AbstractionLayer.IOServices;

namespace DoenaSoft.FileTransferManager;

public sealed class CopyItem
{
    public const string DefaultFileFilter = "*.*";

    public IFolderInfo SourceFolder { get; }

    public IFileInfo SourceFile { get; }

    public IFolderInfo TargetFolder { get; }

    /// <summary>
    /// One or more search patterns separated by ';' (e.g. "*.mkv;*.mp4"). Only relevant for folder items.
    /// </summary>
    public string FileFilter { get; }

    public IEnumerable<string> FileFilterPatterns
        => this.FileFilter.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

    public string DisplayText
    {
        get
        {
            var source = this.SourceFolder != null
                ? this.SourceFolder.FullName
                : this.SourceFile.FullName;

            var filter = this.SourceFolder != null && this.FileFilter != DefaultFileFilter
                ? $" [{this.FileFilter}]"
                : string.Empty;

            return $"{source}{filter} → {this.TargetFolder.FullName}";
        }
    }

    public CopyItem(IFolderInfo sourceFolder
        , IFolderInfo targetFolder)
        : this(sourceFolder, targetFolder, DefaultFileFilter)
    {
    }

    public CopyItem(IFolderInfo sourceFolder
        , IFolderInfo targetFolder
        , string fileFilter)
    {
        this.SourceFolder = sourceFolder;
        this.SourceFile = null;
        this.TargetFolder = targetFolder;
        this.FileFilter = string.IsNullOrWhiteSpace(fileFilter)
            ? DefaultFileFilter
            : fileFilter;
    }

    public CopyItem(IFileInfo sourceFile, IFolderInfo targetFolder)
    {
        this.SourceFolder = null;
        this.SourceFile = sourceFile;
        this.TargetFolder = targetFolder;
        this.FileFilter = DefaultFileFilter;
    }

    public override string ToString()
        => this.DisplayText;
}