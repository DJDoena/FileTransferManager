using DoenaSoft.AbstractionLayer.IOServices;

namespace DoenaSoft.FileTransferManager;

public interface IFileFilterPrompt
{
    /// <summary>
    /// Asks the user for a file filter for the selected folder and may show a live preview of the matching files
    /// (see <see cref="FileFilterPreviewer"/>).
    /// Returns false if the user cancelled; otherwise <paramref name="fileFilter"/> is already normalized.
    /// </summary>
    bool TryGetFileFilter(IFolderInfo folder
        , bool withSubFolders
        , out string fileFilter);
}
