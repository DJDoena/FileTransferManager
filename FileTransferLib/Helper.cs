using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace DoenaSoft.FileTransferManager;

public static class Helper
{
    public static IEnumerable<CopyItem> AddFolder(CopyItem sourceFolderItem
        , bool withSubFolders)
    {
        var option = withSubFolders
            ? System.IO.SearchOption.AllDirectories
            : System.IO.SearchOption.TopDirectoryOnly;

        var files = GetFiles(sourceFolderItem, option);

        var result = files
            .Select(file => AddFolderFile(sourceFolderItem, file))
            .ToList();

        return result;
    }

    public static FileFilterPreview CalculatePreview(IFolderInfo folder
        , string fileFilter
        , bool withSubFolders
        , CancellationToken cancellationToken = default)
    {
        try
        {
            var option = withSubFolders
                ? System.IO.SearchOption.AllDirectories
                : System.IO.SearchOption.TopDirectoryOnly;

            var files = GetFiles(new CopyItem(folder, folder, fileFilter), option, cancellationToken);

            var preview = new FileFilterPreview(files.Count(), files.Sum(file => file.Length));

            return preview;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return FileFilterPreview.Unavailable;
        }
    }

    private static IEnumerable<IFileInfo> GetFiles(CopyItem folderItem
        , System.IO.SearchOption option
        , CancellationToken cancellationToken = default)
    {
        var files = new Dictionary<string, IFileInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (var pattern in folderItem.FileFilterPatterns)
        {
            foreach (var file in folderItem.SourceFolder.GetFiles(pattern, option))
            {
                cancellationToken.ThrowIfCancellationRequested();

                files[file.FullName] = file;
            }
        }

        return files.Values;
    }

    private static CopyItem AddFolderFile(CopyItem sourceFolderItem
        , IFileInfo sourceFile)
    {
        var sourceFolderBase = sourceFolderItem.SourceFolder.Parent; //SourceFolder can never be the drive letter

        var relativeSourcePath = sourceFile.Folder.FullName.Substring(sourceFolderBase.FullName.Length)
            .TrimStart(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);

        var ioServices = sourceFile.IOServices;

        var targetPath = ioServices.GetFolder(ioServices.Path.Combine(sourceFolderItem.TargetFolder.FullName, relativeSourcePath));

        return new CopyItem(sourceFile, targetPath);
    }

    public static long CalculateBytes(IEnumerable<CopyItem> copyItems, bool withSubFolders)
    {
        try
        {
            long bytes = 0;

            foreach (var item in copyItems)
            {
                if (item.SourceFolder?.Exists == true)
                {
                    var option = withSubFolders
                        ? System.IO.SearchOption.AllDirectories
                        : System.IO.SearchOption.TopDirectoryOnly;

                    var files = GetFiles(item, option);

                    foreach (var file in files)
                    {
                        bytes += file.Length;
                    }
                }
                else if (item.SourceFile?.Exists == true)
                {
                    bytes += item.SourceFile.Length;
                }
            }

            return bytes;
        }
        catch
        {
            return -1;
        }
    }

    public static string FormatBytes(long bytes)
    {
        decimal? roundBytes;
        string bytesPower;
        if (bytes < 0)
        {
            roundBytes = null;
            bytesPower = "? Byte";
        }
        else if (bytes / Math.Pow(2, 40) > 1)
        {
            roundBytes = Math.Round(bytes / (decimal)Math.Pow(2, 40), 1, MidpointRounding.AwayFromZero);
            bytesPower = " TiB";
        }
        else if (bytes / Math.Pow(2, 30) > 1)
        {
            roundBytes = Math.Round(bytes / (decimal)(Math.Pow(2, 30)), 1, MidpointRounding.AwayFromZero);
            bytesPower = " GiB";
        }
        else if (bytes / Math.Pow(2, 20) > 1)
        {
            roundBytes = Math.Round(bytes / (decimal)(Math.Pow(2, 20)), 1, MidpointRounding.AwayFromZero);
            bytesPower = " MiB";
        }
        else if (bytes / Math.Pow(2, 10) > 1)
        {
            roundBytes = Math.Round(bytes / (decimal)(Math.Pow(2, 10)), 1, MidpointRounding.AwayFromZero);
            bytesPower = " KiB";
        }
        else
        {
            roundBytes = bytes;
            bytesPower = " Byte";
        }

        return $"{roundBytes}{bytesPower}";
    }

    public static string FormatRemainingTime(long bytes
        , DateTime start
        , int progressMax
        , int progressValue)
    {
        var span = DateTime.UtcNow.Subtract(start);

        var completeTimeTicks = (decimal)progressMax / progressValue * span.Ticks;

        var remainingTime = new TimeSpan(Convert.ToInt64(completeTimeTicks) - span.Ticks);

        var speed = bytes * 1000m / (decimal)span.TotalMilliseconds;

        var speedText = $" ({FormatBytes(Convert.ToInt64(speed))}/s)";

        string text;
        if (remainingTime.Hours > 0)
        {
            var minutes = remainingTime.Minutes;

            if (remainingTime.Seconds > 30)
            {
                minutes++;
            }

            text = $"est. {remainingTime.Hours} hours, {minutes} minutes remaining{speedText}";
        }
        else if (remainingTime.Minutes > 0)
        {
            text = $"est. {remainingTime.Minutes} minutes, {remainingTime.Seconds} seconds remaining{speedText}";
        }
        else
        {
            text = $"est. {remainingTime.Seconds} seconds remaining{speedText}";
        }

        return text;
    }

    public static (long bytes, long divider) CheckDriveSize(IEnumerable<CopyItem> items
        , IMainWindowView view
        , IIOServices ioServices)
    {
        var driveGroups = items
            .GroupBy(item => item.TargetFolder.Root.Name.Substring(0, 1))
            .ToList();

        var bytes = new Dictionary<string, long>(driveGroups.Count);

        foreach (var driveGroup in driveGroups)
        {
            long driveBytes = 0;

            foreach (var item in driveGroup)
            {
                driveBytes += item.SourceFile.Length;
            }

            var drive = ioServices.GetDrive(driveGroup.Key);

            if (drive.AvailableFreeSpace <= driveBytes)
            {
                view.ShowMessageBox($"Target is Full!{Environment.NewLine}Available: {FormatBytes(drive.AvailableFreeSpace)}{Environment.NewLine}Needed: {FormatBytes(driveBytes)}"
                    , "Target Full", MessageButtons.OK, MessageIcon.Warning);

                return (-1, 1);
            }

            bytes.Add(driveGroup.Key, driveBytes);
        }

        var allBytes = bytes.Sum(kvp => kvp.Value);

        long divider;
        if (allBytes >= Math.Pow(2, 40) * 2)
        {
            divider = 1000000;
        }
        else if (allBytes >= Math.Pow(2, 30) * 2)
        {
            divider = 1000;
        }
        else
        {
            divider = 1;
        }

        return (allBytes, divider);
    }
}