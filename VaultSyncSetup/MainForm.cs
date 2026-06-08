using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Management;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Setup
{
    public partial class SetupForm : Form
    {
        private const string ErrorCaption = "VaultSync instalation problem";
        private const string CompletionMessage = "Installation is complete";
        private const string VaultSync = "VaultSync";
        private readonly string archivePath = Path.GetTempFileName();
        private const string InstallDir = "VaultSyncFiles";
        private const bool DeleteExistingFiles = true;

        private int currentStep = 1;
        private const int TotalSteps = 3;
        private CancellationTokenSource extractionCancellation;
        private int totalArchiveEntries;
        private int extractedArchiveCount;
        private bool installationCompleted;
        private bool installationCancelled;

        public SetupForm()
        {
            InitializeComponent();
            ShowStep(1);
        }

        private void ShowStep(int step)
        {
            currentStep = step;
            stepIndicator.Text = "Step " + step + " of " + TotalSteps;

            // Hide all step-specific controls first
            welcomeLabel.Visible = false;
            welcomeMessageLabel.Visible = false;
            installPathLabel.Visible = false;
            installLocationTextBox.Visible = false;
            browseButton.Visible = false;
            nonRemovableWarningLabel.Visible = false;
            progressBar.Visible = false;
            progressPercentLabel.Visible = false;
            currentFileLabel.Visible = false;

            // Reset progress controls
            progressBar.Value = 0;
            progressPercentLabel.Text = "0%";
            currentFileLabel.Text = "Extracting: ...";

            switch (step)
            {
                case 1:
                    // Welcome step
                    welcomeLabel.Visible = true;
                    welcomeMessageLabel.Visible = true;
                    nextButton.Text = "Next >";
                    backButton.Enabled = false;
                    backButton.Visible = true;
                    break;

                case 2:
                    // Install location step
                    installPathLabel.Visible = true;
                    installLocationTextBox.Visible = true;
                    browseButton.Visible = true;
                    // nonRemovableWarningLabel visibility is updated in InstallLocation_TextChanged
                    nextButton.Text = "Install";
                    backButton.Enabled = true;
                    backButton.Visible = true;
                    break;

                case 3:
                    // Installing step - show progress
                    progressBar.Visible = true;
                    progressPercentLabel.Visible = true;
                    currentFileLabel.Visible = true;
                    nextButton.Text = "Close";
                    nextButton.Enabled = false;
                    backButton.Visible = false;
                    browseButton.Enabled = false;
                    installLocationTextBox.Enabled = false;
                    break;
            }
        }

        private void NextButton_Click(object sender, EventArgs e)
        {
            if (currentStep == 1)
            {
                // Go to step 2
                ShowStep(2);
            }
            else if (currentStep == 2)
            {
                // Start installation (go to step 3)
                StartInstallation();
            }
            else if (currentStep == 3 && installationCompleted)
            {
                // Close the form
                Close();
            }
            else if (currentStep == 3 && !installationCompleted)
            {
                // Go back to step 2 to retry
                ShowStep(2);
            }
        }

        private void BackButton_Click(object sender, EventArgs e)
        {
            if (currentStep == 2)
            {
                ShowStep(1);
            }
        }

        private void CancelButton_Click(object sender, EventArgs e)
        {
            if (currentStep == 3 && !installationCompleted && !installationCancelled)
            {
                // Cancel the extraction
                var result = MessageBox.Show(
                    "Are you sure you want to cancel the installation?",
                    "Confirm Cancel",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    extractionCancellation?.Cancel();
                }
            }
            else
            {
                // Just close
                Close();
            }
        }

        private void StartInstallation()
        {
            // Convert single drive letter to proper format (e.g., "D" -> "D:")
            if (installLocationTextBox.Text.Length == 1 && char.IsLetter(installLocationTextBox.Text[0]))
            {
                installLocationTextBox.Text = installLocationTextBox.Text.ToUpper() + ":";
            }

            if (!installLocationTextBox.Text.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                installLocationTextBox.Text += Path.DirectorySeparatorChar;
            }

            var root = Path.GetPathRoot(installLocationTextBox.Text).ToUpper();

            if (IsVaultSyncRunning())
            {
                MessageBox.Show("VaultSync is currently running. Please close it before installing.", ErrorCaption);
                return;
            }

            if (DriveInfo.GetDrives().Any(drive => drive.IsReady && drive.Name.Equals(root)))
            {
                ShowStep(3);
                extractionCancellation = new CancellationTokenSource();

                Task.Run(() =>
                {
                    try
                    {
                        Invoke(new Action(() =>
                        {
                            nextButton.Enabled = false;
                            cancelButton.Text = "Cancel";
                        }));

                        HandleExistingInstall();
                        ExtractArchive();
                        ExtractFiles(extractionCancellation.Token, OnExtractProgress);

                        installationCompleted = true;

                        Invoke(new Action(() =>
                        {
                            currentFileLabel.Text = CompletionMessage;
                            progressPercentLabel.Text = "100%";
                            progressBar.Value = 100;
                            nextButton.Enabled = true;
                            nextButton.Text = "Close";
                            cancelButton.Visible = false;
                        }));
                    }
                    catch (OperationCanceledException)
                    {
                        installationCancelled = true;
                        CleanupPartialExtraction();

                        Invoke(new Action(() =>
                        {
                            currentFileLabel.Text = "Installation cancelled.";
                            nextButton.Enabled = true;
                            nextButton.Text = "Close";
                            cancelButton.Visible = false;
                        }));
                    }
                    catch (Exception ex)
                    {
                        Invoke(new Action(() =>
                        {
                            MessageBox.Show("Installation error: " + ex.Message + "\n\nStack trace:\n" + ex.StackTrace, ErrorCaption);
                            backButton.Visible = true;
                            backButton.Enabled = true;
                            nextButton.Text = "Back";
                            nextButton.Enabled = true;
                            cancelButton.Visible = false;
                        }));
                    }
                });
                return;
            }
            MessageBox.Show("Drive is not ready", ErrorCaption);
        }

        private void OnExtractProgress(string fileName)
        {
            if (extractionCancellation.Token.IsCancellationRequested)
                extractionCancellation.Token.ThrowIfCancellationRequested();

            Invoke(new Action(() =>
            {
                currentFileLabel.Text = $"Extracting: {fileName}";
                var percent = totalArchiveEntries > 0 ? (extractedArchiveCount * 100) / totalArchiveEntries : 0;
                progressBar.Value = Math.Min(percent, 100);
                progressPercentLabel.Text = percent + @"%";
            }));
        }

        private void CleanupPartialExtraction()
        {
            try
            {
                var extractPath = Path.GetFullPath(Path.Combine(installLocationTextBox.Text, InstallDir));
                if (Directory.Exists(extractPath))
                {
                    Directory.Delete(extractPath, true);
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
        }

        private bool IsVaultSyncRunning()
        {
            return Process.GetProcessesByName("VaultSync").Length > 0;
        }

        private void CreateLink()
        {
            // https://stackoverflow.com/questions/1501608/how-do-you-create-an-application-shortcut-lnk-file-in-c-sharp-with-command-li/1501727#1501727
            var filesPath = GetFilesPath();
            var exe = filesPath + "\\VaultSync.exe";

            var wsh = new IWshRuntimeLibrary.WshShell();
            var shortcut = wsh.CreateShortcut(
               installLocationTextBox.Text + "\\VaultSync.lnk") as IWshRuntimeLibrary.IWshShortcut;
            if (shortcut == null) return;
            
            shortcut.Arguments = "";
            shortcut.TargetPath = exe;
            shortcut.WindowStyle = 1;
            shortcut.Description = VaultSync;
            shortcut.WorkingDirectory = filesPath;
            shortcut.IconLocation = exe;
            shortcut.Save();
        }

        private string GetFilesPath()
        {
            return installLocationTextBox.Text + InstallDir;
        }

        private void ExtractArchive()
        {
            var exeName = System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase;
            var fileUri = new Uri(exeName);
            var path = fileUri.LocalPath;

            if (!File.Exists(path))
                throw new Exception("Setup exe not found: " + path);

            using (var fs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var b = new byte[2048];

                fs.Seek(-4, SeekOrigin.End);
                if (fs.Read(b, 0, 4) != 4) return;
                
                var archiveLocation = ((long)b[0] & 0xFF) << 24;
                archiveLocation |= ((long)b[1] & 0xFF) << 16;
                archiveLocation |= ((long)b[2] & 0xFF) << 8;
                archiveLocation |= ((long)b[3] & 0xFF);

                var archiveSize = fs.Length - 4 - archiveLocation;
                fs.Seek(archiveLocation, SeekOrigin.Begin);
                using (var archive = File.Open(archivePath, FileMode.Open, FileAccess.Write))
                {
                    var remaining = archiveSize;
                    while (remaining > 0)
                    {
                        var toRead = (int)Math.Min(b.Length, remaining);
                        var bytes = fs.Read(b, 0, toRead);
                        if (bytes == 0) break;
                        archive.Write(b, 0, bytes);
                        remaining -= bytes;
                    }
                }
            }

        }

        private void ExtractFiles(CancellationToken cancellationToken, Action<string> progressCallback)
        {
            try
            {
                var extractPath = GetFilesPath();

                // Normalizes the path.
                extractPath = Path.GetFullPath(extractPath);

                // Create the base directory
                Directory.CreateDirectory(extractPath);

                // Ensures that the last character on the extraction path is the directory separator char.
                // Without this, a malicious zip file could try to traverse outside of the expected extraction path.
                if (!extractPath.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
                {
                    extractPath += Path.DirectorySeparatorChar;
                }

                extractedArchiveCount = 0;
                if (!File.Exists(archivePath))
                    throw new Exception("Archive temp file not found: " + archivePath);

                using (var archive = ZipFile.OpenRead(archivePath))
                {
                    totalArchiveEntries = archive.Entries.Count;

                    foreach (var entry in archive.Entries)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            cancellationToken.ThrowIfCancellationRequested();

                        // Gets the full path to ensure that relative segments are removed.
                        var destinationPath = Path.GetFullPath(Path.Combine(extractPath, entry.FullName));

                        if (entry.FullName.EndsWith("/"))
                        {
                            Directory.CreateDirectory(destinationPath);
                        }
                        else
                        {

                            // Ordinal match is safest, case-sensitive volumes can be mounted within volumes that
                            // are case-insensitive.
                            if (destinationPath.StartsWith(extractPath, StringComparison.OrdinalIgnoreCase))
                            {
                                if (DeleteExistingFiles && File.Exists(destinationPath))
                                {
                                    File.Delete(destinationPath);
                                }
                                entry.ExtractToFile(destinationPath);
                                extractedArchiveCount++;
                                progressCallback(entry.Name);
                            }
                            else
                            {
                                throw new Exception("Security check failed: " + entry.FullName + " would extract to " + destinationPath + " which is outside " + extractPath);
                            }
                        }
                    }
                }

                CreateLink();
                File.Delete(archivePath);
            }
            catch (Exception)
            {
                try { File.Delete(archivePath); }
                catch
                {
                    // ignored
                }

                throw;
            }
        }

        private void HandleExistingInstall()
        {
            // If there is an existing install then move the vault
            var vaultDir = installLocationTextBox.Text + VaultSync;
            if (!Directory.Exists(vaultDir)) return;
            var filesPath = GetFilesPath();
            if (!Directory.Exists(filesPath)) {
                Directory.CreateDirectory(filesPath);
            }

            Directory.Move(vaultDir, filesPath + "\\" + VaultSync);
            string[] obsoleteFiles = {
                "runtimes",
                "x64",
                "x86",
                "Help",
                "Microsoft.Data.Sqlite.dll",
                "Microsoft.Data.Sqlite.xml",
                "SQLitePCLRaw.batteries_v2.dll",
                "SQLitePCLRaw.core.dll",
                "SQLitePCLRaw.nativelibrary.dll",
                "SQLitePCLRaw.provider.dynamic_cdecl.dll",
                "System.Buffers.dll",
                "System.Buffers.xml",
                "System.Memory.dll",
                "System.Memory.xml",
                "System.Numerics.Vectors.dll",
                "System.Numerics.Vectors.xml",
                "System.Runtime.CompilerServices.Unsafe.dll",
                "System.Runtime.CompilerServices.Unsafe.xml",
                "SQLite.Interop.dll",
                "System.Data.SQLite.dll",
                "VaultSync.exe",
                "VaultSync.exe.config",
                "VaultSync.pdb" };

            foreach (var name in obsoleteFiles)
            {
                var path = installLocationTextBox.Text + name;
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
                else
                {
                    try { File.Delete(path); }
                    catch
                    {
                        // ignored
                    }
                }
            }
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            var dlg = new FolderBrowserDialog
            {
                SelectedPath = installLocationTextBox.Text
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                installLocationTextBox.Text = dlg.SelectedPath;
            }
        }

        private void SetupForm_Load(object sender, EventArgs e)
        {
            // Set default install location
            // Priority: 1. Removable drives (USB flash, SD cards)
            //           2. External drives (USB external hard drives like Backup Plus)
            //           3. Fallback to C: if nothing suitable

            // First, try removable drives
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady || drive.DriveType != DriveType.Removable) continue;
                installLocationTextBox.Text = drive.Name;
                return;
            }

            // If no removable drives, try external USB drives (Fixed drives that are actually external)
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady || drive.DriveType != DriveType.Fixed) continue;
                // Skip C: as it's the system drive, not an external drive
                if (drive.Name == @"C:\") continue;
                if (IsExternalDrive(drive.Name))
                {
                    installLocationTextBox.Text = drive.Name;
                    return;
                }
            }

            // Fallback: install on C: with warning
            installLocationTextBox.Text = @"C:\VaultSync\";
            nonRemovableWarningLabel.Visible = true;
        }

        private static bool IsExternalDrive(string driveName)
        {
            try
            {
                // Get the drive letter without trailing backslash
                var driveLetter = driveName.TrimEnd('\\');

                // Query WMI to check if this is an external/removable drive
                var query = $"SELECT * FROM Win32_LogicalDisk WHERE DeviceID = '{driveLetter}'";
                using (var searcher = new System.Management.ManagementObjectSearcher(query))
                {
                    foreach (var o in searcher.Get())
                    {
                        var disk = (ManagementObject)o;
                        // MediaType 12 (Removable Media) indicates external USB drive
                        // This is how Windows classifies drives like Backup Plus
                        var mediaTypeObj = disk["MediaType"];
                        if (mediaTypeObj == null) continue;
                        var mediaType = Convert.ToUInt32(mediaTypeObj);
                        if (mediaType == 12)
                        {
                            return true;
                        }
                    }
                }
            }
            catch
            {
                // If WMI fails, assume not external
            }
            return false;
        }

        private void InstallLocation_TextChanged(object sender, EventArgs e)
        {
            try
            {
                var root = Path.GetPathRoot(installLocationTextBox.Text).ToUpper();

                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (!drive.Name.Equals(root)) continue;
                    nonRemovableWarningLabel.Visible = drive.DriveType != DriveType.Removable;
                    return;
                }
                nonRemovableWarningLabel.Visible = true;
            }
            catch (Exception)
            {
                // do nothing
            }
        }
    }
}
