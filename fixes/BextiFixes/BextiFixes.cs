using System;
using BattleTech.Framework;
using HarmonyLib;

namespace BextiFixes
{
    public static class Core
    {
        public static void Init(string directory, string settingsJSON)
        {
            new Harmony("BEXTI.Fixes").PatchAll(typeof(Core).Assembly);
        }
    }

    // A skirmish's lances have no name. Expansion Pack 1.4.2 uses the name as a dictionary key and throws,
    // so the match never loads. This names them before it looks. Priority above its Priority.First.
    [HarmonyPatch(typeof(LanceOverride), "RequestLance")]
    public static class NameUnnamedLance
    {
        [HarmonyPriority(Priority.First + 100)]
        public static void Prefix(LanceOverride __instance)
        {
            if (__instance.name == null)
            {
                __instance.name = "BEXTI lance " + Guid.NewGuid().ToString("N");
            }
        }
    }
}
