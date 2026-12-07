using System.Collections;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VFLoader;

[BepInPlugin("verdantfox.vfloader", "VFLoader", "1.0.0")]
public sealed class Plugin : BaseUnityPlugin
{
    public static ManualLogSource Log;

    private void Awake()
    {
        Log = Logger;

        new Harmony(Info.Metadata.GUID).PatchAll();
    }

    private void Start()
    {
        StartCoroutine(LoadContentAsync());
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
    }

    private void HandleActiveSceneChanged(Scene arg0, Scene arg1)
    {
        if(arg1.name != "Main-Menu" || !Loader.IsFinishedLoading)
        {
            return;
        }

        InjectMainMenu();
    }

    private void InjectMainMenu()
    {
        Debug.Log("Injecting gamemode selection");

        var standardGamemode = CL_AssetManager.GetGamemodeAsset("GM_Campaign");
        var challengesParent = GameObject.Find("Canvas - Screens/Screens/Canvas - Screen - Play/Play Menu/Play Pane/Tab Objects/Play Pane - Scroll View Tab - Challenge/Viewport/Content/");
        var template = challengesParent.transform.GetComponentInChildren<UI_Gamemode_Button>();
        foreach(var gamemode in Loader.LoadedContent.SelectMany(x => x.Gamemodes)) {
            var gamemodeAsset = CL_AssetManager.GetGamemodeAsset(gamemode.Id);
            if(gamemodeAsset == null)
            {
                Debug.LogError($"No gamemode with the id '{gamemode.Id}' was found.");
                continue;
            }

            // Fill in certain empty fields with stuff from the campaign mode for easy placeholder
            if(gamemodeAsset.winScreen == null)
            {
                gamemodeAsset.winScreen = standardGamemode.winScreen;
            }
            if(gamemodeAsset.loseScreen == null)
            {
                gamemodeAsset.loseScreen = standardGamemode.loseScreen;
            }
            if(gamemodeAsset.gamemodePanel == null)
            {
                gamemodeAsset.gamemodePanel = standardGamemode.gamemodePanel;
            }

            var button = Instantiate(template);
            button.transform.SetParent(challengesParent.transform, worldPositionStays: false);
            button.transform.localScale = template.transform.localScale;
            button.gamemode = gamemodeAsset;
            button.initialized = false;
        }
    }

    private IEnumerator LoadContentAsync()
    {
        if(Loader.HasStarted)
        {
            yield break;
        }

        yield return new WaitUntil(() => CL_AssetManager.baseDatabase != null);
        Debug.Log("Loading content");
        //Loader.Load(new LoadInfo() {Bundles = [new BundleInfo() {FileName = "vfcourse_assets_all.bundle", DatabaseAssetName = "VFCourse_Database"}], Gamemodes = [new GamemodeInfo() {Id = "VF_GM_VFCourse"}]}, Path.GetDirectoryName(Info.Location));
        Loader.LoadAll();

        if(SceneManager.GetActiveScene().name == "Main-Menu")
        {
            yield return new WaitUntil(() => Loader.IsFinishedLoading);
            InjectMainMenu();
        }
    }
}
