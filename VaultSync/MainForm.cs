// Copyright © 2019-2023 Simon Knight
// This file is part of VaultSync.

// VaultSync is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// any later version.

// VaultSync is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
// GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with VaultSync.  If not, see<https://www.gnu.org/licenses/>.

using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Collections;
using System.Diagnostics;

namespace VaultSync
{
    public partial class MainForm : Form
    {
        // Column sorters for each of the lists
        private readonly ListViewColumnSorter syncColumnSorter;
        private readonly ListViewColumnSorter ignoreColumnSorter;

        private DirectoryManagement directoryManager; // single instance of the directory manager
        private ListCache listCache;
        private const int MaxLoginAttempts = 5;

        public MainForm()
        {
            InitializeComponent();

            // Create an instance of a ListView column sorter and assign it 
            // to the ListView controls.
            syncColumnSorter = new ListViewColumnSorter();
            syncList.ListViewItemSorter = syncColumnSorter;

            ignoreColumnSorter = new ListViewColumnSorter();
            ignoreList.ListViewItemSorter = ignoreColumnSorter;
        }

        private string VaultPath()
        {
            return Path.Combine(Directory.GetCurrentDirectory(), "VaultSync");
        }

        // Refresh the file list view with the contents of the directory table from database
        private void RefreshContentView()
        {
            contentsList.BeginUpdate();
            contentsList.SelectedIndices.Clear();
            SetListViewType();
            SetToolEnables();

            contentsList.VirtualListSize = listCache.ResetCache(0, "");
            contentsList.EndUpdate();

            if (contentsList.VirtualListSize == 0)
            {
                // If there is nothing in the content list then show the sync tab
                tabControl.SelectedTab = tabSync;
            }

            SetToolEnables();
        }

        // Refresh the ignore list view with the contents of the ignore table from database
        private void RereshIgnoreView()
        {
            ignoreList.BeginUpdate();
            ignoreList.Items.Clear();
            ignoreList.SelectedItems.Clear();
            directoryManager.LoadIgnore(UpdateIgnoreList);
            ignoreList.EndUpdate();
            ignoreList.Sort();
        }

        // One stop shop for setting control enables
        private void SetToolEnables()
        {
            SetBackEnable();
            SetUpEnable();
            SetSyncEnable();
            SetExtractEnable();
            SetAddEnable();
            SetDeleteEnable();
            SetIgnoreEnable();
            SetEditEnable();
            SetReHostEnable();
        }

        // Can edit on the ignore tab if there are items there
        private void SetEditEnable()
        {
            contextEdit.Enabled = (tabControl.SelectedTab == tabIgnore && ignoreList.Items.Count > 0);
        }

        // Can ignore files on the file tab if there are items there
        private void SetIgnoreEnable()
        {
            contextIgnore.Enabled = (tabControl.SelectedTab == tabVault && contentsList.VirtualListSize > 0);
        }

        // Can go back a directory level on the file tab if there are items there and a parent directory exists
        private void SetBackEnable()
        {
            if (tabControl.SelectedTab == tabVault && contentsList.VirtualListSize > 0)
            {
                for (int index = 0; index < contentsList.VirtualListSize; index += 1)
                {
                    ListViewItem item = listCache.GetItem(index);
                    if (item.Name.Contains(Path.DirectorySeparatorChar))
                    {
                        toolStripUpLevel.Enabled = true;
                        return;
                    }
                }
            }
            toolStripUpLevel.Enabled = false;
        }

        // Sync is enabled if there are any sync items
        private void SetSyncEnable()
        {
            toolStripSyncButton.Enabled = syncList.Items.Count > 0;
        }

        // Can go to the root directory on the file tab if entries exist that are not at the root
        private void SetUpEnable()
        {
            if (tabControl.SelectedTab == tabVault && contentsList.VirtualListSize > 0)
            {
                for (int index = 0; index < contentsList.VirtualListSize; index += 1)
                {
                    ListViewItem item = listCache.GetItem(index);
                    if (item.Name.Contains(Path.DirectorySeparatorChar))
                    {
                        toolStripUp.Enabled = true;
                        return;
                    }
                }
            }
            toolStripUp.Enabled = false;
        }

        // Can extract in the file tab if items are selected or in the context menu if items exist
        private void SetExtractEnable()
        {
            toolExtract.Enabled = (tabControl.SelectedTab == tabVault && contentsList.SelectedIndices.Count > 0);
            contextExtract.Enabled = (tabControl.SelectedTab == tabVault && contentsList.VirtualListSize > 0);
        }

