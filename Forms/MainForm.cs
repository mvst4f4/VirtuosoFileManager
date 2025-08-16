using MemoryVirtuosoFileManager.Models;
using MemoryVirtuosoFileManager.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using VirtuosoFileManager.Forms;

namespace MemoryVirtuosoFileManager.Forms
{
    public partial class MainForm : Form
    {
        private readonly FileService _fileService;
        private readonly List<FileItem> _currentFiles;
        private readonly List<string> _navigationHistory;
        private readonly List<string> _forwardHistory;
        private string currentPath = "";
        private int _historyIndex = -1;
        private bool _isAtRootDrives = true;
        private bool _isDarkMode = false;

        public MainForm()
        {
            _fileService = new FileService();
            _currentFiles = new List<FileItem>(100); 
            _navigationHistory = new List<string>(100); 
            _forwardHistory = new List<string>(100); 

            InitializeComponent();

            if (listViewFiles == null || darkModeCheckBox == null || textBoxDirectory == null || buttonGo == null || buttonBack == null || buttonForward == null || buttonHome == null || buttonTransfer == null || topPanel == null)
            {
                throw new InvalidOperationException("One or more UI controls failed to initialize.");
            }

            listViewFiles.VirtualMode = true;
            listViewFiles.RetrieveVirtualItem += ListViewFiles_RetrieveVirtualItem;
            listViewFiles.DoubleClick += ListViewFiles_DoubleClick;
            listViewFiles.SelectedIndexChanged += ListViewFiles_SelectedIndexChanged;

            buttonGo.Click += ButtonGo_Click;
            textBoxDirectory.KeyDown += TextBoxDirectory_KeyDown;
            buttonBack.Click += ButtonBack_Click;
            buttonForward.Click += ButtonForward_Click;
            buttonHome.Click += ButtonHome_Click;
            buttonTransfer.Click += ButtonTransfer_Click;
            darkModeCheckBox.CheckedChanged += DarkModeCheckBox_CheckedChanged;
            Resize += MainForm_Resize;

            UpdateTheme();

            LoadRootDrives();
        }

        private void ListViewFiles_SelectedIndexChanged(object? sender, EventArgs e)
        {
            buttonTransfer.Enabled = listViewFiles.SelectedIndices.Count > 0;
            Debug.WriteLine($"Selection changed: {listViewFiles.SelectedIndices.Count} items selected, Transfer button enabled: {buttonTransfer.Enabled}");
        }

        private void MainForm_Resize(object? sender, EventArgs e)
        {
            topPanel.Width = ClientSize.Width;
            darkModeCheckBox.Left = 10;
            buttonHome.Left = darkModeCheckBox.Right + 10;
            buttonBack.Left = buttonHome.Right + 5;
            buttonForward.Left = buttonBack.Right + 5;
            buttonTransfer.Left = buttonForward.Right + 5;
            textBoxDirectory.Left = ClientSize.Width - textBoxDirectory.Width - buttonGo.Width - 15;
            buttonGo.Left = textBoxDirectory.Right + 5;
            listViewFiles.Width = ClientSize.Width - 20;
            listViewFiles.Height = ClientSize.Height - topPanel.Height - 15;
        }

        private void DarkModeCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
            _isDarkMode = darkModeCheckBox.Checked;
            UpdateTheme();
        }

        public bool IsDarkMode => _isDarkMode; 

        private void UpdateTheme()
        {
            if (_isDarkMode)
            {
                BackColor = Color.FromArgb(30, 30, 30);
                topPanel.BackColor = Color.FromArgb(45, 45, 45);
                textBoxDirectory.BackColor = Color.FromArgb(60, 60, 60);
                textBoxDirectory.ForeColor = Color.White;
                buttonGo.BackColor = Color.FromArgb(60, 60, 60);
                buttonGo.ForeColor = Color.White;
                buttonBack.BackColor = Color.FromArgb(60, 60, 60);
                buttonBack.ForeColor = Color.White;
                buttonForward.BackColor = Color.FromArgb(60, 60, 60);
                buttonForward.ForeColor = Color.White;
                buttonTransfer.BackColor = Color.FromArgb(60, 60, 60);
                buttonTransfer.ForeColor = Color.White;
                buttonHome.BackColor = Color.FromArgb(60, 60, 60);
                buttonHome.ForeColor = Color.White;
                listViewFiles.BackColor = Color.FromArgb(60, 60, 60);
                listViewFiles.ForeColor = Color.White;
                darkModeCheckBox.ForeColor = Color.White;
            }
            else
            {
                BackColor = SystemColors.Control;
                topPanel.BackColor = Color.LightGray;
                textBoxDirectory.BackColor = SystemColors.Window;
                textBoxDirectory.ForeColor = SystemColors.WindowText;
                buttonGo.BackColor = SystemColors.Control;
                buttonGo.ForeColor = SystemColors.ControlText;
                buttonBack.BackColor = SystemColors.Control;
                buttonBack.ForeColor = SystemColors.ControlText;
                buttonForward.BackColor = SystemColors.Control;
                buttonForward.ForeColor = SystemColors.ControlText;
                buttonTransfer.BackColor = SystemColors.Control;
                buttonTransfer.ForeColor = SystemColors.ControlText;
                buttonHome.BackColor = SystemColors.Control;
                buttonHome.ForeColor = SystemColors.ControlText;
                listViewFiles.BackColor = SystemColors.Window;
                listViewFiles.ForeColor = SystemColors.WindowText;
                darkModeCheckBox.ForeColor = SystemColors.ControlText;
            }
        }

