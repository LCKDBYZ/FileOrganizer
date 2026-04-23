using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FileOrganizer {

    public enum DateOrganizeMode { None, Today, CreationDate }

    public class Settings {
        [JsonInclude] public string SourceDirectory { get; private set; }
        [JsonInclude] public string DestinationDirectory { get; private set; }
        [JsonInclude] public DateOrganizeMode OrganizeByDate { get; private set; }
        [JsonInclude] public bool OrganizeByType { get; private set; }
        [JsonInclude] public bool OrganizeExistingFiles { get; private set; }
        [JsonInclude] public bool WaitForNewFiles { get; private set; }

        public Settings() {
            SourceDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            DestinationDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "SortedDownloads");
            OrganizeByDate = DateOrganizeMode.Today;
            OrganizeByType = true;
            OrganizeExistingFiles = true;
            WaitForNewFiles = true;
        }        

        public bool WriteSettings() {
            Console.WriteLine("Current Settings:");
            Console.WriteLine($"1. Source Directory: {SourceDirectory}");
            Console.WriteLine($"2. Destination Directory: {DestinationDirectory}");
            Console.WriteLine($"3. Organize By Date: {OrganizeByDate}");
            Console.WriteLine($"4. Organize By Type: {OrganizeByType}");
            Console.WriteLine($"5. Organize Existing Files: {OrganizeExistingFiles}");
            Console.WriteLine($"6. Wait For New Files: {WaitForNewFiles}");
            Console.WriteLine("Do you want to change the settings? (y/n)");

            while (true) {
                string? choice = Console.ReadLine()?.Trim().ToLower();
                if (choice == "y") return true;
                if (choice == "n") return false;
                Console.WriteLine("Invalid input! Please enter 'y' or 'n'.");
            }
        }

        public void ChangeSettings() {
            Console.WriteLine("Enter 0 to leave");
            Console.WriteLine("Enter CANCEL while editing to discard changes and go back.");
            Console.Write("Which setting do you want to change?: ");
            string? settingChoice = Console.ReadLine()?.Trim();

            try {
                switch (settingChoice) {
                    case "1": SetSourceDirectory(); break;
                    case "2": SetDestinationDirectory(); break;
                    case "3": SetOrganizeByDate(); break;
                    case "4": SetOrganizeByType(); break;
                    case "5": SetOrganizeExistingFiles(); break;
                    case "6": SetWaitForNewFiles(); break;
                    case "0": Console.WriteLine("Exiting settings..."); break;
                    default: Console.WriteLine("Non existing setting."); break;
                }
            }
            catch (OperationCanceledException) {
                Console.WriteLine("Change cancelled. Settings unchanged.");
            }
        }

        private static readonly JsonSerializerOptions JsonOptions = new() {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static Settings Load(string filePath) {
            if (!File.Exists(filePath)) return new Settings();
            try {
                var json = File.ReadAllText(filePath);
                return JsonSerializer.Deserialize<Settings>(json, JsonOptions) ?? new Settings();
            }
            catch {
                return new Settings();
            }
        }

        public void Save(string filePath) {
            var json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(filePath, json);
        }

        private static string PromptInput(string prompt) {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            if (string.Equals(input, "CANCEL", StringComparison.OrdinalIgnoreCase))
                throw new OperationCanceledException();
            return input ?? string.Empty;
        }

        private static bool PromptBool(string prompt) {
            while (true) {
                string input = PromptInput(prompt);
                if (bool.TryParse(input, out bool parsed)) return parsed;
                Console.WriteLine("Invalid input! Please enter 'true' or 'false'.");
            }
        }

        public void SetSourceDirectory(string? path = null) {
            if (path == null)
                path = PromptInput("Enter source directory path: ");

            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) {
                Console.WriteLine("Invalid source directory! Source directory stayed the same!");
                throw new ArgumentException("Invalid source directory path.");
            }
            SourceDirectory = path;
        }

        public void SetDestinationDirectory(string? path = null) {
            if (path == null)
                path = PromptInput("Enter destination directory path: ");

            if (string.IsNullOrWhiteSpace(path)) {
                Console.WriteLine("Invalid destination directory! Destination directory stayed the same!");
                throw new ArgumentException("Invalid destination directory path.");
            }
            if (!Directory.Exists(path)) {
                string confirm = PromptInput($"Directory '{path}' does not exist. Create it? (y/n): ");
                if (confirm.ToLower() == "y")
                    Directory.CreateDirectory(path);
                else
                    throw new OperationCanceledException();
            }
            DestinationDirectory = path;
        }

        public void SetOrganizeByDate(DateOrganizeMode? value = null) {
            if (value != null) {
                OrganizeByDate = value.Value;
                return;
            }
            Console.WriteLine("Organize by date:");
            Console.WriteLine("  0 - None");
            Console.WriteLine("  1 - Today");
            Console.WriteLine("  2 - Creation Date");
            while (true) {
                string input = PromptInput("Choose (0/1/2): ");
                switch (input) {
                    case "0": OrganizeByDate = DateOrganizeMode.None; return;
                    case "1": OrganizeByDate = DateOrganizeMode.Today; return;
                    case "2": OrganizeByDate = DateOrganizeMode.CreationDate; return;
                    default: Console.WriteLine("Invalid option."); break;
                }
            }
        }

        public void SetOrganizeByType(bool? value = null) {
            OrganizeByType = value ?? PromptBool("Organize by type? (true/false): ");
        }

        public void SetOrganizeExistingFiles(bool? value = null) {
            OrganizeExistingFiles = value ?? PromptBool("Organize existing files? (true/false): ");
        }

        public void SetWaitForNewFiles(bool? value = null) {
            WaitForNewFiles = value ?? PromptBool("Wait for new files? (true/false): ");
        }
    }
}