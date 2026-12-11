using KenshiCore.Mods;
using KenshiCore.ReverseEngineering;
using KenshiCore.UI;
using System.Diagnostics;
using System.Reflection.Metadata;
using System.Text;

namespace KenshiCore.Utilities
{
    public static class CoreUtils
    {
        //private static CoreUtils? _instance;
        private static readonly object _lock = new object();
        private static HashSet<int> shushed = new HashSet<int>();
        private static StreamWriter? _logWriter;
        private static ModFormatter formatter = new ModFormatter();
        private static ModTemplate? template = null;
        public static ModTemplate GetTemplate()
        {
            if (template == null)
            {
                template = new ModTemplate();
            }
            return template;
        }
        public static ModFormatter GetFormatter()
        {
            return formatter;
        }
        public static string? GetFileAsText(string filePath)
        {
            if (!File.Exists(filePath))
                return null;

            try
            {
                using var stream = new FileStream(filePath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (IOException ex)
            {
                UiService.ShowMessage($"Failed to read patch log: {ex.Message}");
                return "file is busy";
            }
        }
        private static Action<string>? _additionalCallback = null;
        
        public static void setAdditionalCallback(Action<string> cb)
        {
            _additionalCallback = cb; 
        }
        private static string? _currentLogPath;
        private static bool _logEnabled = false;
        private static Dictionary<string,bool> toggles { get; } = new Dictionary<string, bool>();
        public static void SetToggle(string key, bool defaultValue)
        {
            toggles[key] = defaultValue;
        }
        public static List<string> GetToggleKeys()
        {
            return toggles.Keys.ToList();
        }
        public static bool GetToggle(string key)
        {
            if (toggles.ContainsKey(key))
                return toggles[key];
            throw new KeyNotFoundException($"Toggle key '{key}' not found. SetToggle first");
        }
        public static List<string> ReadFileAsList(string filePath, bool strict = true)
        {
            if (!strict && !File.Exists(filePath))
                return new List<string>();

            return File.ReadAllLines(filePath).Select(line => line.Trim()).Where(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith("#")).ToList();
        }
        public static void WriteListToFile(string filePath,IEnumerable<string> items,string? initialComment = null)
        {
            var lines = new List<string>();

            if (!string.IsNullOrWhiteSpace(initialComment))
            {
                foreach (var line in initialComment.Split(new[] { "\r\n", "\n" },StringSplitOptions.None))
                {
                    lines.Add(line.StartsWith("#") ? line : $"# {line}");
                }
            }

            lines.AddRange(items.Where(item => !string.IsNullOrWhiteSpace(item)).Select(item => item.Trim()));

            File.WriteAllLines(filePath, lines);
        }

        public static bool isModPatched(ModItem mod)
        {
            string? modpath = mod.getModFilePath()!;
            if (string.IsNullOrEmpty(modpath))
                return false;
            string dir = Path.GetDirectoryName(modpath)!;
            string modName = Path.GetFileNameWithoutExtension(modpath);
            string patchPath = Path.Combine(dir, modName + ".patch");
            string unpatchedPath = Path.Combine(dir, modName + ".unpatched");
            if (!File.Exists(patchPath))
                return false;
            return File.Exists(unpatchedPath);
        }
        public static bool isModAPatch(ModItem mod)
        {
            string? modpath = mod.getModFilePath()!;
            if (string.IsNullOrEmpty(modpath))
                return false;
            string dir = Path.GetDirectoryName(modpath)!;
            string modName = Path.GetFileNameWithoutExtension(modpath);
            string patchPath = Path.Combine(dir, modName + ".patch");

            return File.Exists(patchPath);
        }
        public static bool isReKenshiMod(ModItem mod)
        {
            string modPath = mod.getModFilePath()!;
            string dir = Path.GetDirectoryName(modPath)!;

            return File.Exists(Path.Combine(dir, "RE_Kenshi.json"));
        }
        public static string getUnpatchedPath(ModItem mod)
        {
            string modpath = mod.getModFilePath()!;
            string dir = Path.GetDirectoryName(modpath)!;
            string modName = Path.GetFileNameWithoutExtension(modpath);
            string unpatchedPath = Path.Combine(dir, modName + ".unpatched");
            return unpatchedPath;
        }
        public static string? GetRealModPath(ModItem mod)
        {
            if (string.IsNullOrEmpty(mod.getModFilePath()))
                return null;

            if (isModPatched(mod))
                return getUnpatchedPath(mod);

            return mod.getModFilePath();
        }

        public static event Action<string, int>? OnPrint;

        public static void CopyDirectory(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);

            foreach (var file in Directory.GetFiles(sourceDir))
                File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), overwrite: true);

