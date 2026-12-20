using System;
using System.Linq;
using ADOFAI;
using UnityEngine;

namespace BetterEditor
{
    internal static class AxleService
    {
        public static bool Horizontal;
        public static bool Vertical;
        public static float HorizontalY;
        public static float VerticalX;

        /// <summary>
        /// 按当前选中的砖块创建轴线：
        /// 选一块 → 横竖轴交点正好在该块中心；
        /// 选多块 → 横轴过序号最小的一块，竖轴过序号最大的一块。
        /// </summary>
        public static string CreateFromSelection()
        {
            scnEditor ed = EditorUtil.Editor;
            if (ed == null || ed.playMode) return "请先进入关卡编辑器。";

            var ordered = ed.selectedFloors?.Where(f => f != null).OrderBy(f => f.seqID).ToList();
            if (ordered == null || ordered.Count == 0)
                return "请先选中砖块，再按回车创建轴线（不选中时回车仍是原版建砖）。";

            scrFloor a = ordered[0];
            scrFloor b = ordered[ordered.Count - 1];
            Horizontal = true;
            HorizontalY = a.transform.position.y;
            Vertical = true;
            VerticalX = b.transform.position.x;

            if (ordered.Count == 1)
                return "已创建轴线，交点在第 " + a.seqID + " 块中心。";
            return "已创建轴线：横轴过第 " + a.seqID + " 块，竖轴过第 " + b.seqID + " 块。";
        }

        public static void CreateHorizontal()
        {
            Vector2 p = EditorUtil.MouseWorld();
            Horizontal = true;
            HorizontalY = p.y;
        }

        public static void CreateVertical()
        {
            Vector2 p = EditorUtil.MouseWorld();
            Vertical = true;
            VerticalX = p.x;
        }

        public static void MoveHorizontal(float delta)
        {
            HorizontalY += delta;
        }

        public static void MoveVertical(float delta)
        {
            VerticalX += delta;
        }

        public static void Clear()
        {
            Horizontal = false;
            Vertical = false;
        }

        public static string CreateMoveCameraEvent()
        {
            scrFloor floor = EditorUtil.TargetFloor();
            if (floor == null) return "请选中一个砖块，或把鼠标移到砖块上。";

            float x = MoreSettings.Current.cameraXOffset;
            float y = MoreSettings.Current.cameraYOffset;
            if (MoreSettings.Current.cameraUseAxisOffset)
            {
                float tile = EditorUtil.TileSize();
                if (Vertical) x = (VerticalX - floor.transform.position.x) / tile;
                if (Horizontal) y = (HorizontalY - floor.transform.position.y) / tile;
            }

            return CreateMoveCameraEvent(
                floor.seqID,
                MoreSettings.Current.cameraRelativeToTile ? CamMovementType.Tile : CamMovementType.Player,
                MoreSettings.Current.cameraDuration,
                x,
                y,
                MoreSettings.Current.cameraZoomEnabled ? MoreSettings.Current.cameraZoom : (float?)null,
                ParseEase(MoreSettings.Current.cameraEase),
                MoreSettings.Current.cameraTag);
        }

        /// <summary>把设置里的缓动名安全解析成 DOTween 枚举，解析失败回退 OutQuint。</summary>
        public static DG.Tweening.Ease ParseEase(string name)
        {
            DG.Tweening.Ease parsed;
            if (!string.IsNullOrEmpty(name) && Enum.TryParse(name, true, out parsed)) return parsed;
            return DG.Tweening.Ease.OutQuint;
        }

        public static string CreateMoveCameraEvent(int floorId, CamMovementType relativeTo, float duration,
            float xOffset, float yOffset, float? zoom, DG.Tweening.Ease ease, string tag)
        {
            scnEditor ed = EditorUtil.Editor;
            if (ed == null || ed.playMode) return "请先进入关卡编辑器。";

            try
            {
                EditorUtil.SaveState(ed);
                LevelEvent ev = NewMoveCamera(floorId, xOffset, yOffset, duration, relativeTo, ease, zoom, tag);
                ed.events.Add(ev);
                ed.ApplyEventsToFloors();
                EditorUtil.MarkUnsaved(ed);
                return "已在第 " + floorId + " 砖创建 MoveCamera 事件。";
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[BetterEditer] 创建移动摄像机事件失败: " + ex);
                return "创建失败，详情见 UMM 日志。";
            }
        }

