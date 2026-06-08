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

namespace VaultSync
{
    partial class SubfolderIgnoreForm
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
            if (disposing && (components != null))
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
            this.descriptionLabel = new System.Windows.Forms.Label();
            this.subfolderList = new System.Windows.Forms.CheckedListBox();
            this.selectAllButton = new System.Windows.Forms.Button();
            this.deselectAllButton = new System.Windows.Forms.Button();
            this.addToIgnoreListButton = new System.Windows.Forms.Button();
            this.skipButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // descriptionLabel
            // 
            this.descriptionLabel.AutoSize = true;
            this.descriptionLabel.Location = new System.Drawing.Point(16, 11);
            this.descriptionLabel.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.descriptionLabel.Name = "descriptionLabel";
            this.descriptionLabel.Size = new System.Drawing.Size(231, 17);
            this.descriptionLabel.TabIndex = 0;
            this.descriptionLabel.Text = "Select folders to exclude from sync:";
            // 
            // subfolderList
            // 
            this.subfolderList.CheckOnClick = true;
            this.subfolderList.FormattingEnabled = true;
            this.subfolderList.Location = new System.Drawing.Point(20, 34);
            this.subfolderList.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.subfolderList.Name = "subfolderList";
            this.subfolderList.Size = new System.Drawing.Size(476, 242);
            this.subfolderList.TabIndex = 1;
            // 
            // selectAllButton
            // 
            this.selectAllButton.Location = new System.Drawing.Point(20, 287);
            this.selectAllButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.selectAllButton.Name = "selectAllButton";
            this.selectAllButton.Size = new System.Drawing.Size(120, 28);
            this.selectAllButton.TabIndex = 2;
            this.selectAllButton.Text = "Select All";
            this.selectAllButton.UseVisualStyleBackColor = true;
            this.selectAllButton.Click += new System.EventHandler(this.SelectAllClick);
            // 
            // deselectAllButton
            // 
            this.deselectAllButton.Location = new System.Drawing.Point(148, 287);
            this.deselectAllButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.deselectAllButton.Name = "deselectAllButton";
            this.deselectAllButton.Size = new System.Drawing.Size(120, 28);
            this.deselectAllButton.TabIndex = 3;
            this.deselectAllButton.Text = "Deselect All";
            this.deselectAllButton.UseVisualStyleBackColor = true;
            this.deselectAllButton.Click += new System.EventHandler(this.DeselectAllClick);
            // 
            // addToIgnoreListButton
            // 
            this.addToIgnoreListButton.Location = new System.Drawing.Point(377, 287);
            this.addToIgnoreListButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.addToIgnoreListButton.Name = "addToIgnoreListButton";
            this.addToIgnoreListButton.Size = new System.Drawing.Size(120, 28);
            this.addToIgnoreListButton.TabIndex = 4;
            this.addToIgnoreListButton.Text = "Add to Ignore List";
            this.addToIgnoreListButton.UseVisualStyleBackColor = true;
            this.addToIgnoreListButton.Click += new System.EventHandler(this.AddToIgnoreListClick);
            // 
            // skipButton
            // 
            this.skipButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.skipButton.Location = new System.Drawing.Point(260, 287);
            this.skipButton.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.skipButton.Name = "skipButton";
            this.skipButton.Size = new System.Drawing.Size(109, 28);
            this.skipButton.TabIndex = 5;
            this.skipButton.Text = "Skip";
            this.skipButton.UseVisualStyleBackColor = true;
            this.skipButton.Click += new System.EventHandler(this.SkipClick);
            // 
            // SubfolderIgnoreForm
            // 
            this.AcceptButton = this.addToIgnoreListButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.skipButton;
            this.ClientSize = new System.Drawing.Size(513, 328);
            this.Controls.Add(this.skipButton);
            this.Controls.Add(this.addToIgnoreListButton);
            this.Controls.Add(this.deselectAllButton);
            this.Controls.Add(this.selectAllButton);
            this.Controls.Add(this.subfolderList);
            this.Controls.Add(this.descriptionLabel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Margin = new System.Windows.Forms.Padding(4, 4, 4, 4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SubfolderIgnoreForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Folder Exclusion Assistant";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label descriptionLabel;
        private System.Windows.Forms.CheckedListBox subfolderList;
        private System.Windows.Forms.Button selectAllButton;
        private System.Windows.Forms.Button deselectAllButton;
        private System.Windows.Forms.Button addToIgnoreListButton;
        private System.Windows.Forms.Button skipButton;
    }
}
