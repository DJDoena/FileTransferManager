using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;
using NSubstitute;

namespace DoenaSoft.FileTransferManager;

[TestClass]
public sealed class CopierTests
{
    private IIOServices _ioServices;

    private IMainWindowView _view;

    [TestInitialize]
    public void Initialize()
    {
        _ioServices = TestDoubles.CreateIOServices();
        _view = Substitute.For<IMainWindowView>();

        _view.InvokeRequired.Returns(false);
    }

    [TestMethod]
    public void Start_CopiesAllFilesAndSignalsFinishWithoutAnyUi()
    {
        var items = new[]
        {
            CreateItem(@"C:\Src\a.bin", 10, targetExists: false),
            CreateItem(@"C:\Src\b.bin", 20, targetExists: false),
        };

        RunToCompletion(items, OverwriteMode.Ask);

        _ioServices.File.Received(1).Copy(@"C:\Src\a.bin", @"D:\Dst\a.bin", true);
        _ioServices.File.Received(1).Copy(@"C:\Src\b.bin", @"D:\Dst\b.bin", true);

        _view.Received().UpdateProgressBar(10, 1, Arg.Any<DateTime>());
        _view.Received().UpdateProgressBar(30, 1, Arg.Any<DateTime>());
        _view.Received(1).UpdateProgressBar(-1, 1, Arg.Any<DateTime>());
        _view.DidNotReceiveWithAnyArgs().ShowMessageBox(default, default, default, default);
    }

    [TestMethod]
    public void Start_CreatesMissingTargetFolder()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: false, targetFolderExists: false);

        RunToCompletion([item], OverwriteMode.Always);

        item.TargetFolder.Received(1).Create();
    }

    [TestMethod]
    public void Start_ExistingTargetWithNever_SkipsFile()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        RunToCompletion([item], OverwriteMode.Never);

        _ioServices.File.DidNotReceiveWithAnyArgs().Copy(default, default, default);
    }

    [TestMethod]
    public void Start_ExistingTargetWithAlways_Overwrites()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        RunToCompletion([item], OverwriteMode.Always);

        _ioServices.File.Received(1).Copy(@"C:\Src\a.bin", @"D:\Dst\a.bin", true);
    }

    [TestMethod]
    public void Start_ExistingTargetWithAsk_UsesViewForDecision()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: true);

        _view.ShowMessageBox(Arg.Any<string>(), "Overwrite?", MessageButtons.YesNoCancel, MessageIcon.Question)
            .Returns(MessageResult.No);

        RunToCompletion([item], OverwriteMode.Ask);

        _view.Received(1).ShowMessageBox(Arg.Any<string>(), "Overwrite?", MessageButtons.YesNoCancel, MessageIcon.Question);
        _ioServices.File.DidNotReceiveWithAnyArgs().Copy(default, default, default);
    }

    [TestMethod]
    public void Start_UnexpectedError_IsReportedThroughTheView()
    {
        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: false);

        _ioServices.File
            .When(file => file.Copy(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>()))
            .Do(_ => throw new InvalidOperationException("boom"));

        RunToCompletion([item], OverwriteMode.Always);

        _view.Received(1).ShowMessageBox("boom", "?!?", MessageButtons.OK, MessageIcon.Error);
    }

    [TestMethod]
    public void Start_ViewRequiresInvoke_MarshalsProgressUpdatesThroughView()
    {
        _view.InvokeRequired.Returns(true);
        _view.Invoke(Arg.Any<Delegate>())
            .Returns(callInfo => callInfo.Arg<Delegate>().DynamicInvoke());

        var item = CreateItem(@"C:\Src\a.bin", 10, targetExists: false);

        RunToCompletion([item], OverwriteMode.Always);

        _view.Received().Invoke(Arg.Any<Delegate>());
        _view.Received(1).UpdateProgressBar(-1, 1, Arg.Any<DateTime>());
    }

    private void RunToCompletion(IReadOnlyCollection<CopyItem> items
        , OverwriteMode overwriteMode)
    {
        using var finished = new ManualResetEventSlim();

        var copier = new Copier(items, overwriteMode, 1, _view, _ioServices);

        copier.CopyFinished += (_, _) => finished.Set();

        copier.Start();

        Assert.IsTrue(finished.Wait(TimeSpan.FromSeconds(10)), "The copier did not signal CopyFinished.");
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
}
