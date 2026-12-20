using System;
using System.Linq;
using System.Reflection;
using ADOFAI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BetterEditor
{
    internal static class EditorUtil
    {
        public static scnEditor Editor => scnEditor.instance;

        public static bool HasEditor()
        {
            try { return Editor != null && !Editor.playMode; }
            catch { return false; }
        }

        public static bool CanUseInput()
        {
            if (!Main.Enabled || !HasEditor()) return false;
            try
            {
                if (Editor.userIsEditingAnInputField) return false;
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
            }
            catch
            {
                // 忽略 UI 系统未初始化的情况
            }
            return true;
        }

        public static Vector2 MouseWorld()
        {
            try
            {
                scnEditor ed = Editor;
                if (ed == null || ed.camera == null) return Vector2.zero;
                return ed.camera.ScreenToWorldPoint(Input.mousePosition);
            }
            catch
            {
                return Vector2.zero;
            }
        }

        public static scrFloor FloorAtMouse()
        {
            try
            {
                scnEditor ed = Editor;
                if (ed == null || ed.floors == null) return null;
                Vector2 p = MouseWorld();
                float tile = 1f;
                try { tile = ADOBase.controller.tileSize; } catch { }
                float best = tile * 1.35f;
                scrFloor bestFloor = null;
                foreach (scrFloor f in ed.floors)
                {
                    if (f == null) continue;
                    float d = Vector2.Distance(f.transform.position, p);
                    if (d < best)
                    {
                        best = d;
                        bestFloor = f;
                    }
                }
                return bestFloor;
            }
            catch
            {
                return null;
            }
        }

        public static scrFloor TargetFloor()
        {
            try
            {
                scnEditor ed = Editor;
                if (ed == null) return null;
                var list = ed.selectedFloors?.Where(f => f != null).OrderBy(f => f.seqID).ToList();
                if (list != null && list.Count > 0) return list[0];
                return FloorAtMouse();
            }
            catch
            {
                return FloorAtMouse();
            }
        }

        public static float TrueBpm(scrFloor floor)
        {
            try
            {
                scnEditor ed = Editor;
                if (ed == null || floor == null) return 0f;
                return ed.levelData.bpm * floor.speed;
            }
            catch
            {
                return 0f;
            }
        }

        public static float TileSize()
        {
            try { return ADOBase.controller.tileSize; }
            catch { return 1f; }
        }

        public static void SaveState(scnEditor editor)
        {
            Invoke(editor, "SaveState", true, true);
        }

        public static void MarkUnsaved(scnEditor editor)
        {
            try
            {
                editor.GetType()
                    .GetField("unsavedChanges", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?.SetValue(editor, true);
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[Morelevelactively] 标记未保存失败: " + ex.Message);
            }
        }

        public static object Invoke(object target, string name, params object[] args)
        {
            try
            {
                return target.GetType()
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == args.Length)
                    ?.Invoke(target, args);
            }
            catch
            {
                return null;
            }
        }
    }
}
