using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;

namespace DoenaSoft.FileTransferManager;

public sealed class MainWindowController
{
    private readonly IIOServices _ioServices;

    private readonly IUIServices _uiServices;

    private readonly IFileFilterPrompt _fileFilterPrompt;

    private IFolderInfo _selectedSourcePath;

    private IFolderInfo _selectedTargetPath;

    public MainWindowController(IIOServices ioServices
        , IUIServices uiServices
        , IFileFilterPrompt fileFilterPrompt)
    {
        _ioServices = ioServices ?? throw new ArgumentNullException(nameof(ioServices));
        _uiServices = uiServices ?? throw new ArgumentNullException(nameof(uiServices));
        _fileFilterPrompt = fileFilterPrompt ?? throw new ArgumentNullException(nameof(fileFilterPrompt));
    }

    public IFolderInfo SelectedSourcePath
        => _selectedSourcePath;

    public IFolderInfo SelectedTargetPath
        => _selectedTargetPath;

    /// <summary>
    /// The last selected source folder, or null if there is none or it does not exist anymore.
    /// </summary>
    public string ExistingSelectedSourcePath
        => this.GetExistingPath(_selectedSourcePath);

    public static bool IsOnLetterDrive(string selectedPath)
        => Regex.IsMatch(selectedPath, @"^[a-zA-Z]:\\", RegexOptions.IgnoreCase);

    public static bool TryNormalizeFileFilter(string input
        , out string fileFilter)
    {
        var patterns = (input ?? string.Empty)
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries)
            .Select(pattern => pattern.Trim())
            .Where(pattern => pattern.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var invalidChars = Path.GetInvalidFileNameChars()
            .Where(c => c != '*' && c != '?')
            .ToArray();

        if (patterns.Any(pattern => pattern.IndexOfAny(invalidChars) >= 0))
        {
            fileFilter = null;

            return false;
        }

        fileFilter = patterns.Count > 0
            ? string.Join(";", patterns)
            : CopyItem.DefaultFileFilter;

        return true;
    }

    public bool TryCreateCopyItemFromFolder(string selectedPath
        , bool withSubFolders
        , out CopyItem item)
    {
        item = null;

        if (!IsOnLetterDrive(selectedPath))
        {
            return false;
        }

        var selectedFolder = _ioServices.GetFolder(selectedPath);

        if (selectedFolder.FullName.Equals(selectedFolder.Root.FullName))
        {
            return false;
        }

        if (!_fileFilterPrompt.TryGetFileFilter(selectedFolder, withSubFolders, out var fileFilter))
        {
            return false;
        }

        if (!this.ShowTargetDialog(out var targetFolder))
        {
            return false;
        }

        item = new CopyItem(selectedFolder, targetFolder, fileFilter);

        _selectedSourcePath = selectedFolder;

        return true;
    }

    public bool TryCreateCopyItemsFromFiles(string[] fileNames
        , out List<CopyItem> items)
    {
        items = null;

        if (fileNames == null || fileNames.Length == 0)
        {
            return false;
        }

        var first = fileNames[0];

        if (!IsOnLetterDrive(first))
        {
            return false;
        }

        if (!this.ShowTargetDialog(out var targetFolder))
        {
            return false;
        }

        items = new List<CopyItem>(fileNames.Length);

        foreach (var fileName in fileNames)
        {
            var sourceFile = _ioServices.GetFile(fileName);

            items.Add(new CopyItem(sourceFile, targetFolder));
        }

        _selectedSourcePath = _ioServices.GetFile(first).Folder;

        return true;
    }

    public List<CopyItem> ReadImportList(string fileName)
    {
        var items = new List<CopyItem>();

        var lines = _ioServices.File.ReadAllLines(fileName, Encoding.GetEncoding(1252));

        foreach (var line in lines)
        {
            var itemParts = line.Split(';');

            // the optional third part is a file filter for folders
            if (itemParts.Length != 2 && itemParts.Length != 3)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(itemParts[0]) || string.IsNullOrWhiteSpace(itemParts[1]))
            {
                continue;
            }

            if (!TryNormalizeFileFilter(itemParts.Length == 3 ? itemParts[2] : null, out var fileFilter))
            {
                continue;
            }

            var targetFolder = _ioServices.GetFolder(itemParts[1]);

            var sourceFolder = _ioServices.GetFolder(itemParts[0]);

            if (sourceFolder.Exists)
            {
                items.Add(new CopyItem(sourceFolder, targetFolder, fileFilter));

                continue;
            }

            var sourceFile = _ioServices.GetFile(itemParts[0]);

            if (sourceFile.Exists)
            {
                items.Add(new CopyItem(sourceFile, targetFolder));
            }
        }

        return items;
    }

    private string GetExistingPath(IFolderInfo folder)
    {
        // a fresh lookup, because the folder may have been deleted since it was selected
        var existingPath = folder != null && _ioServices.GetFolder(folder.FullName).Exists
            ? folder.FullName
            : null;

        return existingPath;
    }

    private bool ShowTargetDialog(out IFolderInfo targetFolder)
    {
        var options = new FolderBrowserDialogOptions()
        {
            ShowNewFolderButton = true,
            Description = "Select Target Folder to Copy",
            SelectedPath = this.GetExistingPath(_selectedTargetPath),
            RootFolder = Environment.SpecialFolder.MyComputer
        };

        if (_uiServices.ShowFolderBrowserDialog(options, out var selectedFolder))
        {
            targetFolder = _ioServices.GetFolder(selectedFolder);

            _selectedTargetPath = targetFolder;

            return true;
        }

        targetFolder = null;

        return false;
    }
}
