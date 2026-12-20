using System;
using System.Collections.Generic;
using System.IO;
using GDMiniJSON;

namespace BetterEditor
{
    internal sealed class HistorySettings
    {
        public bool enabled = true;
        public bool showPanel = true;

        private static HistorySettings _current;

        public static HistorySettings Current => _current ?? (_current = Load());

        private static string ConfigPath => Path.Combine(Main.ModPath ?? "", "history_settings.json");

        public static HistorySettings Load()
        {
            HistorySettings s = new HistorySettings();
            try
            {
                string p = ConfigPath;
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                {
                    var d = Json.Deserialize(File.ReadAllText(p)) as Dictionary<string, object>;
                    if (d != null)
                    {
                        if (d.ContainsKey("enabled")) s.enabled = Convert.ToBoolean(d["enabled"]);
                        if (d.ContainsKey("showPanel")) s.showPanel = Convert.ToBoolean(d["showPanel"]);
                    }
                }
            }
            catch (Exception ex) { Main.Logger?.Warning("[OurEditedLevel] 读取设置失败: " + ex.Message); }
            return s;
        }

        public void Save()
        {
            try
            {
                var d = new Dictionary<string, object> { ["enabled"] = enabled, ["showPanel"] = showPanel };
                string p = ConfigPath;
                if (!string.IsNullOrEmpty(p))
                {
                    string dir = Path.GetDirectoryName(p);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(p, Json.Serialize(d));
                }
            }
            catch (Exception ex) { Main.Logger?.Error("[OurEditedLevel] 保存设置失败: " + ex.Message); }
        }

        public static void Reload() { _current = Load(); }

        public static void Reset()
        {
            _current = new HistorySettings();
            _current.Save();
        }
    }
}
