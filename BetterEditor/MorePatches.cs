using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>进入编辑器时创建浮动面板。</summary>
    [HarmonyPatch(typeof(scnEditor), "Start")]
    internal static class Patch_MoreEditorStart
    {
        private static void Postfix()
        {
            if (!Main.Enabled) return;
            try { MoreController.EnsureCreated(); }
            catch (System.Exception ex) { Main.Logger?.Error("[Morelevelactively] 创建面板失败: " + ex.Message); }
        }
    }

    /// <summary>
    /// 1) Alt+右键时跳过原生鼠标逻辑，避免占用自由角度模式；
    /// 2) 把原生 freeAngle 的 15° 吸附常量换成设置里的角度步长。
    /// </summary>
    [HarmonyPatch(typeof(scnEditor), "HandleMouseActions")]
    internal static class Patch_HandleMouseActions
    {
        private static FieldInfo _freeAngleField;

        private static bool Prefix()
        {
            return !MoreController.ShouldSkipEditorMouse();
        }

        /// <summary>右键旋转时读取原生 freeAngle，换成角度显示在鼠标旁。</summary>
        private static void Postfix()
        {
            if (!Main.Enabled || !MoreSettings.Current.rightDragEnabled) return;
            try
            {
                if (!Input.GetMouseButton(1)) return;
                if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) return;

                scnEditor ed = scnEditor.instance;
                if (ed == null || ed.playMode || ed.SelectionIsEmpty() || !ed.SelectionIsSingle()) return;

                if (_freeAngleField == null)
                    _freeAngleField = typeof(scnEditor).GetField("freeAngle", BindingFlags.Instance | BindingFlags.NonPublic);
                if (_freeAngleField == null) return;

                float rad = Convert.ToSingle(_freeAngleField.GetValue(ed));
                float deg = (90f - rad * Mathf.Rad2Deg) % 360f;
                if (deg < 0f) deg += 360f;
                MoreController.SetRightDragAngle(deg, ed.selectedFloors[0].seqID);
            }
            catch
            {
                // 读取原生字段失败时不影响编辑
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = instructions.ToList();
            FieldInfo stepField = typeof(MoreSettings).GetField("AngleStep", BindingFlags.Static | BindingFlags.Public);
            if (stepField == null) return list;

            int replaced = 0;
            for (int i = 0; i + 4 < list.Count; i++)
            {
                if (!Is15(list[i])) continue;
                if (list[i + 1].opcode != OpCodes.Div) continue;
                if (list[i + 2].opcode != OpCodes.Call || !(list[i + 2].operand is MethodInfo m) || m.Name != "Round") continue;
                if (!Is15(list[i + 3])) continue;
                if (list[i + 4].opcode != OpCodes.Mul) continue;

                list[i] = new CodeInstruction(OpCodes.Ldsfld, stepField);
                list[i + 3] = new CodeInstruction(OpCodes.Ldsfld, stepField);
                replaced += 2;
            }

            Main.Logger?.Log("[Morelevelactively] 角度吸附常量替换数: " + replaced);
            return list;
        }

        private static bool Is15(CodeInstruction ins)
        {
            return ins.opcode == OpCodes.Ldc_R4 && ins.operand is float f && Mathf.Approximately(f, 15f);
        }
    }
}
