namespace DoenaSoft.FileTransferManager
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if(disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.label1 = new System.Windows.Forms.Label();
            this.SourceListBox = new System.Windows.Forms.ListBox();
            this.AddFileButton = new System.Windows.Forms.Button();
            this.AddFolderButton = new System.Windows.Forms.Button();
            this.RemoveEntryButton = new System.Windows.Forms.Button();
            this.WithSubFoldersCheckBox = new System.Windows.Forms.CheckBox();
            this.CopyButton = new System.Windows.Forms.Button();
            this.CopyProgressBar = new System.Windows.Forms.ProgressBar();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.OverwriteComboBox = new System.Windows.Forms.ComboBox();
            this.ClearListButton = new System.Windows.Forms.Button();
            this.RemaingLabel = new System.Windows.Forms.Label();
            this.SizeLabel = new System.Windows.Forms.Label();
            this.ImportListButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(16, 23);
            this.label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(53, 16);
            this.label1.TabIndex = 0;
            this.label1.Text = "Source:";
            // 
            // SourceListBox
            // 
            this.SourceListBox.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.SourceListBox.FormattingEnabled = true;
            this.SourceListBox.HorizontalScrollbar = true;
            this.SourceListBox.ItemHeight = 16;
            this.SourceListBox.Location = new System.Drawing.Point(112, 17);
            this.SourceListBox.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.SourceListBox.Name = "SourceListBox";
            this.SourceListBox.Size = new System.Drawing.Size(699, 420);
            this.SourceListBox.TabIndex = 1;
            this.SourceListBox.KeyDown += new System.Windows.Forms.KeyEventHandler(this.OnSourceListBoxKeyDown);
            // 
            // AddFileButton
            // 
            this.AddFileButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.AddFileButton.Location = new System.Drawing.Point(820, 17);
            this.AddFileButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.AddFileButton.Name = "AddFileButton";
            this.AddFileButton.Size = new System.Drawing.Size(113, 28);
            this.AddFileButton.TabIndex = 2;
            this.AddFileButton.Text = "Add File(s)";
            this.AddFileButton.UseVisualStyleBackColor = true;
            this.AddFileButton.Click += new System.EventHandler(this.OnAddFileButtonClick);
            // 
            // AddFolderButton
            // 
            this.AddFolderButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.AddFolderButton.Location = new System.Drawing.Point(820, 53);
            this.AddFolderButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.AddFolderButton.Name = "AddFolderButton";
            this.AddFolderButton.Size = new System.Drawing.Size(113, 28);
            this.AddFolderButton.TabIndex = 3;
            this.AddFolderButton.Text = "Add Folder";
            this.AddFolderButton.UseVisualStyleBackColor = true;
            this.AddFolderButton.Click += new System.EventHandler(this.OnAddFolderButtonClick);
            // 
            // RemoveEntryButton
            // 
            this.RemoveEntryButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.RemoveEntryButton.Location = new System.Drawing.Point(820, 124);
            this.RemoveEntryButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.RemoveEntryButton.Name = "RemoveEntryButton";
            this.RemoveEntryButton.Size = new System.Drawing.Size(113, 28);
            this.RemoveEntryButton.TabIndex = 5;
            this.RemoveEntryButton.Text = "Remove Entry";
            this.RemoveEntryButton.UseVisualStyleBackColor = true;
            this.RemoveEntryButton.Click += new System.EventHandler(this.OnRemoveEntryButtonClick);
            // 
            // WithSubFoldersCheckBox
            // 
            this.WithSubFoldersCheckBox.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.WithSubFoldersCheckBox.AutoSize = true;
            this.WithSubFoldersCheckBox.Checked = true;
            this.WithSubFoldersCheckBox.CheckState = System.Windows.Forms.CheckState.Checked;
            this.WithSubFoldersCheckBox.Location = new System.Drawing.Point(112, 445);
            this.WithSubFoldersCheckBox.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.WithSubFoldersCheckBox.Name = "WithSubFoldersCheckBox";
            this.WithSubFoldersCheckBox.Size = new System.Drawing.Size(18, 17);
            this.WithSubFoldersCheckBox.TabIndex = 9;
            this.WithSubFoldersCheckBox.UseVisualStyleBackColor = true;
            this.WithSubFoldersCheckBox.CheckedChanged += new System.EventHandler(this.OnWithSubFoldersCheckBoxCheckedChanged);
            // 
            // CopyButton
            // 
            this.CopyButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.CopyButton.Location = new System.Drawing.Point(820, 532);
            this.CopyButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.CopyButton.Name = "CopyButton";
            this.CopyButton.Size = new System.Drawing.Size(113, 28);
            this.CopyButton.TabIndex = 17;
            this.CopyButton.Text = "Copy";
            this.CopyButton.UseVisualStyleBackColor = true;
            this.CopyButton.Click += new System.EventHandler(this.OnCopyButtonClick);
            this.CopyButton.MouseEnter += new System.EventHandler(this.OnCopyButtonMouseEnter);
            this.CopyButton.MouseLeave += new System.EventHandler(this.OnCopyButtonMouseLeave);
            // 
            // CopyProgressBar
            // 
            this.CopyProgressBar.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.CopyProgressBar.Location = new System.Drawing.Point(112, 532);
            this.CopyProgressBar.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.CopyProgressBar.Name = "CopyProgressBar";
            this.CopyProgressBar.Size = new System.Drawing.Size(700, 28);
            this.CopyProgressBar.TabIndex = 15;
            // 
            // label2
            // 
            this.label2.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(16, 503);
            this.label2.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(66, 16);
            this.label2.TabIndex = 12;
            this.label2.Text = "Overwrite:";
            // 
            // label3
            // 
            this.label3.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(13, 444);
            this.label3.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(84, 16);
            this.label3.TabIndex = 8;
            this.label3.Text = "Sub-Folders:";
            // 
            // OverwriteComboBox
            // 
            this.OverwriteComboBox.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.OverwriteComboBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.OverwriteComboBox.FormattingEnabled = true;
            this.OverwriteComboBox.Items.AddRange(new object[] {
            "Ask",
            "Always",
            "Never"});
            this.OverwriteComboBox.Location = new System.Drawing.Point(112, 500);
            this.OverwriteComboBox.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.OverwriteComboBox.MaxDropDownItems = 3;
            this.OverwriteComboBox.Name = "OverwriteComboBox";
            this.OverwriteComboBox.Size = new System.Drawing.Size(160, 24);
            this.OverwriteComboBox.TabIndex = 13;
            // 
            // ClearListButton
            // 
            this.ClearListButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.ClearListButton.Location = new System.Drawing.Point(820, 160);
            this.ClearListButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.ClearListButton.Name = "ClearListButton";
            this.ClearListButton.Size = new System.Drawing.Size(113, 28);
            this.ClearListButton.TabIndex = 6;
            this.ClearListButton.Text = "Clear List";
            this.ClearListButton.UseVisualStyleBackColor = true;
            this.ClearListButton.Click += new System.EventHandler(this.OnClearListButtonClick);
            // 
            // RemaingLabel
            // 
            this.RemaingLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.RemaingLabel.AutoSize = true;
            this.RemaingLabel.Location = new System.Drawing.Point(280, 503);
            this.RemaingLabel.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.RemaingLabel.Name = "RemaingLabel";
            this.RemaingLabel.Size = new System.Drawing.Size(22, 16);
            this.RemaingLabel.TabIndex = 14;
            this.RemaingLabel.Text = ".....";
            // 
            // SizeLabel
            // 
            this.SizeLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.SizeLabel.AutoSize = true;
            this.SizeLabel.Location = new System.Drawing.Point(817, 421);
            this.SizeLabel.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.SizeLabel.Name = "SizeLabel";
            this.SizeLabel.Size = new System.Drawing.Size(44, 16);
            this.SizeLabel.TabIndex = 7;
            this.SizeLabel.Text = "0 Byte";
            // 
            // ImportListButton
            // 
            this.ImportListButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.ImportListButton.Location = new System.Drawing.Point(820, 89);
            this.ImportListButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.ImportListButton.Name = "ImportListButton";
            this.ImportListButton.Size = new System.Drawing.Size(113, 28);
            this.ImportListButton.TabIndex = 4;
            this.ImportListButton.Text = "Import List";
            this.ImportListButton.UseVisualStyleBackColor = true;
            this.ImportListButton.Click += new System.EventHandler(this.OnImportListButtonClick);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(949, 588);
            this.Controls.Add(this.ImportListButton);
            this.Controls.Add(this.SizeLabel);
            this.Controls.Add(this.RemaingLabel);
            this.Controls.Add(this.ClearListButton);
            this.Controls.Add(this.OverwriteComboBox);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.CopyProgressBar);
            this.Controls.Add(this.CopyButton);
            this.Controls.Add(this.WithSubFoldersCheckBox);
            this.Controls.Add(this.RemoveEntryButton);
            this.Controls.Add(this.AddFolderButton);
            this.Controls.Add(this.AddFileButton);
            this.Controls.Add(this.SourceListBox);
            this.Controls.Add(this.label1);
            this.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.MinimumSize = new System.Drawing.Size(954, 611);
            this.Name = "MainForm";
            this.Text = "File Transfer Manager";
            this.Load += new System.EventHandler(this.OnMainFormLoad);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ListBox SourceListBox;
        private System.Windows.Forms.Button AddFileButton;
        private System.Windows.Forms.Button AddFolderButton;
        private System.Windows.Forms.Button RemoveEntryButton;
        private System.Windows.Forms.CheckBox WithSubFoldersCheckBox;
        private System.Windows.Forms.Button CopyButton;
        private System.Windows.Forms.ProgressBar CopyProgressBar;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ComboBox OverwriteComboBox;
        private System.Windows.Forms.Button ClearListButton;
        private System.Windows.Forms.Label RemaingLabel;
        private System.Windows.Forms.Label SizeLabel;
        private System.Windows.Forms.Button ImportListButton;
    }
}

