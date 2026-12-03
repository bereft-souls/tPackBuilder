using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace PackBuilder.Common.ModRecommendations;

internal sealed class IgnoredRecommendations : ModSystem
{
    private sealed class AwesomeJsonType
    {
        [JsonProperty("ignoredRecommendations")]
        public Dictionary<string, List<string>> IgnoredRecommendations { get; set; } = [];

        [JsonProperty("ignoredRecommenders")]
        public List<string> IgnoredRecommenders { get; set; } = [];
    }

    private static string FilePath => Path.Combine(Main.SavePath, "PackBuilder", "ignored_recommendations.json");

    private static Dictionary<string, HashSet<string>> ignoredRecommendations = [];
    private static HashSet<string> ignoredRecommenders = [];

    public static bool IsRecommendedModIgnoredForRecommender(string recommender, string recommendation)
    {
        return ignoredRecommendations.TryGetValue(recommender, out var recommendations) && recommendations.Contains(recommendation);
    }

    public static bool IsRecommenderIgnored(string modName)
    {
        return ignoredRecommenders.Contains(modName);
    }

    public static void SetIgnoredRecommendedModForRecommender(string recommender, string recommendation, bool value)
    {
        if (value && IsRecommendedModIgnoredForRecommender(recommender, recommendation) || !value && !IsRecommendedModIgnoredForRecommender(recommender, recommendation))
        {
            return;
        }

        if (!ignoredRecommendations.TryGetValue(recommender, out var recommendations))
        {
            ignoredRecommendations[recommender] = recommendations = [];
        }

        if (value)
        {
            recommendations.Add(recommendation);
        }
        else
        {
            recommendations.Remove(recommendation);
        }

        SaveIgnored();
    }

    public static void SetIgnoredRecommender(string modName, bool value)
    {
        if (value && IsRecommenderIgnored(modName) || !value && !IsRecommenderIgnored(modName))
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
                ignoredRecommendations = deserialized.IgnoredRecommendations.ToDictionary(x => x.Key, x => x.Value.ToHashSet());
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
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(new AwesomeJsonType { IgnoredRecommendations = ignoredRecommendations.ToDictionary(x => x.Key, x => x.Value.ToList()), IgnoredRecommenders = [.. ignoredRecommenders] }));
        }
        catch
        {
            // ignore
        }
    }
}
