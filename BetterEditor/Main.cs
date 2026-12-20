using System;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;
using ModEntry = UnityModManagerNet.UnityModManager.ModEntry;
using ModLogger = UnityModManagerNet.UnityModManager.ModEntry.ModLogger;
using Object = UnityEngine.Object;

namespace BetterEditor;

public static class Main
{
    internal static ModLogger Logger;
    internal static PopupBehaviour Popup;
    internal static bool Enabled;
    internal static Harmony Harmony;
    internal static string ModPath;

    public static bool Load(ModEntry modEntry)
    {
        Logger = modEntry.Logger;
        ModPath = modEntry.Path;
        Harmony = new Harmony(modEntry.Info.Id);

        MoreSettings.Reload();
        BackupSettings.Reload();
        HistorySettings.Reload();

        Harmony.PatchAll();
        modEntry.OnToggle = OnToggle;
        modEntry.OnGUI = OnGUI;
        Logger.Log("BetterEditer v1.1.1 loaded. Magic + More + Backup + History merged.");
        return true;
    }

    private static void OnGUI(ModEntry modEntry)
    {
        GUILayout.Label("BetterEditer（更好的编辑器）", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 });
        GUILayout.Label("魔法轨道、更多关卡操作、关卡备份、编辑历史已合并为一个模组。");
        GUILayout.Label("编辑器左侧“形”图标可打开菜单；菜单内修改会自动立即生效。");
        GUILayout.Label("主菜单停留于初始砖块时会显示我们编辑过的关卡列表。");
    }

    private static bool OnToggle(ModEntry modEntry, bool value)
    {
        Enabled = value;
        if (value)
        {
            if (Popup == null)
            {
                GameObject host = new GameObject("BetterEditorHost");
                Object.DontDestroyOnLoad(host);
                Popup = host.AddComponent<PopupBehaviour>();
            }
            MoreController.EnsureCreated();
            HistoryMenuUI.EnsureCreated();
            Logger.Log("BetterEditor enabled.");
        }
        else if (Popup != null)
        {
            PreviewManager.Disable();
            Object.Destroy(Popup.gameObject);
            Popup = null;
        }
        return true;
    }
}
