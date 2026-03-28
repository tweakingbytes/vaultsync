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
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading;
using System.Drawing;

namespace VaultSync
{

    // This class wraps all the directory and file operations
    public class DirectoryManagement
    {
        private string password;
        private readonly string vaultLocation;
        private readonly string dbName;
        private readonly string root;
        private const string ValidationParam = "validation_start";
        private RijndaelManaged encryptionKey;
        private IgnorePatternMatcher ignoreMatcher;

        enum ApplyState { Ask, YesAll, Yes, No, NoAll, Cancel };
        private ApplyState applyState;
        private string validationStartPoint;
        private bool fastForwardValidation;
        private const long Headroom = 1024 * 1024 * 5; // Keep at least 5MB free on the device

        public string TempDbName { get; }
        public DataConnector Db { get; private set; }

        internal long Counter { get; set; }

        public Action<string> Progress { get; set; }
        public string ExtractFolder { get; set; }

        public DirectoryManagement(string password, string vaultLocation)
        {
            Abort = false;
            this.password = password;
            this.vaultLocation = vaultLocation;
            dbName = Path.Combine(vaultLocation, "index.dat");
            TempDbName = Path.GetTempFileName();
            root = Path.GetPathRoot(dbName);
        }

        public bool Create()
        {
            // Create a new vault directory and encryption control file. Open a temporary index database file.
            Directory.CreateDirectory(vaultLocation);
            encryptionKey = FileEncryption.KeyManagement(GenerateControlPath(), password);
            if (encryptionKey == null)
            {
                return false;
            }

            Db = new DataConnector(TempDbName);
            Db.CreateDBIfNecessary();
            Db.UpdateSchema(); // handle schema changes
            AddDefaultIgnorePatterns();
            Db.DataChanged = true; // force database save on close even if no changes are made, otherwise the vault directory is incomplete
            return true;
        }

        private void AddDefaultIgnorePatterns()
        {
            // Add default ignore patterns for common Windows system folders and files
            var defaultPatterns = new[]
            {
                "AppData",
                "NTUSER*",
                "ntuser.dat*"
            };

            foreach (var pattern in defaultPatterns)
            {
                try
                {
                    var result = Db.InsertIgnoreItem(pattern);
                    if (result)
                    {
                    }
                }
                catch (Exception e)
                {
                    Debug.WriteLine("Failed to add ignore pattern " + pattern + ": " + e.Message);
                }
            }
        }

        public bool Open()
        {
            // Get the encryption key
            encryptionKey = FileEncryption.KeyManagement(GenerateControlPath(), password);
            if (encryptionKey == null)
            {
                return false;
            }

            FileEncryption.FileDecrypt(dbName, TempDbName, encryptionKey);
            Db = new DataConnector(TempDbName);
            if (!Db.IsValid())
            {
                Db.Close();
                Db = null;
                DeleteTempDb();
                return false;
            }
            Db.UpdateSchema(); // handle future schema changes
            AddDefaultIgnorePatterns();
            return true;
        }

        private void DeleteTempDb()
        {
            if (File.Exists(TempDbName))
            {
                File.Delete(TempDbName);
            }
        }

        public void Close()
        {
            if (Db == null) return;

            Abort = true;

            try
            {
                Db.Vacuum();
                Db.Close(); // Force the database engine to release the file so it can be moved

                if (Db.DataChanged)
                {
                    SaveNewDatabase();
                }
                DeleteTempDb();
            }
            catch (Exception e)
            {
                MessageBoxForm.Show("Problem with close: " + e.Message);
            }
        }

        private void SaveNewDatabase()
        {
            // Exchange the encrypted database for the new one, keeping the most recent as a backup

            var newDb = dbName + "1";
            if (File.Exists(newDb))
            {
                File.Delete(newDb); // file should not exist but it will if the last save had an exception
            }

            try
            {
                FileEncryption.FileEncrypt(TempDbName, newDb, encryptionKey);
            }
            catch (Exception)
            {
                // File still hasn't been released. Try another garbage collect and wait a bit
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Thread.Sleep(200);
                FileEncryption.FileEncrypt(TempDbName, newDb, encryptionKey);
            }

            // Rename the current database as the backup, removing any previous version
            if (File.Exists(dbName))
            {
                var backupName = Path.ChangeExtension(dbName, "bak");
                if (backupName != null)
                {
                    File.Delete(backupName);
                    File.Move(dbName, backupName);
                }
            }
            // Replace the newly vacated database name with the new one and remove the temporary
            File.Move(newDb, dbName);
            File.Delete(TempDbName);
        }

