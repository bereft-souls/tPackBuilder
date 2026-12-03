using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader.Core;

namespace PackBuilder.Common.Project.ManifestFormats;

/// <summary>
///     Provides well-known build manifest format presets.
/// </summary>
public static class WellKnownBuildManifestFormats
{
    public static IBuildManifestFormat BuildTxt { get; } = BuildTxtManifestFormat.Instance;

    public static IBuildManifestFormat PackBuilderTxt { get; } = PackBuilderManifestFormat.Instance;

    public static void FromBuildProperties(BuildProperties buildProperties, BuildManifest manifest)
    {
        manifest.Description = buildProperties.description;
        manifest.AssemblyReferences.AddRange(buildProperties.dllReferences);
        manifest.StrongModReferences.AddRange(ToModReferences(buildProperties.modReferences));
        manifest.WeakModReferences.AddRange(ToModReferences(buildProperties.weakReferences));
        manifest.ModsToSortBefore.AddRange(buildProperties.sortBefore);
        manifest.ModsToSortAfter.AddRange(buildProperties.sortAfter);
        manifest.Author = buildProperties.author;
        manifest.Version = buildProperties.version;
        manifest.DisplayName = buildProperties.displayName;
        manifest.HomepageUrl = buildProperties.homepage;
        manifest.NoCompile = buildProperties.noCompile;
        manifest.PlayableOnPreview = buildProperties.playableOnPreview;
        manifest.TranslationMod = buildProperties.translationMod;
        manifest.HideCode = buildProperties.hideCode;
        manifest.HideResources = buildProperties.hideResources;
        manifest.IncludeSource = buildProperties.includeSource;
        manifest.IgnoredBuildPaths.AddRange(buildProperties.buildIgnores);
        manifest.Side = buildProperties.side;
        return;

        static IEnumerable<ModReference> ToModReferences(IEnumerable<BuildProperties.ModReference> modReferences)
        {
            foreach (var weakReference in modReferences)
            {
                yield return new ModReference(weakReference.mod, weakReference.target?.ToString());
            }
        }
    }

    public static void PackBuilderFromString(string packBuilderText, BuildManifest manifest)
    {
        PackBuilderManifestFormat.DeserializeFromText(manifest, packBuilderText);
    }
}
