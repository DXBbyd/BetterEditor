using System;
using System.Collections.Generic;
using System.IO;
using GDMiniJSON;

namespace BetterEditor
{
    /// <summary>
    /// 模组配置，保存在 mod 目录下的 settings.json。
    /// 测试软件也会读取此文件（同样的 JSON 结构）。
    /// </summary>
    internal sealed class BackupSettings
    {
        public bool enabled = true;
        public int expireMinutes = 30;          // 临时备份过期时间（现实分钟）
        public int autoIntervalMinutes = 5;     // 临时备份周期（现实分钟）
        public int eventChangeThreshold = 10;   // 事件修改累计超过此值触发备份
        public int trackChangeThreshold = 50;   // 轨道修改累计超过此值触发备份
        public bool showPanel = true;

        private static BackupSettings _current;
        private static string _path;

        public static BackupSettings Current
        {
            get
            {
                if (_current == null) _current = Load();
                return _current;
            }
        }

        public static string ConfigPath
        {
            get
            {
                if (_path == null)
                    _path = Path.Combine(Main.ModPath ?? "", "backup_settings.json");
                return _path;
            }
        }

        public static BackupSettings Load()
        {
            BackupSettings s = new BackupSettings();
            try
            {
                string p = ConfigPath;
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                {
                    object obj = Json.Deserialize(File.ReadAllText(p));
                    Dictionary<string, object> d = obj as Dictionary<string, object>;
                    if (d != null)
                    {
                        if (d.ContainsKey("enabled")) s.enabled = Convert.ToBoolean(d["enabled"]);
                        if (d.ContainsKey("showPanel")) s.showPanel = Convert.ToBoolean(d["showPanel"]);
                        if (d.ContainsKey("expireMinutes")) s.expireMinutes = Math.Max(1, Convert.ToInt32(d["expireMinutes"]));
                        if (d.ContainsKey("autoIntervalMinutes")) s.autoIntervalMinutes = Math.Max(1, Convert.ToInt32(d["autoIntervalMinutes"]));
                        if (d.ContainsKey("eventChangeThreshold")) s.eventChangeThreshold = Math.Max(1, Convert.ToInt32(d["eventChangeThreshold"]));
                        if (d.ContainsKey("trackChangeThreshold")) s.trackChangeThreshold = Math.Max(1, Convert.ToInt32(d["trackChangeThreshold"]));
                    }
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[LevelBackup] 读取设置失败，使用默认值: " + ex.Message);
            }
            return s;
        }

        public void Save()
        {
            try
            {
                var d = new Dictionary<string, object>
                {
                    ["enabled"] = enabled,
                    ["showPanel"] = showPanel,
                    ["expireMinutes"] = expireMinutes,
                    ["autoIntervalMinutes"] = autoIntervalMinutes,
                    ["eventChangeThreshold"] = eventChangeThreshold,
                    ["trackChangeThreshold"] = trackChangeThreshold
                };
                string p = ConfigPath;
                if (!string.IsNullOrEmpty(p))
                {
                    string dir = Path.GetDirectoryName(p);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(p, Json.Serialize(d));
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[LevelBackup] 保存设置失败: " + ex.Message);
            }
        }

        public static void Reload()
        {
            _current = Load();
        }

        public static void Reset()
        {
            _current = new BackupSettings();
            _current.Save();
        }
    }
}
