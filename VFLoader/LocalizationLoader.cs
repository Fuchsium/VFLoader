using Newtonsoft.Json;
using UnityEngine;
using static CL_LocalizationManager;

namespace VFLoader;

public static class LocalizationLoader
{
    private readonly static List<string> _localizationPaths = [];
    public static void AddLocalization(string localizationsPath)
    {
        _localizationPaths.Add(localizationsPath);
    }

    public static void LoadLocalizations(string lang)
    {
        foreach (var path in _localizationPaths)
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

