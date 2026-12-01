using System.Collections.Generic;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;

namespace PackBuilder.Common.ModRecommendations;

internal sealed class LocalMods : ModSystem
{
    public static int CurrentVersion { get; private set; }

    private static readonly Dictionary<string, LocalMod> local_mods = [];

    public static LocalMod? GetLocalMod(string modName)
    {
        return local_mods.TryGetValue(modName, out var localMod) ? localMod : null;
    }

    public override void Load()
    {
        base.Load();

        // purposefully blocking on the load thread
        PopulateLocalMods(ModOrganizer.FindMods(logDuplicates: false));
    }

    private static void PopulateLocalMods(LocalMod[] mods)
    {
        CurrentVersion++;
        local_mods.Clear();

        foreach (var mod in mods)
        {
            local_mods[mod.Name] = mod;
        }
    }
}
