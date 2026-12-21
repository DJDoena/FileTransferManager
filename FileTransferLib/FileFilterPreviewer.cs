using System;
using System.Threading;
using System.Threading.Tasks;
using DoenaSoft.AbstractionLayer.IOServices;

namespace DoenaSoft.FileTransferManager;

/// <summary>
/// Calculates a <see cref="FileFilterPreview"/> on a background thread. Each request cancels the previous one
/// and waits briefly, so that typing does not trigger a folder scan per keystroke.
/// <paramref name="onPreviewReady"/> is raised on a background thread; the caller has to marshal to its UI thread.
/// </summary>
public sealed class FileFilterPreviewer : IDisposable
{
    private readonly IFolderInfo _folder;

    private readonly bool _withSubFolders;

    private readonly Action<FileFilterPreview> _onPreviewReady;

    private readonly int _delayMilliseconds;

    private CancellationTokenSource _cancellation;

    private bool _disposed;

    public FileFilterPreviewer(IFolderInfo folder
        , bool withSubFolders
        , Action<FileFilterPreview> onPreviewReady
        , int delayMilliseconds = 300)
    {
        _folder = folder ?? throw new ArgumentNullException(nameof(folder));
        _withSubFolders = withSubFolders;
        _onPreviewReady = onPreviewReady ?? throw new ArgumentNullException(nameof(onPreviewReady));
        _delayMilliseconds = delayMilliseconds;
    }

    public void Request(string fileFilter)
    {
        if (_disposed)
        {
            return;
        }

        var cancellation = new CancellationTokenSource();

        var previous = Interlocked.Exchange(ref _cancellation, cancellation);

        previous?.Cancel();

        Task.Run(() => this.CalculateAsync(fileFilter, cancellation.Token));
    }

    public void Cancel()
    {
        var cancellation = Interlocked.Exchange(ref _cancellation, null);

        cancellation?.Cancel();
    }

    public void Dispose()
    {
        _disposed = true;

        this.Cancel();
    }

    private async Task CalculateAsync(string fileFilter
        , CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(_delayMilliseconds, cancellationToken).ConfigureAwait(false);

            var preview = Helper.CalculatePreview(_folder, fileFilter, _withSubFolders, cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
            {
                _onPreviewReady(preview);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
