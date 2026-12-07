namespace VFLoader;

[HarmonyLib.HarmonyPatch(typeof(CL_LocalizationManager), nameof(CL_LocalizationManager.LoadLocalization))]
file static class LocalizationPatch
{
    static void Postfix(string lang = "en", bool forceReimport = false)
    {
        LocalizationLoader.LoadLocalizations(lang);
    }
}
