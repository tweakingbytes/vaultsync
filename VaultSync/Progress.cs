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
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VaultSync
{
    public abstract partial class ProgressForm : Form
    {
        protected Int64 total;
        private Int64 count;
        private bool aborting;
        protected string currentStatus;
        protected DirectoryManagement manager;
        protected static readonly int CLOSE_DELAY = 200; // Milliseconds to wait after progress completes before closing the form

        public string StatusText
        {
            get => statusLabel.Text;
            set => Invoke(new Action(() => { statusLabel.Text = value; currentStatus = value; }));
        }

        public ProgressForm(DirectoryManagement mgr)
        {
            manager = mgr;
            manager.Abort = false;
            manager.Progress = Progress;
            aborting = false;
            count = 0;
            InitializeComponent();
            statusLabel.Text = string.Empty;
            filePath.Text = string.Empty;
        }

        private void AbortButton_Click(object sender, EventArgs e)
        {
            aborting = manager.Abort = true;
            abortButton.Text = "Cancel in progress";
        }

        abstract protected void ProgressForm_Load(object sender, EventArgs e);

        public void Progress(string item)
        {
            if (total > 0 && !aborting)
            {
                count += 1;
                int percent = (int)((count * 100) / total);
                if (percent > 100)
                {
                    percent = 100;
                }
                Invoke(new Action(() => {progressBar.Value = percent; statusLabel.Text = currentStatus; filePath.Text = item; }));
            }
        }
    }

    public class ExtractProgressForm : ProgressForm
    {
        private readonly List<FileDetail> items;

        public ExtractProgressForm(DirectoryManagement mgr, List<FileDetail> items) : base(mgr)
        {
            this.items = items;
        }

        override protected void ProgressForm_Load(object sender, EventArgs e)
        {
            ExtractFiles();
        }

        async private void ExtractFiles()
        {
            await Task.Run(() => { total = manager.CountSelectedFiles(items); });
            await Task.Run(() => { manager.ExtractFiles(items); });
            await Task.Delay(CLOSE_DELAY);
            Close();
        }
    }

    public class SyncProgressForm : ProgressForm
    {
        public SyncProgressForm(DirectoryManagement mgr) : base(mgr)
        {
        }

        override protected void ProgressForm_Load(object sender, EventArgs e)
        {
            SyncFiles();
        }

        async private void SyncFiles()
        {
            await Task.Run(() => { total = manager.CountSyncFiles(); });
            await Task.Run(() => { manager.SyncFiles(); });
            await Task.Delay(CLOSE_DELAY);
            Close();
        }
    }

    public class DeleteProgressForm : ProgressForm
    {
        private readonly List<FileDetail> items;

        public DeleteProgressForm(DirectoryManagement mgr, List<FileDetail> items) : base(mgr)
        {
            this.items = items;
        }

        override protected void ProgressForm_Load(object sender, EventArgs e)
        {
            DeleteFiles();
        }

        async private void DeleteFiles()
        {
            await Task.Run(() => { total = manager.CountSelectedFiles(items); });
            await Task.Run(() => { manager.DeleteFiles(items); });
            await Task.Delay(CLOSE_DELAY);
            Close();
        }
    }

    public class CleanupProgressForm : ProgressForm
    {
        public Int64 Stage1Count { get; private set; }
        public Int64 Stage2Count { get; private set; }

        public CleanupProgressForm(DirectoryManagement mgr) : base(mgr)
        {
            Stage1Count = 0;
            Stage2Count = 0;
        }

        override protected void ProgressForm_Load(object sender, EventArgs e)
        {
            RunCleanup();
        }

        async private void RunCleanup()
        {
            filePath.Text = string.Empty;

            // Stage 1: Count and execute
            StatusText = Strings.CleanupStage1Files;
            await Task.Run(() => { total = manager.CountCleanupStage1Files(); });
            if (total > 0)
            {
                StatusText = Strings.CleanupStage1Files;
                await Task.Run(() => {
                    manager.DoCleanupStage1();
                    Stage1Count = manager.Counter;
                });
            }

            // Stage 2: Count orphaned files and delete them
            await Task.Run(() => { total = manager.CountCleanupStage2Files(); });
            if (total > 0)
            {
                StatusText = Strings.CleanupStage2Files;
                await Task.Run(() => {
                    manager.DoCleanupStage2();
                    Stage2Count = manager.Counter;
                });
            }

            await Task.Delay(CLOSE_DELAY);
            Close();
        }
    }
}
