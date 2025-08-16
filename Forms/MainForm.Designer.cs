using System.Drawing;
using System.Windows.Forms;

namespace MemoryVirtuosoFileManager.Forms
{
    partial class MainForm
    {
        private TreeView treeViewFolders;
        private ListView listViewFolders;

        private void InitializeComponent()
        {
            treeViewFolders = new TreeView();
            listViewFolders = new ListView();
            SuspendLayout();

            // treeViewFolders
            treeViewFolders.Location = new Point(12, 12);
            treeViewFolders.Size = new Size(381, 426);

            // listViewFolders
            listViewFolders.Location = new Point(407, 12);
            listViewFolders.Size = new Size(381, 426);
            listViewFolders.View = View.Details;
            listViewFolders.VirtualMode = true;

            // MainForm
            ClientSize = new Size(800, 450);
            Controls.Add(listViewFolders);
            Controls.Add(treeViewFolders);
            Text = "Memory Virtuoso File Manager";

            ResumeLayout(false);
        }
    }
}
