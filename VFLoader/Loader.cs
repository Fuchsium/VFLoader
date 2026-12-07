using System.Collections;
using System.Text;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using static CL_LocalizationManager;

namespace VFLoader;

public static class Loader
{
    public static bool HasStarted;
    public static readonly List<LoadInfo> LoadedContent = [];
    public static int BundlesLoaded = 0;
    public static int BundlesFailed = 0;
    public static int TotalBundles = 0;
    public static bool IsFinishedLoading => BundlesLoaded + BundlesFailed >= TotalBundles;

    private static Shader ShdrBase;
    private static Shader ShdrBaseInventory;
    private static Shader ShdrBaseInventoryOutline;
    private static Shader ShdrGlass;
    private static Shader ShdrSoftEffect;

    private static readonly List<AssetBundle> _loadedBundles = [];
    private static readonly List<WKAssetDatabase> _databases = [];

    public static IReadOnlyList<AssetBundle> LoadedBundles => _loadedBundles;
    public static event Action FinishedLoading;

    public static void LoadAll()
    {
        Plugin.Log.LogInfo("Loading modded content");

        HasStarted = true;
        ShdrBase = Shader.Find("Dark Machine/SHDR_Base");
        ShdrBaseInventory = Shader.Find("Dark Machine/SHDR_Base_Inventory");
        ShdrBaseInventoryOutline = Shader.Find("Dark Machine/SHDR_Base_Inventory_Outline");
        ShdrGlass = Shader.Find("Dark Machine/SHDR_Glass");
        ShdrSoftEffect = Shader.Find("Dark Machine/SHDR_SoftEffect");

        var root = BepInEx.Paths.PluginPath;
        foreach (var file in Directory.EnumerateFiles(root, "vfloader.json", SearchOption.AllDirectories))
        {
            Plugin.Log.LogInfo($"Loading content from {file}");
            try
            {
                var loadInfo = JsonConvert.DeserializeObject<LoadInfo>(File.ReadAllText(file));
                Load(loadInfo, Path.GetDirectoryName(file));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Failed to load: {e}");
            }
        }
    }

