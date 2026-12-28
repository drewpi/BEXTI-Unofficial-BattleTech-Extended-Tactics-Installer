using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace BextInstaller;

/// <summary>
/// Some of the Expansion Pack's chassis name their prefab in other upper and lower case than the asset bundles do:
/// "chrPrfMech_shdiicbase-001" for "chrPrfMech_shdiicBase-001". The game compares the exact text, so it would not find the model.
/// MechAffinity's lists name chassis by prefab and tonnage, and compare the exact text too, so they get the same correction.
/// </summary>
public class PrefabNameFix
{
    private const string ExpansionPack = "BTX_ExpansionPack";

    private static readonly Regex PrefabIdentifier = new("(?<=\"PrefabIdentifier\"\\s*:\\s*\")[^\"]+(?=\")");

    private static readonly Regex PrefabWithTonnage = new("(?<=\")[^\"\\s]+(?=_[0-9]+\")");

    private readonly string mods;
    private readonly IEnumerable<string> bundleFolders;
    private readonly Action<string> addNote;

    public PrefabNameFix(string mods, IEnumerable<string> bundleFolders, Action<string> addNote)
    {
        this.mods = mods;
        this.bundleFolders = bundleFolders;
        this.addNote = addNote;
    }

    public void Run()
    {
        var bundleNames = new HashSet<string>(bundleFolders.SelectMany(PrefabNames), StringComparer.Ordinal);
        var nameInAnyCase = bundleNames.ToLookup(name => name, StringComparer.OrdinalIgnoreCase);
        var fixedNames = new SortedDictionary<string, int>(StringComparer.Ordinal);

        // This includes the partial chassis in chassisMerge.
        foreach (var file in FileTools.FilesIn(Path.Combine(mods, ExpansionPack), "chassisdef_*.json").ToList())
        {
            ReplaceNames(file, PrefabIdentifier, name =>
            {
                var bundleName = bundleNames.Contains(name) ? null : nameInAnyCase[name].FirstOrDefault();
                if (bundleName == null)
                {
                    return name; // it is right, or a prefab of the game itself
                }
                fixedNames[bundleName] = fixedNames.TryGetValue(bundleName, out var count) ? count + 1 : 1;
                return bundleName;
            });
        }

        var fixedNameInAnyCase = fixedNames.Keys.ToDictionary(name => name, StringComparer.OrdinalIgnoreCase);
        foreach (var file in FileTools.FilesIn(mods, "AffinityDef*.json").ToList())
        {
            ReplaceNames(file, PrefabWithTonnage, name => fixedNameInAnyCase.TryGetValue(name, out var fixedName) ? fixedName : name);
        }

        foreach (var pair in fixedNames)
        {
            addNote($"{ExpansionPack}: corrected upper and lower case of prefab {pair.Key} in {pair.Value} chassis file(s)");
        }
    }

    /// <summary>Replaces only the names, so that the rest of the file stays as its author wrote it.</summary>
    private static void ReplaceNames(string file, Regex pattern, Func<string, string> correct)
    {
        var text = JsonFile.ReadText(file);
        var newText = pattern.Replace(text, match => correct(match.Value));
        if (newText != text)
        {
            JsonFile.WriteText(file, newText);
        }
    }

    /// <summary>ModTek registers a prefab under its file name in the Manifest of mod.json.</summary>
    private static IEnumerable<string> PrefabNames(string bundleFolder)
    {
        // CAB-Maps has no mod.json of its own, but one in the folder of each map.
        return FileTools.FilesIn(bundleFolder, "mod.json")
            .SelectMany(modJson => JsonFile.Read(modJson).GetOrAddList("Manifest").OfType<JObject>())
            .Where(entry => (string)entry["Type"] == "Prefab")
            .Select(entry => Path.GetFileNameWithoutExtension((string)entry["Path"]));
    }
}
