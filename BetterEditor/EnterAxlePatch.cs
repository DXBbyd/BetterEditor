using System;
using ADOFAI.Editor.Actions;
using HarmonyLib;

namespace BetterEditor
{
    /// <summary>
    /// 选中砖块后按回车创建轴线（交点落在选中砖上）；
    /// 没有选中砖块、正在输入框打字或功能关闭时，保留原版“回车创建任意角度砖块”的行为。
    /// </summary>
    [HarmonyPatch(typeof(CreateArbitraryFloorAction), "Execute")]
    internal static class Patch_EnterCreateAxle
    {
        private static bool Prefix(scnEditor editor)
        {
            if (!Main.Enabled || !MoreSettings.Current.enterAxleEnabled) return true;
            try
            {
                if (editor == null || editor.playMode) return true;
                if (editor.selectedFloors == null || editor.selectedFloors.Count == 0) return true;
                if (!EditorUtil.CanUseInput()) return true;

                PopupBehaviour.Notify(AxleService.CreateFromSelection());
                return false;
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[BetterEditer] 回车创建轴线失败: " + ex);
                return true;
            }
        }
    }
}
