using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>
    /// 双轨备份：临时备份（滚动覆盖一份，按现实时间过期）与正式备份（玩家转正，永不自动删）。
    /// 所有备份都写到 游戏根目录/backup 下，不触碰玩家原始关卡文件。
    /// </summary>
    internal static class BackupService
    {
        private const string BackupFolderName = "backup";
        private const string TempSub = "temp";
        private const string PermanentSub = "permanent";
        private const string OriginalSub = "original";

        private static string _rootDir;
        private static string _backupRoot;

        public static string BackupRoot
        {
            get
            {
                if (_backupRoot == null)
                {
                    string dataPath = Application.dataPath;
                    _rootDir = Directory.GetParent(dataPath)?.FullName ?? Path.GetDirectoryName(dataPath);
                    _backupRoot = Path.Combine(_rootDir, BackupFolderName);
                }
                return _backupRoot;
            }
        }

        public static string TempRoot => Path.Combine(BackupRoot, TempSub);
        public static string PermanentRoot => Path.Combine(BackupRoot, PermanentSub);
        public static string OriginalRoot => Path.Combine(BackupRoot, OriginalSub);

        public static string GetLevelKey(string levelPath)
        {
            if (string.IsNullOrEmpty(levelPath)) return "unsaved";
            string name = Path.GetFileNameWithoutExtension(levelPath);
            if (string.IsNullOrWhiteSpace(name)) name = "level";
            StringBuilder sb = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (c == '/' || c == '\\' || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|')
                    sb.Append('_');
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static string TempLevelDir(string levelPath) => Path.Combine(TempRoot, GetLevelKey(levelPath));
        private static string PermLevelDir(string levelPath) => Path.Combine(PermanentRoot, GetLevelKey(levelPath));
        private static string OrigLevelDir(string levelPath) => Path.Combine(OriginalRoot, GetLevelKey(levelPath));

        private static string TempFilePath(string levelPath)
        {
            string key = GetLevelKey(levelPath);
            return Path.Combine(TempLevelDir(levelPath), key + "_TEMP.adofai");
        }

        private static string OriginalFilePath(string levelPath)
        {
            string key = GetLevelKey(levelPath);
            return Path.Combine(OrigLevelDir(levelPath), key + "_ORIGINAL.adofai");
        }

        /// <summary>获取原稿文件路径；不存在返回 null。</summary>
        public static string GetOriginalFile(string levelPath)
        {
            if (string.IsNullOrEmpty(levelPath)) return null;
            try
            {
                string f = OriginalFilePath(levelPath);
                return File.Exists(f) ? f : null;
            }
            catch { return null; }
        }

        /// <summary>
        /// 写入关卡原稿（进入关卡/未编辑时的快照）。仅在不存在时创建，除非 force=true。
        /// 原稿不受过期清理影响，也不随临时备份滚动覆盖。
        /// </summary>
        public static bool WriteOriginal(string levelPath, string content, bool force, out string message)
        {
            message = "";
            if (string.IsNullOrEmpty(levelPath)) { message = "关卡路径为空"; return false; }
            if (content == null) { message = "内容为空"; return false; }
            try
            {
                string dir = OrigLevelDir(levelPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string f = OriginalFilePath(levelPath);
                if (File.Exists(f) && !force)
                {
                    message = "原稿已存在，未覆盖";
                    return false;
                }
                File.WriteAllText(f, content, new UTF8Encoding(false));
                File.SetLastWriteTime(f, DateTime.Now);
                message = force ? "原稿已重设为当前关卡内容" : "已记录关卡原稿";
                Main.Logger.Log("[LevelBackup] " + message + ": " + Path.GetFileName(f));
                return true;
            }
            catch (Exception ex)
            {
                message = "保存原稿失败: " + ex.Message;
                Main.Logger.Error("[LevelBackup] " + message + "\n" + ex);
                return false;
            }
        }

        public class BackupFileInfo
        {
            public string FullName;
            public string FileName;
            public DateTime WriteTime;
            public long Length;
            public bool IsTemp;
            public string LevelKey;
        }

        private static BackupFileInfo ToInfo(string f, bool isTemp, string levelKey)
        {
            var info = new FileInfo(f);
            return new BackupFileInfo
            {
                FullName = f,
                FileName = info.Name,
                WriteTime = info.LastWriteTime,
                Length = info.Length,
                IsTemp = isTemp,
                LevelKey = levelKey
            };
        }

        /// <summary>读取临时备份最后一次写入的现实时间；没有则返回 DateTime.MinValue。</summary>
        public static DateTime GetTempWriteTime(string levelPath)
        {
            string f = TempFilePath(levelPath);
            try
            {
                if (File.Exists(f)) return File.GetLastWriteTime(f);
            }
            catch { }
            return DateTime.MinValue;
        }

        /// <summary>
        /// 写入/刷新临时备份（滚动覆盖同一份），并把文件的现实写入时间设为当前时间。
        /// 返回是否成功。
        /// </summary>
        public static bool WriteTemp(string levelPath, string content, string reason, out string message)
        {
            message = "";
            if (string.IsNullOrEmpty(levelPath)) { message = "当前关卡尚未保存到文件"; return false; }
            if (content == null) { message = "内容为空"; return false; }
            try
            {
                string dir = TempLevelDir(levelPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string f = TempFilePath(levelPath);
                File.WriteAllText(f, content, new UTF8Encoding(false));
                File.SetLastWriteTime(f, DateTime.Now);
                message = "临时备份已更新 (" + reason + ")  " + DateTime.Now.ToString("HH:mm:ss");
                Main.Logger.Log("[LevelBackup] " + message);
                return true;
            }
            catch (Exception ex)
            {
                message = "临时备份失败: " + ex.Message;
                Main.Logger.Error("[LevelBackup] " + message + "\n" + ex);
                return false;
            }
        }

        /// <summary>把某关卡的临时备份转正为正式备份（复制，不删除临时备份）。</summary>
        public static bool PromoteToPermanent(string levelPath, out string message)
        {
            message = "";
            string temp = TempFilePath(levelPath);
            try
            {
                if (!File.Exists(temp)) { message = "没有可转正的临时备份"; return false; }
                string dir = PermLevelDir(levelPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string key = GetLevelKey(levelPath);
                string name = key + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".adofai";
                string target = Path.Combine(dir, name);
                if (File.Exists(target))
                    target = Path.Combine(dir, key + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".adofai");
                File.Copy(temp, target, false);
                File.SetLastWriteTime(target, DateTime.Now);
                message = "已转正为正式备份: " + Path.GetFileName(target);
                Main.Logger.Log("[LevelBackup] " + message);
                return true;
            }
            catch (Exception ex)
            {
                message = "转正失败: " + ex.Message;
                Main.Logger.Error("[LevelBackup] " + message + "\n" + ex);
                return false;
            }
        }

        /// <summary>按玩家手动触发写一个正式备份（内容来自当前编辑器）。</summary>
        public static bool WritePermanent(string levelPath, string content, out string message)
        {
            message = "";
            if (string.IsNullOrEmpty(levelPath) || content == null) { message = "关卡或内容为空"; return false; }
            try
            {
                string dir = PermLevelDir(levelPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string key = GetLevelKey(levelPath);
                string name = key + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".adofai";
                string target = Path.Combine(dir, name);
                if (File.Exists(target))
                    target = Path.Combine(dir, key + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".adofai");
                File.WriteAllText(target, content, new UTF8Encoding(false));
                File.SetLastWriteTime(target, DateTime.Now);
                message = "正式备份已保存: " + name;
                Main.Logger.Log("[LevelBackup] " + message);
                return true;
            }
            catch (Exception ex)
            {
                message = "正式备份失败: " + ex.Message;
                Main.Logger.Error("[LevelBackup] " + message + "\n" + ex);
                return false;
            }
        }

        /// <summary>从已有内容再存一份正式备份（例如复制某个正式备份）。</summary>
        public static bool WritePermanentFromContent(string levelPath, string content, out string message)
        {
            return WritePermanent(levelPath, content, out message);
        }

        /// <summary>
        /// 清理过期的临时备份：用现实时间(DateTime.Now - 文件LastWriteTime)判断，不使用游戏刻。
        /// 只删 temp 目录，正式备份永不动。
        /// </summary>
        public static int CleanupExpired(int expireMinutes, out string message)
        {
            int removed = 0;
            message = "";
            try
            {
                if (!Directory.Exists(TempRoot)) return 0;
                DateTime now = DateTime.Now;
                foreach (string f in Directory.GetFiles(TempRoot, "*.adofai", SearchOption.AllDirectories))
                {
                    try
                    {
                        DateTime wt = File.GetLastWriteTime(f);
                        if ((now - wt).TotalMinutes >= expireMinutes)
                        {
                            File.Delete(f);
                            removed++;
                            Main.Logger.Log("[LevelBackup] 已清理过期临时备份: " + Path.GetFileName(f) +
                                            " (距今 " + (int)(now - wt).TotalMinutes + " 分钟)");
                        }
                    }
                    catch { }
                }
                try
                {
                    foreach (string d in Directory.GetDirectories(TempRoot))
                        if (Directory.GetFiles(d, "*", SearchOption.AllDirectories).Length == 0)
                            Directory.Delete(d, false);
                }
                catch { }
                message = removed > 0 ? ("已清理 " + removed + " 个过期临时备份") : "";
            }
            catch (Exception ex)
            {
                message = "清理失败: " + ex.Message;
                Main.Logger.Error("[LevelBackup] " + message);
            }
            return removed;
        }

        public static List<BackupFileInfo> GetTempFiles(string levelPath)
        {
            var list = new List<BackupFileInfo>();
            string f = TempFilePath(levelPath);
            try { if (File.Exists(f)) list.Add(ToInfo(f, true, GetLevelKey(levelPath))); } catch { }
            return list;
        }

        public static List<BackupFileInfo> GetPermanentFiles(string levelPath)
        {
            var list = new List<BackupFileInfo>();
            try
            {
                string dir = PermLevelDir(levelPath);
                if (Directory.Exists(dir))
                    foreach (string f in Directory.GetFiles(dir, "*.adofai"))
                        list.Add(ToInfo(f, false, GetLevelKey(levelPath)));
            }
            catch { }
            return list.OrderByDescending(x => x.WriteTime).ToList();
        }

        public static string ReadContent(string fullPath)
        {
            try { return File.ReadAllText(fullPath, Encoding.UTF8); }
            catch (Exception ex) { Main.Logger.Error("[LevelBackup] 读取失败: " + ex.Message); return null; }
        }

        public static bool Delete(string fullPath)
        {
            try
            {
                if (File.Exists(fullPath)) { File.Delete(fullPath); return true; }
            }
            catch (Exception ex) { Main.Logger.Error("[LevelBackup] 删除失败: " + ex.Message); }
            return false;
        }
    }
}
