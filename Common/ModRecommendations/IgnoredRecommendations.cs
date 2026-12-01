using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ModLoader;

namespace PackBuilder.Common.ModRecommendations;

internal sealed class IgnoredRecommendations : ModSystem
{
    private sealed class AwesomeJsonType
    {
        [JsonProperty("ignoredRecommendations")]
        public List<string> IgnoredRecommendations { get; set; } = [];

        [JsonProperty("ignoredRecommenders")]
        public List<string> IgnoredRecommenders { get; set; } = [];
    }

    private static string FilePath => Path.Combine(Main.SavePath, "PackBuilder", "ignored_recommendations.json");

    private static HashSet<string> ignoredRecommendations = [];
    private static HashSet<string> ignoredRecommenders = [];

    public static bool IsIgnoredRecommendation(string modName)
    {
        return ignoredRecommendations.Contains(modName);
    }

    public static bool IsIgnoredRecommender(string modName)
    {
        return ignoredRecommenders.Contains(modName);
    }

    public static void SetIgnoredRecommendation(string modName, bool value)
    {
        if (value && IsIgnoredRecommendation(modName) || !value && !IsIgnoredRecommendation(modName))
        {
            return;
        }

        if (value)
        {
            ignoredRecommendations.Add(modName);
        }
        else
        {
            ignoredRecommendations.Remove(modName);
        }

        SaveIgnored();
    }

    public static void SetIgnoredRecommender(string modName, bool value)
    {
        if (value && IsIgnoredRecommender(modName) || !value && !IsIgnoredRecommender(modName))
        {
            return;
        }

        if (value)
        {
            ignoredRecommenders.Add(modName);
        }
        else
        {
            ignoredRecommenders.Remove(modName);
        }

        SaveIgnored();
    }

    public override void Load()
    {
        base.Load();

        try
        {
            if (File.Exists(FilePath) && JsonConvert.DeserializeObject<AwesomeJsonType>(File.ReadAllText(FilePath)) is { } deserialized)
            {
                ignoredRecommendations = [.. deserialized.IgnoredRecommendations];
                ignoredRecommenders = [.. deserialized.IgnoredRecommenders];
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void SaveIgnored()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(new AwesomeJsonType { IgnoredRecommendations = [.. ignoredRecommendations], IgnoredRecommenders = [.. ignoredRecommenders] }));
        }
        catch
        {
            // ignore
        }
    }
}
