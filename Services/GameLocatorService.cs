using System.IO;
using Microsoft.Win32;
using LongYinEditor.Models;

namespace LongYinEditor.Services;

public static class GameLocatorService
{
    // Possible game folder names (the game might be installed under different names)
    private static readonly string[] GameFolderNames = new[]
    {
        "LongYinLiZhiZhuan",
        "龙胤立志传",
        "longyinlizhizhuan",
        "Long Yin Li Zhi Zhuan",
    };

    // Possible save-directory relative paths from the game root
    private static readonly string[] SaveRelativePaths = new[]
    {
        @"LongYinLiZhiZhuan_Data\Save",
        @"Save",
        @"Saves",
        @"LongYinLiZhiZhuan_Data\Saves",
        @"data\Save",
    };

    /// <summary>
    /// Attempt to auto-detect the game installation path.
    /// Returns (gamePath, saveDirectory) or (null, null).
    /// Also populates diagnostics list with all paths checked.
    /// </summary>
    public static (string? gamePath, string? saveDir, List<string> diagnostics) AutoDetect()
    {
        var diagnostics = new List<string>();

        // 1. Steam registry (uninstall key)
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 3202030");
            var loc = key?.GetValue("InstallLocation") as string;
            diagnostics.Add($"[Registry Uninstall] {loc ?? "(not found)"}");
            if (!string.IsNullOrEmpty(loc) && Directory.Exists(loc))
            {
                var save = FindSaveDir(loc);
                if (save != null) return (loc, save, diagnostics);
            }
        }
        catch { diagnostics.Add("[Registry Uninstall] access denied or missing"); }

        // 2. Steam library folders
        var steamPaths = GetSteamLibraryPaths();
        foreach (var lib in steamPaths)
        {
            foreach (var name in GameFolderNames)
            {
                var candidate = Path.Combine(lib, "steamapps", "common", name);
                diagnostics.Add($"[Steam lib] checking {candidate}");
                if (Directory.Exists(candidate))
                {
                    var save = FindSaveDir(candidate);
                    if (save != null) return (candidate, save, diagnostics);
                }
            }
        }

        // 3. Common drive roots
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
        {
            var commonRoots = new[]
            {
                Path.Combine(drive.Name, "Program Files (x86)", "Steam", "steamapps", "common"),
                Path.Combine(drive.Name, "Program Files", "Steam", "steamapps", "common"),
                Path.Combine(drive.Name, "SteamLibrary", "steamapps", "common"),
                Path.Combine(drive.Name, "Steam", "steamapps", "common"),
                Path.Combine(drive.Name, "Games"),
                Path.Combine(drive.Name, "steam", "steamapps", "common"),
                Path.Combine(drive.Name, "Steam Games", "steamapps", "common"),
            };

            foreach (var root in commonRoots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (var name in GameFolderNames)
                {
                    var candidate = Path.Combine(root, name);
                    diagnostics.Add($"[Drive scan] checking {candidate}");
                    if (Directory.Exists(candidate))
                    {
                        var save = FindSaveDir(candidate);
                        if (save != null) return (candidate, save, diagnostics);
                    }
                }

                // Also try to find by searching one level for any folder containing "LongYin"
                try
                {
                    foreach (var dir in Directory.GetDirectories(root))
                    {
                        var dirName = Path.GetFileName(dir);
                        if (dirName.Contains("LongYin", StringComparison.OrdinalIgnoreCase) ||
                            dirName.Contains("龙胤", StringComparison.Ordinal))
                        {
                            diagnostics.Add($"[Fuzzy match] found {dir}");
                            var save = FindSaveDir(dir);
                            if (save != null) return (dir, save, diagnostics);
                        }
                    }
                }
                catch { }
            }
        }

