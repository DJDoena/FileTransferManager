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

        AssertCopied(@"C:\Src\a.bin", @"D:\Dst\a.bin");
        AssertCopied(@"C:\Src\b.bin", @"D:\Dst\b.bin");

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

        AssertNothingCopied();
        Assert.AreEqual(0, _progress.Reports.Last().Maximum);
    }

    [TestMethod]
    public async Task RunAsync_ExistingTargetWithAlways_Overwrites()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        await RunToCompletion([item], OverwriteMode.Always);

        AssertCopied(@"C:\Src\a.bin", @"D:\Dst\a.bin");
    }

    [TestMethod]
    public async Task RunAsync_ExistingTargetWithAsk_UsesViewForDecision()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        _view.ShowMessageBox(Arg.Any<string>(), "Overwrite?", MessageButtons.YesNoCancel, MessageIcon.Question)
            .Returns(MessageResult.No);

        await RunToCompletion([item], OverwriteMode.Ask);

        _view.Received(1).ShowMessageBox(Arg.Any<string>(), "Overwrite?", MessageButtons.YesNoCancel, MessageIcon.Question);
        AssertNothingCopied();
    }

    [TestMethod]
    public async Task RunAsync_UnexpectedError_IsReportedThroughTheView()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: false);

        SetupCopy(@"C:\Src\a.bin", @"D:\Dst\a.bin", _ => throw new InvalidOperationException("boom"));

        await RunToCompletion([item], OverwriteMode.Always);

        _view.Received(1).ShowMessageBox("boom", "?!?", MessageButtons.OK, MessageIcon.Error);
    }

    [TestMethod]
    public async Task RunAsync_IoErrorWhileCopying_RollsBackBytesAndAsksToContinue()
    {
        var failing = CreateItem(@"C:\Src\a.bin", 10, targetExists: false);
        var next = CreateItem(@"C:\Src\b.bin", 20, targetExists: false);

        SetupCopy(@"C:\Src\a.bin", @"D:\Dst\a.bin", call =>
        {
            call.ArgAt<IProgress<long>>(3).Report(5);

            throw new IOException("disk full");
        });

        _view.ShowMessageBox(Arg.Any<string>(), "Continue?", MessageButtons.YesNo, MessageIcon.Question)
            .Returns(MessageResult.Yes);

        await RunToCompletion([failing, next], OverwriteMode.Always);

        AssertCopied(@"C:\Src\b.bin", @"D:\Dst\b.bin");
        Assert.AreEqual(20, _progress.Reports.Last().Bytes);
    }

    [TestMethod]
    public async Task Abort_WhileCopyingAFile_CancelsTheTokenSkipsRemainingFilesAndReportsCancellation()
    {
        var first = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);
        var second = CreateItem(@"C:\Src\b.bin", 20, targetExists: false);

        using var copyStarted = new ManualResetEventSlim();
        using var releaseCopy = new ManualResetEventSlim();

        var tokenCancelled = false;

        SetupCopy(@"C:\Src\a.bin", @"D:\Dst\a.bin", call =>
        {
            var token = call.ArgAt<CancellationToken>(4);

            copyStarted.Set();

            releaseCopy.Wait(TimeSpan.FromSeconds(10));

            tokenCancelled = token.IsCancellationRequested;

            token.ThrowIfCancellationRequested();
        });

        var copier = new Copier([first, second], OverwriteMode.Always, 1, _progress, _view, _ioServices);

        var task = copier.RunAsync();

        Assert.IsTrue(copyStarted.Wait(TimeSpan.FromSeconds(10)), "The copy did not start.");

        copier.Abort();

        releaseCopy.Set();

        await task;

        Assert.IsTrue(tokenCancelled, "The cancellation token was not passed to the copy.");
        AssertNothingCopied(@"C:\Src\b.bin");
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

        // the real implementation reports the bytes copied so far for the file
        SetupCopy(sourcePath, targetPath, call => call.ArgAt<IProgress<long>>(3).Report(length));

        return new CopyItem(sourceFile, targetFolder);
    }

    private void SetupCopy(string sourcePath
        , string targetPath
        , Action<NSubstitute.Core.CallInfo> action)
    {
        _ioServices.File
            .When(file => file.Copy(sourcePath, targetPath, true, Arg.Any<IProgress<long>>(), Arg.Any<CancellationToken>()))
            .Do(action);
    }

    private void AssertCopied(string sourcePath
        , string targetPath)
    {
        _ioServices.File.Received(1).Copy(sourcePath, targetPath, true, Arg.Any<IProgress<long>>(), Arg.Any<CancellationToken>());
    }

    private void AssertNothingCopied(string sourcePath = null)
    {
        if (sourcePath == null)
        {
            _ioServices.File.DidNotReceiveWithAnyArgs().Copy(default, default, default, default, default);
        }
        else
        {
            _ioServices.File.DidNotReceive().Copy(sourcePath, Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<IProgress<long>>(), Arg.Any<CancellationToken>());
        }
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
