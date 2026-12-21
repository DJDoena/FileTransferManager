namespace DoenaSoft.FileTransferManager;

[TestClass]
public sealed class CopyItemTests
{
    [TestMethod]
    public void FolderItem_WithoutFilter_UsesDefaultFilter()
    {
        var item = new CopyItem(TestDoubles.CreateFolder(@"C:\Src"), TestDoubles.CreateFolder(@"D:\Dst"));

        Assert.AreEqual(CopyItem.DefaultFileFilter, item.FileFilter);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void FolderItem_WithBlankFilter_UsesDefaultFilter(string filter)
    {
        var item = new CopyItem(TestDoubles.CreateFolder(@"C:\Src"), TestDoubles.CreateFolder(@"D:\Dst"), filter);

        Assert.AreEqual(CopyItem.DefaultFileFilter, item.FileFilter);
    }

    [TestMethod]
    public void FileFilterPatterns_SplitsOnSemicolon()
    {
        var item = new CopyItem(TestDoubles.CreateFolder(@"C:\Src"), TestDoubles.CreateFolder(@"D:\Dst"), "*.mkv;*.mp4");

        CollectionAssert.AreEqual(new[] { "*.mkv", "*.mp4" }, item.FileFilterPatterns.ToArray());
    }

    [TestMethod]
    public void DisplayText_FolderWithCustomFilter_ShowsFilter()
    {
        var item = new CopyItem(TestDoubles.CreateFolder(@"C:\Src"), TestDoubles.CreateFolder(@"D:\Dst"), "*.mkv");

        Assert.AreEqual("C:\\Src [*.mkv] \u2192 D:\\Dst", item.DisplayText);
    }

    [TestMethod]
    public void DisplayText_FolderWithDefaultFilter_HidesFilter()
    {
        var item = new CopyItem(TestDoubles.CreateFolder(@"C:\Src"), TestDoubles.CreateFolder(@"D:\Dst"));

        Assert.AreEqual("C:\\Src \u2192 D:\\Dst", item.DisplayText);
    }

    [TestMethod]
    public void DisplayText_File_ShowsFileAndTarget()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var item = new CopyItem(TestDoubles.CreateFile(ioServices, @"C:\Src\a.mkv"), TestDoubles.CreateFolder(@"D:\Dst"));

        Assert.AreEqual("C:\\Src\\a.mkv \u2192 D:\\Dst", item.ToString());
    }
}