            foreach (var dir in Directory.GetDirectories(sourceDir))
                CopyDirectory(dir, Path.Combine(targetDir, Path.GetFileName(dir)));
        }
        public static List<string> SplitModList(string? modList)
        {
            if (string.IsNullOrWhiteSpace(modList))
                return new List<string>();

            var result = new List<string>();
            var parts = modList.Split(',');
            var currentPart = new StringBuilder();

            foreach (var part in parts)
            {
                var trimmed = part.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                    continue;

                if (currentPart.Length > 0)
                    currentPart.Append(",");

                currentPart.Append(trimmed);

                if (IsCompleteModFilename(currentPart.ToString()))
                {
                    result.Add(currentPart.ToString());
                    currentPart.Clear();
                }
            }

            if (currentPart.Length > 0)
                result.Add(currentPart.ToString());

            return result
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }
        public static void Print(string s, int id = -1)
        {
            if (shushed.Contains(id))
                return;
            System.Diagnostics.Debug.WriteLine(s);
            OnPrint?.Invoke(s, id);
            if (_additionalCallback != null)
                _additionalCallback(s);
            lock (_lock)
            {
                if (_logEnabled)
                    WriteDirect($"[{DateTime.Now:HH:mm:ss}] {s}");
            }
            //if (_logEnabled)
              //  WriteDirect($"[{DateTime.Now:HH:mm:ss}] {s}");
        }
        public static void Prompt(string s, int id = -1)
        {
            if(shushed.Contains(id))
                return;

            UiService.ShowMessage(s);
            OnPrint?.Invoke(s, id);

            if (_logEnabled)
                WriteDirect($"[{DateTime.Now:HH:mm:ss}] {s}");
        }
        private static bool IsCompleteModFilename(string filename)
        {
            // A complete mod filename should end with .mod or .base
            // and have at least one character before the extension
            if (filename.EndsWith(".mod", StringComparison.Ordinal) ||
                filename.EndsWith(".base", StringComparison.Ordinal))
            {
                var withoutExtension = Path.GetFileNameWithoutExtension(filename);
                return !string.IsNullOrWhiteSpace(withoutExtension);
            }
            return false;
        }

        public static string AddModToList(string? modList, string modName, int hardStringLimit = 99999999)
        {
            if((modList?.Length ?? 0)+modName.Length+1 > hardStringLimit)
            {
                return modList ?? string.Empty;
            }
            if (string.IsNullOrWhiteSpace(modName))
                return modList ?? string.Empty;
            var mods = SplitModList(modList);
            if (string.Join(",", mods)!.Contains(",.base"))
            {
                UiService.ShowMessage($"old Dependency:{string.Join(",", modList)} \nfound weird\n {modName}");
                UiService.ShowMessage($"new Dependency:{string.Join(",", mods)} \nfound weird\n {modName}");
            }
            if (!mods.Any(d => d.Equals(modName, StringComparison.Ordinal)))
                mods.Add(modName);
            if (modName == ".base")
                UiService.ShowMessage("found .base");
            
            return string.Join(",", mods);
        }
        public static void StartLog(string modName, string outputDir)
        {
            lock (_lock)
            {
                try
                {
                    Directory.CreateDirectory(outputDir);
                    _currentLogPath = Path.Combine(outputDir, $"{modName}_patch.log");
                    _logWriter?.Dispose();

                    var stream = new FileStream(_currentLogPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);

                    _logWriter = new StreamWriter(stream, Encoding.UTF8);
                    _logEnabled = true;

                    WriteDirect($"[{DateTime.Now}] Starting patch for {modName}");
                    WriteDirect(new string('-', 60));
                }
                catch (Exception ex)
                {
                    Print($"[CoreUtils] Failed to start log: {ex.Message}");
                    _logEnabled = false;
                }
            }
        }
        public static void EndLog(string? summary = null)
        {
            if (!_logEnabled) return;

            lock (_lock)
            {
                WriteDirect(new string('-', 60));
                if (!string.IsNullOrWhiteSpace(summary))
                    WriteDirect(summary);
                WriteDirect($"[{DateTime.Now}] Patch process finished");
                _logWriter?.Flush();
                _logWriter?.Close();
                _logWriter = null;
                _logEnabled = false;
            }
        }
        private static void WriteDirect(string msg)
        {
            if (!_logEnabled || _logWriter == null) return;
            lock (_lock)
            {   
                _logWriter.WriteLine(msg);
                _logWriter.Flush();
            }
        }

    }

}