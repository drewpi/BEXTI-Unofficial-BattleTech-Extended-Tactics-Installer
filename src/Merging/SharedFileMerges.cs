using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BextInstaller;

/// <summary>
/// Handles the files in which several mods each need their own lines, so that picking one mod's copy is not enough.
/// Works on the staging folder, after all mods have been added.
/// </summary>
public class SharedFileMerges
{
    private const string MissionControlSettings = "MissionControl/settings.json";

    private readonly StagingFolder staging;
    private readonly Action<string> log;

    /// <summary>What was merged, for the report.</summary>
    public readonly List<string> Notes = new();

    public SharedFileMerges(StagingFolder staging, Action<string> log)
    {
        this.staging = staging;
        this.log = log;
    }

    public void Run(ISet<string> selectedIds)
    {
        if (selectedIds.Contains("cato-dialogue"))
        {
            RepairFactionList();
        }
        if (selectedIds.Contains("mission-pack"))
        {
            KeepSunkenHillsBoundary();
        }
        if (selectedIds.Contains("bn-missions"))
        {
            AddMoreMissionsTypes();
        }
        if (selectedIds.Contains("cato-argo") && selectedIds.Contains("ep"))
        {
            new ArgoCostMerge(staging.Mods, AddNote).Run();
        }
        if (selectedIds.Contains("lore"))
        {
            AddLorePackMarkers();
        }
        if (selectedIds.Contains("tbd"))
        {
            new BigDealAffinityMerge(staging, AddNote).Run();
        }
        if (selectedIds.Contains("ep"))
        {
            // After the merge above, which can add chassis to the affinities.
            new PrefabNameFix(staging.Mods, staging.BundleFolders, AddNote).Run();
            AddFixesMod();
        }
        FileTools.DeleteFolder(Path.Combine(staging.Root, StagingFolder.MergeInput)); // or it would be installed too
    }

    private string InMods(string path) => Path.Combine(staging.Mods, path);

    private void AddNote(string note)
    {
        Notes.Add(note);
        log("  " + note);
    }

    /// <summary>Rep Dialogue Variety's copy of this file lacks commas.</summary>
    private void RepairFactionList()
    {
        const string factionList = "BT_Extended_Timeline/enums/Faction.json";
        var text = JsonFile.ReadText(InMods(factionList));
        var addedCommas = JsonRepair.AddMissingCommas(ref text);
        if (addedCommas > 0)
        {
            JsonFile.WriteText(InMods(factionList), text);
            AddNote($"{factionList}: added {addedCommas} missing comma(s) in Rep Dialogue Variety's copy");
        }
    }

    /// <summary>The Expansion Pack's copy of these settings replaces the Mission Pack's, and lacks this entry.</summary>
    private void KeepSunkenHillsBoundary()
    {
        const string sunkenHills = "mapGeneral_sunkenHills_iTnd";
        var settings = JsonFile.Read(InMods(MissionControlSettings));
        var overrides = settings.RequireObject("ExtendedBoundaries").GetOrAddList("Overrides");
        var isPresent = overrides.Any(item => (string)item["MapId"] == sunkenHills && item["ContractTypeName"] == null);
        if (isPresent)
        {
            return;
        }
        overrides.Add(new JObject { ["MapId"] = sunkenHills, ["IncreaseBoundarySizeByPercentage"] = 0.5 });
        JsonFile.Write(InMods(MissionControlSettings), settings);
        AddNote($"{MissionControlSettings}: kept the Mission Pack's Sunken Hills map boundary");
    }

    private void AddMoreMissionsTypes()
    {
        const string customUnitsModJson = "CustomUnits/mod.json";
        string[] contractTypes =
        {
            "CombatPatrol", "CombatPatrolD2", "CombatPatrolD5", "CombatPatrolD8",
            "CombatPatrolSunkenD2", "CombatPatrolSunkenD5", "CombatPatrolSunkenD8",
            "MajorPush", "MajorPushTwo", "RapidAdvance", "PlanetaryLanding", "PlanetaryEvacuation",
            "ComplexAssignment", "ContestedGround", "Reconnaissance", "ScoutHunt", "PreventTheLanding",
            "PreventTheEvacuation", "TheVice", "ByTheSword"
        };

        var missionControl = JsonFile.Read(InMods(MissionControlSettings));
        foreach (var feature in new[] { "RandomSpawns", "AdditionalLances", "ExtendedLances", "DynamicWithdraw" })
        {
            missionControl.RequireObject(feature).GetOrAddList("ExcludeContractTypes").AddMissing(contractTypes);
        }
        JsonFile.Write(InMods(MissionControlSettings), missionControl);

        // These contracts use the drop zone on the map, so manual deployment is off for them.
        var customUnits = JsonFile.Read(InMods(customUnitsModJson));
        customUnits.RequireObject("Settings").GetOrAddList("ManualDeployForbidContractTypes")
            .AddMissing(contractTypes.Concat(new[] { "Scramble_DefendBase" }).ToArray());
        JsonFile.Write(InMods(customUnitsModJson), customUnits);

        AddNote("MissionControl and CustomUnits settings: added More Missions' contract types, as its README asks");
    }

    /// <summary>BEXTI's own small mod, whose source is in the fixes folder.</summary>
    private void AddFixesMod()
    {
        var folder = InMods("BEXTI_Fixes");
        Directory.CreateDirectory(folder);
        foreach (var name in new[] { "mod.json", "BEXTI_Fixes.dll" })
        {
            using var from = typeof(SharedFileMerges).Assembly.GetManifestResourceStream($"BEXTI_Fixes/{name}");
            using var to = File.Create(Path.Combine(folder, name));
            from.CopyTo(to);
        }
        AddNote("BEXTI_Fixes: added, so that skirmish matches load with the Expansion Pack");
    }

    private void AddLorePackMarkers()
    {
        const string flashpointSettings = "ColourfulFlashpoints/settings.json";
        const string prefix = "flashpointPrefix";
        var settings = JsonFile.Read(InMods(flashpointSettings));
        var markers = settings.GetOrAddList("markers");
        foreach (var number in new[] { 3, 4 })
        {
            var marker = JsonFile.Read(InMods($"Lore_Pack_4SW/settings/cfp-markers/fp_lp4sw_FamilyMatters{number}.json"));
            if (markers.All(other => (string)other[prefix] != (string)marker[prefix]))
            {
                markers.Add(marker);
            }
        }
        JsonFile.Write(InMods(flashpointSettings), settings);
        AddNote($"{flashpointSettings}: added the Lore Pack's two Family Matters markers, as its notes ask");
    }
}
