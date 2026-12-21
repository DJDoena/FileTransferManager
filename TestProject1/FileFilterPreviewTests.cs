using DoenaSoft.AbstractionLayer.IOServices;
using NSubstitute;

namespace DoenaSoft.FileTransferManager;

[TestClass]
public sealed class FileFilterPreviewTests
{
    [TestMethod]
    public void CalculatePreview_CountsOnlyMatchingFilesAndSumsBytes()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var files = new[]
        {
            TestDoubles.CreateFile(ioServices, @"C:\Src\a.mkv", 100),
            TestDoubles.CreateFile(ioServices, @"C:\Src\b.mkv", 250),
        };

        var folder = TestDoubles.CreateFolder(@"C:\Src");

        folder.GetFiles("*.mkv", System.IO.SearchOption.TopDirectoryOnly).Returns(files);

        var preview = Helper.CalculatePreview(folder, "*.mkv", false);

        Assert.IsTrue(preview.IsAvailable);
        Assert.AreEqual(2, preview.FileCount);
        Assert.AreEqual(350L, preview.Bytes);
        Assert.AreEqual("2 files, 350 Byte", preview.Text);
    }

    [TestMethod]
    public void CalculatePreview_WithSubFolders_SearchesAllDirectories()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var files = new[] { TestDoubles.CreateFile(ioServices, @"C:\Src\Sub\a.mkv", 5) };

        var folder = TestDoubles.CreateFolder(@"C:\Src");

        folder.GetFiles("*.mkv", System.IO.SearchOption.AllDirectories).Returns(files);

        var preview = Helper.CalculatePreview(folder, "*.mkv", true);

        Assert.AreEqual(1, preview.FileCount);
        Assert.AreEqual("1 file, 5 Byte", preview.Text);
    }

    [TestMethod]
    public void CalculatePreview_NoMatches_ReportsNoFiles()
    {
        var folder = TestDoubles.CreateFolder(@"C:\Src");

        folder.GetFiles(Arg.Any<string>(), Arg.Any<System.IO.SearchOption>()).Returns(Array.Empty<IFileInfo>());

        var preview = Helper.CalculatePreview(folder, "*.mkv", false);

        Assert.AreEqual(0, preview.FileCount);
        Assert.AreEqual("No matching files found.", preview.Text);
    }

    [TestMethod]
    public void CalculatePreview_WhenIoFails_IsUnavailable()
    {
        var folder = TestDoubles.CreateFolder(@"C:\Src");

        folder.GetFiles(Arg.Any<string>(), Arg.Any<System.IO.SearchOption>())
            .Returns(_ => throw new UnauthorizedAccessException());

        var preview = Helper.CalculatePreview(folder, "*.mkv", false);

        Assert.IsFalse(preview.IsAvailable);
        Assert.AreEqual("Preview not available.", preview.Text);
    }

    [TestMethod]
    public void CalculatePreview_Cancelled_Throws()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var files = new[] { TestDoubles.CreateFile(ioServices, @"C:\Src\a.mkv", 1) };

        var folder = TestDoubles.CreateFolder(@"C:\Src");

        folder.GetFiles(Arg.Any<string>(), Arg.Any<System.IO.SearchOption>()).Returns(files);

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => Helper.CalculatePreview(folder, "*.mkv", false, cancellation.Token));
    }

    [TestMethod]
    public void Previewer_RaisesPreviewForLatestRequestOnly()
    {
        var ioServices = TestDoubles.CreateIOServices();

        var mkv = new[] { TestDoubles.CreateFile(ioServices, @"C:\Src\a.mkv", 10) };
        var mp4 = new[]
        {
            TestDoubles.CreateFile(ioServices, @"C:\Src\a.mp4", 10),
            TestDoubles.CreateFile(ioServices, @"C:\Src\b.mp4", 20),
        };

        var folder = TestDoubles.CreateFolder(@"C:\Src");

        folder.GetFiles("*.mkv", Arg.Any<System.IO.SearchOption>()).Returns(mkv);
        folder.GetFiles("*.mp4", Arg.Any<System.IO.SearchOption>()).Returns(mp4);

        var previews = new System.Collections.Concurrent.ConcurrentQueue<FileFilterPreview>();

        using var received = new ManualResetEventSlim();

        using var previewer = new FileFilterPreviewer(folder, false, preview =>
        {
            previews.Enqueue(preview);

            received.Set();
        }, 50);

        previewer.Request("*.mkv");
        previewer.Request("*.mp4");

        Assert.IsTrue(received.Wait(TimeSpan.FromSeconds(10)), "No preview was raised.");

        Thread.Sleep(200);

        Assert.HasCount(1, previews);
        Assert.IsTrue(previews.TryPeek(out var result));
        Assert.AreEqual(2, result.FileCount);
    }

    [TestMethod]
    public void Previewer_Cancel_SuppressesPendingPreview()
    {
        var folder = TestDoubles.CreateFolder(@"C:\Src");

        var raised = false;

        using var previewer = new FileFilterPreviewer(folder, false, _ => raised = true, 50);

        previewer.Request("*.mkv");
        previewer.Cancel();

        Thread.Sleep(300);

        Assert.IsFalse(raised);
    }
}
