using System.Collections.Generic;
using System.Linq;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;

namespace PackBuilder.Common.ModRecommendations;

internal static class LocalModManager
{
    // Adapted stuff from UIModItem sigh
    public static void Enable(LocalMod mod, UIRecommendedMods state)
    {
        if (mod.Enabled)
        {
            return;
        }

        mod.Enabled = true;
        // UpdateUIForEnabledChange();
    }

    public static void Disable(LocalMod mod, UIRecommendedMods state)
    {
        if (!mod.Enabled)
        {
            return;
        }

        mod.Enabled = false;
        // UpdateUIForEnabledChange();
    }

    public static void EnableDependencies(LocalMod mod, UIRecommendedMods state)
    {
        var missingRefs = new List<string>();
        {
            EnableDepsRecursive(mod, state, missingRefs);
        }

        if (missingRefs.Count != 0)
        {
            Interface.infoMessage.Show(Language.GetTextValue("tModLoader.ModDependencyModsNotFound", string.Join(", ", missingRefs)), MenuID.FancyUI, state);
        }
    }

    private static void EnableDepsRecursive(LocalMod mod, UIRecommendedMods state, List<string> missingRefs)
    {
        foreach (var name in mod.properties.modReferences)
        {
            if (!state.LocalMods.TryGetValue(name.mod, out var dep))
            {
                missingRefs.Add(name.mod);
                continue;
            }

            EnableDepsRecursive(dep, state, missingRefs);
            Enable(dep, state);
        }
    }

    public static void DisableDependents(LocalMod mod, UIRecommendedMods state)
    {
        DisableDependentsRecursive(mod, state);
    }

    private static void DisableDependentsRecursive(LocalMod mod, UIRecommendedMods state)
    {
        foreach (var name in GetAllDependents(mod, state))
        {
            var dep = Interface.modsMenu.FindUIModItem(name);
            if (dep == null)
            {
                continue;
            }
            dep.DisableDependentsRecursive();
            dep.Disable();
        }
    }

    public static void DisableUnusedLibraryDependenciesRecursive(LocalMod mod, UIRecommendedMods state)
    {
        foreach (var name in mod.properties.modReferences)
        {
            if (!state.LocalMods.TryGetValue(name.mod, out var dep) || !dep.properties.libraryMod || IsAnyEnabledDependents(dep, state))
            {
                continue;
            }

            DisableDependentsRecursive(dep, state);
            Disable(dep, state);
        }
    }

    private static bool IsAnyEnabledDependents(LocalMod mod, UIRecommendedMods state)
    {
        foreach (var name in GetAllDependents(mod, state))
        {
            var dep = Interface.modsMenu.FindUIModItem(name);
            if (dep == null)
            {
                continue;
            }

            if (dep._mod.Enabled)
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<string> GetAllDependents(LocalMod mod, UIRecommendedMods state)
    {
        var allDependents = new HashSet<string>();
        {
            GetDependents(mod.Name, state, allDependents);
        }
        return allDependents;

        static void GetDependents(string name, UIRecommendedMods state, HashSet<string> allDependents)
        {
            var dependents = state.LocalMods.Values
                .Where(x => x.properties.RefNames(includeWeak: false).Any(x => x.Equals(name)))
                .Select(x => x.Name);

            foreach (var dependent in dependents)
            {
                if (allDependents.Add(dependent))
                {
                    GetDependents(dependent, state, allDependents);
                }
            }
        }
    }
}
