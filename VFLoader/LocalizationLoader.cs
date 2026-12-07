using Newtonsoft.Json;
using UnityEngine;
using static CL_LocalizationManager;

namespace VFLoader;

public static class LocalizationLoader
{
    public static List<string> LocalizationPaths = [];
    public static void AddLocalization(string localizationsPath)
    {
        LocalizationPaths.Add(localizationsPath);
    }

    public static void LoadLocalizations(string lang)
    {
        foreach (var path in LocalizationPaths)
        {
            var root = Path.Combine(path, lang);
            foreach (var file in Directory.EnumerateFiles(root))
            {
                try
                {
                    var textAsset = File.ReadAllText(file);
                    Localization.LocalizationTextGroup item = JsonConvert.DeserializeObject<Localization.LocalizationTextGroup>(textAsset);
                    currentLocalization.textGroups.Add(item);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Failed to load localization: {e}");
                }
            }
        }
    }
}

