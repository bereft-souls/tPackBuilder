using GoldMeridian.CodeAnalysis;
using PackBuilder.Common.Project.IO;
using PackBuilder.Common.Project.ManifestFormats;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;

namespace PackBuilder.Common.Project;

/// <summary>
///     Provides access to <see cref="ModProject"/> objects.
/// </summary>
public static partial class ModProjectProvider
{
    [ExtensionDataFor<UIModItem>("ProjectData")]
    internal sealed class UIModItemModProjectData
    {
        public BuildManifest? Manifest { get; set; }
    }

    public static IEnumerable<ModProjectView> ModSourcesViews
    {
        get
        {
            var modSources = ModCompile.FindModSources();
            foreach (var modSource in modSources)
            {
                if (TryGetFromDirectory(modSource, out var project))
                    yield return new ModProjectView(project);
            }
        }
    }

    public static bool TryGetFromModSources(
        string modName,
        [NotNullWhen(returnValue: true)] out ModProject? project
    )
    {
        var modSources = ModCompile.FindModSources();
        var matchedSource = modSources.FirstOrDefault(x => string.Equals(Path.GetFileName(x), modName, StringComparison.InvariantCultureIgnoreCase));
        if (matchedSource is null)
        {
            project = null;
            return false;
        }

        return TryGetFromDirectory(matchedSource, out project);
    }

    public static bool TryCreateInModSources(
        string modName,
        [NotNullWhen(returnValue: true)] out ModProject? project
    )
    {
        var path = Path.Combine(ModCompile.ModSourcePath, modName);
        return TryCreateDirectory(path, out project);
    }

    public static bool TryGetFromDirectory(
        string directory,
        [NotNullWhen(returnValue: true)] out ModProject? project
    )
    {
        if (!Directory.Exists(directory))
        {
            project = null;
            return false;
        }

        // TODO: Un-hardcode manifest reading!!!
        var modSource = new DirectoryModSource(directory);

        var manifest = new BuildManifest();

        if (!WellKnownBuildManifestFormats.BuildTxt.Deserialize(manifest, modSource))
        {
            project = null;
            return false;
        }

        if (!WellKnownBuildManifestFormats.PackBuilderTxt.Deserialize(manifest, modSource))
        {
            project = null;
            return false;
        }

        project = new ModProject(modSource, manifest);
        return true;
    }

    public static bool TryCreateDirectory(
        string directory,
        [NotNullWhen(returnValue: true)] out ModProject? project
    )
    {
        if (Directory.Exists(directory))
        {
            project = null;
            return false;
        }

        if (File.Exists(directory))
        {
            project = null;
            return false;
        }

        Directory.CreateDirectory(directory);

        var modSource = new DirectoryModSource(directory);
        var manifest = new BuildManifest();
        project = new ModProject(modSource, manifest);
        return true;
    }

    internal static BuildManifest GetPropertiesForModItem(UIModItem modItem)
    {
        modItem.ProjectData ??= new UIModItemModProjectData
        {
            Manifest = CreateManifestFromModItem(modItem),
        };
        return modItem.ProjectData!.Manifest!;
    }

    private static BuildManifest CreateManifestFromModItem(UIModItem modItem)
    {
        var manifest = new BuildManifest();
        {
            WellKnownBuildManifestFormats.FromBuildProperties(modItem._mod.properties, manifest);

            if (modItem._mod.modFile.HasFile("packbuilder.txt"))
            {
                using var _ = modItem._mod.modFile.Open();
                using var s = modItem._mod.modFile.GetStream("packbuilder.txt");
                using var r = new StreamReader(s);
                WellKnownBuildManifestFormats.PackBuilderFromString(r.ReadToEnd(), manifest);
            }
        }

        return manifest;
    }
}
