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

    public static bool AddIgnoredRecommendation(string modName)
    {
        if (!ignoredRecommendations.Add(modName))
        {
            return false;
        }

        SaveIgnored();
        return true;
    }

    public static bool AddIgnoredRecommender(string modName)
    {
        if (!ignoredRecommenders.Add(modName))
        {
            return false;
        }

        SaveIgnored();
        return true;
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
