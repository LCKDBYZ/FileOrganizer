using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace FileOrganizer {
    class FileOrganizer {

        private static string GetSettingsPath() {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string folder = Path.Combine(appData, "FileOrganizer");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "settings.json");
        }

        static readonly string SettingsPath = GetSettingsPath();
        static Settings settings = Settings.Load(SettingsPath);

        static readonly Dictionary<string, string> ExtensionMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { ".jpg",  "Images" }, { ".jpeg", "Images" }, { ".png",  "Images" },
            { ".gif",  "Images" }, { ".bmp",  "Images" }, { ".webp", "Images" },
            { ".svg",  "Images" }, { ".ico",  "Images" }, { ".tiff", "Images" },

            { ".pdf",  "Documents" }, { ".doc",  "Documents" },
            { ".docx", "Documents" }, { ".xls",  "Documents" },
            { ".xlsx", "Documents" }, { ".ppt",  "Documents" },
            { ".pptx", "Documents" }, { ".txt",  "Documents" },
            { ".odt",  "Documents" }, { ".csv",  "Documents" },
            { ".rtf",  "Documents" },

            { ".mp4",  "Videos" }, { ".mkv",  "Videos" }, { ".avi",  "Videos" },
            { ".mov",  "Videos" }, { ".wmv",  "Videos" }, { ".flv",  "Videos" },
            { ".webm", "Videos" }, { ".m4v",  "Videos" },

            { ".mp3",  "Music" }, { ".wav",  "Music" }, { ".flac", "Music" },
            { ".aac",  "Music" }, { ".ogg",  "Music" }, { ".wma",  "Music" },
            { ".m4a",  "Music" },

            { ".zip",  "Archives" }, { ".rar",  "Archives" },
            { ".7z",   "Archives" }, { ".tar",  "Archives" },
            { ".gz",   "Archives" }, { ".bz2",  "Archives" },

            { ".exe",  "Programs" }, { ".msi",  "Programs" },
            { ".appx", "Programs" }, { ".msix", "Programs" },

            { ".cs",   "Code" }, { ".py",   "Code" }, { ".js",  "Code" },
            { ".ts",   "Code" }, { ".html", "Code" }, { ".css", "Code" },
            { ".json", "Code" }, { ".xml",  "Code" }, { ".sh",  "Code" },
            { ".sql",  "Code" },
        };

        const string FallbackCategory = "Other";
        const string FolderCategory = "Folders";

        static void Main(string[] args) {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Menu();
        }

        static void Menu() {
            while (true) {
                Console.Clear();
                PrintBanner();
                Console.WriteLine("1. Organize Files");
                Console.WriteLine("2. Settings");
                Console.WriteLine("3. Leave");
                Console.Write("\nOption: ");

                switch (Console.ReadLine()?.Trim()) {
                    case "1": StartOrganizing(); break;
                    case "2": OpenSettings(); break;
                    case "3":
                        Console.WriteLine("Exiting...");
                        Environment.Exit(0);
                        break;
                    default:
                        Console.WriteLine("Invalid option. Please try again.");
                        break;
                }
            }
        }

        static void OpenSettings() {
            Console.Clear();
            while (settings.WriteSettings()) {
                settings.ChangeSettings();
                settings.Save(SettingsPath);
                Console.Clear();
            }
        }

        static void StartOrganizing() {
            Console.Clear();
            if (!Directory.Exists(settings.SourceDirectory)) {
                Log($"❌ Source directory does not exist: {settings.SourceDirectory}", ConsoleColor.Red);
                Console.ReadKey();
                return;
            }

            Directory.CreateDirectory(settings.DestinationDirectory);

            if (settings.OrganizeExistingFiles) {
                Console.WriteLine("🔄 Organizing existing files...\n");
                OrganizeExisting();
            }

            if (!settings.WaitForNewFiles) {
                Console.WriteLine("\nDone. Press ENTER to return to the menu...");
                Console.ReadLine();
                return;
            }

            using var watcher = new FileSystemWatcher(settings.SourceDirectory) {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
                IncludeSubdirectories = false,
                EnableRaisingEvents = true
            };

            watcher.Created += OnItemCreated;
            watcher.Error += OnWatcherError;

            Log($"✅ Watching: {settings.SourceDirectory}", ConsoleColor.Green);
            Log($"📁 Output:   {settings.DestinationDirectory}", ConsoleColor.Green);
            Console.WriteLine("\nPress ENTER to return to the menu...\n");
            Console.ReadLine();
        }

        static void OrganizeExisting() {
            int files = 0, folders = 0, other = 0;

            foreach (string filePath in Directory.GetFiles(settings.SourceDirectory)) {
                var result = MoveFile(filePath);
                if (result == MoveResult.Moved) files++;
                else if (result == MoveResult.Other) other++;
            }

            if (settings.OrganizeByType) {
                foreach (string dirPath in Directory.GetDirectories(settings.SourceDirectory)) {
                    if (MoveDirectory(dirPath)) folders++;
                }
            }

            Log($"Files: {files}  |  Folders: {folders}  |  Other: {other}\n", ConsoleColor.White);
        }

        static void OnItemCreated(object sender, FileSystemEventArgs e) {
            Thread.Sleep(1500);

            if (Directory.Exists(e.FullPath))
                MoveDirectory(e.FullPath);
            else
                MoveFile(e.FullPath);
        }

        enum MoveResult { Moved, Other, Failed }

        static string? GetDateFolder(string path, bool isDirectory = false) {
            return settings.OrganizeByDate switch {
                DateOrganizeMode.Today => DateTime.Now.ToString("yyyy-MM-dd"),
                DateOrganizeMode.CreationDate => isDirectory
                    ? Directory.GetCreationTime(path).ToString("yyyy-MM-dd")
                    : File.GetCreationTime(path).ToString("yyyy-MM-dd"),
                _ => null
            };
        }

        static MoveResult MoveFile(string sourcePath) {
            try {
                if (!File.Exists(sourcePath)) return MoveResult.Failed;

                string ext = Path.GetExtension(sourcePath);
                string fileName = Path.GetFileName(sourcePath);

                bool isOther = !ExtensionMap.TryGetValue(ext, out string? category);
                if (isOther) category = FallbackCategory;

                string targetDir = settings.DestinationDirectory;

                if (settings.OrganizeByType)
                    targetDir = Path.Combine(targetDir, category!);

                string? dateFolder = GetDateFolder(sourcePath);
                if (dateFolder != null)
                    targetDir = Path.Combine(targetDir, dateFolder);

                Directory.CreateDirectory(targetDir);

                string targetPath = GetUniqueFilePath(targetDir, fileName);
                File.Move(sourcePath, targetPath);

                var color = isOther ? ConsoleColor.Yellow : ConsoleColor.Cyan;
                Log($"✔  {fileName,-40} →  {Path.GetRelativePath(settings.DestinationDirectory, targetPath)}", color);
                return isOther ? MoveResult.Other : MoveResult.Moved;
            }
            catch (Exception ex) {
                Log($"❌ Error ({Path.GetFileName(sourcePath)}): {ex.Message}", ConsoleColor.Red);
                return MoveResult.Failed;
            }
        }

        static bool MoveDirectory(string sourcePath) {
            try {
                if (!Directory.Exists(sourcePath)) return false;

                string dirName = Path.GetFileName(sourcePath);
                string targetDir = Path.Combine(settings.DestinationDirectory, FolderCategory);

                string? dateFolder = GetDateFolder(sourcePath, isDirectory: true);
                if (dateFolder != null)
                    targetDir = Path.Combine(targetDir, dateFolder);

                Directory.CreateDirectory(targetDir);

                string targetPath = GetUniqueDirPath(targetDir, dirName);
                Directory.Move(sourcePath, targetPath);

                Log($"📂 {dirName,-40} →  {Path.GetRelativePath(settings.DestinationDirectory, targetPath)}", ConsoleColor.Magenta);
                return true;
            }
            catch (Exception ex) {
                Log($"❌ Folder error ({Path.GetFileName(sourcePath)}): {ex.Message}", ConsoleColor.Red);
                return false;
            }
        }

        static string GetUniqueFilePath(string dir, string fileName) {
            string dest = Path.Combine(dir, fileName);
            if (!File.Exists(dest)) return dest;

            string nameNoExt = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);
            int i = 1;

            do { dest = Path.Combine(dir, $"{nameNoExt} ({i}){ext}"); i++; }
            while (File.Exists(dest));

            return dest;
        }

        static string GetUniqueDirPath(string parentDir, string dirName) {
            string dest = Path.Combine(parentDir, dirName);
            if (!Directory.Exists(dest)) return dest;

            int i = 1;
            do { dest = Path.Combine(parentDir, $"{dirName} ({i})"); i++; }
            while (Directory.Exists(dest));

            return dest;
        }

        static void OnWatcherError(object sender, ErrorEventArgs e) =>
            Log($"❌ Watcher error: {e.GetException().Message}", ConsoleColor.Red);

        static void Log(string message, ConsoleColor color = ConsoleColor.White) {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write($"[{DateTime.Now:HH:mm:ss}] ");
            Console.ForegroundColor = color;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        static void PrintBanner() {
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine(@"
╔══════════════════════════════════════════╗
║        📂  FILE ORGANIZER  v1.0          ║
║     Automatic File Organizer – C#        ║
╚══════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();
        }
    }
}