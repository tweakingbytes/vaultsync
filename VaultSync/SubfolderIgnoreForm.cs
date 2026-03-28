// Copyright © 2019-2023 Simon Knight
// This file is part of VaultSync.

// VaultSync is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// any later version.

// VaultSync is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See the GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with VaultSync.  If not, see<https://www.gnu.org/licenses/>.

using System.Collections.Generic;
using System.Windows.Forms;

namespace VaultSync
{
    public partial class SubfolderIgnoreForm : Form
    {
        private int lastSelectedIndex = -1;
        private bool isRangeSelection = false;

        public SubfolderIgnoreForm()
        {
            InitializeComponent();
            subfolderList.MouseDown += SubfolderList_MouseDown;
            subfolderList.ItemCheck += SubfolderList_ItemCheck;
        }

        private void SubfolderList_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (isRangeSelection) return;

            if (Control.ModifierKeys.HasFlag(Keys.Shift) && lastSelectedIndex >= 0)
            {
                e.NewValue = e.CurrentValue;
            }
        }

        public List<string> SelectedFolders { get; private set; } = new List<string>();

        public void SetSubfolders(string[] subfolders)
        {
            subfolderList.Items.Clear();
            subfolderList.Items.AddRange(subfolders);
        }

        private void SubfolderList_MouseDown(object sender, MouseEventArgs e)
        {
            int clickedIndex = subfolderList.IndexFromPoint(e.Location);
            if (clickedIndex < 0) return;

            if (Control.ModifierKeys.HasFlag(Keys.Shift) && lastSelectedIndex >= 0)
            {
                int start = System.Math.Min(lastSelectedIndex, clickedIndex);
                int end = System.Math.Max(lastSelectedIndex, clickedIndex);
                bool checkState = subfolderList.GetItemChecked(lastSelectedIndex);

                isRangeSelection = true;
                for (int i = start; i <= end; i++)
                {
                    subfolderList.SetItemChecked(i, checkState);
                }
                isRangeSelection = false;
            }
            else
            {
                lastSelectedIndex = clickedIndex;
            }
        }

        private void SelectAllClick(object sender, System.EventArgs e)
        {
            for (int i = 0; i < subfolderList.Items.Count; i++)
            {
                subfolderList.SetItemChecked(i, true);
            }
        }

        private void DeselectAllClick(object sender, System.EventArgs e)
        {
            for (int i = 0; i < subfolderList.Items.Count; i++)
            {
                subfolderList.SetItemChecked(i, false);
            }
        }

        private void AddToIgnoreListClick(object sender, System.EventArgs e)
        {
            SelectedFolders.Clear();
            foreach (var item in subfolderList.CheckedItems)
            {
                SelectedFolders.Add(item.ToString());
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private void SkipClick(object sender, System.EventArgs e)
        {
            SelectedFolders.Clear();
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
