using System;
using HarmonyLib;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>
    /// 诊断：编辑器 Update 若每帧抛异常，鼠标/键位会全部失灵（UI 是独立 EventSystem 不受影响）。
    /// 这里只观察并记录异常，不吞掉，游戏行为不变；同类异常 5 秒内只记一次，避免刷爆日志。
    /// </summary>
    [HarmonyPatch(typeof(scnEditor), "Update")]
    internal static class Patch_EditorUpdateDiagnostics
    {
        private static Type _lastType;
        private static float _lastTime;
        private static int _repeat;

        private static void Finalizer(Exception __exception)
        {
            if (__exception == null) return;
            try
            {
                float now = Time.realtimeSinceStartup;
                if (__exception.GetType() == _lastType && now - _lastTime < 5f)
                {
                    _repeat++;
                    return;
                }
                if (_repeat > 0)
                    Main.Logger?.Warning("[BetterEditer][诊断] 上一异常在 5 秒内重复了 " + _repeat + " 次");
                _lastType = __exception.GetType();
                _lastTime = now;
                _repeat = 0;
                Main.Logger?.Error("[BetterEditer][诊断] scnEditor.Update 抛出异常（这就是输入失灵的常见原因）: " + __exception);
            }
            catch
            {
                // 诊断本身绝不添乱
            }
        }
    }

    /// <summary>
    /// 安全网：装饰精灵刷新若抛异常（典型：关卡未保存时 ADOBase.levelPath 为空，
    /// 游戏 Setup 里 Path.Combine(null, ...) 抛 ArgumentNullException），异常会打断
    /// scnEditor.Update，导致鼠标视角和键位全部失灵。这里记录后吞掉异常，让 Update 走完，
    /// 编辑器保持可操作（只是这次装饰没刷新出来）。
    /// </summary>
    [HarmonyPatch(typeof(scnGame), "UpdateDecorationObjects")]
    internal static class Patch_UpdateDecorationObjectsGuard
    {
        private static Exception Finalizer(Exception __exception)
        {
            return Guard.Swallow(__exception, "scnGame.UpdateDecorationObjects");
        }
    }

    [HarmonyPatch(typeof(scnGame), "UpdateBackgroundSprites")]
    internal static class Patch_UpdateBackgroundSpritesGuard
    {
        private static Exception Finalizer(Exception __exception)
        {
            return Guard.Swallow(__exception, "scnGame.UpdateBackgroundSprites");
        }
    }

    internal static class Guard
    {
        private static Type _lastType;
        private static float _lastTime;
        private static int _repeat;

        /// <summary>记录并吞掉异常（返回 null 表示异常不再向外抛）。</summary>
        public static Exception Swallow(Exception ex, string where)
        {
            if (ex == null) return null;
            try
            {
                float now = Time.realtimeSinceStartup;
                if (ex.GetType() == _lastType && now - _lastTime < 5f)
                {
                    _repeat++;
                    return null;
                }
                if (_repeat > 0)
                    Main.Logger?.Warning("[BetterEditer][安全网] 上一异常在 5 秒内重复了 " + _repeat + " 次");
                _lastType = ex.GetType();
                _lastTime = now;
                _repeat = 0;
                Main.Logger?.Error("[BetterEditer][安全网] " + where + " 异常已拦下，避免打断编辑器输入: " + ex);
            }
            catch
            {
                // 安全网本身绝不添乱
            }
            return null;
        }
    }
}
