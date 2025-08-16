using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using MemoryVirtuosoFileManager.Models;

namespace MemoryVirtuosoFileManager.Forms
{
    public partial class TransferForm : Form
    {
        private readonly List<string> _filesToTransfer;
        private readonly List<FileItem> _fileItems;
        private readonly bool _isDarkMode;
        private CancellationTokenSource _cancellationTokenSource;

        public TransferForm(List<string> filePaths, bool isDarkMode)
        {
            _filesToTransfer = filePaths ?? new List<string>();
            _fileItems = new List<FileItem>(100); 
            _isDarkMode = isDarkMode;
            _cancellationTokenSource = new CancellationTokenSource();

            InitializeComponent();

            if (textBoxDestination == null || buttonBrowse == null || buttonStartTransfer == null || buttonCancel == null || listViewFilesToTransfer == null || progressBarTransfer == null)
            {
                throw new InvalidOperationException("One or more UI controls failed to initialize.");
            }

            listViewFilesToTransfer.VirtualMode = true;
            listViewFilesToTransfer.RetrieveVirtualItem += ListViewFilesToTransfer_RetrieveVirtualItem;
            buttonBrowse.Click += ButtonBrowse_Click;
            buttonStartTransfer.Click += ButtonStartTransfer_Click;
            buttonCancel.Click += ButtonCancel_Click;
            Resize += TransferForm_Resize;

            PopulateFileList();

            UpdateTheme();
        }

        private void PopulateFileList()
        {
            _fileItems.Clear();
            foreach (var filePath in _filesToTransfer)
            {
                try
                {
                    var fi = new FileInfo(filePath);
                    _fileItems.Add(new FileItem(fi.Name, fi.Extension, $"{fi.Length / 1024} KB", fi.FullName));
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error adding file {filePath}: {ex.Message}");
                }
            }
            listViewFilesToTransfer.VirtualListSize = _fileItems.Count;
            listViewFilesToTransfer.Invalidate();
            Debug.WriteLine($"Populated {_fileItems.Count} files for transfer.");
        }

