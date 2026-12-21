using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;
using NSubstitute;

namespace DoenaSoft.FileTransferManager;

[TestClass]
public sealed class HelperTests
{
    [TestMethod]
    [DataRow(-1L, "? Byte")]
    [DataRow(0L, "0 Byte")]
    [DataRow(512L, "512 Byte")]
    [DataRow(1536L, "1.5 KiB")]
    [DataRow(1572864L, "1.5 MiB")]
    [DataRow(2684354560L, "2.5 GiB")]
    public void FormatBytes_ReturnsHumanReadableText(long bytes
        , string expected)
    {
        var originalCulture = System.Threading.Thread.CurrentThread.CurrentCulture;

        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

            Assert.AreEqual(expected, Helper.FormatBytes(bytes));
        }
        finally
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = originalCulture;
        }
    }

    [TestMethod]
    public void FormatRemainingTime_Seconds()
    {
        var text = Helper.FormatRemainingTime(1000, DateTime.UtcNow.AddSeconds(-10), 100, 50);

        StringAssert.StartsWith(text, "est.");
        StringAssert.Contains(text, "seconds remaining");
        StringAssert.Contains(text, "/s)");
    }

    [TestMethod]
    public void FormatRemainingTime_Minutes()
    {
        var text = Helper.FormatRemainingTime(1000, DateTime.UtcNow.AddMinutes(-5), 100, 50);

        StringAssert.StartsWith(text, "est. 5 minutes");
    }

    [TestMethod]
    public void FormatRemainingTime_Hours()
    {
        var text = Helper.FormatRemainingTime(1000, DateTime.UtcNow.AddHours(-2), 100, 50);

        StringAssert.StartsWith(text, "est. 2 hours");
    }

    [TestMethod]
    public void AddFolder_WithoutSubFolders_AppliesAllPatternsAndSearchesTopDirectoryOnly()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var mkv = TestDoubles.CreateFile(ioServices, @"C:\Src\Movies\a.mkv");
        var mp4 = TestDoubles.CreateFile(ioServices, @"C:\Src\Movies\b.mp4");

        var source = TestDoubles.CreateFolder(@"C:\Src\Movies");

        source.GetFiles("*.mkv", System.IO.SearchOption.TopDirectoryOnly).Returns(new[] { mkv });
        source.GetFiles("*.mp4", System.IO.SearchOption.TopDirectoryOnly).Returns(new[] { mp4 });

        var item = new CopyItem(source, TestDoubles.CreateFolder(@"D:\Dst"), "*.mkv;*.mp4");

        var result = Helper.AddFolder(item, false).ToList();

        Assert.HasCount(2, result);
        Assert.AreSame(mkv, result[0].SourceFile);
        Assert.AreEqual(@"D:\Dst\Movies", result[0].TargetFolder.FullName);
        Assert.AreSame(mp4, result[1].SourceFile);
    }

    [TestMethod]
    public void AddFolder_WithSubFolders_KeepsRelativeStructure()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var nested = TestDoubles.CreateFile(ioServices, @"C:\Src\Movies\Sub\a.mkv");

        var source = TestDoubles.CreateFolder(@"C:\Src\Movies");

        source.GetFiles("*.mkv", System.IO.SearchOption.AllDirectories).Returns(new[] { nested });

        var item = new CopyItem(source, TestDoubles.CreateFolder(@"D:\Dst"), "*.mkv");

        var result = Helper.AddFolder(item, true).ToList();

        Assert.HasCount(1, result);
        Assert.AreEqual(@"D:\Dst\Movies\Sub", result[0].TargetFolder.FullName);
    }

    [TestMethod]
    public void AddFolder_FileMatchedByTwoPatterns_IsReturnedOnce()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var file = TestDoubles.CreateFile(ioServices, @"C:\Src\Movies\a.mkv");

        var source = TestDoubles.CreateFolder(@"C:\Src\Movies");

        source.GetFiles(Arg.Any<string>(), Arg.Any<System.IO.SearchOption>()).Returns(new[] { file });

        var item = new CopyItem(source, TestDoubles.CreateFolder(@"D:\Dst"), "*.mkv;a.*");

        var result = Helper.AddFolder(item, false).ToList();

        Assert.HasCount(1, result);
    }

    [TestMethod]
    public void CalculateBytes_SumsFilteredFolderFilesAndSingleFiles()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var source = TestDoubles.CreateFolder(@"C:\Src\Movies");

        var files = new[]
        {
            TestDoubles.CreateFile(ioServices, @"C:\Src\Movies\a.mkv", 100),
            TestDoubles.CreateFile(ioServices, @"C:\Src\Movies\Sub\b.mkv", 200),
        };

        source.GetFiles("*.mkv", System.IO.SearchOption.AllDirectories).Returns(files);

        var items = new[]
        {
            new CopyItem(source, TestDoubles.CreateFolder(@"D:\Dst"), "*.mkv"),
            new CopyItem(TestDoubles.CreateFile(ioServices, @"C:\Other\c.txt", 7), TestDoubles.CreateFolder(@"D:\Dst")),
        };

        Assert.AreEqual(307L, Helper.CalculateBytes(items, true));
    }

    [TestMethod]
    public void CalculateBytes_WhenIoFails_ReturnsMinusOne()
    {
        var source = TestDoubles.CreateFolder(@"C:\Src");

        source.GetFiles(Arg.Any<string>(), Arg.Any<System.IO.SearchOption>())
            .Returns(_ => throw new System.IO.IOException());

        var items = new[] { new CopyItem(source, TestDoubles.CreateFolder(@"D:\Dst")) };

        Assert.AreEqual(-1L, Helper.CalculateBytes(items, false));
    }

    [TestMethod]
    public void CheckDriveSize_TargetFull_ShowsWarningAndReturnsMinusOne()
    {
        var ioServices = TestDoubles.CreateIOServices();
        var view = Substitute.For<IMainWindowView>();

        var drive = Substitute.For<IDriveInfo>();

        drive.AvailableFreeSpace.Returns(50L);

        ioServices.GetDrive("D").Returns(drive);

        var items = new[] { CreateFileItem(ioServices, 100) };

        var (bytes, divider) = Helper.CheckDriveSize(items, view, ioServices);

        Assert.AreEqual(-1L, bytes);
        Assert.AreEqual(1L, divider);

        view.Received(1).ShowMessageBox(Arg.Any<string>(), "Target Full", MessageButtons.OK, MessageIcon.Warning);
    }

    [TestMethod]
    public void CheckDriveSize_EnoughSpace_ReturnsTotalBytes()
    {
        var ioServices = TestDoubles.CreateIOServices();
        var view = Substitute.For<IMainWindowView>();

        var drive = Substitute.For<IDriveInfo>();

        drive.AvailableFreeSpace.Returns(long.MaxValue);

        ioServices.GetDrive("D").Returns(drive);

        var items = new[] { CreateFileItem(ioServices, 100), CreateFileItem(ioServices, 23) };

        var (bytes, divider) = Helper.CheckDriveSize(items, view, ioServices);

        Assert.AreEqual(123L, bytes);
        Assert.AreEqual(1L, divider);

        view.DidNotReceiveWithAnyArgs().ShowMessageBox(default, default, default, default);
    }

    [TestMethod]
    public void CheckDriveSize_LargeCopy_ScalesDivider()
    {
        var ioServices = TestDoubles.CreateIOServices();
        var view = Substitute.For<IMainWindowView>();

        var drive = Substitute.For<IDriveInfo>();

        drive.AvailableFreeSpace.Returns(long.MaxValue);

        ioServices.GetDrive("D").Returns(drive);

        var items = new[] { CreateFileItem(ioServices, 3L * 1024 * 1024 * 1024) };

        var (_, divider) = Helper.CheckDriveSize(items, view, ioServices);

        Assert.AreEqual(1000L, divider);
    }

    private static CopyItem CreateFileItem(IIOServices ioServices
        , long length)
    {
        var item = new CopyItem(TestDoubles.CreateFile(ioServices, @"C:\Src\a.bin", length), TestDoubles.CreateFolder(@"D:\Dst"));

        return item;
    }
}
