
namespace Setup
{
    partial class SetupForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SetupForm));
            this.welcomeLabel = new System.Windows.Forms.Label();
            this.stepIndicator = new System.Windows.Forms.Label();
            this.welcomeMessageLabel = new System.Windows.Forms.Label();
            this.installPathLabel = new System.Windows.Forms.Label();
            this.installLocationTextBox = new System.Windows.Forms.TextBox();
            this.browseButton = new System.Windows.Forms.Button();
            this.nonRemovableWarningLabel = new System.Windows.Forms.Label();
            this.progressBar = new System.Windows.Forms.ProgressBar();
            this.progressPercentLabel = new System.Windows.Forms.Label();
            this.currentFileLabel = new System.Windows.Forms.Label();
            this.cancelButton = new System.Windows.Forms.Button();
            this.nextButton = new System.Windows.Forms.Button();
            this.backButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // welcomeLabel
            //
            this.welcomeLabel.AutoSize = true;
            this.welcomeLabel.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.welcomeLabel.Location = new System.Drawing.Point(15, 15);
            this.welcomeLabel.Name = "welcomeLabel";
            this.welcomeLabel.Size = new System.Drawing.Size(151, 21);
            this.welcomeLabel.TabIndex = 0;
            this.welcomeLabel.Text = "Welcome to VaultSync";
            //
            // stepIndicator
            //
            this.stepIndicator.AutoSize = true;
            this.stepIndicator.Location = new System.Drawing.Point(15, 45);
            this.stepIndicator.Name = "stepIndicator";
            this.stepIndicator.Size = new System.Drawing.Size(62, 13);
            this.stepIndicator.TabIndex = 1;
            this.stepIndicator.Text = "Step 1 of 3";
            //
            // welcomeMessageLabel
            //
            this.welcomeMessageLabel.Location = new System.Drawing.Point(15, 75);
            this.welcomeMessageLabel.Name = "welcomeMessageLabel";
            this.welcomeMessageLabel.Size = new System.Drawing.Size(470, 55);
            this.welcomeMessageLabel.TabIndex = 2;
            this.welcomeMessageLabel.Text = "This wizard will guide you through VaultSync installation.\r\n\r\nClick Next to continue.";
            //
            // installPathLabel
            //
            this.installPathLabel.AutoSize = true;
            this.installPathLabel.Location = new System.Drawing.Point(15, 145);
            this.installPathLabel.Name = "installPathLabel";
            this.installPathLabel.Size = new System.Drawing.Size(94, 13);
            this.installPathLabel.TabIndex = 3;
            this.installPathLabel.Text = "Installation folder:";
            //
            // installLocationTextBox
            //
            this.installLocationTextBox.Location = new System.Drawing.Point(15, 163);
            this.installLocationTextBox.Name = "installLocationTextBox";
            this.installLocationTextBox.Size = new System.Drawing.Size(395, 20);
            this.installLocationTextBox.TabIndex = 4;
            this.installLocationTextBox.TextChanged += new System.EventHandler(this.InstallLocation_TextChanged);
            //
            // browseButton
            //
            this.browseButton.Location = new System.Drawing.Point(415, 161);
            this.browseButton.Name = "browseButton";
            this.browseButton.Size = new System.Drawing.Size(75, 23);
            this.browseButton.TabIndex = 5;
            this.browseButton.Text = "Browse";
            this.browseButton.UseVisualStyleBackColor = true;
            this.browseButton.Click += new System.EventHandler(this.BrowseButton_Click);
            //
            // nonRemovableWarningLabel
            //
            this.nonRemovableWarningLabel.AutoSize = true;
            this.nonRemovableWarningLabel.Location = new System.Drawing.Point(15, 190);
            this.nonRemovableWarningLabel.Name = "nonRemovableWarningLabel";
            this.nonRemovableWarningLabel.Size = new System.Drawing.Size(470, 13);
            this.nonRemovableWarningLabel.TabIndex = 6;
            this.nonRemovableWarningLabel.Text = "Warning: Non-removable drive selected. Consider another location for your Vault.";
            this.nonRemovableWarningLabel.Visible = false;
            //
            // progressBar
            //
            this.progressBar.Location = new System.Drawing.Point(15, 145);
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(475, 25);
            this.progressBar.TabIndex = 7;
            //
            // progressPercentLabel
            //
            this.progressPercentLabel.AutoSize = true;
            this.progressPercentLabel.Location = new System.Drawing.Point(15, 175);
            this.progressPercentLabel.Name = "progressPercentLabel";
            this.progressPercentLabel.Size = new System.Drawing.Size(30, 13);
            this.progressPercentLabel.TabIndex = 8;
            this.progressPercentLabel.Text = "0%";
            //
            // currentFileLabel
            //
            this.currentFileLabel.AutoSize = true;
            this.currentFileLabel.Location = new System.Drawing.Point(15, 193);
            this.currentFileLabel.Name = "currentFileLabel";
            this.currentFileLabel.Size = new System.Drawing.Size(83, 13);
            this.currentFileLabel.TabIndex = 9;
            this.currentFileLabel.Text = "Extracting: ...";
            //
            // cancelButton
            //
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.Location = new System.Drawing.Point(415, 300);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 10;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.UseVisualStyleBackColor = true;
            this.cancelButton.Click += new System.EventHandler(this.CancelButton_Click);
            //
            // nextButton
            //
            this.nextButton.Location = new System.Drawing.Point(320, 300);
            this.nextButton.Name = "nextButton";
            this.nextButton.Size = new System.Drawing.Size(75, 23);
            this.nextButton.TabIndex = 11;
            this.nextButton.Text = "Next >";
            this.nextButton.UseVisualStyleBackColor = true;
            this.nextButton.Click += new System.EventHandler(this.NextButton_Click);
            //
            // backButton
            //
            this.backButton.Enabled = false;
            this.backButton.Location = new System.Drawing.Point(225, 300);
            this.backButton.Name = "backButton";
            this.backButton.Size = new System.Drawing.Size(75, 23);
            this.backButton.TabIndex = 12;
            this.backButton.Text = "< Back";
            this.backButton.UseVisualStyleBackColor = true;
            this.backButton.Click += new System.EventHandler(this.BackButton_Click);
            //
            // SetupForm
            //
            this.AcceptButton = this.nextButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(510, 350);
            this.Controls.Add(this.backButton);
            this.Controls.Add(this.nextButton);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.currentFileLabel);
            this.Controls.Add(this.progressPercentLabel);
            this.Controls.Add(this.progressBar);
            this.Controls.Add(this.nonRemovableWarningLabel);
            this.Controls.Add(this.browseButton);
            this.Controls.Add(this.installLocationTextBox);
            this.Controls.Add(this.installPathLabel);
            this.Controls.Add(this.welcomeMessageLabel);
            this.Controls.Add(this.stepIndicator);
            this.Controls.Add(this.welcomeLabel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SetupForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "VaultSync Setup";
            this.Load += new System.EventHandler(this.SetupForm_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label welcomeLabel;
        private System.Windows.Forms.Label stepIndicator;
        private System.Windows.Forms.Label welcomeMessageLabel;
        private System.Windows.Forms.Label installPathLabel;
        private System.Windows.Forms.TextBox installLocationTextBox;
        private System.Windows.Forms.Button browseButton;
        private System.Windows.Forms.Label nonRemovableWarningLabel;
        private System.Windows.Forms.ProgressBar progressBar;
        private System.Windows.Forms.Label progressPercentLabel;
        private System.Windows.Forms.Label currentFileLabel;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.Button nextButton;
        private System.Windows.Forms.Button backButton;
    }
}
