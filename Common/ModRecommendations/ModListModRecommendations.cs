using MonoMod.Cil;
using PackBuilder.Common.Project;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;

namespace PackBuilder.Common.ModRecommendations;

internal sealed class ModListModRecommendations : ModSystem
{
    public override void Load()
    {
        base.Load();

        MonoModHooks.Modify(
            typeof(UIModItem).GetMethod(nameof(UIModItem.OnInitialize), BindingFlags.Public | BindingFlags.Instance)!,
            AddToReferencesButton
        );

        MonoModHooks.Add(
            typeof(UIModItem).GetMethod(nameof(UIModItem.OnInitialize), BindingFlags.Public | BindingFlags.Instance)!,
            (Action<UIModItem> orig, UIModItem self) =>
            {
                orig(self);

                try
                {
                    var properties = ModProjectProvider.GetPropertiesForModItem(self);
                    if (properties.RecommendedMods.Count == 0 || self._modReferenceIcon is not { } button)
                    {
                        return;
                    }

                    button.OnLeftClick += (evt, listeningElement) =>
                    {
                        var recommendedMods = new UIRecommendedMods([new ModRecommendations(RecommendingMod.FromLocalMod(self._mod), properties.RecommendedMods)], shownVoluntarily: true);
                        recommendedMods.Show(MenuID.FancyUI, Interface.modsMenu);
                    };
                }
                catch
                {
                    // ignore
                }
            }
        );
    }

    private static void AddToReferencesButton(ILContext il)
    {
        var c = new ILCursor(il)
        {
            Next = null,
        };

        c.GotoPrev(MoveType.Before, x => x.MatchLdfld<UIModItem>(nameof(UIModItem._modRequiresTooltip)));

        c.EmitLdarg0();
        c.EmitDelegate(ModifyReferencesTooltip);
    }

    private static void ModifyReferencesTooltip(UIModItem self)
    {
        try
        {
            var properties = ModProjectProvider.GetPropertiesForModItem(self);
            if (properties.RecommendedMods.Count == 0)
            {
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine(Language.GetTextValue("Mods.PackBuilder.UI.RecommendsMods.Header"));
            {
                var missingMods = 0;
                var installedMods = new List<string>();
                foreach (var mod in properties.RecommendedMods)
                {
                    var displayName = Interface.modsMenu.FindUIModItem(mod)?._mod.DisplayName;
                    if (displayName is null)
                    {
                        missingMods++;
                        continue;
                    }

                    sb.AppendLine(Language.GetTextValue("Mods.PackBuilder.UI.RecommendsMods.Item", displayName));
                }

                if (missingMods > 0)
                {
                    sb.AppendLine(Language.GetTextValue("Mods.PackBuilder.UI.RecommendsMods.Continuation", missingMods));
                }
            }
            sb.AppendLine(Language.GetTextValue("Mods.PackBuilder.UI.RecommendsMods.Footer"));

            var textToAppend = sb.ToString().Trim();
            if (!string.IsNullOrEmpty(self._modRequiresTooltip))
            {
                self._modRequiresTooltip += "\n\n";
            }
            self._modRequiresTooltip += textToAppend;
        }
        catch
        {
            // ignore
        }
    }
}
