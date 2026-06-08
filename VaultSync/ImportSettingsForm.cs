// Copyright © 2019-2023 Simon Knight
// This file is part of VaultSync.

// VaultSync is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// any later version.

// VaultSync is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with VaultSync.  If not, see<https://www.gnu.org/licenses/>.

using System;
using System.Windows.Forms;

namespace VaultSync
{
    public partial class ImportSettingsForm : Form
    {
        public bool ReplaceSettings { get; private set; }

        public ImportSettingsForm()
        {
            InitializeComponent();
            ReplaceSettings = true;
        }

        private void InitializeComponent()
        {
            this.labelHeader = new System.Windows.Forms.Label();
            this.radioReplace = new System.Windows.Forms.RadioButton();
            this.radioMerge = new System.Windows.Forms.RadioButton();
            this.buttonOK = new System.Windows.Forms.Button();
            this.buttonCancel = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // labelHeader
            //
            this.labelHeader.AutoSize = true;
            this.labelHeader.Location = new System.Drawing.Point(12, 9);
            this.labelHeader.Name = "labelHeader";
            this.labelHeader.Size = new System.Drawing.Size(244, 13);
            this.labelHeader.TabIndex = 0;
            this.labelHeader.Text = "How would you like to import these settings?";
            //
            // radioReplace
            //
            this.radioReplace.AutoSize = true;
            this.radioReplace.Checked = true;
            this.radioReplace.Location = new System.Drawing.Point(15, 36);
            this.radioReplace.Name = "radioReplace";
            this.radioReplace.Size = new System.Drawing.Size(290, 17);
            this.radioReplace.TabIndex = 1;
            this.radioReplace.TabStop = true;
            this.radioReplace.Text = "Replace: Clear existing settings and use imported ones";
            this.radioReplace.UseVisualStyleBackColor = true;
            //
            // radioMerge
            //
            this.radioMerge.AutoSize = true;
            this.radioMerge.Location = new System.Drawing.Point(15, 59);
            this.radioMerge.Name = "radioMerge";
            this.radioMerge.Size = new System.Drawing.Size(265, 17);
            this.radioMerge.TabIndex = 2;
            this.radioMerge.Text = "Merge: Keep existing settings and add new ones";
            this.radioMerge.UseVisualStyleBackColor = true;
            //
            // buttonOK
            //
            this.buttonOK.Location = new System.Drawing.Point(124, 92);
            this.buttonOK.Name = "buttonOK";
            this.buttonOK.Size = new System.Drawing.Size(75, 23);
            this.buttonOK.TabIndex = 3;
            this.buttonOK.Text = "OK";
            this.buttonOK.UseVisualStyleBackColor = true;
            this.buttonOK.Click += new System.EventHandler(this.ButtonOK_Click);
            //
            // buttonCancel
            //
            this.buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.buttonCancel.Location = new System.Drawing.Point(205, 92);
            this.buttonCancel.Name = "buttonCancel";
            this.buttonCancel.Size = new System.Drawing.Size(75, 23);
            this.buttonCancel.TabIndex = 4;
            this.buttonCancel.Text = "Cancel";
            this.buttonCancel.UseVisualStyleBackColor = true;
            this.buttonCancel.Click += new System.EventHandler(this.ButtonCancel_Click);
            //
            // ImportSettingsForm
            //
            this.AcceptButton = this.buttonOK;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.buttonCancel;
            this.ClientSize = new System.Drawing.Size(292, 127);
            this.Controls.Add(this.buttonCancel);
            this.Controls.Add(this.buttonOK);
            this.Controls.Add(this.radioMerge);
            this.Controls.Add(this.radioReplace);
            this.Controls.Add(this.labelHeader);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ImportSettingsForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Import Settings";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.Label labelHeader;
        private System.Windows.Forms.RadioButton radioReplace;
        private System.Windows.Forms.RadioButton radioMerge;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;

        private void ButtonOK_Click(object sender, EventArgs e)
        {
            ReplaceSettings = radioReplace.Checked;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
