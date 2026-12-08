using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace BepInExPackStormforge;

/// <summary>
/// Part of the BepInEx Pack for Stormforge. Makes it obvious that the game is modded:
/// a notice in the main menu, and a notice plus a visible "[Modded: ...]" line in the game's bug report dialog,
/// so that issues caused by mods don't end up with the game developers unnoticed.
/// </summary>
[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BasePlugin
{
    public const string PluginGuid = "uniquepanda.stormforge.bepinexpack";
    public const string PluginName = "BepInEx Pack for Stormforge";
    // Keep in sync with PACK_VERSION in package.sh.
    public const string PluginVersion = "1.0.0";

    internal static ManualLogSource Logger { get; private set; }

    public override void Load()
    {
        Logger = Log;
        new Harmony(PluginGuid).PatchAll(typeof(ModdedNotice));
        Log.LogInfo($"{PluginName} {PluginVersion} loaded");
    }
}
