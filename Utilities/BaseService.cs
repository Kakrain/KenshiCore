using KenshiCore.Mods;
using KenshiCore.ReverseEngineering;
using KenshiCore.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.ComponentModel.Design.ObjectSelectorEditor;

namespace KenshiCore.Utilities
{
    public abstract class BaseService
    {
        protected ReverseEngineerRepository RERepository = ReverseEngineerRepository.Instance; 
        public string? KenshiPathOverride { get; set; }
        public void initializeService()
        {
            EnsurePaths(KenshiPathOverride);
            LoadMods();
        }
        protected abstract void LoadMods();
        public static void OpenModDirectories(List<string> mods)
        {
            var (found, missing) = FindModFiles(mods);   // folder scan from before, loads nothing

            if (missing.Count > 0)
                throw new InvalidOperationException($"Mod not found: {string.Join(", ", missing)}");

            foreach (var dir in found.Select(Path.GetDirectoryName).Distinct())
                Process.Start("explorer.exe", dir!);
        }
        public static (List<string> found, List<string> missing) FindModFiles(IEnumerable<string> names)
        {
            _ = ModManager.Instance;

            var folders = new[] { ModManager.gamedirModsPath, ModManager.workshopModsPath }.Where(r => !string.IsNullOrEmpty(r) && Directory.Exists(r))
                .SelectMany(r => Directory.EnumerateDirectories(r!)).ToList();

            var found = new List<string>();
            var missing = new List<string>();
            foreach (var name in names)
            {
                var hits = folders.Select(f => Path.Combine(f, name)).Where(File.Exists).ToList();
                if (hits.Count == 0) missing.Add(name);
                else found.AddRange(hits);
            }
            return (found, missing);
        }
        public List<ModItem> GetSelectedMods(string modArgs)
        {
            var names = modArgs.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (names.Length == 0)
                throw new InvalidOperationException("Argument should be a list of mods: mod1.mod,mod2.mod (comma-separated)");

            var merged = ModRepository.Instance.GetMergedMods().Values;
            var selected = new List<ModItem>();
            var missing = new List<string>();

            foreach (var name in names)
            {
                var mod = merged.FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.Ordinal));
                if (mod == null) missing.Add(name);
                else selected.Add(mod);
            }

            if (missing.Count > 0)
                throw new InvalidOperationException($"Mod not found: {string.Join(", ", missing)}");

            return selected;
        }
        protected void EnsurePaths(string? kenshiPathOverride = null)
        {
            ModManager.Instance.EnsurePaths(kenshiPathOverride);
            /*var mm = ModManager.Instance;   // first access runs solvePaths()

            if (!string.IsNullOrEmpty(kenshiPathOverride) &&
                !mm.TrySetKenshiPath(kenshiPathOverride, out var error))throw new InvalidOperationException(error);

            if (string.IsNullOrEmpty(ModManager.kenshiPath))
                throw new InvalidOperationException("Kenshi directory not found. Set it in the GUI once, or pass --kenshi-path <dir>.");

            if (string.IsNullOrEmpty(ModManager.workshopModsPath))
                throw new InvalidOperationException("Steam workshop folder not found. Set the Steam directory in the GUI once.");*/
        }
    }
}
