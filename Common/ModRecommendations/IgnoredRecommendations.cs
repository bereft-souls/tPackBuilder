using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;

namespace PackBuilder.Common.ModRecommendations;

internal static class IgnoredRecommendations
{
    private static string FilePath => Path.Combine(Main.SavePath, "PackBuilder", "ignored_recommendations.json");

    private static HashSet<string>? ignoredRecommendations;

    public static bool IsIgnored(string modName)
    {
        ignoredRecommendations ??= LoadIgnoredRecommendations();
        return ignoredRecommendations.Contains(modName);
    }

    public static bool AddIgnoredRecommendation(string modName)
    {
        ignoredRecommendations ??= LoadIgnoredRecommendations();
        if (!ignoredRecommendations.Add(modName))
        {
            return false;
        }

        SaveIgnoredRecommendations();
        return true;
    }

    private static HashSet<string> LoadIgnoredRecommendations()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                return JsonConvert.DeserializeObject<List<string>>(File.ReadAllText(FilePath))?.ToHashSet() ?? [];
            }

            return [];
        }
        catch
        {
            return [];
        }
    }

    private static void SaveIgnoredRecommendations()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(ignoredRecommendations?.ToList() ?? []));
        }
        catch { 
            // ignore
        }
    }
}