        private void LoadRootDrives()
        {
            _currentFiles.Clear();
            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (!drive.IsReady)
                        {
                            Debug.WriteLine($"Drive {drive.Name} is not ready.");
                            continue;
                        }
                        long totalSize = drive.TotalSize / 1073741824; // GB
                        long usedSize = (drive.TotalSize - drive.TotalFreeSpace) / 1073741824; // GB
                        _currentFiles.Add(new FileItem(drive.Name, "Drive", $"{usedSize} GB/{totalSize} GB", drive.RootDirectory.FullName));
                        Debug.WriteLine($"Loaded drive {drive.Name} with {usedSize} GB/{totalSize} GB");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error loading drive {drive.Name}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading drives: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            listViewFiles.VirtualListSize = _currentFiles.Count;
            listViewFiles.Invalidate();
            UpdateNavigationButtons();
            textBoxDirectory.Text = "Drives";
            _isAtRootDrives = true;
            currentPath = "";
            Debug.WriteLine($"Loaded {_currentFiles.Count} drives.");
        }

        private void LoadDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                MessageBox.Show($"Directory {path} does not exist or is inaccessible.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            currentPath = path;
            _currentFiles.Clear();

            try
            {
                foreach (var dir in Directory.GetDirectories(path))
                {
                    try
                    {
                        var di = new DirectoryInfo(dir);
                        _currentFiles.Add(new FileItem(di.Name, "Directory", "", di.FullName));
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error loading directory {dir}: {ex.Message}");
                    }
                }

                var files = _fileService.ListFiles(path);
                if (files.Count > 1000)
                {
                    files = files.GetRange(0, 1000);
                    Debug.WriteLine($"Capped files to 1000 in {path}");
                }
                _currentFiles.AddRange(files);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading directory {path}: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (_isAtRootDrives)
            {
                _navigationHistory.Clear();
                _forwardHistory.Clear();
                _historyIndex = -1;
                _isAtRootDrives = false;
            }

            if (_historyIndex == -1 || _navigationHistory[_historyIndex] != path)
            {
                _navigationHistory.Add(path);
                _historyIndex++;
                _forwardHistory.Clear(); 
                Debug.WriteLine($"Navigated to {path}, history index: {_historyIndex}");
            }

            textBoxDirectory.Text = path;
            listViewFiles.VirtualListSize = _currentFiles.Count;
            listViewFiles.Invalidate();
            UpdateNavigationButtons();
        }

        private void UpdateNavigationButtons()
        {
            buttonBack.Enabled = _historyIndex > 0 || !_isAtRootDrives;
            buttonForward.Enabled = _forwardHistory.Count > 0;
            Debug.WriteLine($"Navigation buttons: Back={buttonBack.Enabled}, Forward={buttonForward.Enabled}, HistoryIndex={_historyIndex}, IsAtRoot={_isAtRootDrives}");
        }

        private void ListViewFiles_RetrieveVirtualItem(object? sender, RetrieveVirtualItemEventArgs e)
        {
            if (e.ItemIndex < 0 || e.ItemIndex >= _currentFiles.Count)
            {
                Debug.WriteLine($"Invalid item index: {e.ItemIndex}");
                return;
            }

            try
            {
                var file = _currentFiles[e.ItemIndex];
                e.Item = new ListViewItem(file.Name)
                {
                    SubItems = { file.Type, file.SizeString }
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error rendering item {e.ItemIndex}: {ex.Message}");
            }
        }

        private void ListViewFiles_DoubleClick(object? sender, EventArgs e)
        {
            if (listViewFiles.SelectedIndices.Count == 0) return;

            var index = listViewFiles.SelectedIndices[0];
            var file = _currentFiles[index];
            string path = file.FullPath;

            if (Directory.Exists(path))
            {
                LoadDirectory(path);
            }
            else if (File.Exists(path))
            {
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Cannot open file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ButtonGo_Click(object? sender, EventArgs e)
        {
            Debug.WriteLine($"Go button clicked with path: {textBoxDirectory.Text}");
            LoadDirectory(textBoxDirectory.Text);
        }

        private void TextBoxDirectory_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                Debug.WriteLine($"Enter key pressed with path: {textBoxDirectory.Text}");
                LoadDirectory(textBoxDirectory.Text);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void ButtonBack_Click(object? sender, EventArgs e)
        {
            Debug.WriteLine($"Back button clicked, current index: {_historyIndex}, is at root: {_isAtRootDrives}");

            if (_isAtRootDrives) return;

            if (_historyIndex > 0)
            {
                _forwardHistory.Add(_navigationHistory[_historyIndex]);
                _historyIndex--;
                LoadDirectory(_navigationHistory[_historyIndex]);
            }
            else
            {
                LoadRootDrives();
            }
        }

        private void ButtonForward_Click(object? sender, EventArgs e)
        {
            if (_forwardHistory.Count == 0) return;

            Debug.WriteLine($"Forward button clicked, forward count: {_forwardHistory.Count}");
            _historyIndex++;
            string path = _forwardHistory[_forwardHistory.Count - 1];
            _forwardHistory.RemoveAt(_forwardHistory.Count - 1);
            LoadDirectory(path);
        }

        private void ButtonHome_Click(object? sender, EventArgs e)
        {
            Debug.WriteLine("Home button clicked.");
            LoadRootDrives();
        }

        private void ButtonTransfer_Click(object? sender, EventArgs e)
        {
            Debug.WriteLine("Transfer button clicked.");
            if (listViewFiles.SelectedIndices.Count == 0) return;

            var selectedFiles = new List<string>(listViewFiles.SelectedIndices.Count);
            foreach (int index in listViewFiles.SelectedIndices)
            {
                var file = _currentFiles[index];
                if (File.Exists(file.FullPath))
                {
                    selectedFiles.Add(file.FullPath);
                }
            }

            if (selectedFiles.Count > 0)
            {
                using (var transferForm = new TransferForm(selectedFiles, _isDarkMode))
                {
                    transferForm.ShowDialog(this);
                }
            }
            else
            {
                MessageBox.Show("No valid files selected for transfer.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _currentFiles?.Clear();
                _navigationHistory?.Clear();
                _forwardHistory?.Clear();
            }
            base.Dispose(disposing);
        }
    }
}

namespace MemoryVirtuosoFileManager.Forms
{
    partial class MainForm
    {
        private Panel topPanel;
        private TextBox textBoxDirectory;
        private Button buttonGo;
        private Button buttonBack;
        private Button buttonForward;
        private Button buttonHome;
        private Button buttonTransfer;
        private ListView listViewFiles;
        private CheckBox darkModeCheckBox;

        private void InitializeComponent()
        {
            topPanel = new Panel();
            textBoxDirectory = new TextBox();
            buttonGo = new Button();
            buttonBack = new Button();
            buttonForward = new Button();
            buttonHome = new Button();
            buttonTransfer = new Button();
            listViewFiles = new ListView();
            darkModeCheckBox = new CheckBox();

            SuspendLayout();

            Text = "Virtuoso File Manager";
            ClientSize = new Size(800, 600);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(400, 300);

            topPanel.Height = 40;
            topPanel.Top = 0;
            topPanel.Left = 0;
            topPanel.Width = ClientSize.Width;
            topPanel.BackColor = Color.LightGray;
            Controls.Add(topPanel);

            darkModeCheckBox.Text = "Dark Mode";
            darkModeCheckBox.Width = 100;
            darkModeCheckBox.Top = 8;
            darkModeCheckBox.Left = 10;
            topPanel.Controls.Add(darkModeCheckBox);

            buttonHome.Text = "Home";
            buttonHome.Width = 60;
            buttonHome.Top = 8;
            buttonHome.Left = darkModeCheckBox.Right + 10;
            topPanel.Controls.Add(buttonHome);

            buttonBack.Text = "<";
            buttonBack.Width = 40;
            buttonBack.Top = 8;
            buttonBack.Left = buttonHome.Right + 5;
            buttonBack.Enabled = false;
            topPanel.Controls.Add(buttonBack);

            buttonForward.Text = ">";
            buttonForward.Width = 40;
            buttonForward.Top = 8;
            buttonForward.Left = buttonBack.Right + 5;
            buttonForward.Enabled = false;
            topPanel.Controls.Add(buttonForward);

            buttonTransfer.Text = "Transfer";
            buttonTransfer.Width = 60;
            buttonTransfer.Top = 8;
            buttonTransfer.Left = buttonForward.Right + 5;
            buttonTransfer.Enabled = false;
            topPanel.Controls.Add(buttonTransfer);

            textBoxDirectory.Width = 200;
            textBoxDirectory.Top = 8;
            textBoxDirectory.Left = ClientSize.Width - textBoxDirectory.Width - buttonGo.Width - 15;
            topPanel.Controls.Add(textBoxDirectory);

            buttonGo.Text = "Go";
            buttonGo.Width = 60;
            buttonGo.Top = 8;
            buttonGo.Left = textBoxDirectory.Right + 5;
            topPanel.Controls.Add(buttonGo);

            listViewFiles.View = View.Details;
            listViewFiles.FullRowSelect = true;
            listViewFiles.MultiSelect = true; 
            listViewFiles.Columns.Add("Name", 300);
            listViewFiles.Columns.Add("Type", 100);
            listViewFiles.Columns.Add("Size", 100);
            listViewFiles.Top = topPanel.Bottom + 5;
            listViewFiles.Left = 10;
            listViewFiles.Width = ClientSize.Width - 20;
            listViewFiles.Height = ClientSize.Height - topPanel.Height - 15;
            Controls.Add(listViewFiles);

            ResumeLayout(false);
        }
    }
}