using System.Text;
using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;
using NSubstitute;

namespace DoenaSoft.FileTransferManager;

[TestClass]
public sealed class MainWindowControllerTests
{
    private IIOServices _ioServices;

    private IUIServices _uiServices;

    private IFileFilterPrompt _fileFilterPrompt;

    private MainWindowController _controller;

    [TestInitialize]
    public void Initialize()
    {
        _ioServices = TestDoubles.CreateIOServices();
        _uiServices = Substitute.For<IUIServices>();
        _fileFilterPrompt = Substitute.For<IFileFilterPrompt>();

        _controller = new MainWindowController(_ioServices, _uiServices, _fileFilterPrompt);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new MainWindowController(null, _uiServices, _fileFilterPrompt));
        Assert.Throws<ArgumentNullException>(() => new MainWindowController(_ioServices, null, _fileFilterPrompt));
        Assert.Throws<ArgumentNullException>(() => new MainWindowController(_ioServices, _uiServices, null));
    }

    [TestMethod]
    [DataRow(@"C:\Folder", true)]
    [DataRow(@"d:\", true)]
    [DataRow(@"\\server\share", false)]
    [DataRow(@"C:", false)]
    [DataRow("relative", false)]
    public void IsOnLetterDrive_DetectsDriveLetters(string path
        , bool expected)
    {
        Assert.AreEqual(expected, MainWindowController.IsOnLetterDrive(path));
    }

    [TestMethod]
    [DataRow(null, "*.*")]
    [DataRow("", "*.*")]
    [DataRow("  ", "*.*")]
    [DataRow("*.mkv", "*.mkv")]
    [DataRow("*.mkv, *.MP4 ;*.mkv", "*.mkv;*.MP4")]
    [DataRow("a,b;c", "a;b;c")]
    [DataRow("movie?.mkv", "movie?.mkv")]
    public void TryNormalizeFileFilter_ValidInput_IsNormalized(string input
        , string expected)
    {
        var success = MainWindowController.TryNormalizeFileFilter(input, out var filter);

        Assert.IsTrue(success);
        Assert.AreEqual(expected, filter);
    }

    [TestMethod]
    [DataRow("a<b")]
    [DataRow(@"sub\*.mkv")]
    [DataRow("*.mkv;a|b")]
    public void TryNormalizeFileFilter_InvalidCharacters_Fails(string input)
    {
        var success = MainWindowController.TryNormalizeFileFilter(input, out var filter);

        Assert.IsFalse(success);
        Assert.IsNull(filter);
    }

    [TestMethod]
    public void TryCreateCopyItemFromFolder_NotOnLetterDrive_DoesNotAskAnything()
    {
        var success = _controller.TryCreateCopyItemFromFolder(@"\\server\share\x", false, out var item);

        Assert.IsFalse(success);
        Assert.IsNull(item);

        AssertFilterPromptNotShown();
    }

    [TestMethod]
    public void TryCreateCopyItemFromFolder_DriveRoot_IsRejected()
    {
        var success = _controller.TryCreateCopyItemFromFolder(@"C:\", false, out var item);

        Assert.IsFalse(success);
        Assert.IsNull(item);

        AssertFilterPromptNotShown();
    }

    [TestMethod]
    public void TryCreateCopyItemFromFolder_FilterPromptCancelled_DoesNotShowTargetDialog()
    {
        SetupFilterPrompt(false, null);

        var success = _controller.TryCreateCopyItemFromFolder(@"C:\Src", false, out var item);

        Assert.IsFalse(success);
        Assert.IsNull(item);

        string target;
        _uiServices.DidNotReceive().ShowFolderBrowserDialog(Arg.Any<FolderBrowserDialogOptions>(), out target);
    }

    [TestMethod]
    public void TryCreateCopyItemFromFolder_TargetDialogCancelled_ReturnsFalse()
    {
        SetupFilterPrompt(true, "*.mkv");
        SetupTargetDialog(false, null);

        var success = _controller.TryCreateCopyItemFromFolder(@"C:\Src", false, out var item);

        Assert.IsFalse(success);
        Assert.IsNull(item);
        Assert.IsNull(_controller.SelectedSourcePath);
    }

    [TestMethod]
    public void TryCreateCopyItemFromFolder_Confirmed_CreatesItemWithFilter()
    {
        SetupFilterPrompt(true, "*.mkv");
        SetupTargetDialog(true, @"D:\Dst");

        var success = _controller.TryCreateCopyItemFromFolder(@"C:\Src", true, out var item);

        Assert.IsTrue(success);
        Assert.AreEqual(@"C:\Src", item.SourceFolder.FullName);
        Assert.AreEqual(@"D:\Dst", item.TargetFolder.FullName);
        Assert.AreEqual("*.mkv", item.FileFilter);
        Assert.AreEqual(@"C:\Src", _controller.SelectedSourcePath.FullName);
        Assert.AreEqual(@"D:\Dst", _controller.SelectedTargetPath.FullName);

        string filter;
        _fileFilterPrompt.Received(1).TryGetFileFilter(Arg.Is<IFolderInfo>(folder => folder.FullName == @"C:\Src"), true, out filter);
    }

    [TestMethod]
    public void ExistingSelectedSourcePath_NothingSelected_IsNull()
    {
        Assert.IsNull(_controller.ExistingSelectedSourcePath);
    }

    [TestMethod]
    public void ExistingSelectedSourcePath_SelectedFolderStillExists_ReturnsPath()
    {
        SetupFilterPrompt(true, "*.*");
        SetupTargetDialog(true, @"D:\Dst");

        _controller.TryCreateCopyItemFromFolder(@"C:\Src", false, out _);

        Assert.AreEqual(@"C:\Src", _controller.ExistingSelectedSourcePath);
    }

    [TestMethod]
    public void ExistingSelectedSourcePath_SelectedFolderWasDeleted_IsNull()
    {
        SetupFilterPrompt(true, "*.*");
        SetupTargetDialog(true, @"D:\Dst");

        _controller.TryCreateCopyItemFromFolder(@"C:\Src", false, out _);

        _ioServices.GetFolder(Arg.Any<string>())
            .Returns(callInfo => TestDoubles.CreateFolder(callInfo.Arg<string>(), false));

        Assert.IsNull(_controller.ExistingSelectedSourcePath);
    }

    [TestMethod]
    public void TargetDialog_PreselectsLastTargetOnlyIfItStillExists()
    {
        var shownOptions = new List<FolderBrowserDialogOptions>();

        _uiServices.ShowFolderBrowserDialog(Arg.Do<FolderBrowserDialogOptions>(shownOptions.Add), out Arg.Any<string>())
            .Returns(callInfo =>
            {
                callInfo[1] = @"D:\Dst";

                return true;
            });

        _controller.TryCreateCopyItemsFromFiles([@"C:\Src\a.txt"], out _);

        _ioServices.GetFile(Arg.Any<string>())
            .Returns(callInfo => TestDoubles.CreateFile(_ioServices, callInfo.Arg<string>()));

        _controller.TryCreateCopyItemsFromFiles([@"C:\Src\a.txt"], out _);

        _ioServices.GetFolder(Arg.Any<string>())
            .Returns(callInfo => TestDoubles.CreateFolder(callInfo.Arg<string>(), false));

        _controller.TryCreateCopyItemsFromFiles([@"C:\Src\a.txt"], out _);

        Assert.HasCount(3, shownOptions);
        Assert.IsNull(shownOptions[0].SelectedPath);
        Assert.AreEqual(@"D:\Dst", shownOptions[1].SelectedPath);
        Assert.IsNull(shownOptions[2].SelectedPath);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(new string[0])]
    public void TryCreateCopyItemsFromFiles_NothingSelected_ReturnsFalse(string[] fileNames)
    {
        var success = _controller.TryCreateCopyItemsFromFiles(fileNames, out var items);

        Assert.IsFalse(success);
        Assert.IsNull(items);
    }

    [TestMethod]
    public void TryCreateCopyItemsFromFiles_NotOnLetterDrive_ReturnsFalse()
    {
        var success = _controller.TryCreateCopyItemsFromFiles([@"\\server\share\a.txt"], out var items);

        Assert.IsFalse(success);
        Assert.IsNull(items);
    }

    [TestMethod]
    public void TryCreateCopyItemsFromFiles_TargetDialogCancelled_ReturnsFalse()
    {
        SetupTargetDialog(false, null);

        var success = _controller.TryCreateCopyItemsFromFiles([@"C:\Src\a.txt"], out var items);

        Assert.IsFalse(success);
        Assert.IsNull(items);
    }

    [TestMethod]
    public void TryCreateCopyItemsFromFiles_Confirmed_CreatesOneItemPerFile()
    {
        SetupTargetDialog(true, @"D:\Dst");

        _ioServices.GetFile(Arg.Any<string>())
            .Returns(callInfo => TestDoubles.CreateFile(_ioServices, callInfo.Arg<string>()));

        var success = _controller.TryCreateCopyItemsFromFiles([@"C:\Src\a.txt", @"C:\Src\b.txt"], out var items);

        Assert.IsTrue(success);
        Assert.HasCount(2, items);
        Assert.AreEqual(@"C:\Src\a.txt", items[0].SourceFile.FullName);
        Assert.AreEqual(@"D:\Dst", items[1].TargetFolder.FullName);
        Assert.AreEqual(@"C:\Src", _controller.SelectedSourcePath.FullName);

        AssertFilterPromptNotShown();
    }

    [TestMethod]
    public void ReadImportList_ParsesFoldersFilesFiltersAndSkipsInvalidLines()
    {
        const string listFile = @"C:\Lists\list.txt";
        const string sourceFolder = @"C:\Src\folder";
        const string sourceFile = @"C:\Src\file.txt";

        _ioServices.GetFolder(Arg.Any<string>())
            .Returns(callInfo => TestDoubles.CreateFolder(callInfo.Arg<string>(), callInfo.Arg<string>() == sourceFolder));

        _ioServices.GetFile(Arg.Any<string>())
            .Returns(callInfo => TestDoubles.CreateFile(_ioServices, callInfo.Arg<string>(), 0, callInfo.Arg<string>() == sourceFile));

        var lines = new[]
        {
            $@"{sourceFolder};D:\Dst;*.mkv, *.mp4",
            $@"{sourceFolder};D:\Dst2",
            $@"{sourceFile};D:\Dst3",
            @"C:\Src\missing;D:\Dst4",
            $@"{sourceFolder};D:\Dst5;a|b",
            ";D:\\Dst6",
            "no separator",
        };

        _ioServices.File.ReadAllLines(listFile, Arg.Is<Encoding>(encoding => encoding.CodePage == 1252)).Returns(lines);

        var items = _controller.ReadImportList(listFile);

        Assert.HasCount(3, items);
        Assert.AreEqual("*.mkv;*.mp4", items[0].FileFilter);
        Assert.AreEqual(CopyItem.DefaultFileFilter, items[1].FileFilter);
        Assert.AreEqual(sourceFile, items[2].SourceFile.FullName);
        Assert.AreEqual(@"D:\Dst3", items[2].TargetFolder.FullName);
    }

    private void AssertFilterPromptNotShown()
    {
        string filter;
        _fileFilterPrompt.DidNotReceive().TryGetFileFilter(Arg.Any<IFolderInfo>(), Arg.Any<bool>(), out filter);
    }

    private void SetupFilterPrompt(bool result
        , string filter)
    {
        _fileFilterPrompt.TryGetFileFilter(Arg.Any<IFolderInfo>(), Arg.Any<bool>(), out Arg.Any<string>())
            .Returns(callInfo =>
            {
                callInfo[2] = filter;

                return result;
            });
    }

    private void SetupTargetDialog(bool result
        , string selectedPath)
    {
        _uiServices.ShowFolderBrowserDialog(Arg.Any<FolderBrowserDialogOptions>(), out Arg.Any<string>())
            .Returns(callInfo =>
            {
                callInfo[1] = selectedPath;

                return result;
            });
    }
}