    public static void ReloadAll()
    {
        Plugin.Log.LogInfo("Unloading modded content");

        HasStarted = false;
        LoadedContent.Clear();
        BundlesLoaded = 0;
        BundlesFailed = 0;
        TotalBundles = 0;
        foreach(var database in _databases)
        {
            CL_AssetManager.databases.RemoveAll(x => x.database == database);
        }
        foreach(var bundle in _loadedBundles)
        {
            try {
                bundle.Unload(true);
            } catch(Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }
        _loadedBundles.Clear();
        _databases.Clear();

        LoadAll();
    }

    public static void Load(LoadInfo info, string cwd)
    {
        TotalBundles += info.Bundles.Length;

        var obj = CL_AssetManager.GetLoaderObject();

        foreach(var bundle in info.Bundles)
        {
            Plugin.Log.LogInfo($" - Bundle: {bundle.FileName} with DB: {bundle.DatabaseAssetName}");
            obj.StartCoroutine(LoadBundleAsync(bundle, cwd, info));
        }
        foreach (var gamemode in info.Gamemodes)
        {
            Plugin.Log.LogInfo($" - Gamemode: {gamemode.Id}");
        }
        foreach (var localization in info.Localizations)
        {
            Plugin.Log.LogInfo($" - Localization: {localization.FolderName}");
            LocalizationLoader.AddLocalization(Path.Combine(cwd, localization.FolderName));
        }

        LoadedContent.Add(info);
    }
    
    private static IEnumerator LoadBundleAsync(BundleInfo info, string cwd, LoadInfo loadInfo)
    {
        var path = Path.Combine(cwd, info.FileName);

        AssetBundleCreateRequest req = null;
        try {
            req = AssetBundle.LoadFromFileAsync(path);
        } catch(Exception e)
        {
            Plugin.Log.LogError($"Bundle {info.FileName} could not be loaded: {e}");
            BundlesFailed++;
            yield break;
        }
        yield return new WaitUntil(() => req.isDone);
        var bundle = req.assetBundle;
        _loadedBundles.Add(bundle);

        // Retrieve the database and register it
        var dbs = bundle.LoadAllAssets<WKAssetDatabase>();
        var db = dbs.FirstOrDefault(x => x.name == info.DatabaseAssetName);
        if(db == null)
        {
            Plugin.Log.LogError($"Bundle {info.FileName} does not contain a WKAssetDatabase asset with the name '{info.DatabaseAssetName}'. It does contain the following databases: [{string.Join(", ", (object[])dbs)}]");
            BundlesFailed++;
            yield break;
        } else {
            CL_AssetManager.AddNewDatabase(db.id, db);
            BundlesLoaded++;
        }
        _databases.Add(db);

        // Load trinkets from database
        var trinketAssets = db.trinketAssets.Where(x => loadInfo.Trinkets.Any(y => y.AssetName == x.name));
        foreach (var trinketAsset in trinketAssets)
        {
            TrinketInjector.AddTrinket(trinketAsset);
        }

        // -- FIXES --

        // Reassign Shaders
        if(info.Fixes.FixShaders) {
            // Assign materials to use base game shaders instead of the copies that get packed with the bundle
            // This fixes lightmaps not showing up
            var fixedMaterials = new HashSet<Material>();
            void FixMaterial(Material material)
            {
                Plugin.Log.LogInfo($"Fixing material: {material.name}, shader: {material.shader.name}");
                try {
                    if(material.shader.name == "Dark Machine/SHDR_Base")
                    {
                        material.shader = ShdrBase;
                    } else if(material.shader.name == "Dark Machine/SHDR_Base_Inventory")
                    {
                        material.shader = ShdrBaseInventory;
                    } else if(material.shader.name == "Dark Machine/SHDR_Base_Inventory_Outline")
                    {
                        material.shader = ShdrBaseInventoryOutline;
                    } else if(material.shader.name == "Dark Machine/SHDR_Glass")
                    {
                        material.shader = ShdrGlass;
                    } else if(material.shader.name == "Dark Machine/SHDR_SoftEffect")
                    {
                        material.shader = ShdrSoftEffect;
                    }
                } catch(Exception e)
                {
                    Plugin.Log.LogError(e);
                }
                fixedMaterials.Add(material);
            }
            foreach(var material in bundle.LoadAllAssets<Material>())
            {
                FixMaterial(material);
            }
            // For some reason, LoadAllAssets does not return materials from the base game that were packed into the bundle.
            // We fix these by iterating through the bundle's level and item assets.
            foreach (var level in db.levelAssets)
            {
                foreach (var material in level.level.GetComponentsInChildren<MeshRenderer>().SelectMany(x => x.sharedMaterials))
                {
                    if (fixedMaterials.Contains(material))
                    {
                        continue;
                    }

                    FixMaterial(material);
                }
            }
            foreach(var item in db.itemPrefabs)
            {
                foreach (var material in item.GetComponentsInChildren<MeshRenderer>().SelectMany(x => x.sharedMaterials))
                {
                    if (fixedMaterials.Contains(material))
                    {
                        continue;
                    }

                    FixMaterial(material);
                }
                foreach (var material in item.GetComponent<Item_Object>().itemData.handItemAsset.GetComponentsInChildren<SpriteRenderer>().SelectMany(x => x.sharedMaterials))
                {
                    if (fixedMaterials.Contains(material))
                    {
                        continue;
                    }

                    FixMaterial(material);
                }

                var outlineMaterial = item.GetComponent<Item_Object>().itemData.handItemAsset.GetComponent<FX_SpriteOutline>().outlineMaterial;
                FixMaterial(outlineMaterial);
            }
        }

        // Reassign Spawn Table Entries
        if (info.Fixes.FixSpawnTables)
        {
            GameObject ReassignPrefab(GameObject prefab)
            {
                var newPrefab = CL_AssetManager.baseDatabase.entityPrefabs.First(x => x.name == prefab.name);
                if (newPrefab == null)
                {
                    newPrefab = CL_AssetManager.baseDatabase.denizenPrefabs.First(x => x.name == prefab.name);
                }
                if (newPrefab == null)
                {
                    return prefab;
                }
                return newPrefab;
            }

            var fixedSpawnTables = new HashSet<SpawnTable>();
            void FixSpawnTable(SpawnTable table)
            {
                foreach (var entry in table.spawnList)
                {
                    entry.prefabs = entry.prefabs.Select(ReassignPrefab).ToList();
                }

                fixedSpawnTables.Add(table);
            }

            foreach (var level in db.levelAssets)
            {
                foreach (var triggerSpawner in level.level.GetComponentsInChildren<UT_TriggerSpawner>())
                {
                    var table = triggerSpawner.spawnTable;
                    if (!fixedSpawnTables.Contains(table))
                    {
                        FixSpawnTable(table);
                    }
                }
            }
        }

        if (IsFinishedLoading) 
        {
            FinishedLoading.Invoke(); 
            TrinketInjector.InjectTrinkets();
        }
    }
}

[Serializable]
public sealed partial class LoadInfo
{
    public BundleInfo[] Bundles {get; set;} = [];
    public GamemodeInfo[] Gamemodes { get; set; } = [];
    public TrinketInfo[] Trinkets { get; set; } = [];
    public LocalizationInfo[] Localizations {get; set;} = [];
}
[Serializable]
public sealed partial class BundleInfo
{
    public string FileName {get; set;} = "";
    public string DatabaseAssetName {get; set;} = "Database";
    public FixesInfo Fixes {get; set;} = new();
}
[Serializable]
public sealed partial class GamemodeInfo
{
    public string Id { get; set; } = "";
}
[Serializable]
public sealed partial class TrinketInfo
{
    public string AssetName { get; set; } = "";
}
[Serializable]
public sealed partial class LocalizationInfo
{
    public string FolderName {get; set;} = "";
}
[Serializable]
public sealed partial class FixesInfo
{
    public bool FixShaders {get; set;} = true;
    public bool FixSpawnTables {get; set;} = true;
}