        private long GetDbFileSize()
        {
            var fi = new FileInfo(TempDbName);
            return fi.Length;
        }

        private bool IsInsufficientSpace(long fileSize)
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady || !drive.Name.Equals(root)) continue;
                
                // Note: The old index is already on the disk and is kept for safety, so only need to account for the size of new index
                if ((drive.AvailableFreeSpace - GetDbFileSize() - fileSize) < Headroom)
                {
                    MessageBox.Show(Strings.OutOfSpace);
                    Abort = true;
                    return true;
                }
                break;
            }
            return false;
        }

        public bool Abort { get ; set ; }

        public void SyncFiles()
        {
            SetupIgnoreMatcher();
            LoadSyncNames(SyncAction, SyncFile);
            if (encryptCount > 0)
            {
                encryptDone.WaitOne();
            }
            ValidateEncryption();
        }

        public long CountSyncFiles()
        {
            SetupIgnoreMatcher();
            Counter = 0;
            LoadSyncNames(SyncAction, Count);
            return Counter;
        }

        public void Count(string path)
        {
            Counter += 1;
        }

        private void SyncAction(string host, string path, DataConnector.SyncType type, Action<string> job)
        {
            if (type == DataConnector.SyncType.Folder)
            {
                SyncDirectory(path, job);
            }
            else
            {
                if (ignoreMatcher.IgnoreFile(path)) return;

                Progress?.Invoke(path);
                job(path);
            }
        }

        private void SyncDirectory(string dirRoot, Action<string> job)
        {
            EnumerateDirectory(false, dirRoot, job);
        }

        private void EnumerateDirectory(bool silent, string dirRoot, Action<string> job)
        {
            try
            {
                var fi = new FileInfo(dirRoot);
                var fa = fi.Attributes;
                if ((fa & (FileAttributes.System | FileAttributes.ReparsePoint | FileAttributes.Hidden)) != 0
                    || (ignoreMatcher != null && ignoreMatcher.IgnoreFile(dirRoot)))
                {
                    return; // Skip this directory
                }

                EnumerateFiles(silent, dirRoot, job);
                foreach (var dir in Directory.EnumerateDirectories(dirRoot))
                {
                    if (Abort) return;

                    // Skip hidden, system, and reparse point directories
                    var di = new DirectoryInfo(dir);
                    if ((di.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0)
                        continue;

                    // Skip directories matching ignore patterns
                    if (ignoreMatcher != null && ignoreMatcher.IgnoreFile(dir))
                        continue;

                    EnumerateDirectory(silent, dir, job);
                }
            }
            catch (Exception e)
            {
                var fi = new FileInfo(dirRoot);
                var fa = fi.Attributes;
                MessageBoxForm.Show(string.Format(Strings.EnumerateDirectoryFailed, dirRoot, e.Message, fa.ToString()));
            }
        }

        private void EnumerateFiles(bool silent, string dir, Action<string> job)
        {
            try
            {
                foreach (var path in Directory.EnumerateFiles(dir))
                {
                    if (Abort) return;
                    if (ignoreMatcher != null &&  ignoreMatcher.IgnoreFile(path)) continue;

                    // Skip NTUSER files (Windows user profile files) - case insensitive
                    var fileName = Path.GetFileName(path);
                    if (fileName.StartsWith("NTUSER", StringComparison.OrdinalIgnoreCase)) continue;

                    // Skip 'nul' files (artifact of Claude Code on Windows)
                    if (fileName.Equals("nul", StringComparison.OrdinalIgnoreCase)) continue;

                    if (!silent)
                    {
                        Progress?.Invoke(path);
                    }
                    job(path);
                }
            }
            catch (Exception e)
            {
                var fi = new FileInfo(dir);
                var fa = fi.Attributes;
                MessageBoxForm.Show(string.Format(Strings.EnumerateDirectoryFailed, dir, e.Message, fa.ToString()));
            }
        }

        public void SyncFile(string path)
        {
            if (Abort) return;

            FileInfo fi;
            try
            {
                fi = new FileInfo(path);
                if (IsInsufficientSpace(fi.Length))
                {
                    return;
                }
            }
            catch (FileNotFoundException)
            {
                // Ignore missing files
                return;
            }

            var fd = Db.GetFileDetails(path);
            if (fd == null)
            {
 
                fd = new FileDetail(path, Guid.NewGuid().ToString(), fi.Length, fi.CreationTimeUtc.ToFileTimeUtc(), fi.LastWriteTimeUtc.ToFileTimeUtc(), Db.FindOrCreatParent(path), Environment.MachineName);
                try
                {
                    Db.InsertFileDetail(fd);
                    EncryptFile(path, fd.EncryptedName);
                }
                catch (Exception e)
                {
                    var result = MessageBoxForm.Show(string.Format(Strings.SyncFailure, path, e.Message), MessageBoxButtons.OKCancel);
                    if (result == DialogResult.Cancel)
                        Abort = true;
                    DeleteFile(path, fd.EncryptedName, Environment.MachineName);
                }
            }
            else
            {
                if (fd.Size == fi.Length && fd.ModDate == fi.LastWriteTimeUtc.ToFileTimeUtc()) return;
                
                try
                {
                    fd.Size = fi.Length;
                    fd.ModDate = fi.LastWriteTimeUtc.ToFileTimeUtc();

                    Db.UpdateFileDetail(fd);
                    EncryptFile(path, fd.EncryptedName);
                }
                catch (Exception e)
                {
                    var result = MessageBoxForm.Show(string.Format(Strings.SyncFailure, path, e.Message), MessageBoxButtons.OKCancel);
                    if (result == DialogResult.Cancel)
                        Abort = true;
                }
            }
        }
        
        private static readonly SemaphoreSlim EncryptSemaphore = new SemaphoreSlim(5);
        private int encryptCount;
        private readonly AutoResetEvent encryptDone = new AutoResetEvent(false);

        private static readonly SemaphoreSlim DecryptSemaphore = new SemaphoreSlim(5);
        private int decryptCount;
        private readonly AutoResetEvent decryptDone = new AutoResetEvent(false);

        private void EncryptFile(string path, string encryptedName)
        {
            if (Abort) return;

            EncryptSemaphore.Wait();
            if (Abort) return;
            var encPath = GenerateEncryptedFilePath(encryptedName);
            var keyBytes = encryptionKey.Key;
            var ivBytes = encryptionKey.IV;
            Task.Run(() =>
            {
                try
                {
                    if (Abort) return;
                    Interlocked.Increment(ref encryptCount);
                    FileEncryption.FileEncrypt(path, encPath, keyBytes, ivBytes);
                }
                finally
                {
                    EncryptSemaphore.Release();
                    if (Interlocked.Decrement(ref encryptCount) == 0)
                    {
                        encryptDone.Set();
                    }
                }
            });
        }

        private void DecryptFile(string encryptedName, string path)
        {
            var encPath = GenerateEncryptedFilePath(encryptedName);
            var keyBytes = encryptionKey.Key;
            var ivBytes = encryptionKey.IV;
            if (Abort) return;
            DecryptSemaphore.Wait();
            if (Abort) return;
            Interlocked.Increment(ref decryptCount);
            Task.Run(() =>
            {
                try
                {
                    if (Abort) return;
                    Interlocked.Increment(ref decryptCount);
                    var aes = new RijndaelManaged();
                    aes.Key = keyBytes;
                    aes.IV = ivBytes;
                    aes.Mode = CipherMode.CFB;
                    FileEncryption.FileDecrypt(encPath, path, aes);
                }
                finally
                {
                    DecryptSemaphore.Release();
                    if (Interlocked.Decrement(ref decryptCount) == 0)
                    {
                        decryptDone.Set();
                    }
                }
            });
        }

        private void DeleteFile(string path, string host, string encryptedName)
        {
            if (Abort) return;

            // File delete         
            Progress?.Invoke(path);
            File.Delete(GenerateEncryptedFilePath(encryptedName));
            Db.DeleteFile(path, host);
        }

        private void ValidationAction(string path)
        {
            if (Abort) return;

            if (Path.GetExtension(path).Length > 0)
            {
                return; // Skip control files. Data files have no extension.
            }

            string encryptedName = Path.GetFileName(path);

            if (fastForwardValidation && !validationStartPoint.Equals(encryptedName))
            {
                return; // Skip until start point reached
            }

            fastForwardValidation = false;

            if (!Db.IndexExists(encryptedName))
            {
                File.Delete(path); // file is not indexed so delete it
            }

            validationStartPoint = encryptedName;
        }

        public void ValidateIndex()
        {
            validationStartPoint = Db.GetParameter(ValidationParam);
            if (validationStartPoint == null)
            {
                validationStartPoint = "";
            }
            fastForwardValidation = !string.IsNullOrEmpty(validationStartPoint);

            EnumerateDirectory(true, vaultLocation, ValidationAction);

            if (!Abort)
            {
                // Clean finish of validation
                validationStartPoint = "";
            }
            Db.UpdateParameter(ValidationParam, validationStartPoint);
        }

        // Validate that all files in the database have corresponding encrypted files
        public void ValidateEncryption()
        {
            Db.ListAllItems(ValidateEncryptionAction);
        }

        private void ValidateEncryptionAction(FileDetail detail)
        {
            if (Abort) return;
            if (detail.IsFolder) return;

            string encPath = GenerateEncryptedFilePath(detail.EncryptedName);
            if (!File.Exists(encPath))
            {
                // Missing encrypted file indicates a problem - report it
                MessageBoxForm.Show(string.Format("Missing encrypted file for: {0}\r\nEncrypted path: {1}", detail.Path, encPath));
                Abort = true;
            }
        }

        // Count files for stage 1 cleanup (matching ignore patterns)
        public Int64 CountCleanupStage1Files()
        {
            SetupIgnoreMatcher();
            Counter = 0;
            Db.ListAllItems(CleanupStage1CountAction);
            return Counter;
        }

        // Execute stage 1 cleanup
        public void DoCleanupStage1()
        {
            SetupIgnoreMatcher();
            Db.ListAllItems(CleanupStage1Action);
        }

        // Count action for stage 1
        private void CleanupStage1CountAction(FileDetail detail)
        {
            if (detail.IsFolder) return;
            if (ignoreMatcher != null && ignoreMatcher.IgnoreFile(detail.Path))
                Counter += 1;
        }

        // Delete action for stage 1
        private void CleanupStage1Action(FileDetail detail)
        {
            if (Abort) return;
            if (detail.IsFolder) return;
            if (ignoreMatcher != null && ignoreMatcher.IgnoreFile(detail.Path))
            {
                Progress?.Invoke(detail.Path);
                DeleteFile(detail.Path, detail.Host, detail.EncryptedName);
                Counter += 1;
            }
        }

        // Count files for stage 2 cleanup (orphaned encrypted files)
        public Int64 CountCleanupStage2Files()
        {
            Counter = 0;
            EnumerateDirectory(true, vaultLocation, CleanupStage2CountAction);
            return Counter;
        }

        // Count action for stage 2
        private void CleanupStage2CountAction(string path)
        {
            if (Abort) return;
            if (Path.GetExtension(path).Length > 0) return;

            string encryptedName = Path.GetFileName(path);
            if (!Db.IndexExists(encryptedName))
            {
                Counter += 1;
            }
        }

        // Execute stage 2 cleanup
        public void DoCleanupStage2()
        {
            EnumerateDirectory(true, vaultLocation, CleanupStage2Action);
            Db.DeleteChildlessFolders();
        }

        // Delete action for stage 2
        private void CleanupStage2Action(string path)
        {
            if (Abort) return;
            if (Path.GetExtension(path).Length > 0) return;

            string encryptedName = Path.GetFileName(path);
            if (!Db.IndexExists(encryptedName))
            {
                Progress?.Invoke(path);
                File.Delete(path);
                Counter += 1;
            }
        }

        private string GenerateEncryptedFilePath(string encryptedName)
        {
            string encDir = Path.Combine(vaultLocation, encryptedName.Substring(0, 2));
            if (!Directory.Exists(encDir))
            {
                Directory.CreateDirectory(encDir);
            }

            var encPath = Path.Combine(encDir, encryptedName);
            return encPath;
        }

        private string GenerateControlPath()
        {
            return Path.Combine(vaultLocation, "control.dat");
        }

        private string GenerateExtractPath(FileDetail item)
        {
            return string.IsNullOrEmpty(ExtractFolder) ? item.Path : Path.Combine(ExtractFolder, RemoveRoot(item.Path));
        }
        

        public void LoadSyncNames(Action<string, string, DataConnector.SyncType, Action<string>> action, Action<string> job)
        {
            Db.ListSyncPoints(action, job);
        }

        public bool InsertSyncPoint(string host, string path, DataConnector.SyncType type)
        {
            return Db.InsertSyncPoint(host, path, type);
        }

        public void DeleteSyncPoint(string host, string path)
        {
            Db.DeleteSyncPoint(host, path);
        }

        public void DeleteFile(FileDetail item)
        {
            if (item.IsFolder)
            {
                // Directory delete
                if (Abort) return;

                Db.ListContents(DeleteFile, item.Parent, "");
            }
            else
            {
                // File delete          
                DeleteFile(item.Path, item.Host, item.EncryptedName);
            }
        }

        public void ExtractFiles(List<FileDetail> items)
        {
            applyState = ApplyState.Ask;
            foreach (var item in items)
            {
                ExtractFile(item);
            }
            if (decryptCount > 0)
            {
                decryptDone.WaitOne();
            }
        }

        public void ExtractFile(FileDetail item)
        {
            if (Abort) return;

            if (item.IsFolder)
            {
                // Directory extract
                Db.ListContents(ExtractFile, item.Parent, "");
            }
            else
            {
                ExtractTheFile(item);
            }
        }

        private void ExtractTheFile(FileDetail item)
        {
            if (!CheckExtractionOk(item)) return;

            // File extract
            var extractFolder = GenerateExtractPath(item);

            Directory.CreateDirectory(Path.GetDirectoryName(extractFolder) ?? string.Empty);

            Progress?.Invoke(item.Path);
            DecryptFile(item.EncryptedName, extractFolder);
        }

        private bool CheckExtractionOk(FileDetail item)
        {
            if (item.Host == Environment.MachineName) return true;
            
            switch (applyState)
            {
                case ApplyState.Ask:
                case ApplyState.Yes:
                case ApplyState.No:
                    SetApplySate(item);
                    break;

                case ApplyState.YesAll:
                case ApplyState.NoAll:
                case ApplyState.Cancel:
                default:
                    break;
            }

            switch (applyState)
            {
                case ApplyState.Cancel:
                    Abort = true;
                    return false;

                case ApplyState.No:
                case ApplyState.NoAll:
                    Progress?.Invoke(item.Path);
                    return false;

                case ApplyState.Yes:
                case ApplyState.YesAll:
                case ApplyState.Ask:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            return true;
        }

        private void SetApplySate(FileDetail item)
        {
            var check = new CheckMachineForm
            {
                Path = item.Path,
                Host = item.Host
            };
            var result = check.ShowDialog();

            switch (result)
            {
                case DialogResult.Yes:
                    if (check.ApplyAll)
                    {
                        applyState = ApplyState.YesAll;
                    }
                    else
                    {
                        applyState = ApplyState.Yes;
                    }
                    break;

                case DialogResult.No:
                    if (check.ApplyAll)
                    {
                        applyState = ApplyState.NoAll;
                    }
                    else
                    {
                        applyState = ApplyState.No;
                    }
                    break;

                case DialogResult.Cancel:
                    Abort = true;
                    applyState = ApplyState.Cancel;
                    break;
                case DialogResult.None:
                case DialogResult.OK:
                case DialogResult.Abort:
                case DialogResult.Retry:
                case DialogResult.Ignore:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

        }

        public long CountSelectedFiles
            (List<FileDetail> items)
        {
            Counter = 0;
            foreach (var item in items)
            {
                CountSelectedFile(item);
            }
            return Counter;
        }

        private void CountSelectedFile(FileDetail item)
        {
            if (item.IsFolder)
            {
                // Directory count
                Db.ListContents(CountSelectedFile, item.Parent, "");
            }
            else
            {
                Counter += 1;
            }
        }

        public void DeleteFiles(List<FileDetail> items)
        {
            foreach (var item in items)
            {
                if (Abort) return;
                DeleteFile(item);
            }
            Db.DeleteChildlessFolders();
        }

        public void LoadContent(Action<FileDetail> action)
        {
            Db.ListContents(action, 0, "");
        }

        public void LoadIgnore(Action<string> action)
        {
            Db.ListIgnoreItems(action);
        }

        public void LoadContent(Action<FileDetail> action, Int64 parent, string currentText)
        {
            Db.ListContents(action, parent, currentText);
        }

        public bool InsertIgnoreItem(string pattern)
        {
            ResetIgnoreMatcher();
            return Db.InsertIgnoreItem(pattern);
        }

        public bool DeleteIgnorePattern(string pattern)
        {
            ResetIgnoreMatcher();
            return Db.DeleteIgnorePattern(pattern);
        }

        private void SetupIgnoreMatcher()
        {
            if (ignoreMatcher != null) return;
            
            ignoreMatcher = new IgnorePatternMatcher();
            ignoreMatcher.LoadIgnoreList(Db);
        }

        private void ResetIgnoreMatcher()
        {
            ignoreMatcher = null;
        }

        public long FindOrCreatParent(string path)
        {
            return Db.FindOrCreatParent(path);
        }

        public string RemoveLastFolder(string path)
        {
            var index = path.LastIndexOf(Path.DirectorySeparatorChar);
            return index < 0 ? "" : path.Substring(0, index);
        }

        private static string RemoveRoot(string path)
        {
            var root = Directory.GetDirectoryRoot(path);
            return string.IsNullOrEmpty(root) ? path : path.Substring(root.Length);
        }

        public void ChangePassword(string newPwd)
        {
            var aes = FileEncryption.ChangePassword(GenerateControlPath(), password, newPwd);

            if (aes == null) return;
            password = newPwd;
            encryptionKey = aes;
        }

        public void ShowFile(FileDetail item)
        {
            // Create a temp file but keep the extension from the original file
            var tempFile = Path.GetTempFileName();
            var typedFile = Path.ChangeExtension(tempFile, Path.GetExtension(item.Path));
            File.Move(tempFile, typedFile);

            FileEncryption.FileDecrypt(GenerateEncryptedFilePath(item.EncryptedName), typedFile, encryptionKey);

            Task.Run(() => StartProcessForShow(typedFile) );
        }

        private static async void StartProcessForShow(string typedFile)
        {
            try
            {
                var p = Process.Start(typedFile);
                if (p != null)
                {
                    // Windows started a new process to view the file.
                    // Wait for it to terminate and delete the temp file.

                    p.WaitForExit();
                    File.Delete(typedFile);
                }
                else
                {
                    // Windows has reused an existing process to view the file and we don't have a reference. 
                    // Periodically try to delete the temp file

                    await Task.Delay(2000); // Give the process time to load the file
                    while (true)
                    {
                        await Task.Delay(500);
                        try
                        {
                            File.Delete(typedFile);
                            break;
                        }
                        catch (Exception)
                        {
                            // Ignore the exception
                        }
                    }
                }
            }
            catch (Exception e)
            {
                MessageBoxForm.Show(string.Format("Error showing the file: {0}", e.Message));
            }
        }

        internal void MoveHost(string oldHost, string newHost)
        {
            Db.MoveHost(oldHost, newHost);
        }

        public void GetThumbnail(FileDetail item, Action<FileDetail, Bitmap> onLoaded)
        {
            // Create a temp file but keep the extension from the original file
            var tempFile = Path.GetTempFileName();
            var typedFile = Path.ChangeExtension(tempFile, Path.GetExtension(item.Path));
            File.Move(tempFile, typedFile);

            FileEncryption.FileDecrypt(GenerateEncryptedFilePath(item.EncryptedName), typedFile, encryptionKey);

            Task.Run(() => AskShellForThumbnail(item, typedFile, onLoaded));
        }

        private static void AskShellForThumbnail(FileDetail item, string typedFile, Action<FileDetail, Bitmap> onLoaded)
        {
            try
            {
                var shellFile = Microsoft.WindowsAPICodePack.Shell.ShellFile.FromFilePath(typedFile);
                var largeThumb = shellFile.Thumbnail.LargeBitmap;
                onLoaded(item, largeThumb);
            }
            catch (Exception e)
            {
                MessageBoxForm.Show(string.Format("Error getting a thumbnail: {0}", e.Message));
            }
        }
    }
}