        private void ListViewFilesToTransfer_RetrieveVirtualItem(object? sender, RetrieveVirtualItemEventArgs e)
        {
            if (e.ItemIndex < 0 || e.ItemIndex >= _fileItems.Count)
            {
                Debug.WriteLine($"Invalid transfer item index: {e.ItemIndex}");
                return;
            }

            try
            {
                var file = _fileItems[e.ItemIndex];
                e.Item = new ListViewItem(file.Name)
                {
                    SubItems = { file.SizeString }
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error rendering transfer item {e.ItemIndex}: {ex.Message}");
            }
        }

        private void TransferForm_Resize(object? sender, EventArgs e)
        {
            textBoxDestination.Width = ClientSize.Width - buttonBrowse.Width - 20;
            buttonBrowse.Left = textBoxDestination.Right + 5;
            listViewFilesToTransfer.Width = ClientSize.Width - 20;
            listViewFilesToTransfer.Height = ClientSize.Height - textBoxDestination.Height - buttonStartTransfer.Height - progressBarTransfer.Height - 25;
            buttonStartTransfer.Left = ClientSize.Width - buttonStartTransfer.Width - buttonCancel.Width - 15;
            buttonCancel.Left = buttonStartTransfer.Right + 5;
            progressBarTransfer.Width = ClientSize.Width - 20;
        }

        private void UpdateTheme()
        {
            if (_isDarkMode)
            {
                BackColor = Color.FromArgb(30, 30, 30);
                textBoxDestination.BackColor = Color.FromArgb(60, 60, 60);
                textBoxDestination.ForeColor = Color.White;
                buttonBrowse.BackColor = Color.FromArgb(60, 60, 60);
                buttonBrowse.ForeColor = Color.White;
                buttonStartTransfer.BackColor = Color.FromArgb(60, 60, 60);
                buttonStartTransfer.ForeColor = Color.White;
                buttonCancel.BackColor = Color.FromArgb(60, 60, 60);
                buttonCancel.ForeColor = Color.White;
                listViewFilesToTransfer.BackColor = Color.FromArgb(60, 60, 60);
                listViewFilesToTransfer.ForeColor = Color.White;
                progressBarTransfer.BackColor = Color.FromArgb(60, 60, 60);
            }
            else
            {
                BackColor = SystemColors.Control;
                textBoxDestination.BackColor = SystemColors.Window;
                textBoxDestination.ForeColor = SystemColors.WindowText;
                buttonBrowse.BackColor = SystemColors.Control;
                buttonBrowse.ForeColor = SystemColors.ControlText;
                buttonStartTransfer.BackColor = SystemColors.Control;
                buttonStartTransfer.ForeColor = SystemColors.ControlText;
                buttonCancel.BackColor = SystemColors.Control;
                buttonCancel.ForeColor = SystemColors.ControlText;
                listViewFilesToTransfer.BackColor = SystemColors.Window;
                listViewFilesToTransfer.ForeColor = SystemColors.WindowText;
                progressBarTransfer.BackColor = SystemColors.Control;
            }
        }

        private void ButtonBrowse_Click(object? sender, EventArgs e)
        {
            using (var folderBrowser = new FolderBrowserDialog())
            {
                folderBrowser.Description = "Select destination folder or drive";
                if (folderBrowser.ShowDialog() == DialogResult.OK)
                {
                    textBoxDestination.Text = folderBrowser.SelectedPath;
                    Debug.WriteLine($"Selected destination: {textBoxDestination.Text}");
                }
            }
        }

        private async void ButtonStartTransfer_Click(object? sender, EventArgs e)
        {
            string destination = textBoxDestination.Text.Trim();
            if (string.IsNullOrEmpty(destination))
            {
                MessageBox.Show("Please enter or select a destination path.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Directory.Exists(destination) && !IsNetworkPath(destination))
            {
                MessageBox.Show($"Destination {destination} is not accessible.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            buttonStartTransfer.Enabled = false;
            buttonCancel.Enabled = true;
            progressBarTransfer.Value = 0;
            progressBarTransfer.Maximum = _fileItems.Count;

            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = new CancellationTokenSource();
            var token = _cancellationTokenSource.Token;

            try
            {
                int filesTransferred = 0;
                foreach (var file in _fileItems)
                {
                    token.ThrowIfCancellationRequested();
                    await Task.Run(() =>
                    {
                        try
                        {
                            string destFile = Path.Combine(destination, Path.GetFileName(file.FullPath));
                            File.Copy(file.FullPath, destFile, true);
                            Debug.WriteLine($"Transferred {file.FullPath} to {destFile}");
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"Error transferring {file.FullPath}: {ex.Message}");
                            throw;
                        }
                    }, token);

                    filesTransferred++;
                    progressBarTransfer.Value = filesTransferred;
                    await Task.Delay(10); 
                }

                MessageBox.Show("Transfer completed successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("Transfer cancelled.");
                MessageBox.Show("Transfer was cancelled.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Transfer failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                buttonStartTransfer.Enabled = true;
                buttonCancel.Enabled = false;
                progressBarTransfer.Value = 0;
            }
        }

        private void ButtonCancel_Click(object? sender, EventArgs e)
        {
            Debug.WriteLine("Cancel transfer clicked.");
            _cancellationTokenSource?.Cancel();
            buttonStartTransfer.Enabled = true;
            buttonCancel.Enabled = false;
            progressBarTransfer.Value = 0;
            Close();
        }

        private bool IsNetworkPath(string path)
        {
            try
            {
                return path.StartsWith(@"\\") && Directory.Exists(path);
            }
            catch
            {
                return false;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fileItems?.Clear();
                _cancellationTokenSource?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    partial class TransferForm
    {
        private TextBox textBoxDestination;
        private Button buttonBrowse;
        private Button buttonStartTransfer;
        private Button buttonCancel;
        private ListView listViewFilesToTransfer;
        private ProgressBar progressBarTransfer;

        private void InitializeComponent()
        {
            textBoxDestination = new TextBox();
            buttonBrowse = new Button();
            buttonStartTransfer = new Button();
            buttonCancel = new Button();
            listViewFilesToTransfer = new ListView();
            progressBarTransfer = new ProgressBar();

            SuspendLayout();

            Text = "Transfer Files";
            ClientSize = new Size(600, 400);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(300, 200);

            textBoxDestination.Width = ClientSize.Width - 70 - 20;
            textBoxDestination.Top = 10;
            textBoxDestination.Left = 10;
            Controls.Add(textBoxDestination);

            buttonBrowse.Text = "Browse";
            buttonBrowse.Width = 70;
            buttonBrowse.Top = 10;
            buttonBrowse.Left = textBoxDestination.Right + 5;
            Controls.Add(buttonBrowse);

            listViewFilesToTransfer.View = View.Details;
            listViewFilesToTransfer.FullRowSelect = true;
            listViewFilesToTransfer.Columns.Add("Name", 300);
            listViewFilesToTransfer.Columns.Add("Size", 100);
            listViewFilesToTransfer.Top = textBoxDestination.Bottom + 5;
            listViewFilesToTransfer.Left = 10;
            listViewFilesToTransfer.Width = ClientSize.Width - 20;
            listViewFilesToTransfer.Height = ClientSize.Height - textBoxDestination.Height - buttonStartTransfer.Height - progressBarTransfer.Height - 25;
            Controls.Add(listViewFilesToTransfer);

            buttonStartTransfer.Text = "Transfer";
            buttonStartTransfer.Width = 80;
            buttonStartTransfer.Top = listViewFilesToTransfer.Bottom + 5;
            buttonStartTransfer.Left = ClientSize.Width - buttonStartTransfer.Width - buttonCancel.Width - 15;
            Controls.Add(buttonStartTransfer);

            buttonCancel.Text = "Cancel";
            buttonCancel.Width = 80;
            buttonCancel.Top = listViewFilesToTransfer.Bottom + 5;
            buttonCancel.Left = buttonStartTransfer.Right + 5;
            Controls.Add(buttonCancel);

            progressBarTransfer.Top = buttonStartTransfer.Bottom + 5;
            progressBarTransfer.Left = 10;
            progressBarTransfer.Width = ClientSize.Width - 20;
            progressBarTransfer.Height = 20;
            Controls.Add(progressBarTransfer);

            ResumeLayout(false);
        }
    }
}