        // Can delete items if any are selected or on the context menu if items exist
        private void SetDeleteEnable()
        {
            if (tabControl.SelectedTab == tabSync)
            {
                toolDelete.Enabled = syncList.SelectedItems.Count > 0;
                contextDelete.Enabled = syncList.Items.Count > 0;
            }
            else if (tabControl.SelectedTab == tabVault)
            {
                toolDelete.Enabled = contentsList.SelectedIndices.Count > 0;
                contextDelete.Enabled = contentsList.VirtualListSize > 0;
            }
            else if (tabControl.SelectedTab == tabIgnore)
            {
                toolDelete.Enabled = ignoreList.SelectedItems.Count > 0;
                contextDelete.Enabled = ignoreList.Items.Count > 0;
            }
        }

        // Can add new items on the sync and ignore tabs. Can add folders on the sync tab.
        private void SetAddEnable()
        {
            if (tabControl.SelectedTab == tabSync)
            {
                toolAddItem.Enabled = toolAddFolder.Enabled = true;
            }
            else if (tabControl.SelectedTab == tabIgnore)
            {
                toolAddItem.Enabled = true;
                toolAddFolder.Enabled = false;
            }
            else
            {
                toolAddItem.Enabled = toolAddFolder.Enabled = false;
            }
        }

        // Can rehost items if any are selected or on the context menu if items exist
        private void SetReHostEnable()
        {
            if (contentsList.SelectedIndices.Count == 0)
            {
                moveHostToolStripMenuItem.Enabled = false;
                return;
            }
            
            var item = listCache.GetItem(contentsList.SelectedIndices[0]); // Item under the mouse
            if (tabControl.SelectedTab == tabVault && contentsList.SelectedIndices.Count > 0)
            {
                var detail = (FileDetail)item.Tag;

                moveHostToolStripMenuItem.Enabled = (detail.Host != "" && detail.Host != Environment.MachineName);
            }
            else
            {
                moveHostToolStripMenuItem.Enabled = false;
            }
        }


        // Action handler to add items to the sync list view.
        // The job parameter isn't used here but is required by other handlers
        private void UpdateSyncList(string host, string path, DataConnector.SyncType type, Action<string> job)
        {
            var item = new ListViewItem(path);
            var typeString = Utils.TypeString(type);
            item.Name = path;
            item.SubItems.Add(typeString);
            item.SubItems.Add(host);
            Utils.SetIcon(item);
            syncList.Items.Add(item);
        }

        // Action handler for the ignore list.
        private void UpdateIgnoreList(string pattern)
        {
            var item = new ListViewItem(pattern)
            {
                Name = pattern
            };
            ignoreList.Items.Add(item);
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            // See if the program is already running and don't let it be run twice
            CheckForExistingProcess();

            // Assign the image cache to the sync and file list views
            ImageCache.Init();
            contentsList.SmallImageList = ImageCache.SmallThumbnail;
            contentsList.LargeImageList = ImageCache.LargeThumbnail;
            syncList.SmallImageList = ImageCache.SmallThumbnail;
        }

        private static void CheckForExistingProcess()
        {
            var me = Process.GetCurrentProcess().ProcessName;
            var count = Process.GetProcesses().Count(proc => proc.ProcessName.Equals(me));

            if (count <= 1) return;
            MessageBoxForm.Show(Strings.DuplicateProcess);

            Application.Exit();
        }

        private void CreateVault()
        {
            var pwd = new ChangePasswordForm();
            if (pwd.ShowDialog() == DialogResult.Cancel)
            {
                Application.Exit();
                return;
            }

            var vaultLocation = VaultPath();
            directoryManager = new DirectoryManagement(pwd.Password, vaultLocation);

            if (directoryManager.Create())
            {
                listCache = new ListCache(directoryManager.Db);
                RereshIgnoreView();
                toolStripChangePwd.Enabled = true;
                toolCleanup.Enabled = true;
                toolHelp.Enabled = true;
                toolUpdate.Enabled = true;
                AutoSync.Enabled = true;
            }
            else
            {
                MessageBoxForm.Show(string.Format(Strings.VaultCreateFailure, vaultLocation));
                Application.Exit();
                return;
            }
        }

        // Keep asking for a password until the database successfully opens, we run out of attempts or the user gives up
        private void TryToOpenTheDatabase()
        {
            var pwd = new PasswordForm();
            for (var i =0; i < MaxLoginAttempts; i += 1)
            {
                if (pwd.ShowDialog() == DialogResult.Cancel)
                {
                    Application.Exit();
                    return;
                }
                var password = pwd.Password;
                pwd.DisplayIncorrectPassword();
                Cursor = Cursors.WaitCursor;
                if (OpenVault(password))
                {
                    toolStripChangePwd.Enabled = true;
                    toolCleanup.Enabled = true;
                    toolHelp.Enabled = true;
                    toolUpdate.Enabled = true;
                    Cursor = Cursors.Arrow;
                    startUpTimer.Enabled = true;
                    startUpTimer.Start();
                    return;
                }
                Cursor = Cursors.Arrow;
            }

            // Failed to open the database within the number of attempts
            MessageBoxForm.Show(Strings.TooManyAttempts);
            
            Application.Exit();
        }

