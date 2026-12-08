using System;
using System.Linq;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BepInExPackStormforge;

internal static class ModdedNotice
{
    private const string TagPrefix = "[Modded:";
    private const string MainMenuNoticeName = "BepInExPack_ModdedNotice";
    private const string BugReportNoticeName = "BepInExPack_BugReportNotice";
    private const string BugReportWindowPath = "SafeArea/AnimationContainer";

    private static readonly Color TextColor = new(1f, 0.78f, 0.35f, 1f);
    // Semi-transparent box behind the text, so it stays readable on any background.
    private static readonly Color BoxColor = new(0f, 0f, 0f, 0.65f);

    private const string MainMenuText =
        "Modded game (BepInEx, {0}). Please reproduce issues without mods before reporting them to Roboto Games.";

    private const string BugReportText =
        "Mods are installed. Please only report issues that also happen without mods. " +
        "Issues caused by mods belong to the respective mod authors.";

    /// <summary>All loaded BepInEx plugins except this one, as "Name Version".</summary>
    private static string[] OtherPlugins() =>
        IL2CPPChainloader.Instance.Plugins.Values
            .Where(p => p.Metadata.GUID != Plugin.PluginGuid)
            .Select(p => $"{p.Metadata.Name} {p.Metadata.Version}")
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static string BugReportTag()
    {
        var plugins = OtherPlugins();
        return $"{TagPrefix} {Plugin.PluginName} {Plugin.PluginVersion}; plugins: " +
               $"{(plugins.Length > 0 ? string.Join(", ", plugins) : "none")}]";
    }

    // ---- Main menu ----

    // Not LobbyPanel.Start: that method is empty and folded with ~135 other functions in GameAssembly.dll
    // (CallerCount(135), no own xrefs), so a hook on it runs for unrelated objects and crashes.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(LobbyPanel), nameof(LobbyPanel.OnEnable))]
    private static void LobbyPanelOnEnablePostfix(LobbyPanel __instance)
    {
        try
        {
            if (!IsExactly<LobbyPanel>(__instance) || __instance.transform.Find(MainMenuNoticeName) != null)
                return;

            var count = OtherPlugins().Length;
            var box = CreateNoticeBox(__instance.transform, MainMenuNoticeName,
                string.Format(MainMenuText, count == 1 ? "1 plugin" : $"{count} plugins"),
                FindFont(__instance.gameObject), 20f);

            box.anchorMin = new Vector2(0.5f, 1f);
            box.anchorMax = new Vector2(0.5f, 1f);
            box.pivot = new Vector2(0.5f, 1f);
            box.anchoredPosition = new Vector2(0f, -12f);
            box.SetAsLastSibling();
            Plugin.Logger.LogDebug("Main menu notice added");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to add the main menu notice: {e}");
        }
    }

    // ---- Bug report dialog ----

    [HarmonyPostfix]
    [HarmonyPatch(typeof(BugReportFeedbackUI), nameof(BugReportFeedbackUI.Start))]
    private static void BugReportStartPostfix(BugReportFeedbackUI __instance)
    {
        try
        {
            if (!IsExactly<BugReportFeedbackUI>(__instance))
                return;
            EnsureTag(__instance);
            AddBugReportNotice(__instance);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to add the bug report notice: {e}");
        }
    }

    /// <summary>The game may prefill the dialog (e.g. after an error); keep the tag in front of that text.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(BugReportFeedbackUI), nameof(BugReportFeedbackUI.PrefillBugReport))]
    private static void PrefillBugReportPostfix(BugReportFeedbackUI __instance)
    {
        try
        {
            if (IsExactly<BugReportFeedbackUI>(__instance))
                EnsureTag(__instance);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to tag the prefilled bug report: {e}");
        }
    }

    /// <summary>Puts the visible "[Modded: ...]" line at the start of the description (the player can still edit it).</summary>
    private static void EnsureTag(BugReportFeedbackUI ui)
    {
        var field = ui._descriptionInputField;
        if (field == null)
            return;
        var current = field.text ?? string.Empty;
        if (current.Contains(TagPrefix))
            return;
        field.text = BugReportTag() + "\n" + current;
    }

    /// <summary>
    /// The dialog root is a full-screen overlay; the visible window is "SafeArea/AnimationContainer" (1000x900,
    /// fixed-position panels inside, no layout group). The notice goes directly above the window's top edge.
    /// </summary>
    private static void AddBugReportNotice(BugReportFeedbackUI ui)
    {
        var window = ui.transform.Find(BugReportWindowPath);
        var parent = window != null ? window : ui.transform;
        if (parent.Find(BugReportNoticeName) != null)
            return;

        var box = CreateNoticeBox(parent, BugReportNoticeName, BugReportText, FindFont(ui.gameObject), 18f);
        box.anchorMin = new Vector2(0.5f, 1f);
        box.anchorMax = new Vector2(0.5f, 1f);
        if (window != null)
        {
            box.pivot = new Vector2(0.5f, 0f);
            box.anchoredPosition = new Vector2(0f, 12f);
        }
        else
        {
            // Unknown layout (game update?): below the main menu notice at the top of the screen.
            box.pivot = new Vector2(0.5f, 1f);
            box.anchoredPosition = new Vector2(0f, -70f);
            Plugin.Logger.LogWarning($"Bug report window '{BugReportWindowPath}' not found, using fallback position");
        }
        box.SetAsLastSibling();
    }

    // ---- Helpers ----

    /// <summary>
    /// Guard against hooks firing for unrelated objects: IL2CPP folds identical method bodies, so a patched
    /// native function can be shared with other types. Accessing such an object as the wrong type crashes the game.
    /// </summary>
    private static bool IsExactly<T>(Il2CppObjectBase obj) where T : Il2CppObjectBase =>
        obj != null && obj.Pointer != IntPtr.Zero &&
        IL2CPP.il2cpp_object_get_class(obj.Pointer) == Il2CppClassPointerStore<T>.NativeClassPtr;

    /// <summary>Uses the font of an existing text in the given UI so the notice matches the game's look.</summary>
    private static TMP_FontAsset FindFont(GameObject root)
    {
        var existing = root.GetComponentInChildren<TextMeshProUGUI>(true);
        return existing != null ? existing.font : TMP_Settings.defaultFontAsset;
    }

    /// <summary>
    /// Single-line text on a semi-transparent box that sizes itself to the text.
    /// Returns the box; the caller sets anchors and position.
    /// </summary>
    private static RectTransform CreateNoticeBox(Transform parent, string name, string content, TMP_FontAsset font, float fontSize)
    {
        var boxGo = new GameObject(name);
        boxGo.layer = parent.gameObject.layer;
        var box = boxGo.AddComponent<RectTransform>();
        box.SetParent(parent, false);

        var image = boxGo.AddComponent<Image>();
        image.color = BoxColor;
        image.raycastTarget = false;

        var layout = boxGo.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 6, 6);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = boxGo.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var textGo = new GameObject("Text");
        textGo.layer = parent.gameObject.layer;
        var textRect = textGo.AddComponent<RectTransform>();
        textRect.SetParent(box, false);

        var text = textGo.AddComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.color = TextColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return box;
    }
}
