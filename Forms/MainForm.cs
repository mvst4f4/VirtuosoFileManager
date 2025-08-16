using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using MemoryVirtuosoFileManager.Models;
using MemoryVirtuosoFileManager.Services;

namespace MemoryVirtuosoFileManager.Forms
{
    public partial class MainForm : Form
    {
        private FileService _fileService;
        private List<FileItem> _currentFiles;

        public MainForm()
        {
            InitializeComponent();
            _fileService = new FileService();
            _currentFiles = new List<FileItem>();

            treeViewFolders.AfterSelect += TreeViewFolders_AfterSelect;
            listViewFolders.RetrieveVirtualItem += ListViewFolders_RetrieveVirtualItem;

            listViewFolders.Columns.Add("Name", 300);
            listViewFolders.Columns.Add("Type", 100);
            listViewFolders.Columns.Add("Size", 100);

            LoadDrives();
        }

        private void LoadDrives()
        {
            treeViewFolders.Nodes.Clear();
            foreach (var drive in DriveInfo.GetDrives())
            {
                TreeNode node = new TreeNode(drive.Name) { Tag = drive.RootDirectory.FullName };
                node.Nodes.Add("Loading...");
                treeViewFolders.Nodes.Add(node);
            }
        }

        private void TreeViewFolders_AfterSelect(object? sender, TreeViewEventArgs e)
        {
            string path = e.Node.Tag?.ToString();
            if (string.IsNullOrEmpty(path)) return;

            LoadItems(path);
            LazyLoadSubfolders(e.Node);
        }

        private void LazyLoadSubfolders(TreeNode node)
        {
            if (node.Nodes.Count == 1 && node.Nodes[0].Text == "Loading...")
            {
                node.Nodes.Clear();
                try
                {
                    foreach (var dir in Directory.GetDirectories(node.Tag?.ToString() ?? ""))
                    {
                        TreeNode child = new TreeNode(Path.GetFileName(dir)) { Tag = dir };
                        child.Nodes.Add("Loading...");
                        node.Nodes.Add(child);
                    }
                }
                catch { /* ignore access denied */ }
            }
        }

        private void LoadItems(string path)
        {
            _currentFiles = _fileService.ListFiles(path);
            listViewFolders.VirtualListSize = _currentFiles.Count;
            listViewFolders.Refresh();
        }

        private void ListViewFolders_RetrieveVirtualItem(object? sender, RetrieveVirtualItemEventArgs e)
        {
            if (e.ItemIndex < 0 || e.ItemIndex >= _currentFiles.Count) return;
            var file = _currentFiles[e.ItemIndex];
            e.Item = new ListViewItem(file.Name)
            {
                SubItems = { file.Type, file.SizeString }
            };
        }
    }
}
