using System;
using HarmonyLib;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>
    /// 编辑动作钩子：scnEditor.SaveState(bool clearRedo, bool dataHasChanged) 在每次实质编辑时被调用。
    /// dataHasChanged=true 才是真的改了内容，据此记录“编辑过”。
    /// </summary>
    [HarmonyPatch(typeof(scnEditor), "SaveState")]
    internal static class Patch_SaveState
    {
        private static void Postfix(bool dataHasChanged)
        {
            try
            {
                if (!Main.Enabled || !dataHasChanged) return;
                if (scnGame.instance == null) return;
                string path = ADOBase.levelPath;
                if (string.IsNullOrEmpty(path)) return;
                HistoryService.RecordEdit(path);
            }
            catch (Exception ex)
            {
                Main.Logger.Error("[OurEditedLevel] 记录编辑失败: " + ex.Message);
            }
        }
    }

    /// <summary>进入编辑器时确保 UI 面板创建。</summary>
    [HarmonyPatch(typeof(scnEditor), "Start")]
    internal static class Patch_HistoryEditorStart
    {
        private static void Postfix()
        {
            try { if (Main.Enabled) HistoryUI.EnsureCreated(); }
            catch (Exception ex) { Main.Logger.Error("[OurEditedLevel] 创建面板失败: " + ex.Message); }
        }
    }
}
