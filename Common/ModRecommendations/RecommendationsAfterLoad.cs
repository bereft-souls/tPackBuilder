using Microsoft.Xna.Framework;
using PackBuilder.Common.Project;
using PackBuilder.Common.Project.ManifestFormats;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace PackBuilder.Common.ModRecommendations;

internal sealed class RecommendationsAfterLoad : ModSystem
{
    private static bool hasTriedServingRecommendations;

    public override void Load()
    {
        base.Load();

        On_Main.UpdateUIStates += (orig, gameTime) =>
        {
            try
            {
                GiveMeAHookTml();
            }
            catch
            {
                // ignore
            }

            orig(gameTime);
        };
    }

    private static void GiveMeAHookTml()
    {
        if (Main.menuMode != MenuID.Title || !Main.gameMenu || hasTriedServingRecommendations)
        {
            return;
        }

        hasTriedServingRecommendations = true;

        var recommendations = new List<ModRecommendations>();
        foreach (var mod in ModLoader.Mods)
        {
            if (mod.FileExists("packbuilder.txt"))
            {
                var manifest = new BuildManifest();
                {
                    using var s = mod.GetFileStream("packbuilder.txt");
                    using var r = new StreamReader(s);
                    WellKnownBuildManifestFormats.PackBuilderFromString(r.ReadToEnd(), manifest);
                }

                var filteredRecommendations = manifest.RecommendedMods.Where(x => !IgnoredRecommendations.IsRecommendedModIgnoredForRecommender(mod.Name, x)).ToList();
                if (filteredRecommendations.Count > 0)
                {
                    recommendations.Add(new ModRecommendations(RecommendingMod.FromMod(mod), filteredRecommendations));
                }
            }
        }

        var filteredRecommenders = recommendations.Where(x => !IgnoredRecommendations.IsRecommenderIgnored(x.Mod.InternalName)).ToList();
        var showMenu = filteredRecommenders.Count > 0 && !filteredRecommenders.SelectMany(x => x.Recommendations).Distinct().All(ModLoader.Mods.Select(x => x.Name).ToHashSet().Contains);
        if (showMenu)
        {
            var recommendedMods = new UIRecommendedMods(recommendations, shownVoluntarily: false);
            {
                recommendedMods.Show(MenuID.Title);
            }
        }
    }
}
