using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DoenaSoft.AbstractionLayer.IOServices;

namespace DoenaSoft.FileTransferManager;

public partial class FileFilterWindow : Window
{
    private const string InvalidFilterText = "Invalid file filter. Use patterns like *.mkv, separated by ';'.";

    private readonly FileFilterPreviewer _previewer;

    public FileFilterWindow(IFolderInfo folder
        , bool withSubFolders)
    {
        _previewer = new FileFilterPreviewer(folder, withSubFolders, this.OnPreviewReady);

        this.InitializeComponent();

        FolderTextBlock.Text = folder.FullName;

        this.Closed += (_, _) => _previewer.Dispose();

        FileFilterTextBox.Text = CopyItem.DefaultFileFilter;

        FileFilterTextBox.SelectAll();
    }

    public string FileFilter { get; private set; }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (MainWindowController.TryNormalizeFileFilter(FileFilterTextBox.Text, out var fileFilter))
        {
            this.FileFilter = fileFilter;

            this.DialogResult = true;
        }
    }

    private void OnFileFilterTextChanged(object sender, TextChangedEventArgs e)
    {
        if (MainWindowController.TryNormalizeFileFilter(FileFilterTextBox.Text, out var fileFilter))
        {
            StatusTextBlock.Foreground = SystemColors.ControlTextBrush;
            StatusTextBlock.Text = "Calculating...";

            _previewer.Request(fileFilter);
        }
        else
        {
            _previewer.Cancel();

            StatusTextBlock.Foreground = Brushes.Red;
            StatusTextBlock.Text = InvalidFilterText;
        }
    }

    private void OnPreviewReady(FileFilterPreview preview)
    {
        this.Dispatcher.BeginInvoke(new Action(() => StatusTextBlock.Text = preview.Text));
    }
}
