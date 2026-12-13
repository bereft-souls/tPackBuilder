using PackBuilder.Common.Project.IO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace PackBuilder.Common.Project.ManifestFormats;

/// <summary>
///     Implements the <c>packbuilder.txt</c> format.
/// </summary>
internal sealed class PackBuilderManifestFormat : IBuildManifestFormat
{
    public static PackBuilderManifestFormat Instance { get; } = new();

    void IBuildManifestFormat.Serialize(BuildManifest manifest, IModSource source)
    {
        var sb = new StringBuilder();

        if (manifest.SoftModReferences.Count > 0)
        {
            WriteList(sb, "softReferences", manifest.SoftModReferences);
        }

        if (manifest.RecommendedMods.Count > 0)
        {
            WriteList(sb, "recommendedMods", manifest.RecommendedMods);
        }

        var dir = source.GetDirectory().FullName;
        if (sb.Length != 0)
        {
            File.WriteAllText(Path.Combine(dir, "packbuilder.txt"), sb.ToString());
        }

        return;

        static void WriteList<T>(StringBuilder sb, string property, IEnumerable<T> values)
        {
            sb.AppendLine($"{property} = {string.Join(',', values)}");
        }
    }

    bool IBuildManifestFormat.Deserialize(BuildManifest manifest, IModSource source)
    {
        var dir = source.GetDirectory();
        var packBuilderTxtPath = Path.Combine(dir.FullName, "packbuilder.txt");

        if (!File.Exists(packBuilderTxtPath))
        {
            // It's okay for this one to be missing...
            return true;
        }

        return DeserializeFromText(manifest, File.ReadAllText(packBuilderTxtPath));
    }

    private static readonly string[] line_endings = ["\r\n", "\r", "\n"];

    internal static bool DeserializeFromText(BuildManifest manifest, string packBuilderText)
    {
        foreach (var line in packBuilderText.Split(line_endings, StringSplitOptions.None))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var split = line.Split('=', 2);
            if (split.Length != 2)
                continue;

            var property = split[0].Trim();
            var value = split[1].Trim();
            if (value.Length == 0)
                continue;

            switch (property)
            {
                case "softReferences":
                    var softRefs = new List<ModReference>();
                    foreach (var modRefVal in ReadList(value))
                    {
                        if (ModReference.TryParse(modRefVal, out var modRef))
                            softRefs.Add(modRef);
                    }

                    manifest.SoftModReferences.AddRange(softRefs);
                    break;

                case "recommendedMods":
                    manifest.RecommendedMods.AddRange(ReadList(value));
                    break;
            }
        }

        return true;

        static IEnumerable<string> ReadList(string value)
        {
            return value.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0);
        }
    }
}
