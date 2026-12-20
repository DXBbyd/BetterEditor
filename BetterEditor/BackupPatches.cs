using System;
using HarmonyLib;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>进入关卡编辑器时创建游戏内浮动面板。</summary>
    [HarmonyPatch(typeof(scnEditor), "Start")]
    internal static class Patch_BackupEditorStart
    {
        private static void Postfix()
        {
            try
            {
                if (Main.Enabled)
                {
                    BackupUI.EnsureCreated();
                    BackupUI.RequestRefresh();
                }
            }
            catch (Exception ex)
            {
                Main.Logger.Error("[LevelBackup] 创建面板失败: " + ex);
            }
        }
    }

    /// <summary>
    /// 正常离开编辑器（切换关卡 / 退出 / 关游戏）时刷新一次临时备份。
    /// 注意：这仅是"正常路径"的额外保障；进程被杀 / 崩溃不走这里，
    /// 那类异常完全靠 ChangeTracker 的持续快照兜底。
    /// </summary>
    [HarmonyPatch(typeof(scnEditor), "CheckUnsavedChanges")]
    internal static class Patch_CheckUnsavedChanges
    {
        private static void Prefix(scnEditor __instance)
        {
            try
            {
                if (!Main.Enabled || __instance == null || __instance.playMode)
                    return;
                if (scnGame.instance == null)
                    return;
                string levelPath = ADOBase.levelPath;
                if (string.IsNullOrEmpty(levelPath))
                    return;
                // 正常退出时刷一次临时备份（无视节流），确保离开前内容是新的
                ChangeTracker.ManualTempBackup(__instance, levelPath);
                BackupUI.RequestRefresh();
            }
            catch (Exception ex)
            {
                Main.Logger.Error("[LevelBackup] 离开时备份异常: " + ex);
            }
        }
    }
}
