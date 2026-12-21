using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;
using NSubstitute;

namespace DoenaSoft.FileTransferManager;

[TestClass]
public sealed class CopierTests
{
    private IIOServices _ioServices;

    private IMainWindowView _view;

    private CollectingProgress _progress;

    [TestInitialize]
    public void Initialize()
    {
        _ioServices = TestDoubles.CreateIOServices();
        _view = Substitute.For<IMainWindowView>();
        _progress = new CollectingProgress();
    }

    [TestMethod]
    public async Task RunAsync_CopiesAllFilesAndReportsProgressWithoutAnyUi()
    {
        var items = new[]
        {
            CreateItem(@"C:\Src\a.bin", 10, targetExists: false),
            CreateItem(@"C:\Src\b.bin", 20, targetExists: false),
        };

        await RunToCompletion(items, OverwriteMode.Ask);

        _ioServices.File.Received(1).Copy(@"C:\Src\a.bin", @"D:\Dst\a.bin", true);
        _ioServices.File.Received(1).Copy(@"C:\Src\b.bin", @"D:\Dst\b.bin", true);

        CollectionAssert.AreEqual(new[] { 10, 30 }, _progress.Reports.Select(report => report.Value).ToArray());
        Assert.IsTrue(_progress.Reports.All(report => report.Maximum == 30));
        _view.DidNotReceiveWithAnyArgs().ShowMessageBox(default, default, default, default);
    }

    [TestMethod]
    public async Task RunAsync_CreatesMissingTargetFolder()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: false, targetFolderExists: false);

        await RunToCompletion([item], OverwriteMode.Always);

        item.TargetFolder.Received(1).Create();
    }

    [TestMethod]
    public async Task RunAsync_ExistingTargetWithNever_SkipsFileAndShrinksMaximum()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        await RunToCompletion([item], OverwriteMode.Never);

        _ioServices.File.DidNotReceiveWithAnyArgs().Copy(default, default, default);
        Assert.AreEqual(0, _progress.Reports.Last().Maximum);
    }

    [TestMethod]
    public async Task RunAsync_ExistingTargetWithAlways_Overwrites()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        await RunToCompletion([item], OverwriteMode.Always);

        _ioServices.File.Received(1).Copy(@"C:\Src\a.bin", @"D:\Dst\a.bin", true);
    }

    [TestMethod]
    public async Task RunAsync_ExistingTargetWithAsk_UsesViewForDecision()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        _view.ShowMessageBox(Arg.Any<string>(), "Overwrite?", MessageButtons.YesNoCancel, MessageIcon.Question)
            .Returns(MessageResult.No);

        await RunToCompletion([item], OverwriteMode.Ask);

        _view.Received(1).ShowMessageBox(Arg.Any<string>(), "Overwrite?", MessageButtons.YesNoCancel, MessageIcon.Question);
        _ioServices.File.DidNotReceiveWithAnyArgs().Copy(default, default, default);
    }

    [TestMethod]
    public async Task RunAsync_UnexpectedError_IsReportedThroughTheView()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: false);

        _ioServices.File
            .When(file => file.Copy(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>()))
            .Do(_ => throw new InvalidOperationException("boom"));

        await RunToCompletion([item], OverwriteMode.Always);

        _view.Received(1).ShowMessageBox("boom", "?!?", MessageButtons.OK, MessageIcon.Error);
    }

    [TestMethod]
    public async Task Abort_WhileCopying_StopsAfterCurrentFileAndReportsCancellation()
    {
        var first = CreateItem(@"C:\Src\a.bin", 10, targetExists: false);
        var second = CreateItem(@"C:\Src\b.bin", 20, targetExists: false);

        using var copyStarted = new ManualResetEventSlim();
        using var releaseCopy = new ManualResetEventSlim();

        _ioServices.File
            .When(file => file.Copy(@"C:\Src\a.bin", Arg.Any<string>(), Arg.Any<bool>()))
            .Do(_ =>
            {
                copyStarted.Set();

                releaseCopy.Wait(TimeSpan.FromSeconds(10));
            });

        var copier = new Copier([first, second], OverwriteMode.Always, 1, _progress, _view, _ioServices);

        var task = copier.RunAsync();

        Assert.IsTrue(copyStarted.Wait(TimeSpan.FromSeconds(10)), "The copy did not start.");

        copier.Abort();

        releaseCopy.Set();

        await task;

        _ioServices.File.DidNotReceive().Copy(@"C:\Src\b.bin", Arg.Any<string>(), Arg.Any<bool>());
        _view.Received(1).ShowMessageBox(Arg.Any<string>(), "Cancelled", MessageButtons.OK, MessageIcon.Warning);
    }

    private async Task RunToCompletion(IReadOnlyCollection<CopyItem> items
        , OverwriteMode overwriteMode)
    {
        var copier = new Copier(items, overwriteMode, 1, _progress, _view, _ioServices);

        var task = copier.RunAsync();

        var finished = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(10)));

        Assert.AreSame(task, finished, "The copier did not finish.");

        await task;
    }

    private CopyItem CreateItem(string sourcePath
        , long length
        , bool targetExists
        , bool targetFolderExists = true)
    {
        var sourceFile = TestDoubles.CreateFile(_ioServices, sourcePath, length);

        var targetFolder = TestDoubles.CreateFolder(@"D:\Dst", targetFolderExists);

        var targetPath = Path.Combine(@"D:\Dst", sourceFile.Name);

        var targetFile = TestDoubles.CreateFile(_ioServices, targetPath, length, targetExists);

        _ioServices.GetFile(targetPath).Returns(targetFile);

        return new CopyItem(sourceFile, targetFolder);
    }

    private sealed class CollectingProgress : IProgress<CopyProgress>
    {
        private readonly List<CopyProgress> _reports = new List<CopyProgress>();

        public IReadOnlyList<CopyProgress> Reports
            => _reports;

        public void Report(CopyProgress value)
        {
            lock (_reports)
            {
                _reports.Add(value);
            }
        }
    }
}
