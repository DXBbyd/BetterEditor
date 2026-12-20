using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ADOFAI;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>
    /// 采样关卡内容指纹，累计事件/轨道修改次数，并驱动临时备份的被动触发条件。
    /// 全部基于现实时间(DateTime)，与游戏刻/帧率无关，进程被杀后依然可靠。
    /// </summary>
    internal static class ChangeTracker
    {
        // 上一次采样的指纹
        private static HashSet<string> _prevEventSet = new HashSet<string>();
        private static string _prevPath = "";
        private static string[] _prevAngles = new string[0];
        private static string _trackedLevelPath;

        // 自上次临时备份以来累计的修改数
        private static int _eventChanges;
        private static int _trackChanges;

        // 上一次临时备份的现实时间
        private static DateTime _lastTempWrite = DateTime.MinValue;

        // 采样/清理节流（现实时间）
        private static DateTime _lastSample = DateTime.MinValue;
        private static DateTime _lastCleanup = DateTime.MinValue;
        private const double SAMPLE_INTERVAL_SEC = 0.8;

        public static int EventChanges => _eventChanges;
        public static int TrackChanges => _trackChanges;

        /// <summary>切换关卡时调用：重置所有累计状态，避免跨关卡误触发。</summary>
        public static void ResetForLevel(string levelPath)
        {
            if (_trackedLevelPath == levelPath) return;
            _trackedLevelPath = levelPath;
            _prevEventSet = new HashSet<string>();
            _prevPath = "";
            _prevAngles = new string[0];
            _eventChanges = 0;
            _trackChanges = 0;
            _lastTempWrite = BackupService.GetTempWriteTime(levelPath);

            // 立即采样一次作为基线
            scnEditor ed = scnEditor.instance;
            if (ed != null && ed.levelData != null)
            {
                Sample(ed.levelData, silent: true);
                // 关键点存档：进入关卡（尚未编辑）时自动记录一份原稿。
                // force=false 保证已存在的原稿不被再次进入时覆盖。
                if (!string.IsNullOrEmpty(levelPath))
                {
                    try
                    {
                        string content = ed.levelData.Encode();
                        string msg;
                        BackupService.WriteOriginal(levelPath, content, false, out msg);
                    }
                    catch (Exception ex)
                    {
                        Main.Logger.Error("[LevelBackup] 自动记录原稿失败: " + ex.Message);
                    }
                }
            }
        }

        private static string EventFingerprint(LevelEvent e)
        {
            if (e == null) return "null";
            StringBuilder sb = new StringBuilder();
            sb.Append(e.floor).Append('|').Append((int)e.eventType).Append('|');
            try
            {
                Dictionary<string, object> d = e.GetData();
                if (d != null)
                {
                    foreach (var kv in d.OrderBy(x => x.Key, StringComparer.Ordinal))
                    {
                        sb.Append(kv.Key).Append('=');
                        sb.Append(kv.Value == null ? "null" : kv.Value.ToString());
                        sb.Append(';');
                    }
                }
            }
            catch { }
            return sb.ToString();
        }

        /// <summary>对当前 levelData 采样，返回本次检测到的修改数（事件、轨道）。</summary>
        private static void Sample(LevelData data, bool silent)
        {
            if (data == null) return;

            // --- 事件集合 ---
            var currentEvents = new HashSet<string>();
            try
            {
                if (data.levelEvents != null)
                    foreach (LevelEvent e in data.levelEvents)
                        if (e != null) currentEvents.Add(EventFingerprint(e));
            }
            catch { }

            int evChanged = 0;
            if (!silent)
            {
                evChanged = currentEvents.Count(x => !_prevEventSet.Contains(x)) + _prevEventSet.Count(x => !currentEvents.Contains(x));
            }
            _prevEventSet = currentEvents;

            // --- 轨道：pathData + angleData ---
            string path = data.pathData ?? "";
            string[] angles;
            try
            {
                angles = (data.angleData ?? new List<float>()).Select(f => f.ToString("F3")).ToArray();
            }
            catch { angles = new string[0]; }

            int trackChanged = 0;
            if (!silent)
            {
                // pathData 逐字符差异
                int max = Math.Max(path.Length, _prevPath.Length);
                for (int i = 0; i < max; i++)
                {
                    char a = i < path.Length ? path[i] : '\0';
                    char b = i < _prevPath.Length ? _prevPath[i] : '\0';
                    if (a != b) trackChanged++;
                }
                // angleData 逐元素差异
                int amax = Math.Max(angles.Length, _prevAngles.Length);
                for (int i = 0; i < amax; i++)
                {
                    string a = i < angles.Length ? angles[i] : null;
                    string b = i < _prevAngles.Length ? _prevAngles[i] : null;
                    if (a != b) trackChanged++;
                }
            }
            _prevPath = path;
            _prevAngles = angles;

            if (!silent)
            {
                _eventChanges += evChanged;
                _trackChanges += trackChanged;
            }
        }

        /// <summary>
        /// 每次更新调用（由 UI 的 Update 驱动）。返回触发备份的原因， null 表示不触发。
        /// </summary>
        public static string Tick(scnEditor editor, string levelPath)
        {
            if (editor == null || editor.levelData == null || string.IsNullOrEmpty(levelPath))
                return null;

            ResetForLevel(levelPath);

            DateTime now = DateTime.Now;
            if ((now - _lastSample).TotalSeconds < SAMPLE_INTERVAL_SEC)
                return null;
            _lastSample = now;

            // 采样并累计修改
            Sample(editor.levelData, silent: false);

            // 定期清理过期临时备份（每分钟一次，现实时间）
            if ((now - _lastCleanup).TotalMinutes >= 1)
            {
                _lastCleanup = now;
                string cmsg;
                int removed = BackupService.CleanupExpired(BackupSettings.Current.expireMinutes, out cmsg);
                if (removed > 0) BackupUI.SetStatus(cmsg);
            }

            // 未启用则只采样不备份
            if (!BackupSettings.Current.enabled)
                return null;

            // 被动触发条件
            string reason = null;
            if (_lastTempWrite == DateTime.MinValue)
            {
                // 还没有临时备份：立即建立第一份基线快照
                reason = "首次快照";
            }
            else if ((now - _lastTempWrite).TotalMinutes >= BackupSettings.Current.autoIntervalMinutes)
            {
                reason = "定时 " + BackupSettings.Current.autoIntervalMinutes + " 分钟";
            }
            else if (_eventChanges > BackupSettings.Current.eventChangeThreshold)
            {
                reason = "事件修改 " + _eventChanges + " > " + BackupSettings.Current.eventChangeThreshold;
            }
            else if (_trackChanges > BackupSettings.Current.trackChangeThreshold)
            {
                reason = "轨道修改 " + _trackChanges + " > " + BackupSettings.Current.trackChangeThreshold;
            }

            if (reason == null)
                return null;

            string content;
            try { content = editor.levelData.Encode(); }
            catch (Exception ex)
            {
                Main.Logger.Error("[LevelBackup] 序列化失败: " + ex.Message);
                return null;
            }

            string msg;
            bool ok = BackupService.WriteTemp(levelPath, content, reason, out msg);
            if (ok)
            {
                _eventChanges = 0;
                _trackChanges = 0;
                _lastTempWrite = DateTime.Now;
                BackupUI.SetStatus(msg);
                BackupUI.RequestRefresh();
                return reason;
            }
            return null;
        }

        /// <summary>玩家手动触发临时备份（立即，无视节流）。</summary>
        public static void ManualTempBackup(scnEditor editor, string levelPath)
        {
            if (editor == null || editor.levelData == null || string.IsNullOrEmpty(levelPath)) return;
            try
            {
                string content = editor.levelData.Encode();
                string msg;
                if (BackupService.WriteTemp(levelPath, content, "手动", out msg))
                {
                    _eventChanges = 0;
                    _trackChanges = 0;
                    _lastTempWrite = DateTime.Now;
                    BackupUI.SetStatus(msg);
                }
            }
            catch (Exception ex) { Main.Logger.Error("[LevelBackup] 手动备份失败: " + ex); }
        }

        public static DateTime LastTempWrite => _lastTempWrite;
    }
}
