using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;

namespace DoenaSoft.FileTransferManager;

public partial class MainWindow : Window, IMainWindowView, IFileFilterPrompt
{
    private readonly IIOServices _ioServices;

    private readonly IUIServices _uiServices;

    private readonly MainWindowController _controller;

    private Copier _copier;

    public MainWindow(IIOServices ioServices
        , IUIServices uiServices)
    {
        _ioServices = ioServices;
        _uiServices = uiServices;

        _controller = new MainWindowController(_ioServices, _uiServices, this);

        this.InitializeComponent();

        this.Icon = ToImageSource(FileTransferManager.Resources.djdsoft);

        this.Title += " " + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
    }

    private IEnumerable<CopyItem> SourceListBoxItems
        => [.. SourceListBox.Items.Cast<CopyItem>()];

    public bool InvokeRequired
        => !this.Dispatcher.CheckAccess();

    public int ProgressBarMax
    {
        get => (int)CopyProgressBar.Maximum;
        set => CopyProgressBar.Maximum = value;
    }

    public object Invoke(Delegate method)
    {
        // If we're already on the UI thread invoke directly to avoid unnecessary
        // cross-thread marshalling. Otherwise dispatch to the UI thread.
        var result = this.Dispatcher.CheckAccess()
            ? method.DynamicInvoke()
            : this.Dispatcher.Invoke(method);

        return result;
    }

    public MessageResult ShowMessageBox(string message
        , string title
        , MessageButtons buttons, MessageIcon icon)
        => _uiServices.ShowMessageBox(message, title, buttons, icon);

    public void UpdateProgressBar(long bytes
        , long divider
        , DateTime start)
    {
        if (bytes == -1)
        {
            TaskbarInfo.ProgressState = TaskbarItemProgressState.None;

            CopyProgressBar.IsIndeterminate = false;
            CopyProgressBar.Value = CopyProgressBar.Maximum;

            RemainingLabel.Content = ".....";

            return;
        }

        var value = (int)(bytes / divider);

        if (value == 0)
        {
            return;
        }

        CopyProgressBar.IsIndeterminate = false;

        TaskbarInfo.ProgressState = TaskbarItemProgressState.Normal;
        TaskbarInfo.ProgressValue = CopyProgressBar.Maximum > 0
            ? value / CopyProgressBar.Maximum
            : 0;

        CopyProgressBar.Value = value;

        RemainingLabel.Content = Helper.FormatRemainingTime(bytes, start, (int)CopyProgressBar.Maximum, value);
    }

    public bool TryGetFileFilter(IFolderInfo folder
        , bool withSubFolders
        , out string fileFilter)
    {
        var window = new FileFilterWindow(folder, withSubFolders)
        {
            Owner = this,
        };

        var accepted = window.ShowDialog() == true;

        fileFilter = accepted
            ? window.FileFilter
            : null;

        return accepted;
    }

    public void Refresh()
    {
        Action refresh = () =>
        {
            this.InvalidateVisual();
            this.UpdateLayout();
        };

        this.Invoke(refresh);
    }

    private void OnAddFolderClick(object sender, RoutedEventArgs e)
    {
        var options = new FolderBrowserDialogOptions()
        {
            ShowNewFolderButton = false,
            Description = "Select Source Folder to Copy",
            SelectedPath = _controller.ExistingSelectedSourcePath,
            RootFolder = Environment.SpecialFolder.MyComputer
        };

        if (_uiServices.ShowFolderBrowserDialog(options, out var selected))
        {
            if (_controller.TryCreateCopyItemFromFolder(selected, WithSubFoldersCheckBox.IsChecked == true, out var item))
            {
                SourceListBox.Items.Add(item);
                this.FormatBytes();
            }
            else if (!MainWindowController.IsOnLetterDrive(selected))
            {
                this.ShowNotOnLetterDriveError(selected);
            }
        }
    }

    private void ShowNotOnLetterDriveError(string selectedPath)
        => this.ShowMessageBox($"'{selectedPath}' is not valid.{Environment.NewLine}Please choose file / folder on a letter drive.", "Invalid", MessageButtons.OK, MessageIcon.Warning);

    private void OnAddFileClick(object sender, RoutedEventArgs e)
    {
        var options = new OpenFileDialogOptions()
        {
            CheckFileExists = true,
            Title = "Select File(s) to Copy",
            InitialFolder = _controller.ExistingSelectedSourcePath,
            RestoreFolder = true,
        };

        if (_uiServices.ShowOpenFileDialog(options, out string[] files))
        {
            if (_controller.TryCreateCopyItemsFromFiles(files, out var items))
            {
                foreach (var it in items)
                {
                    SourceListBox.Items.Add(it);
                }

                this.FormatBytes();
            }
            else if (files?.Length > 0 && !MainWindowController.IsOnLetterDrive(files[0]))
            {
                this.ShowNotOnLetterDriveError(files[0]);
            }
        }
    }

    private void OnImportListClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog()
        {
            CheckFileExists = true,
            Filter = "Text files|*.lst;*.txt",
            Multiselect = false,
            RestoreDirectory = true,
        };

