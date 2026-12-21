using System;
using System.Drawing;
using System.Windows.Forms;
using DoenaSoft.AbstractionLayer.IOServices;

namespace DoenaSoft.FileTransferManager;

internal sealed class FileFilterForm : Form
{
    private const string InvalidFilterText = "Invalid file filter. Use patterns like *.mkv, separated by ';'.";

    private readonly TextBox _fileFilterTextBox;

    private readonly Label _statusLabel;

    private readonly FileFilterPreviewer _previewer;

    public FileFilterForm(IFolderInfo folder
        , bool withSubFolders)
    {
        _previewer = new FileFilterPreviewer(folder, withSubFolders, this.OnPreviewReady);

        this.Text = "File Filter";
        this.AutoScaleMode = AutoScaleMode.Font;
        this.AutoScaleDimensions = new SizeF(8F, 16F);
        this.ClientSize = new Size(460, 190);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.ShowInTaskbar = false;
        this.StartPosition = FormStartPosition.CenterParent;

        var folderLabel = new Label()
        {
            Location = new Point(12, 12),
            Size = new Size(436, 36),
            Text = folder.FullName,
        };

        var promptLabel = new Label()
        {
            Location = new Point(12, 54),
            Size = new Size(436, 36),
            Text = "Only copy files matching (separate several patterns with ';', e.g. *.mkv;*.mp4):",
        };

        _fileFilterTextBox = new TextBox()
        {
            Location = new Point(12, 94),
            Size = new Size(436, 22),
            Text = CopyItem.DefaultFileFilter,
        };

        _statusLabel = new Label()
        {
            Location = new Point(12, 120),
            Size = new Size(436, 20),
        };

        var okButton = new Button()
        {
            Location = new Point(278, 150),
            Size = new Size(80, 28),
            Text = "OK",
        };

        okButton.Click += this.OnOkButtonClick;

        var cancelButton = new Button()
        {
            DialogResult = DialogResult.Cancel,
            Location = new Point(368, 150),
            Size = new Size(80, 28),
            Text = "Cancel",
        };

        this.AcceptButton = okButton;
        this.CancelButton = cancelButton;

        this.Controls.AddRange(new Control[] { folderLabel, promptLabel, _fileFilterTextBox, _statusLabel, okButton, cancelButton });

        this.ActiveControl = _fileFilterTextBox;

        _fileFilterTextBox.TextChanged += this.OnFileFilterTextChanged;

        this.FormClosed += (_, _) => _previewer.Dispose();

        this.UpdatePreview();
    }

    public string FileFilter { get; private set; }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        _fileFilterTextBox.SelectAll();
    }

    private void OnOkButtonClick(object sender, EventArgs e)
    {
        if (MainWindowController.TryNormalizeFileFilter(_fileFilterTextBox.Text, out var fileFilter))
        {
            this.FileFilter = fileFilter;

            this.DialogResult = DialogResult.OK;
        }
    }

    private void OnFileFilterTextChanged(object sender, EventArgs e)
        => this.UpdatePreview();

    private void UpdatePreview()
    {
        if (MainWindowController.TryNormalizeFileFilter(_fileFilterTextBox.Text, out var fileFilter))
        {
            _statusLabel.ForeColor = SystemColors.ControlText;
            _statusLabel.Text = "Calculating...";

            _previewer.Request(fileFilter);
        }
        else
        {
            _previewer.Cancel();

            _statusLabel.ForeColor = Color.Red;
            _statusLabel.Text = InvalidFilterText;
        }
    }

    private void OnPreviewReady(FileFilterPreview preview)
    {
        try
        {
            this.BeginInvoke(new Action(() => _statusLabel.Text = preview.Text));
        }
        catch (InvalidOperationException)
        {
            // the form was closed in the meantime
        }
    }
}