        // Open the vault if the password is correct
        // Return false if the vault won't open
        private bool OpenVault(string password)
        {
            var vaultLocation = VaultPath();
            directoryManager = new DirectoryManagement(password, vaultLocation);

            if (!directoryManager.Open()) return false;
            
            listCache = new ListCache(directoryManager.Db);
            UseWaitCursor = true;
            syncList.BeginUpdate();
            directoryManager.LoadSyncNames(UpdateSyncList, null);
            syncList.EndUpdate();
            syncList.Sort();
            RefreshContentView();
            RereshIgnoreView();
            SetToolEnables();
            SetAutoSync();
            SetViewType();
            UseWaitCursor = false;
            return true;
        }

        private void SetListViewType()
        {
            switch(ViewType.SelectedIndex)
            {
                case 0: contentsList.View = View.LargeIcon; break;
                case 1: contentsList.View = View.SmallIcon; break;
                default: contentsList.View = View.Details; break;
            }            
        }

        private void SetViewType()
        {
            try
            {
                var viewType = directoryManager.Db.GetParameter("view-type");
                ViewType.SelectedIndex = Int32.Parse(viewType);
            }
            catch
            {
                ViewType.SelectedIndex = 2; // Select 'Details' as default
            }
        }

        private void DoAutoSync()
        {
            if (AutoSync.Checked)
            {
                toolStripSyncButton.PerformClick();
            }
        }

        private void SetAutoSync()
        {
            AutoSync.Enabled = true;
            var doAutosync = directoryManager.Db.GetParameter("auto-sync");
            AutoSync.Checked = doAutosync != null && doAutosync.Equals("yes");
        }

        // Most tool enables depend on selection so if it changes reset the enables
        private void FileList_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetToolEnables();
        }

        // Multiselect with shift fires this event
        private void FileList_VirtualItemsSelectionRangeChanged(object sender, ListViewVirtualItemsSelectionRangeChangedEventArgs e)
        {
            SetToolEnables();
        }

        // Endpoint for the event handler for adding a file to the sync list
        // Open a multiselect file dialog and add each file selected
        private void AddFileClick()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Multiselect = true;
                var result = dlg.ShowDialog();

