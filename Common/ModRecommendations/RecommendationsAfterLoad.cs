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

                if (manifest.RecommendedMods.Count > 0)
                {
                    recommendations.Add(new ModRecommendations(RecommendingMod.FromMod(mod), manifest.RecommendedMods));
                }
            }
        }

        var legalRecommendations = recommendations.Where(x => !IgnoredRecommendations.IsIgnored(x.Mod.InternalName)).ToList();
        if (legalRecommendations.Count > 0)
        {
            var recommendedMods = new UIRecommendedMods(legalRecommendations, shownVoluntarily: false);
            recommendedMods.Show(MenuID.Title);
        }
    }
}
