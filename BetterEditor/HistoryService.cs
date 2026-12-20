using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GDMiniJSON;

namespace BetterEditor
{
    /// <summary>一条历史关卡记录。</summary>
    internal sealed class LevelRecord
    {
        public string Path;
        public string Name;
        public string Folder;
        public DateTime EditedTime;   // 最后一次编辑
        public DateTime OpenedTime;   // 最后一次打开
        public int EditCount;

        public Dictionary<string, object> ToDict()
        {
            return new Dictionary<string, object>
            {
                ["path"] = Path ?? "",
                ["name"] = Name ?? "",
                ["folder"] = Folder ?? "",
                ["edited"] = EditedTime.ToString("o"),
                ["opened"] = OpenedTime.ToString("o"),
                ["edits"] = EditCount
            };
        }

        public static LevelRecord FromDict(Dictionary<string, object> d)
        {
            if (d == null) return null;
            string p = d.ContainsKey("path") ? Convert.ToString(d["path"]) : "";
            if (string.IsNullOrEmpty(p)) return null;
            LevelRecord r = new LevelRecord
            {
                Path = p,
                Name = d.ContainsKey("name") ? Convert.ToString(d["name"]) : System.IO.Path.GetFileNameWithoutExtension(p),
                Folder = d.ContainsKey("folder") ? Convert.ToString(d["folder"]) : "",
                EditCount = d.ContainsKey("edits") ? Convert.ToInt32(d["edits"]) : 0
            };
            DateTime t;
            if (d.ContainsKey("edited") && DateTime.TryParse(Convert.ToString(d["edited"]), out t)) r.EditedTime = t;
            if (d.ContainsKey("opened") && DateTime.TryParse(Convert.ToString(d["opened"]), out t)) r.OpenedTime = t;
            return r;
        }
    }

    /// <summary>历史关卡列表的持久化服务（JSON 存在 mod 目录）。</summary>
    internal static class HistoryService
    {
        private static List<LevelRecord> _records;
        private static string _file;

        public static string FilePath => _file ?? (_file = Path.Combine(Main.ModPath ?? "", "history.json"));

        public static List<LevelRecord> Records
        {
            get
            {
                if (_records == null) _records = Load();
                return _records;
            }
        }

        private static List<LevelRecord> Load()
        {
            var list = new List<LevelRecord>();
            try
            {
                string p = FilePath;
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                {
                    object obj = Json.Deserialize(File.ReadAllText(p));
                    var arr = obj as List<object>;
                    if (arr != null)
                    {
                        foreach (object o in arr)
                        {
                            var d = o as Dictionary<string, object>;
                            LevelRecord r = LevelRecord.FromDict(d);
                            if (r != null) list.Add(r);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[OurEditedLevel] 读取历史失败: " + ex.Message);
            }
            return list.OrderByDescending(r => r.EditedTime).ToList();
        }

        public static void Save()
        {
            try
            {
                var arr = Records.Select(r => (object)r.ToDict()).ToList();
                string p = FilePath;
                if (!string.IsNullOrEmpty(p))
                {
                    string dir = Path.GetDirectoryName(p);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(p, Json.Serialize(arr));
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[OurEditedLevel] 保存历史失败: " + ex.Message);
            }
        }

        /// <summary>记录一次关卡打开。返回该记录。</summary>
        public static LevelRecord RecordOpen(string levelPath)
        {
            if (string.IsNullOrEmpty(levelPath)) return null;
            LevelRecord r = Records.FirstOrDefault(x => string.Equals(x.Path, levelPath, StringComparison.OrdinalIgnoreCase));
            if (r == null)
            {
                r = new LevelRecord
                {
                    Path = levelPath,
                    Name = Path.GetFileNameWithoutExtension(levelPath),
                    Folder = Path.GetDirectoryName(levelPath)
                };
                Records.Insert(0, r);
            }
            r.OpenedTime = DateTime.Now;
            if (r.EditedTime == DateTime.MinValue) r.EditedTime = DateTime.Now;
            Save();
            HistoryUI.RequestRefresh();
            return r;
        }

        /// <summary>记录一次编辑（dataHasChanged=true）。</summary>
        public static void RecordEdit(string levelPath)
        {
            if (string.IsNullOrEmpty(levelPath)) return;
            LevelRecord r = Records.FirstOrDefault(x => string.Equals(x.Path, levelPath, StringComparison.OrdinalIgnoreCase));
            if (r == null) r = RecordOpen(levelPath);
            if (r == null) return;
            r.EditedTime = DateTime.Now;
            r.EditCount++;
            Save();
            HistoryUI.RequestRefresh();
        }

        public static void Remove(LevelRecord r)
        {
            if (r == null) return;
            Records.Remove(r);
            Save();
            HistoryUI.RequestRefresh();
        }

        public static void Clear()
        {
            Records.Clear();
            Save();
            HistoryUI.RequestRefresh();
        }

        /// <summary>历史关卡是否仍然存在（文件被删/移动则失效）。</summary>
        public static bool Exists(LevelRecord r)
        {
            try { return r != null && !string.IsNullOrEmpty(r.Path) && File.Exists(r.Path); }
            catch { return false; }
        }
    }
}
