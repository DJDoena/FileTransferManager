using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;

namespace DoenaSoft.FileTransferManager;

public sealed partial class Copier
{
    private static readonly TimeSpan ProgressInterval;

    private DateTime _start;

    private long _bytes;

    private int _maximum;

    private readonly IReadOnlyCollection<CopyItem> _items;

    private readonly OverwriteMode _overwrite;

    private readonly long _divider;

    private readonly IProgress<CopyProgress> _progress;

    private readonly IMainWindowView _view;

    private readonly IIOServices _ioServices;

    private readonly CancellationTokenSource _cancellation;

    static Copier()
    {
        ProgressInterval = TimeSpan.FromMilliseconds(100);
    }

    /// <param name="progress">Receives progress reports from a background thread; use a <see cref="Progress{T}"/> created on the UI thread to get them marshalled.</param>
    /// <param name="view">Is asked for decisions and shows messages from a background thread; it has to marshal to the UI thread itself.</param>
    public Copier(IReadOnlyCollection<CopyItem> items
        , OverwriteMode overwrite
        , long divider
        , IProgress<CopyProgress> progress
        , IMainWindowView view
        , IIOServices ioServices)
    {
        _items = items;
        _overwrite = overwrite;
        _divider = divider;
        _progress = progress;
        _view = view;
        _ioServices = ioServices;
        _cancellation = new CancellationTokenSource();
    }

    /// <summary>
    /// Copies all items on a background thread. Errors and cancellation are reported through the view, so the task itself does not fail.
    /// </summary>
    public Task RunAsync()
    {
        _maximum = (int)(_items.Sum(item => item.SourceFile.Length) / _divider);

        var task = Task.Run(this.CopyFiles);

        return task;
    }

    /// <summary>
    /// Requests cancellation; the copy stops after the file that is currently being copied.
    /// </summary>
    public void Abort()
        => _cancellation.Cancel();

    private void CopyFiles()
    {
        _start = DateTime.UtcNow;

        try
        {
            _bytes = 0;

            foreach (var item in _items)
            {
                _cancellation.Token.ThrowIfCancellationRequested();

                if (!this.CopyFile(item))
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            _view.ShowMessageBox("The copy process was cancelled.", "Cancelled", MessageButtons.OK, MessageIcon.Warning);
        }
        catch (System.IO.IOException ioEx)
        {
            _view.ShowMessageBox(ioEx.Message, "?!?", MessageButtons.OK, MessageIcon.Error);
        }
        catch (Exception ex)
        {
            _view.ShowMessageBox(ex.Message, "?!?", MessageButtons.OK, MessageIcon.Error);
        }
    }

    private bool CopyFile(CopyItem item
        )
    {
        if (!item.TargetFolder.Exists)
        {
            item.TargetFolder.Create();
        }

        var targetFile = _ioServices.GetFile(_ioServices.Path.Combine(item.TargetFolder.FullName, item.SourceFile.Name));

        var overwriteDecision = this.GetOverwriteDecision(item, targetFile);

        if (overwriteDecision == MessageResult.Cancel)
        {
            return false;
        }
        else if (overwriteDecision == MessageResult.No)
        {
            this.SkipFile(item);

            return true;
        }
        else if (overwriteDecision == MessageResult.Yes)
        {
            var continueDecision = this.OverwriteFile(item, targetFile);

            return continueDecision;
        }
        else
        {
            throw new NotSupportedException();
        }
    }

    private void SkipFile(CopyItem item)
    {
        _maximum -= (int)(item.SourceFile.Length / _divider);

        this.ReportProgress();
    }

    private bool OverwriteFile(CopyItem item, IFileInfo targetFile)
    {
        var bytesBeforeFile = _bytes;

        try
        {
            var fileProgress = new FileProgress(this, bytesBeforeFile);

            _ioServices.File.Copy(item.SourceFile.FullName, targetFile.FullName, true, fileProgress, _cancellation.Token);
        }
        catch (System.IO.IOException ioEx)
        {
            _bytes = bytesBeforeFile;

            this.ReportProgress();

            var continueDecision = this.ShowTimedMessageBox($"{ioEx.Message}\nContinue?", "Continue?", MessageButtons.YesNo, MessageIcon.Question);

            return continueDecision == MessageResult.Yes;
        }

        this.ReportProgress();

        return true;
    }

    private MessageResult GetOverwriteDecision(CopyItem item, IFileInfo targetFile)
    {
        if (!targetFile.Exists)
        {
            return MessageResult.Yes;
        }
        else if (_overwrite == OverwriteMode.Ask)
        {
            var decision = this.ShowTimedMessageBox($"Overwrite \"{targetFile.FullName}\"\nfrom \"{item.SourceFile.FullName}\"?", "Overwrite?"
                , MessageButtons.YesNoCancel, MessageIcon.Question);

            return decision;
        }
        else if (_overwrite == OverwriteMode.Always)
        {
            return MessageResult.Yes;
        }
        else
        {
            return MessageResult.No;
        }
    }

    private MessageResult ShowTimedMessageBox(string message, string title, MessageButtons buttons, MessageIcon icon)
    {
        var openDialogTimestamp = DateTime.UtcNow;

        var decision = _view.ShowMessageBox(message, title, buttons, icon);

        var dialogTime = DateTime.UtcNow.Subtract(openDialogTimestamp);

        _start = _start.Add(dialogTime);

        return decision;
    }

    private void ReportProgress()
    {
        var value = (int)Math.Min(_bytes / _divider, _maximum);

        _progress.Report(new CopyProgress(_bytes, value, _maximum, _start));
    }
}