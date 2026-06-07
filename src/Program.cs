using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;

namespace EniGravity
{
    class Program
    {
        static void PrintUsage()
        {
            Console.WriteLine("EniGravity - Lightning Fast Profile Manager (C# Edition)");
            Console.WriteLine("Usage: enigravity <command> [args]");
            Console.WriteLine("\nCommands:");
            Console.WriteLine("  new <name> [--shared]   Create a new profile");
            Console.WriteLine("  run <name>              Launch a profile");
        }

        static string GetAppData()
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        }

        static bool CreateJunction(string link, string target)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = string.Format("/c mklink /J \"{0}\" \"{1}\"", link, target),
                CreateNoWindow = true,
                UseShellExecute = false
            };
            try
            {
                using (Process process = Process.Start(psi))
                {
                    process.WaitForExit();
                    return process.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(string.Format("[!] Error creating junction: {0}", ex.Message));
                return false;
            }
        }

        static void LaunchProfile(string profilePath, string name)
        {
            if (!Directory.Exists(profilePath))
            {
                Console.WriteLine(string.Format("[!] Profile does not exist: {0}", name));
                return;
            }

            Console.WriteLine(string.Format("[*] Preparing environment for profile: {0}", name));
            string extensionsDir = Path.Combine(profilePath, ".antigravity", "extensions");

            string args = string.Format("/c antigravity-ide --user-data-dir \"{0}\" --extensions-dir \"{1}\"", profilePath, extensionsDir);
            
            string workspaceFile = Path.Combine(profilePath, "workspace.txt");
            if (File.Exists(workspaceFile))
            {
                string boundPath = File.ReadAllText(workspaceFile).Trim();
                if (!string.IsNullOrWhiteSpace(boundPath))
                {
                    args += string.Format(" \"{0}\"", boundPath);
                    Console.WriteLine(string.Format("[*] Auto-loading workspace: {0}", boundPath));
                }
            }

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            try
            {
                Console.WriteLine("[*] Launching IDE...");
                Process.Start(psi);
                Console.WriteLine("[+] Profile launched!");
            }
            catch (Exception ex)
            {
                Console.WriteLine(string.Format("[!] Failed to launch IDE: {0}", ex.Message));
            }
        }

        static void CreateProfile(string name, bool shared, string baseDir)
        {
            string profilePath = Path.Combine(baseDir, name);

            if (Directory.Exists(profilePath))
            {
                Console.WriteLine(string.Format("[!] Profile already exists: {0}", name));
                return;
            }

            Directory.CreateDirectory(profilePath);
            Directory.CreateDirectory(Path.Combine(profilePath, "AppData", "Roaming", "Antigravity", "User"));
            Directory.CreateDirectory(Path.Combine(profilePath, "AppData", "Local"));

            if (shared)
            {
                Console.WriteLine("[*] Creating shared profile...");
                string sysProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string sysExt = Path.Combine(sysProfile, ".antigravity", "extensions");

                if (Directory.Exists(sysExt))
                {
                    Directory.CreateDirectory(Path.Combine(profilePath, ".antigravity"));
                    CreateJunction(Path.Combine(profilePath, ".antigravity", "extensions"), sysExt);
                }

                string sysData = Path.Combine(GetAppData(), "Antigravity", "User", "settings.json");
                if (File.Exists(sysData))
                {
                    File.Copy(sysData, Path.Combine(profilePath, "AppData", "Roaming", "Antigravity", "User", "settings.json"), true);
                }
            }
            else
            {
                Console.WriteLine("[*] Creating isolated profile with aggressive settings injection...");
                Directory.CreateDirectory(Path.Combine(profilePath, ".antigravity", "extensions"));
                
                string defaultSettings = @"{
    ""telemetry.enableTelemetry"": false,
    ""telemetry.telemetryLevel"": ""off"",
    ""update.mode"": ""none"",
    ""workbench.colorTheme"": ""Default Dark+"",
    ""workbench.startupEditor"": ""none"",
    ""security.workspace.trust.enabled"": false
}";
                File.WriteAllText(Path.Combine(profilePath, "AppData", "Roaming", "Antigravity", "User", "settings.json"), defaultSettings);
            }

            Console.WriteLine(string.Format("[+] Profile created successfully: {0}", name));
        }

        static void DeleteProfile(string profilePath, string name)
        {
            Console.WriteLine(string.Format("\n[WARNING] You are about to completely delete the profile '{0}' and all its data.", name));
            Console.Write("Are you absolutely sure? Type 'YES' to confirm: ");
            string confirm = Console.ReadLine() ?? "";
            
            if (confirm == "YES")
            {
                try
                {
                    Console.WriteLine("[*] Deleting profile...");
                    Directory.Delete(profilePath, true);
                    Console.WriteLine("[+] Profile deleted successfully.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine(string.Format("[!] Failed to delete profile: {0}", ex.Message));
                }
            }
            else
            {
                Console.WriteLine("[*] Deletion cancelled.");
            }
            
            Console.WriteLine("Press any key to return...");
            Console.ReadKey();
        }

        static List<string> ScanForProfiles(string baseDir)
        {
            var profiles = new List<string>();
            
            // 1. Get standard EniGravity profiles
            if (Directory.Exists(baseDir))
            {
                foreach (string d in Directory.GetDirectories(baseDir))
                {
                    profiles.Add(d);
                }
            }

            // 2. Scan user profile directory for any custom folders containing "antigravity" (like your original batch file)
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (Directory.Exists(userProfile))
            {
                foreach (string d in Directory.GetDirectories(userProfile, "*antigravity*"))
                {
                    // Ignore the main .antigravity extensions folder
                    if (!d.EndsWith(".antigravity") && !profiles.Contains(d))
                    {
                        profiles.Add(d);
                    }
                }
            }

            return profiles;
        }

        static void InteractiveMode(string baseDir)
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("======================================");
                Console.WriteLine("       EniGravity Profile Manager     ");
                Console.WriteLine("======================================");
                Console.WriteLine("");
                
                var profilePaths = ScanForProfiles(baseDir);
                var profileNames = profilePaths.Select(p => new DirectoryInfo(p).Name).ToList();

                if (profilePaths.Count == 0)
                {
                    Console.WriteLine("No profiles found.");
                }
                else
                {
                    Console.WriteLine("Available Profiles (Detected System-Wide):");
                    for (int i = 0; i < profilePaths.Count; i++)
                    {
                        Console.WriteLine(string.Format("  [{0}] {1}", i + 1, profileNames[i]));
                    }
                }

                Console.WriteLine("");
                Console.WriteLine("Options:");
                Console.WriteLine("  [N] Create New Profile");
                Console.WriteLine("  [D] Delete a Profile");
                Console.WriteLine("  [Q] Quit");
                Console.WriteLine("");
                Console.Write("Enter choice (or profile number to launch): ");
                
                string choice = Console.ReadLine() ?? "";
                choice = choice.Trim().ToUpper();

                if (choice == "Q")
                {
                    return;
                }
                else if (choice == "N")
                {
                    Console.Write("Enter new profile name: ");
                    string newName = Console.ReadLine() ?? "";
                    if (!string.IsNullOrWhiteSpace(newName))
                    {
                        Console.Write("Make it shared? (Y/N, default Y): ");
                        string shareChoice = Console.ReadLine() ?? "";
                        bool isShared = (shareChoice.ToUpper() != "N");
                        
                        Console.Write("Bind a workspace folder? (Paste full path, or press Enter to skip): ");
                        string workspacePath = Console.ReadLine() ?? "";
                        
                        CreateProfile(newName.Trim(), isShared, baseDir);
                        
                        if (!string.IsNullOrWhiteSpace(workspacePath))
                        {
                            File.WriteAllText(Path.Combine(baseDir, newName.Trim(), "workspace.txt"), workspacePath.Trim());
                        }
                        
                        Console.WriteLine("Press any key to launch it...");
                        Console.ReadKey();
                        LaunchProfile(Path.Combine(baseDir, newName.Trim()), newName.Trim());
                    }
                }
                else if (choice == "D")
                {
                    Console.Write("Enter the number of the profile to DELETE: ");
                    string delChoice = Console.ReadLine() ?? "";
                    int delIndex;
                    if (int.TryParse(delChoice, out delIndex) && delIndex >= 1 && delIndex <= profilePaths.Count)
                    {
                        DeleteProfile(profilePaths[delIndex - 1], profileNames[delIndex - 1]);
                    }
                    else
                    {
                        Console.WriteLine("Invalid choice. Press any key to return...");
                        Console.ReadKey();
                    }
                }
                else
                {
                    int index;
                    if (int.TryParse(choice, out index) && index >= 1 && index <= profilePaths.Count)
                    {
                        LaunchProfile(profilePaths[index - 1], profileNames[index - 1]);
                    }
                    else
                    {
                        Console.WriteLine("Invalid choice. Press any key to return...");
                        Console.ReadKey();
                    }
                }
            }
        }

        static int Main(string[] args)
        {
            string baseDir = Path.Combine(GetAppData(), "EniGravityProfiles");
            if (!Directory.Exists(baseDir))
            {
                Directory.CreateDirectory(baseDir);
            }

            if (args.Length == 0)
            {
                InteractiveMode(baseDir);
                return 0;
            }

            string cmd = args[0].ToLower();

            if (cmd == "new")
            {
                if (args.Length < 2)
                {
                    Console.WriteLine("[!] Profile name required.");
                    return 1;
                }
                string name = args[1];
                bool shared = args.Length > 2 && args[2] == "--shared";
                CreateProfile(name, shared, baseDir);
            }
            else if (cmd == "run")
            {
                if (args.Length < 2)
                {
                    Console.WriteLine("[!] Profile name required.");
                    return 1;
                }
                LaunchProfile(Path.Combine(baseDir, args[1]), args[1]);
            }
            else
            {
                Console.WriteLine(string.Format("[!] Unknown command: {0}", cmd));
                PrintUsage();
                return 1;
            }

            return 0;
        }
    }
}