                if (result == DialogResult.OK)
                {
                    syncList.BeginUpdate();
                    foreach (var fileName in dlg.FileNames)
                    {
                        // Skip NTUSER files (Windows user profile files)
                        if (Path.GetFileName(fileName).StartsWith("NTUSER", StringComparison.OrdinalIgnoreCase))
                            continue;

                        // Add the file to the list if it was sucessfully added to the database (duplicates are ignored)
                        AddSyncItem(fileName, DataConnector.SyncType.File);
                    }
                    syncList.EndUpdate();
                    syncList.Sort();
                }
                SetToolEnables();
            }
        }

        // Endpoint for the event handler for adding a folder to the sync list
        // Open a folder browser dialog and add the selected folder
        private void AddFolderClick()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                var result = dlg.ShowDialog();

                if (result == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    // Get the full path to use for ignore patterns
                    var basePath = dlg.SelectedPath;

                    // Scan for immediate subfolders
                    var subfolders = Directory.GetDirectories(dlg.SelectedPath)
                        .Select(Path.GetFileName)
                        .Where(fileName => !string.IsNullOrEmpty(fileName))
                        .Where(fileName => (new DirectoryInfo(Path.Combine(dlg.SelectedPath, fileName)).Attributes &
                                            (FileAttributes.Hidden | FileAttributes.System)) == 0)
                        .ToArray();

                    // If subfolders exist, show the exclusion assistant
                    if (subfolders.Length > 0)
                    {
                        using (var excludeDlg = new SubfolderIgnoreForm())
                        {
                            excludeDlg.SetSubfolders(subfolders);
                            if (excludeDlg.ShowDialog() == DialogResult.OK)
                            {
                                // Add selected subfolders to ignore list with full path
                                foreach (var pattern in excludeDlg.SelectedFolders.Select(folder => basePath + Path.DirectorySeparatorChar + folder + "*"))
                                {
                                    directoryManager.InsertIgnoreItem(pattern);
                                    UpdateIgnoreList(pattern);
                                }
                            }
                        }
                    }

                    AddSyncItem(dlg.SelectedPath, DataConnector.SyncType.Folder);
                    syncList.Sort();
                }
            }
            SetToolEnables();
        }

        private void AddSyncItem(string path, DataConnector.SyncType type)
        {
            // Add the folder to the list if it was sucessfully added to the database (duplicates are ignored)
            if (directoryManager.InsertSyncPoint(Environment.MachineName, path, type))
            {
                UpdateSyncList(Environment.MachineName, path, type, null);
            }
        }

        // Delete selected sync items
        private void DeleteSyncItems()
        {
            syncList.BeginUpdate();
            foreach (ListViewItem item in syncList.SelectedItems)
            {
                directoryManager.DeleteSyncPoint(Environment.MachineName, item.Name);
                syncList.Items.Remove(item);
            }
            syncList.SelectedItems.Clear();
            syncList.EndUpdate();
            syncList.Sort();

            SetToolEnables();
        }

        // End point for an extract event
        // Ask if the file should be extracted to the original folder and provide an alternative folder if not
        // Allow the user to abandon the extract at each stage
        private void ExtractClick()
        {
            DialogResult dialogResult = MessageBoxForm.Show(Strings.AskIfExtractToOriginalFolder, MessageBoxButtons.YesNoCancel);
            switch (dialogResult) {
                case DialogResult.Yes:
                    directoryManager.ExtractFolder = null;
                    break;

                case DialogResult.No:
                    using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                    {
                        dialogResult = dlg.ShowDialog();

                        if (dialogResult == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                        {
                            directoryManager.ExtractFolder = dlg.SelectedPath;
                        }
                        else
                        {
                            return;
                        }
                    }
                    break;

                case DialogResult.Cancel:
                    return;
            }

            DoExtraction();
        }

        // Set up the progress dialog to do the extraction asynchronously
        // The extraction folder has been previously set in the directory manager
        private void DoExtraction()
        {
            List<FileDetail> items = GetSelectionList();

            ProgressForm progress = new ExtractProgressForm(directoryManager, items);
            progress.ShowDialog();
            SetExtractEnable();
        }


        // Context menu handler to add a file to the ignore list
        private void IgnoreClick()
        {
            ListViewItem item = listCache.GetItem(contentsList.SelectedIndices[0]); // Item under the mouse
            FileDetail detail = (FileDetail)item.Tag;
            string pattern;
            if (detail.IsFolder)
            {
                // This is a directory entry so add a wild card to make it ignore all paths below the directory
                // Use the full path from the vault root
                pattern = detail.Path + Path.DirectorySeparatorChar + "*";
            }
            else
            {
                pattern = detail.Path;
            }

            DoIgnoreInsert(pattern);
        }

        // Allow the user to edit the ignore pattern before saving it
        private void DoIgnoreInsert(string pattern)
        {
            IgnorePatternForm dlg = new IgnorePatternForm
            {
                IgnorePattern = pattern
            };
            if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.IgnorePattern))
            {
                ignoreList.BeginUpdate();

                // Update the list only if the item was saved (duplicates are ignored)
                if (directoryManager.InsertIgnoreItem(dlg.IgnorePattern))
                {
                    UpdateIgnoreList(dlg.IgnorePattern);
                }

                // Deselect ignored item
                ignoreList.SelectedItems.Clear();
                ignoreList.EndUpdate();
                ignoreList.Sort();

                SetToolEnables();
            }
        }

        // Return a list of FileDetails from the file view selection list
        private List<FileDetail> GetSelectionList()
        {
            List<FileDetail> items = new List<FileDetail>();
            foreach (int index in contentsList.SelectedIndices)
            {
                ListViewItem item = listCache.GetItem(index);
                if (item.Tag != null)
                {
                    items.Add((FileDetail)(item.Tag));
                }
            }

            return items;
        }

        // Set up a progress dialog to delete the files asynchronously
        private void DeleteVaultItem()
        {
            List<FileDetail> items = GetSelectionList();

            ProgressForm progress = new DeleteProgressForm(directoryManager, items);
            progress.ShowDialog();

            contentsList.BeginUpdate();
            contentsList.SelectedIndices.Clear();
            contentsList.VirtualListSize = listCache.ResetCache();
            contentsList.EndUpdate();
            if (contentsList.VirtualListSize == 0)
            {
                // Everyting in the list has been deleted and possibly also up the directory chain, so display the file list at the root
                ListFromDirectoryRoot();
            }
            else
            {
                SetToolEnables();
            }
        }

        // Selections have changed so update the control enables
        private void ListContentsView_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetToolEnables();
        }

        // Event handler on the file list
        private void ListContentsView_DoubleClick(object sender, EventArgs e)
        {
            FileDetail detail = (FileDetail)listCache.GetItem(contentsList.SelectedIndices[0]).Tag;
            if (detail.IsFolder)
            {
                // Item is a directory so open the next diretory level down
                Int64 parentId = detail.Parent;
                string text = listCache.GetItem(contentsList.SelectedIndices[0]).Name;
                CurrentDirectory.Text = text;

                UseWaitCursor = true;
                contentsList.BeginUpdate();
                SetToolEnables();
                contentsList.VirtualListSize = listCache.ResetCache(parentId, text);
                contentsList.EndUpdate();

                // contentsList.Sort();
                SetToolEnables();
                UseWaitCursor = false;
            }
            else
            {
                // Item is a file so then the file using the system viewer for the file type
                directoryManager.ShowFile(detail);
            }
        }

        // Event handler for the up button
        private void ToolStripUpButton_Click(object sender, EventArgs e)
        {
            ListFromDirectoryRoot();
            SetToolEnables();
        }

        // Display the file list at the root
        private void ListFromDirectoryRoot()
        {
            UseWaitCursor = true;
            contentsList.SelectedIndices.Clear();
            SetToolEnables();
            CurrentDirectory.Text = "";

            contentsList.BeginUpdate();
            contentsList.VirtualListSize = listCache.ResetCache(0, "");
            contentsList.EndUpdate();
            SetToolEnables();
            UseWaitCursor = false;
        }

        // Event handler for the back button
        // Load the contents of the parent folder to the file list
        private void ToolStripUpLevel_Click(object sender, EventArgs e)
        {
            var here = listCache.GetItem(0).Name;
            var path = directoryManager.RemoveLastFolder(here);
            var nextPath = directoryManager.RemoveLastFolder(path);
            CurrentDirectory.Text = nextPath;

            UseWaitCursor = true;
            contentsList.SelectedIndices.Clear();
            SetToolEnables();
            contentsList.BeginUpdate();
            contentsList.VirtualListSize = listCache.ResetCache(directoryManager.FindOrCreatParent(path), nextPath);
            contentsList.EndUpdate();
            SetToolEnables();
            UseWaitCursor = false;
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            directoryManager?.Close();
            Cursor = Cursors.Arrow;
        }

        // Clear all selections when the tab is switched
        private void TabControl_Selected(object sender, TabControlEventArgs e)
        {
            syncList.SelectedItems.Clear();
            contentsList.SelectedIndices.Clear();
            ignoreList.SelectedItems.Clear();
            SetToolEnables();
        }

        // Set up a progress for to perform the sync asynchronously
        private void ToolStripSyncButton_Click(object sender, EventArgs e)
        {
            ProgressForm progress = new SyncProgressForm(directoryManager);
            progress.ShowDialog();
            RefreshContentView();
            SetToolEnables();
        }

        // Delay vault opening until the main form is actually shown
        private void MainForm_Shown(object sender, EventArgs e)
        {
            if (!Directory.Exists(VaultPath()))
            {
                CreateVault();
            }
            else
            {
                TryToOpenTheDatabase();
            }
        }

        private void ToolStripChangePwd_Click(object sender, EventArgs e)
        {
            var dlg = new ChangePasswordForm();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                directoryManager.ChangePassword(dlg.Password);
            }
        }

        private void ToolCleanup_Click(object sender, EventArgs e)
        {
            var progress = new CleanupProgressForm(directoryManager);
            progress.ShowDialog();

            MessageBoxForm.Show(string.Format(Strings.CleanupComplete));
            RefreshContentView();
        }

        private void TabControl_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Delete:
                    if (toolDelete.Enabled)
                    {
                        ProcessDelete();
                    }
                    e.Handled = true;
                    break;

                case Keys.F2:
                    // Show the name of the temp database file
                    MessageBoxForm.Show(directoryManager.TempDbName.Replace('\\', '/')); // Make the path compatible with SQLite command shell
                    e.Handled = true;
                    break;

                case Keys.V:
                    if (e.Control && tabControl.SelectedTab == tabSync)
                    {
                        System.Collections.Specialized.StringCollection files = Clipboard.GetFileDropList();
                        AddDroppedFiles(files);
                        e.Handled = true;
                    }
                    break;
                case Keys.KeyCode:
                case Keys.Modifiers:
                case Keys.None:
                case Keys.LButton:
                case Keys.RButton:
                case Keys.Cancel:
                case Keys.MButton:
                case Keys.XButton1:
                case Keys.XButton2:
                case Keys.Back:
                case Keys.Tab:
                case Keys.LineFeed:
                case Keys.Clear:
                case Keys.Return:
                case Keys.ShiftKey:
                case Keys.ControlKey:
                case Keys.Menu:
                case Keys.Pause:
                case Keys.Capital:
                case Keys.KanaMode:
                case Keys.JunjaMode:
                case Keys.FinalMode:
                case Keys.HanjaMode:
                case Keys.Escape:
                case Keys.IMEConvert:
                case Keys.IMENonconvert:
                case Keys.IMEAccept:
                case Keys.IMEModeChange:
                case Keys.Space:
                case Keys.Prior:
                case Keys.Next:
                case Keys.End:
                case Keys.Home:
                case Keys.Left:
                case Keys.Up:
                case Keys.Right:
                case Keys.Down:
                case Keys.Select:
                case Keys.Print:
                case Keys.Execute:
                case Keys.Snapshot:
                case Keys.Insert:
                case Keys.Help:
                case Keys.D0:
                case Keys.D1:
                case Keys.D2:
                case Keys.D3:
                case Keys.D4:
                case Keys.D5:
                case Keys.D6:
                case Keys.D7:
                case Keys.D8:
                case Keys.D9:
                case Keys.A:
                case Keys.B:
                case Keys.C:
                case Keys.D:
                case Keys.E:
                case Keys.F:
                case Keys.G:
                case Keys.H:
                case Keys.I:
                case Keys.J:
                case Keys.K:
                case Keys.L:
                case Keys.M:
                case Keys.N:
                case Keys.O:
                case Keys.P:
                case Keys.Q:
                case Keys.R:
                case Keys.S:
                case Keys.T:
                case Keys.U:
                case Keys.W:
                case Keys.X:
                case Keys.Y:
                case Keys.Z:
                case Keys.LWin:
                case Keys.RWin:
                case Keys.Apps:
                case Keys.Sleep:
                case Keys.NumPad0:
                case Keys.NumPad1:
                case Keys.NumPad2:
                case Keys.NumPad3:
                case Keys.NumPad4:
                case Keys.NumPad5:
                case Keys.NumPad6:
                case Keys.NumPad7:
                case Keys.NumPad8:
                case Keys.NumPad9:
                case Keys.Multiply:
                case Keys.Add:
                case Keys.Separator:
                case Keys.Subtract:
                case Keys.Decimal:
                case Keys.Divide:
                case Keys.F1:
                case Keys.F3:
                case Keys.F4:
                case Keys.F5:
                case Keys.F6:
                case Keys.F7:
                case Keys.F8:
                case Keys.F9:
                case Keys.F10:
                case Keys.F11:
                case Keys.F12:
                case Keys.F13:
                case Keys.F14:
                case Keys.F15:
                case Keys.F16:
                case Keys.F17:
                case Keys.F18:
                case Keys.F19:
                case Keys.F20:
                case Keys.F21:
                case Keys.F22:
                case Keys.F23:
                case Keys.F24:
                case Keys.NumLock:
                case Keys.Scroll:
                case Keys.LShiftKey:
                case Keys.RShiftKey:
                case Keys.LControlKey:
                case Keys.RControlKey:
                case Keys.LMenu:
                case Keys.RMenu:
                case Keys.BrowserBack:
                case Keys.BrowserForward:
                case Keys.BrowserRefresh:
                case Keys.BrowserStop:
                case Keys.BrowserSearch:
                case Keys.BrowserFavorites:
                case Keys.BrowserHome:
                case Keys.VolumeMute:
                case Keys.VolumeDown:
                case Keys.VolumeUp:
                case Keys.MediaNextTrack:
                case Keys.MediaPreviousTrack:
                case Keys.MediaStop:
                case Keys.MediaPlayPause:
                case Keys.LaunchMail:
                case Keys.SelectMedia:
                case Keys.LaunchApplication1:
                case Keys.LaunchApplication2:
                case Keys.OemSemicolon:
                case Keys.Oemplus:
                case Keys.Oemcomma:
                case Keys.OemMinus:
                case Keys.OemPeriod:
                case Keys.OemQuestion:
                case Keys.Oemtilde:
                case Keys.OemOpenBrackets:
                case Keys.OemPipe:
                case Keys.OemCloseBrackets:
                case Keys.OemQuotes:
                case Keys.Oem8:
                case Keys.OemBackslash:
                case Keys.ProcessKey:
                case Keys.Packet:
                case Keys.Attn:
                case Keys.Crsel:
                case Keys.Exsel:
                case Keys.EraseEof:
                case Keys.Play:
                case Keys.Zoom:
                case Keys.NoName:
                case Keys.Pa1:
                case Keys.OemClear:
                case Keys.Shift:
                case Keys.Control:
                case Keys.Alt:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

        }

        private void AddDroppedFiles(IEnumerable files)
        {
            syncList.BeginUpdate();
            foreach (string path in files)
            {
                if (Directory.Exists(path))
                {
                    AddSyncItem(path, DataConnector.SyncType.Folder);
                }
                else
                {
                    // Skip NTUSER files (Windows user profile files)
                    if (Path.GetFileName(path).StartsWith("NTUSER", StringComparison.OrdinalIgnoreCase))
                        continue;

                    AddSyncItem(path, DataConnector.SyncType.File);
                }
            }
            syncList.EndUpdate();
            syncList.Sort();
        }

        private void ToolDelete_Click(object sender, EventArgs e)
        {
            ProcessDelete();
        }

        private void ProcessDelete()
        {
            if (tabControl.SelectedTab == tabSync)
            {
                DeleteSyncItems();
            }
            else if (tabControl.SelectedTab == tabVault)
            {
                DeleteVaultItem();
            }
            else if (tabControl.SelectedTab == tabIgnore)
            {
                DeleteIgnoreItems();
            }
        }

        // Change the file list column sorting according to the column clicked
        private void ListContentsView_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            // Determine if clicked column is already the column that is being sorted.
            if (e.Column == listCache.SortColumn)
            {
                // Reverse the current sort direction for this column.
                if (listCache.Order == SortOrder.Ascending)
                {
                    listCache.Order = SortOrder.Descending;
                }
                else
                {
                    listCache.Order = SortOrder.Ascending;
                }
            }
            else
            {
                // Set the column number that is to be sorted; default to ascending.
                listCache.SortColumn = e.Column;
                listCache.Order = SortOrder.Ascending;
            }

            // Perform the sort with these new sort options.
            contentsList.BeginUpdate();
            listCache.ResetCache();
            contentsList.EndUpdate();
            ListViewExtensions.SetSortIcon(contentsList, e.Column, listCache.Order);
        }

        // Change the sync list column sorting according to the column clicked
        private void SyncList_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            // Determine if clicked column is already the column that is being sorted.
            if (e.Column == syncColumnSorter.SortColumn)
            {
                // Reverse the current sort direction for this column.
                if (syncColumnSorter.Order == SortOrder.Ascending)
                {
                    syncColumnSorter.Order = SortOrder.Descending;
                }
                else
                {
                    syncColumnSorter.Order = SortOrder.Ascending;
                }
            }
            else
            {
                // Set the column number that is to be sorted; default to ascending.
                syncColumnSorter.SortColumn = e.Column;
                syncColumnSorter.Order = SortOrder.Ascending;
            }

            // Perform the sort with these new sort options.
            syncList.Sort();
            ListViewExtensions.SetSortIcon(syncList, e.Column, syncColumnSorter.Order);
        }

        // Change the ignore list column sorting according to the column clicked
        private void ListIgnore_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            // Determine if clicked column is already the column that is being sorted.
            if (e.Column == ignoreColumnSorter.SortColumn)
            {
                // Reverse the current sort direction for this column.
                if (ignoreColumnSorter.Order == SortOrder.Ascending)
                {
                    ignoreColumnSorter.Order = SortOrder.Descending;
                }
                else
                {
                    ignoreColumnSorter.Order = SortOrder.Ascending;
                }
            }
            else
            {
                // Set the column number that is to be sorted; default to ascending.
                ignoreColumnSorter.SortColumn = e.Column;
                ignoreColumnSorter.Order = SortOrder.Ascending;
            }

            // Perform the sort with these new sort options.
            ignoreList.Sort();
            ListViewExtensions.SetSortIcon(ignoreList, e.Column, ignoreColumnSorter.Order);
        }


        private void ToolExtract_Click(object sender, EventArgs e)
        {
            ExtractClick();
        }

        private void ToolAddFile_Click(object sender, EventArgs e)
        {
            if (tabControl.SelectedTab == tabSync)
            {
                AddFileClick();
            }
            if (tabControl.SelectedTab == tabIgnore)
            {
                AddIgnoreClick();
            }
        }

        private void AddIgnoreClick()
        {
            DoIgnoreInsert("");
        }

        private void DeleteIgnoreItems()
        {
            foreach(ListViewItem item in ignoreList.SelectedItems)
            {
                if (directoryManager.DeleteIgnorePattern(item.Name))
                {
                    ignoreList.Items.Remove(item);
                }
            }
            ignoreList.SelectedItems.Clear();
        }

        private void ToolAddFolder_Click(object sender, EventArgs e)
        {
            AddFolderClick();
        }

        private void ListIgnore_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetToolEnables();
        }

        private void IgnoreList_DoubleClick(object sender, EventArgs e)
        {
            EditIgnoreItem();
        }

        private void EditIgnoreItem()
        {
            IgnorePatternForm dlg = new IgnorePatternForm();
            ListViewItem item = ignoreList.SelectedItems[0];
            dlg.IgnorePattern = item.Name;
            if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.IgnorePattern))
            {
                ignoreList.BeginUpdate();
                directoryManager.DeleteIgnorePattern(item.Name);
                if (directoryManager.InsertIgnoreItem(dlg.IgnorePattern))
                {   
                    item.Name = dlg.IgnorePattern;
                }

                ignoreList.SelectedItems.Clear();
                ignoreList.EndUpdate();
                ignoreList.Sort();

                SetToolEnables();
            }
        }

        private void ContextIgnore_Click(object sender, EventArgs e)
        {
            IgnoreClick();
        }

        private void ContentDelete_Click(object sender, EventArgs e)
        {
            ProcessDelete();
        }

        private void ContextExtract_Click(object sender, EventArgs e)
        {
            ExtractClick();
        }

        private void ContextEdit_Click(object sender, EventArgs e)
        {
            EditIgnoreItem();
        }

        private void ToolHelp_Click(object sender, EventArgs e)
        {
            try
            {
                // Find the help file with the executable
                var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                var path = Path.GetDirectoryName(exe).Replace('\\', '/');
                if (path[path.Length-1] != '/') {
                    path += "/";
                }
                var url = "file:///" + path + "Help/index.html";

                System.Diagnostics.Process.Start(url);
            }
            catch (Exception ex)
            {
                MessageBoxForm.Show("Can't open the help file " + ex.Message);
            }
        }

        private void ContentsList_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            e.Item = listCache.GetItem(e.ItemIndex);
        }

        private void TabControl_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && tabControl.SelectedTab == tabSync)
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void TabControl_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            AddDroppedFiles(files);
        }

        private void ToolUpdate_Click(object sender, EventArgs e)
        {
            UpdateCheckForm check = new UpdateCheckForm(false);
            check.ShowDialog();
        }

        private void StartUpTimer_Tick(object sender, EventArgs e)
        {
            startUpTimer.Stop();
            startUpTimer.Enabled = false;
            DoAutoSync();
            UpdateCheck checker = new UpdateCheck();
            checker.OnVersionResult += OnVersionCheckResult;
            checker.CheckForUdate();
        }

        private void OnVersionCheckResult(UpdateCheck.VersionResult checkResult)
        {
            if (checkResult == UpdateCheck.VersionResult.UpdateAvailable) {
                if (!IsDisposed)
                {

                    if (InvokeRequired)
                    {
                        Action show = delegate
                        {
                            ShowUpateAvailableDialog();
                        };

                        Invoke(show);
                    }
                    else
                    {
                        ShowUpateAvailableDialog();
                    }
                }
            }
        }
        
        private void ShowUpateAvailableDialog()
        {
            UpdateCheckForm check = new UpdateCheckForm(true);
            check.ShowDialog();
        }

        private void OnAutoSyncClick(object sender, EventArgs e)
        {
            var check = "no";
            if (!AutoSync.Checked)
            {
                check = "yes";
            }
 
            directoryManager.Db.UpdateParameter("auto-sync", check);
            SetAutoSync();
        }

        private void MoveHostToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var item = listCache.GetItem(contentsList.SelectedIndices[0]); // Item under the mouse
            var detail = (FileDetail)item.Tag;

            var moveMsg = string.Format(Strings.AskHostMove, detail.Host, Environment.MachineName);
            var dialogResult = MessageBoxForm.Show(moveMsg, MessageBoxButtons.YesNo);
            if (dialogResult != DialogResult.Yes) return;
            directoryManager.MoveHost(detail.Host, Environment.MachineName);
            RefreshContentView();
        }

        private void ViewType_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                var index = ViewType.SelectedIndex.ToString();
                var updated = directoryManager.Db.UpdateParameter("view-type", index);
                if (!updated)
                {
                    MessageBoxForm.Show(Strings.UpdateViewTypeFailed);
                }
            }
            catch
            {
                MessageBoxForm.Show(Strings.UpdateViewTypeFailed);
            }
            SetListViewType();
        }

        private void CurrentDirectory_Click(object sender, EventArgs e)
        {

        }

        private void ExportSettings_Click(object sender, EventArgs e)
        {
            if (directoryManager == null)
            {
                MessageBoxForm.Show("No vault is currently open.");
                return;
            }

            var saveDialog = new SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json",
                FileName = "vault-settings.json"
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var json = directoryManager.Db.ExportSettings();
                    System.IO.File.WriteAllText(saveDialog.FileName, json);
                    MessageBoxForm.Show("Settings exported successfully.");
                }
                catch (Exception ex)
                {
                    MessageBoxForm.Show("Failed to export settings: " + ex.Message);
                }
            }
        }

        private void ImportSettings_Click(object sender, EventArgs e)
        {
            if (directoryManager == null)
            {
                MessageBoxForm.Show("No vault is currently open.");
                return;
            }

            var openDialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json"
            };

            if (openDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var json = System.IO.File.ReadAllText(openDialog.FileName);

                    var importForm = new ImportSettingsForm();
                    if (importForm.ShowDialog() == DialogResult.OK)
                    {
                        if (directoryManager.Db.ImportSettings(json, importForm.ReplaceSettings, true))
                        {
                            MessageBoxForm.Show("Settings imported successfully.");
                            // Refresh the UI to reflect new settings
                            SetAutoSync();
                            SetViewType();
                            RereshIgnoreView();
                            syncList.BeginUpdate();
                            syncList.Items.Clear();
                            directoryManager.LoadSyncNames(UpdateSyncList, null);
                            syncList.EndUpdate();
                            syncList.Sort();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBoxForm.Show("Failed to import settings: " + ex.Message);
                }
            }
        }
    }
}
