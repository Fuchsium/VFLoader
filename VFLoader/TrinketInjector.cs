using Newtonsoft.Json;
using Unity.Microsoft.GDK;
using UnityEngine;

namespace VFLoader;

public static class TrinketInjector
{
    private readonly static List<Trinket> _trinketAssets = [];
    private readonly static List<Trinket> _bindingAssets = [];

    private readonly static HashSet<TrinketList> _injectedLists = [];
    public static void AddTrinket(Trinket trinket)
    {
        if (!trinket.isBinding)
        {
            _trinketAssets.Add(trinket);
            Plugin.Log.LogInfo($"Added Trinket: {trinket.name}");
        }
        else
        {
            _bindingAssets.Add(trinket);
            Plugin.Log.LogInfo($"Added Binding: {trinket.name}");
        }
    }

    public static void InjectTrinkets()
    {
        var databases = CL_AssetManager.databases;
        if (_trinketAssets.Count == 0 && _bindingAssets.Count == 0) 
        {
            Plugin.Log.LogInfo("No trinkets to inject");
            return; 
        }

        if (databases.Count == 0)
        {
            Plugin.Log.LogInfo("Tried to inject trinkets but there are no databases to inject");
        }
        foreach (var database in databases)
        {
            foreach (var gamemode in database.database.gamemodeAssets)
            {
                if (gamemode.availableTrinkets == null || _injectedLists.Contains(gamemode.availableTrinkets)) continue;
                Plugin.Log.LogInfo($"Injecting trinkets to {gamemode.gamemodeName}");
                if (gamemode.availableTrinkets.trinkets != null && gamemode.availableTrinkets.trinkets.Count > 0)
                {
                    gamemode.availableTrinkets.trinkets.AddRange(_trinketAssets);
                }
                if (gamemode.availableTrinkets.bindings != null && gamemode.availableTrinkets.bindings.Count > 0)
                {
                    gamemode.availableTrinkets.trinkets.AddRange(_bindingAssets);
                }
                _injectedLists.Add(gamemode.availableTrinkets);
            }
        }

    }
}