        // 4. Check user's AppData areas (some Unity games save here)
        var appDataPaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "..","LocalLow", "TPP Studio"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TPP Studio"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TPP Studio"),
        };
        foreach (var p in appDataPaths)
        {
            diagnostics.Add($"[AppData] checking {p}");
            if (Directory.Exists(p))
            {
                // Search subdirectories for Save folders
                try
                {
                    foreach (var sub in Directory.GetDirectories(p))
                    {
                        var save = FindSaveDir(sub);
                        if (save != null) return (sub, save, diagnostics);
                    }
                }
                catch { }
            }
        }

        diagnostics.Add("[RESULT] Could not auto-detect. Please browse manually.");
        return (null, null, diagnostics);
    }

    /// <summary>
    /// Given any path the user selected, try to find the save directory.
    /// Walks up from the selected path looking for a known save folder structure.
    /// </summary>
    public static (string? gamePath, string? saveDir) FindFromUserPath(string userPath)
    {
        // If user pointed directly at a save directory or a slot
        if (ContainsSaveSlots(userPath))
            return (Path.GetDirectoryName(userPath), userPath);

        // Try the given path as game root
        var save = FindSaveDir(userPath);
        if (save != null) return (userPath, save);

        // Walk up parent directories
        var current = userPath;
        for (int i = 0; i < 5; i++)
        {
            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) || parent == current) break;
            current = parent;

            save = FindSaveDir(current);
            if (save != null) return (current, save);
        }

        // Maybe user pointed right at the save folder
        if (Directory.Exists(userPath))
        {
            if (ContainsSaveSlots(userPath))
                return (Path.GetDirectoryName(userPath), userPath);

            // Search all subdirectories (1 level) for save slots
            try
            {
                foreach (var sub in Directory.GetDirectories(userPath))
                {
                    if (ContainsSaveSlots(sub))
                        return (userPath, sub);
                }
            }
            catch { }
        }

        return (null, null);
    }

    /// <summary>
    /// Find the save directory within a game root.
    /// </summary>
    public static string? FindSaveDir(string gameRoot)
    {
        foreach (var rel in SaveRelativePaths)
        {
            var candidate = Path.Combine(gameRoot, rel);
            if (Directory.Exists(candidate) && ContainsSaveSlots(candidate))
                return candidate;
        }

        // Deeper search: look for any folder named "Save" or "Saves" that has SaveSlot* or numbered subfolders
        try
        {
            foreach (var dir in Directory.GetDirectories(gameRoot, "*", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(dir);
                if (name.Equals("Save", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("Saves", StringComparison.OrdinalIgnoreCase))
                {
                    if (ContainsSaveSlots(dir))
                        return dir;
                }
            }
        }
        catch { }

        return null;
    }

    /// <summary>
    /// Check if a directory contains save slot subdirectories.
    /// Supports multiple naming patterns: SaveSlot0, Slot0, 0, save_0, AutoSave, etc.
    /// </summary>
    public static bool ContainsSaveSlots(string directory)
    {
        if (!Directory.Exists(directory)) return false;
        try
        {
            var subdirs = Directory.GetDirectories(directory);
            foreach (var sub in subdirs)
            {
                var name = Path.GetFileName(sub);
                // Match: SaveSlot*, Slot*, numeric names, AutoSave, save_*
                if (name.StartsWith("SaveSlot", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("Slot", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("save_", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("AutoSave", StringComparison.OrdinalIgnoreCase) ||
                    int.TryParse(name, out _))
                {
                    // Verify it contains at least one file (not just an empty folder)
                    if (Directory.GetFiles(sub).Length > 0)
                        return true;
                }
            }
        }
        catch { }
        return false;
    }

    /// <summary>
    /// Enumerate all save slots in the save directory.
    /// Supports multiple naming patterns.
    /// </summary>
    public static List<SaveSlotInfo> GetSaveSlots(string saveDirectory)
    {
        var slots = new List<SaveSlotInfo>();
        if (!Directory.Exists(saveDirectory))
            return slots;

        foreach (var dir in Directory.GetDirectories(saveDirectory))
        {
            var files = Directory.GetFiles(dir);
            if (files.Length == 0) continue;

            // Folder mtime is unreliable — Windows only updates it when files are added/removed,
            // not when game overwrites existing save data. Use the newest data-file mtime instead.
            // Skip .bak/.dat/.vdf so editor backups and metadata don't masquerade as the latest write.
            DateTime lastMod;
            try
            {
                lastMod = files
                    .Where(f =>
                    {
                        var ext = Path.GetExtension(f).ToLowerInvariant();
                        return ext != ".bak" && ext != ".dat" && ext != ".vdf";
                    })
                    .Select(File.GetLastWriteTime)
                    .DefaultIfEmpty(new DirectoryInfo(dir).LastWriteTime)
                    .Max();
            }
            catch
            {
                lastMod = new DirectoryInfo(dir).LastWriteTime;
            }

            slots.Add(new SaveSlotInfo
            {
                Name = Path.GetFileName(dir),
                FolderPath = dir,
                LastModified = lastMod,
                DataFiles = files.Select(Path.GetFileName).Where(f => f != null).ToList()!
            });
        }

        var sorted = slots.OrderByDescending(s => s.LastModified).ToList();
        if (sorted.Count > 0)
            sorted[0].IsLatest = true;

        return sorted;
    }

    /// <summary>
    /// Get all Steam library paths from libraryfolders.vdf.
    /// </summary>
    private static List<string> GetSteamLibraryPaths()
    {
        var paths = new List<string>();
        try
        {
            using var steamKey = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var steamPath = steamKey?.GetValue("SteamPath") as string;
            if (string.IsNullOrEmpty(steamPath)) return paths;

            paths.Add(steamPath);

            // Parse libraryfolders.vdf for additional library paths
            var vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdfPath))
            {
                var lines = File.ReadAllLines(vdfPath);
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    if (trimmed.StartsWith("\"path\""))
                    {
                        var parts = trimmed.Split('"');
                        if (parts.Length >= 4)
                        {
                            var libPath = parts[3].Replace("\\\\", "\\");
                            if (Directory.Exists(libPath) && !paths.Contains(libPath))
                                paths.Add(libPath);
                        }
                    }
                }
            }
        }
        catch { }
        return paths;
    }
}