        if (dialog.ShowDialog(this) == true)
        {
            try
            {
                var items = _controller.ReadImportList(dialog.FileName);

                foreach (var item in items)
                {
                    SourceListBox.Items.Add(item);
                }

                this.FormatBytes();
            }
            catch (Exception ex)
            {
                this.ShowMessageBox(ex.Message, "Error", MessageButtons.OK, MessageIcon.Error);
            }
        }
    }

    private void OnSourceListBoxKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Delete)
        {
            this.OnRemoveEntryClick(sender, e);
        }
    }

    private void OnRemoveEntryClick(object sender, RoutedEventArgs e)
    {
        if (SourceListBox.SelectedIndex >= 0)
        {
            var index = SourceListBox.SelectedIndex;

            SourceListBox.Items.RemoveAt(index);

            if (SourceListBox.Items.Count > index)
            {
                SourceListBox.SelectedIndex = index;
            }
            else if (SourceListBox.Items.Count > 0)
            {
                SourceListBox.SelectedIndex = SourceListBox.Items.Count - 1;
            }

            this.FormatBytes();
        }
    }

    private void OnClearListClick(object sender, RoutedEventArgs e)
    {
        SourceListBox.Items.Clear();

        this.FormatBytes();
    }

    private void OnWithSubFoldersCheckedChanged(object sender, RoutedEventArgs e)
    {
        this.FormatBytes();
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        if (_copier == null)
        {
            this.StartCopy();
        }
        else
        {
            CopyButton.IsEnabled = false;

            _copier.Abort();
        }
    }

    private void StartCopy()
    {
        TaskbarInfo.ProgressState = TaskbarItemProgressState.Normal;
        TaskbarInfo.ProgressValue = 0;

        CopyProgressBar.Value = 0;

        var targetItems = new List<CopyItem>();

        foreach (var sourceItem in this.SourceListBoxItems)
        {
            if (sourceItem.SourceFolder?.Exists == true)
            {
                var folderItems = Helper.AddFolder(sourceItem, WithSubFoldersCheckBox.IsChecked == true);

                targetItems.AddRange(folderItems);
            }
            else if (sourceItem.SourceFile?.Exists == true)
            {
                targetItems.Add(sourceItem);
            }
                else
            {
                this.ShowMessageBox($"Something is weird about{Environment.NewLine}{sourceItem}", "?!?", MessageButtons.OK, MessageIcon.Error);
            }
        }

        var (allBytes, divider) = Helper.CheckDriveSize(targetItems, this, _ioServices);

        if (allBytes <= 0)
        {
            TaskbarInfo.ProgressState = TaskbarItemProgressState.None;

            if (allBytes == 0)
            {
                this.ShowMessageBox("There is nothing to copy.", "Nothing to Copy", MessageButtons.OK, MessageIcon.Information);
            }

            return;
        }

        CopyProgressBar.Maximum = (int)(allBytes / divider);

        targetItems.Sort((l, r) => l.SourceFile.FullName.CompareTo(r.SourceFile.FullName));

        var overwriteText = (OverwriteComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();

        var overwrite = Enum.TryParse(overwriteText, out OverwriteMode selectedOverwrite)
            ? selectedOverwrite
            : OverwriteMode.Ask;

        this.SwitchUI(false);

        TaskbarInfo.ProgressState = TaskbarItemProgressState.Indeterminate;

        CopyProgressBar.IsIndeterminate = true;

        try
        {
            _copier = new Copier(targetItems.AsReadOnly(), overwrite, divider, this, _ioServices);

            _copier.CopyFinished += this.OnCopyFinished;

            _copier.Start();
        }
        catch
        {
            _copier = null;

            CopyProgressBar.IsIndeterminate = false;
            TaskbarInfo.ProgressState = TaskbarItemProgressState.None;

            this.SwitchUI(true);

            throw;
        }
    }

    private void OnCopyFinished(object sender, EventArgs e)
    {
        // CopyFinished may be raised from a timer thread after an abort
        Action finish = () =>
        {
            _copier.CopyFinished -= this.OnCopyFinished;
            _copier = null;

            this.SwitchUI(true);
        };

        this.Invoke(finish);
    }

    private void SwitchUI(bool enable)
    {
        AddFolderButton.IsEnabled = enable;
        AddFileButton.IsEnabled = enable;
        RemoveEntryButton.IsEnabled = enable;
        ClearListButton.IsEnabled = enable;
        SourceListBox.IsEnabled = enable;
        WithSubFoldersCheckBox.IsEnabled = enable;
        OverwriteComboBox.IsEnabled = enable;

        CopyButton.Content = enable
            ? "Copy"
            : "Abort";
        CopyButton.IsEnabled = true;

        this.Cursor = enable
            ? null
            : System.Windows.Input.Cursors.Wait;
    }

    private void FormatBytes()
    {
        // raised while the window is being initialized, before all controls exist
        if (SizeLabel == null || SourceListBox == null)
        {
            return;
        }

        SizeLabel.Content = SourceListBox.Items.Count > 0
            ? Helper.FormatBytes(Helper.CalculateBytes(this.SourceListBoxItems, WithSubFoldersCheckBox.IsChecked == true))
            : "0 Byte";
    }

    private static ImageSource ToImageSource(System.Drawing.Icon icon)
    {
        var bmpSrc = Imaging.CreateBitmapSourceFromHIcon(
            icon.Handle,
            Int32Rect.Empty,
            BitmapSizeOptions.FromEmptyOptions());

        // Freeze so the ImageSource is immutable and can be used across threads
        bmpSrc.Freeze();

        return bmpSrc;
    }
}