        /// <summary>
        /// 统一构造 MoveCamera：类型严格按游戏 ffxCameraPlus.Decode 的要求，
        /// ease 必须是 DG.Tweening.Ease 枚举、relativeTo 必须是 CamMovementType 枚举，
        /// 字符串会被 unbox.any 拒绝并抛 InvalidCastException。
        /// </summary>
        private static LevelEvent NewMoveCamera(int floorId, float x, float y, float duration,
            CamMovementType relativeTo, DG.Tweening.Ease ease, float? zoom, string tag)
        {
            LevelEvent ev = new LevelEvent(floorId, LevelEventType.MoveCamera);
            ev["position"] = new Vector2(x, y);
            ev["duration"] = Mathf.Max(0f, duration);
            ev["ease"] = ease;
            ev["relativeTo"] = relativeTo;

            ev.disabled["position"] = false;
            ev.disabled["duration"] = false;
            ev.disabled["ease"] = false;
            ev.disabled["relativeTo"] = false;

            if (zoom.HasValue)
            {
                ev["zoom"] = Mathf.Max(1f, zoom.Value);
                ev.disabled["zoom"] = false;
            }
            if (!string.IsNullOrEmpty(tag)) ev["eventTag"] = tag;
            return ev;
        }

        public static string CreatePickedCameraEvent(int floorId)
        {
            scnEditor ed = EditorUtil.Editor;
            if (ed == null || ed.playMode) return "请先进入关卡编辑器。";
            if (floorId < 0 || ed.floors == null || floorId >= ed.floors.Count) return "没找到该砖块。";

            try
            {
                EditorUtil.SaveState(ed);
                scrFloor floor = ed.floors[floorId];
                float tile = Mathf.Max(0.01f, EditorUtil.TileSize());
                float px = Vertical ? (VerticalX - floor.transform.position.x) / tile : 0f;
                float py = Horizontal ? (HorizontalY - floor.transform.position.y) / tile : 0f;
                if (float.IsNaN(px) || float.IsInfinity(px)) px = 0f;
                if (float.IsNaN(py) || float.IsInfinity(py)) py = 0f;
                px = Mathf.Clamp(px, -50f, 50f);
                py = Mathf.Clamp(py, -50f, 50f);

                // 只设置位置与基准，缓动走游戏默认枚举值（DG.Tweening.Ease.OutQuint 数值 21），不写字符串。
                LevelEvent ev = new LevelEvent(floorId, LevelEventType.MoveCamera);
                ev["position"] = new Vector2(px, py);
                ev["relativeTo"] = CamMovementType.Tile;
                ev.disabled["position"] = false;
                ev.disabled["relativeTo"] = false;

                ed.events.Add(ev);
                ed.ApplyEventsToFloors();
                EditorUtil.MarkUnsaved(ed);
                return "已在第 " + floorId + " 砖创建 MoveCamera（目标为轴线交点）。";
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[Morelevelactively] 选点创建视角失败: " + ex);
                return "创建失败，详情见 UMM 日志。";
            }
        }

        public static float WorldToGuiY(float worldY)
        {
            try
            {
                scnEditor ed = EditorUtil.Editor;
                if (ed == null || ed.camera == null) return 0f;
                Vector3 s = ed.camera.WorldToScreenPoint(new Vector3(0f, worldY, 0f));
                return Screen.height - s.y;
            }
            catch
            {
                return 0f;
            }
        }

        public static float WorldToGuiX(float worldX)
        {
            try
            {
                scnEditor ed = EditorUtil.Editor;
                if (ed == null || ed.camera == null) return 0f;
                Vector3 s = ed.camera.WorldToScreenPoint(new Vector3(worldX, 0f, 0f));
                return s.x;
            }
            catch
            {
                return 0f;
            }
        }
    }
}
