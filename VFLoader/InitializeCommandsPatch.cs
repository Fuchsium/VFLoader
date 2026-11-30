namespace VFLoader;

[HarmonyLib.HarmonyPatch(typeof(CL_GameManager), nameof(CL_GameManager.InitializeCommands))]
file static class InitializeCommandsPatch
{
    static void Postfix()
    {
        CommandConsole.AddCommand("vf_reload", _ =>
        {
            Loader.ReloadAll();
        });
    }
}
