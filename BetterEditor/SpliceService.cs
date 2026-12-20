using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ADOFAI;
using GDMiniJSON;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>拼接历史里的一条记录：一段砖块角度 + 事件 + 装饰 + 引用的素材文件 + 标签清单。</summary>
    internal sealed class SpliceClip
    {
        public string Id = "";
        public string Name = "";
        public string SavedAt = "";
        public string SourceLevel = "";
        public List<float> Angles = new List<float>();
        public string PathChars = ""; // 源关卡是老格式时的原始 pathData 字符（与 Angles 一一对齐）
        public List<string> Events = new List<string>();
        public List<string> Tags = new List<string>();
        public List<string> Assets = new List<string>();
        public float CamZoom = 100f;   // 源关卡相机缩放（旧版换算用，保留兼容）
        public bool Converted = false; // 旧版标记：装饰曾被折算成贴砖坐标
        public int DecoMode = 0;       // 2 = 保留原视差的重新锚定（v1.1.0+）；0/1 = 旧记录
        public bool HasCamOffset = false; // 是否记录了编辑器镜头相对第一块选中砖的偏移
        public float CamOffX = 0f;
        public float CamOffY = 0f;
        public bool HasCamSettings = false; // 是否记录了源关卡相机设置
        public string CamRelTo = "Tile";
        public float CamPosX = 0f;
        public float CamPosY = 0f;
        public float CamRot = 0f;
        public bool LegacyCamRel = false;
        public bool LegacyFlash = false;

        public bool HasContent => Angles != null && Angles.Count > 0;
    }

    /// <summary>
    /// 拼接：复制源谱面选中一整段（砖块角度、关卡事件、装饰事件含文字装饰），
    /// 自动探测事件里引用的素材文件与事件标签，在目标谱面选中一个方块后，
    /// 把内容插到该方块之后，素材文件迁入目标谱面目录并改写引用，标签保持一致。
    /// 支持多条复制历史（最多 MaxClips 条，新复制的排最前），每条素材缓存放在 splice_cache/&lt;Id&gt;/。
    /// 新老格式关卡都支持：老格式读 pathData 迁移角度、粘贴时写回 pathData 字符。
    /// 事件序列化走游戏自己的 Encode/Decode（LevelEvent(Dictionary) 构造器）。
    /// </summary>
    internal static class SpliceService
    {
        public const int MaxClips = 6;

        private static List<SpliceClip> _clips;
        private static int _selected;
        private static readonly List<string> MissingAssets = new List<string>();

        public static string ClipDir => Path.Combine(Main.ModPath ?? "", "splice_cache");
        public static string ClipsFile => Path.Combine(Main.ModPath ?? "", "splice_clips.json");
        private static string LegacyFile => Path.Combine(Main.ModPath ?? "", "splice_clip.json");

        public static List<SpliceClip> Clips
        {
            get
            {
                EnsureLoaded();
                return _clips;
            }
        }

        public static int SelectedIndex
        {
            get
            {
                EnsureLoaded();
                if (_selected < 0 || _selected >= _clips.Count) _selected = _clips.Count > 0 ? 0 : -1;
                return _selected;
            }
        }

        public static SpliceClip Selected
        {
            get
            {
                int idx = SelectedIndex;
                return idx >= 0 && idx < Clips.Count ? Clips[idx] : null;
            }
        }

        private static string AssetRoot(SpliceClip clip) => Path.Combine(ClipDir, clip.Id ?? "unknown");

        // ------------------------------------------------------------------ 存取

        private static void EnsureLoaded()
        {
            if (_clips != null) return;
            _clips = new List<SpliceClip>();
            _selected = 0;
            try
            {
                if (File.Exists(ClipsFile))
                {
                    if (Json.Deserialize(File.ReadAllText(ClipsFile)) is Dictionary<string, object> root
                        && root.ContainsKey("clips") && root["clips"] is List<object> list)
                    {
                        foreach (object item in list)
                        {
                            SpliceClip clip = DecodeClip(item as Dictionary<string, object>);
                            if (clip != null) _clips.Add(clip);
                        }
                    }
                    return;
                }
                // 旧版单条拼接板 → 迁移进历史
                if (File.Exists(LegacyFile))
                {
                    SpliceClip clip = DecodeClip(Json.Deserialize(File.ReadAllText(LegacyFile)) as Dictionary<string, object>);
                    if (clip != null && clip.HasContent)
                    {
                        clip.Id = "legacy_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                        if (string.IsNullOrEmpty(clip.Name)) clip.Name = "旧拼接板";
                        MigrateLegacyAssets(clip.Id);
                        _clips.Add(clip);
                        SaveClips();
                        try { File.Delete(LegacyFile); } catch { /* 删不掉也不影响 */ }
                    }
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[BetterEditer] 读取拼接历史失败: " + ex.Message);
            }
        }

        /// <summary>把旧版根目录 splice_cache/ 下的素材挪进 splice_cache/&lt;Id&gt;/。</summary>
        private static void MigrateLegacyAssets(string id)
        {
            try
            {
                if (!Directory.Exists(ClipDir)) return;
                string dest = Path.Combine(ClipDir, id);
                Directory.CreateDirectory(dest);
                foreach (string entry in Directory.GetFileSystemEntries(ClipDir))
                {
                    string name = Path.GetFileName(entry);
                    if (string.Equals(name, id, StringComparison.OrdinalIgnoreCase)) continue;
                    string target = Path.Combine(dest, name);
                    if (Directory.Exists(entry))
                    {
                        if (Directory.Exists(target)) Directory.Delete(target, true);
                        Directory.Move(entry, target);
                    }
                    else
                    {
                        if (File.Exists(target)) File.Delete(target);
                        File.Move(entry, target);
                    }
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[BetterEditer] 迁移旧拼接素材失败: " + ex.Message);
            }
        }

        private static SpliceClip DecodeClip(Dictionary<string, object> d)
        {
            if (d == null) return null;
            SpliceClip clip = new SpliceClip();
            if (d.TryGetValue("id", out object o)) clip.Id = Convert.ToString(o) ?? "";
            if (d.TryGetValue("name", out o)) clip.Name = Convert.ToString(o) ?? "";
            if (d.TryGetValue("savedAt", out o)) clip.SavedAt = Convert.ToString(o) ?? "";
            if (d.TryGetValue("sourceLevel", out o)) clip.SourceLevel = Convert.ToString(o) ?? "";
            if (d.TryGetValue("pathChars", out o)) clip.PathChars = Convert.ToString(o) ?? "";
            if (d.TryGetValue("camZoom", out o)) { try { clip.CamZoom = Convert.ToSingle(o); } catch { clip.CamZoom = 100f; } }
            if (d.TryGetValue("converted", out o)) { try { clip.Converted = Convert.ToBoolean(o); } catch { clip.Converted = false; } }
            if (d.TryGetValue("decoMode", out o)) { try { clip.DecoMode = Convert.ToInt32(o); } catch { clip.DecoMode = 0; } }
            if (d.TryGetValue("hasCamOffset", out o)) { try { clip.HasCamOffset = Convert.ToBoolean(o); } catch { clip.HasCamOffset = false; } }
            if (d.TryGetValue("camOffX", out o)) { try { clip.CamOffX = Convert.ToSingle(o); } catch { clip.CamOffX = 0f; } }
            if (d.TryGetValue("camOffY", out o)) { try { clip.CamOffY = Convert.ToSingle(o); } catch { clip.CamOffY = 0f; } }
            if (d.TryGetValue("hasCamSettings", out o)) { try { clip.HasCamSettings = Convert.ToBoolean(o); } catch { clip.HasCamSettings = false; } }
            if (d.TryGetValue("camRelTo", out o)) clip.CamRelTo = Convert.ToString(o) ?? "Tile";
            if (d.TryGetValue("camPosX", out o)) { try { clip.CamPosX = Convert.ToSingle(o); } catch { clip.CamPosX = 0f; } }
            if (d.TryGetValue("camPosY", out o)) { try { clip.CamPosY = Convert.ToSingle(o); } catch { clip.CamPosY = 0f; } }
            if (d.TryGetValue("camRot", out o)) { try { clip.CamRot = Convert.ToSingle(o); } catch { clip.CamRot = 0f; } }
            if (d.TryGetValue("legacyCamRel", out o)) { try { clip.LegacyCamRel = Convert.ToBoolean(o); } catch { clip.LegacyCamRel = false; } }
            if (d.TryGetValue("legacyFlash", out o)) { try { clip.LegacyFlash = Convert.ToBoolean(o); } catch { clip.LegacyFlash = false; } }
            if (d.ContainsKey("angles") && d["angles"] is List<object> angles)
                foreach (object v in angles) clip.Angles.Add(Convert.ToSingle(v));
            if (d.ContainsKey("events") && d["events"] is List<object> events)
                foreach (object v in events)
                    if (v != null) clip.Events.Add(v.ToString());
            if (d.ContainsKey("tags") && d["tags"] is List<object> tags)
                foreach (object v in tags)
                    if (v != null) clip.Tags.Add(v.ToString());
            if (d.ContainsKey("assets") && d["assets"] is List<object> assets)
                foreach (object v in assets)
                    if (v != null) clip.Assets.Add(v.ToString());
            if (string.IsNullOrEmpty(clip.Id)) clip.Id = "clip_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            return clip;
        }

        private static Dictionary<string, object> EncodeClip(SpliceClip clip)
        {
            return new Dictionary<string, object>
            {
                ["id"] = clip.Id,
                ["name"] = clip.Name,
                ["savedAt"] = clip.SavedAt,
                ["sourceLevel"] = clip.SourceLevel,
                ["pathChars"] = clip.PathChars ?? "",
                ["camZoom"] = clip.CamZoom,
                ["converted"] = clip.Converted,
                ["decoMode"] = clip.DecoMode,
                ["hasCamOffset"] = clip.HasCamOffset,
                ["camOffX"] = clip.CamOffX,
                ["camOffY"] = clip.CamOffY,
                ["hasCamSettings"] = clip.HasCamSettings,
                ["camRelTo"] = clip.CamRelTo ?? "Tile",
                ["camPosX"] = clip.CamPosX,
                ["camPosY"] = clip.CamPosY,
                ["camRot"] = clip.CamRot,
                ["legacyCamRel"] = clip.LegacyCamRel,
                ["legacyFlash"] = clip.LegacyFlash,
                ["angles"] = clip.Angles.Cast<object>().ToList(),
                ["events"] = clip.Events.Cast<object>().ToList(),
                ["tags"] = clip.Tags.Cast<object>().ToList(),
                ["assets"] = clip.Assets.Cast<object>().ToList()
            };
        }

        private static void SaveClips()
        {
            try
            {
                string p = ClipsFile;
                if (string.IsNullOrEmpty(p)) return;
                string dir = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var list = new List<object>();
                foreach (SpliceClip c in _clips) list.Add(EncodeClip(c));
                var root = new Dictionary<string, object>
                {
                    ["format"] = "BetterEditorSpliceHistory",
                    ["version"] = 1,
                    ["clips"] = list
                };
                File.WriteAllText(p, Json.Serialize(root));
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[BetterEditer] 保存拼接历史失败: " + ex.Message);
            }
        }

        private static void DeleteAssetDir(SpliceClip clip)
        {
            try
            {
                if (clip == null || string.IsNullOrEmpty(clip.Id)) return;
                string dir = AssetRoot(clip);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[BetterEditer] 删除片段素材目录失败: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ 历史管理

        public static string RowText(int index)
        {
            if (index < 0 || index >= Clips.Count) return "";
            SpliceClip c = Clips[index];
            string src = c.SourceLevel ?? "";
            if (src.EndsWith(".adofai", StringComparison.OrdinalIgnoreCase)) src = src.Substring(0, src.Length - 7);
            if (src.Length > 12) src = src.Substring(0, 11) + "…";
            string time = "";
            try
            {
                if (!string.IsNullOrEmpty(c.SavedAt) && DateTime.TryParse(c.SavedAt, out DateTime dt)) time = dt.ToString("HH:mm");
            }
            catch { /* 时间解析失败就不显示 */ }
            string text = c.Angles.Count + "格·" + (c.Events?.Count ?? 0) + "事·" + (c.Assets?.Count ?? 0) + "图";
            if (!string.IsNullOrEmpty(src)) text += " · " + src;
            if (!string.IsNullOrEmpty(time)) text += " · " + time;
            return text;
        }

        public static string SelectClip(int index)
        {
            if (index < 0 || index >= Clips.Count) return "";
            _selected = index;
            return "已选中：" + RowText(index);
        }

        public static string DeleteSelected()
        {
            int idx = SelectedIndex;
            if (idx < 0 || idx >= Clips.Count) return "拼接历史是空的。";
            SpliceClip clip = Clips[idx];
            Clips.RemoveAt(idx);
            DeleteAssetDir(clip);
            if (_selected >= Clips.Count) _selected = Clips.Count - 1;
            if (_selected < 0) _selected = 0;
            SaveClips();
            return "已删除记录，剩余 " + Clips.Count + " 条。";
        }

        public static string ClearAll()
        {
            EnsureLoaded();
            foreach (SpliceClip c in _clips) DeleteAssetDir(c);
            _clips.Clear();
            _selected = 0;
            SaveClips();
            try
            {
                if (File.Exists(LegacyFile)) File.Delete(LegacyFile);
            }
            catch { /* 忽略 */ }
            return "拼接历史已清空。";
        }

        public static string Summary()
        {
            SpliceClip clip = Selected;
            if (clip == null || !clip.HasContent) return "拼接历史是空的，先在源谱面选中一段砖点「复制选中片段」。";
            return "选中第 " + (SelectedIndex + 1) + " 条（共 " + Clips.Count + " 条）：" + clip.Angles.Count + " 格轨道、"
                + (clip.Events?.Count ?? 0) + " 个事件" + ((clip.Assets?.Count ?? 0) > 0 ? "、" + clip.Assets.Count + " 个素材" : "")
                + (!string.IsNullOrEmpty(clip.SourceLevel) ? "，来自 " + clip.SourceLevel : "")
                + ((clip.Tags?.Count ?? 0) > 0 ? "；标签: " + string.Join(", ", clip.Tags.Take(6)) + (clip.Tags.Count > 6 ? " 等" : "") : "");
        }

        // ------------------------------------------------------------------ 复制

        public static string CopySelection()
        {
            scnEditor ed = EditorUtil.Editor;
            if (ed == null || ed.playMode) return "请先进入关卡编辑器。";

            List<scrFloor> list = ed.selectedFloors?.Where(f => f != null).OrderBy(f => f.seqID).ToList();
            if (list == null || list.Count == 0) return "请先选中一段砖块。";

            bool oldLevel = ed.levelData.isOldLevel;
            int first = list[0].seqID;
            int last = list[list.Count - 1].seqID;
            List<scrFloor> floors = ed.floors;

            // 老格式以 pathData 迁移出的角度为准（angleData 可能因编辑不同步）。
            List<float> effectiveAngles = oldLevel
                ? FloorHelper.MigratePathData(ed.levelData.pathData).ToList()
                : ed.levelData.angleData;

            List<float> angles = new List<float>();
            for (int id = first; id <= last && id < floors.Count; id++)
            {
                if (id > 0 && id - 1 < effectiveAngles.Count)
                    angles.Add(effectiveAngles[id - 1]);
                else
                    angles.Add(floors[id].floatDirection);
            }
            if (angles.Count == 0) return "选区中没有可复制的轨道。";

            // 老格式源：额外保留原始 pathData 字符（与 angles 一一对齐），老→老粘贴可无损还原。
            string pathChars = "";
            if (oldLevel && first >= 1 && first - 1 + angles.Count <= ed.levelData.pathData.Length)
                pathChars = ed.levelData.pathData.Substring(first - 1, angles.Count);

            EnsureLoaded();
            string clipId = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            int suffix = 1;
            while (_clips.Any(c => c.Id == clipId))
                clipId = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + (suffix++);
            string assetRoot = Path.Combine(ClipDir, clipId);

            MissingAssets.Clear();
            HashSet<string> tags = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> assets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string sourceDir = GetLevelDir();
            Main.Logger?.Log("[BetterEditer] 拼接复制：源目录=" + (sourceDir ?? "(未能定位)") + "，格式=" + (oldLevel ? "老(pathData)" : "新(angleData)") + "，记录=" + clipId);

            List<string> encoded = new List<string>();

            // 选段内普通关卡事件；顺便收集装饰相关事件引用的 tag（MoveDecorations 的 tag 可空格分隔多个）
            HashSet<string> referencedTags = new HashSet<string>(StringComparer.Ordinal);
            foreach (LevelEvent item in ed.events)
            {
                if (item == null || item.IsDecoration) continue;
                if (item.floor < first || item.floor > last) continue;
                encoded.Add(EncodeEvent(item, first));
                CollectRefs(item, tags, assets, sourceDir, assetRoot);
                if (item.eventType == LevelEventType.MoveDecorations || item.eventType == LevelEventType.Hide)
                {
                    string t = GetString(item, "tag");
                    if (!string.IsNullOrEmpty(t))
                        foreach (string part in t.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                            referencedTags.Add(part);
                }
            }
            foreach (string t in referencedTags) tags.Add(t);

            // 记录编辑器镜头相对第一块选中砖的位置：粘后把镜头摆到同样位置，视差/屏幕装饰看起来和源谱一致
            Vector2 camOff = Vector2.zero;
            bool hasCamOff = false;
            try
            {
                Vector3 cp = ed.camera.transform.position;
                Vector3 fp = floors[first].transform.position;
                camOff = new Vector2(cp.x - fp.x, cp.y - fp.y);
                hasCamOff = true;
            }
            catch { hasCamOff = false; }

            // 源关卡相机设置：一起带过去，镜头轨迹/画面才和源谱一致
            // （legacyCamRelativeTo 决定没有显式 relativeTo 的 MoveCamera 事件怎么算，影响很大）
            bool hasCamSettings = false;
            string camRelTo = "Tile";
            Vector2 camPos = Vector2.zero;
            float camRot = 0f, camZoomVal = 100f;
            bool legacyCamRel = false, legacyFlash = false;
            try
            {
                camZoomVal = ed.levelData.camZoom;
                camRelTo = ed.levelData.camRelativeTo.ToString();
                camPos = ed.levelData.camPosition;
                camRot = ed.levelData.camRotation;
                legacyCamRel = ed.levelData.legacyCamRelativeTo;
                legacyFlash = ed.levelData.legacyFlash;
                hasCamSettings = true;
            }
            catch { hasCamSettings = false; }

            // 选段世界包围盒（外扩 30 格）：锚点在选段外但画面落在选段区域的装饰也一并带上
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = first; i <= last && i < floors.Count; i++)
            {
                Vector3 p = floors[i].transform.position;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
            Vector2 bboxMin = new Vector2(minX - 30f, minY - 30f);
            Vector2 bboxMax = new Vector2(maxX + 30f, maxY + 30f);

            foreach (LevelEvent item in ed.levelData.decorations)
            {
                if (item == null) continue;
                LevelEvent copy = BuildDecorationCopy(item, ed, first, last, bboxMin, bboxMax, referencedTags);
                if (copy == null) continue;
                encoded.Add(EncodeEventCopy(copy));
                CollectRefs(copy, tags, assets, sourceDir, assetRoot);
            }

            string sourceName = Path.GetFileName(ADOBase.levelPath ?? "");
            string shortName = sourceName.EndsWith(".adofai", StringComparison.OrdinalIgnoreCase)
                ? sourceName.Substring(0, sourceName.Length - 7) : sourceName;

            SpliceClip clip = new SpliceClip
            {
                Id = clipId,
                Name = "片段 " + DateTime.Now.ToString("MM-dd HH:mm") + (string.IsNullOrEmpty(shortName) ? "" : " · " + shortName),
                SavedAt = DateTime.Now.ToString("o"),
                SourceLevel = sourceName,
                Angles = angles,
                PathChars = pathChars,
                Events = encoded,
                Tags = tags.OrderBy(x => x, StringComparer.Ordinal).ToList(),
                Assets = assets.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                DecoMode = 2,
                HasCamOffset = hasCamOff,
                CamOffX = camOff.x,
                CamOffY = camOff.y,
                HasCamSettings = hasCamSettings,
                CamRelTo = camRelTo,
                CamPosX = camPos.x,
                CamPosY = camPos.y,
                CamRot = camRot,
                CamZoom = camZoomVal,
                LegacyCamRel = legacyCamRel,
                LegacyFlash = legacyFlash
            };
            _clips.Insert(0, clip);
            while (_clips.Count > MaxClips)
            {
                SpliceClip dropped = _clips[_clips.Count - 1];
                _clips.RemoveAt(_clips.Count - 1);
                DeleteAssetDir(dropped);
            }
            _selected = 0;
            SaveClips();

            Main.Logger?.Log("[BetterEditer] 拼接复制完成：角度 " + angles.Count + "，事件 " + encoded.Count
                + "，素材 " + assets.Count + "，缺失 " + MissingAssets.Count + "，历史共 " + _clips.Count + " 条");

            string msg = "已复制 " + angles.Count + " 格轨道、" + encoded.Count + " 个事件";
            if (assets.Count > 0) msg += "、" + assets.Count + " 个素材";
            if (tags.Count > 0) msg += "；标签: " + string.Join(", ", clip.Tags.Take(6)) + (clip.Tags.Count > 6 ? " 等" : "");
            if (MissingAssets.Count > 0) msg += "（缺素材 " + MissingAssets.Count + " 个: " + string.Join(", ", MissingAssets.Take(3)) + "）";
            if (oldLevel) msg += "（老格式）";
            msg += "；已存入历史第 1 条（共 " + _clips.Count + " 条）";
            return msg;
        }

        /// <summary>按游戏自己的 Encode 路径把事件存成 JSON（floor 重基到片段起点）。</summary>
        private static string EncodeEvent(LevelEvent item, int first)
        {
            var copy = new LevelEvent(item.floor - first, item.eventType, item.info,
                item.GetData(), item.disabled, item.active, item.visible, item.locked);
            return EncodeEventCopy(copy);
        }

        private static string EncodeEventCopy(LevelEvent copy)
        {
            Dictionary<string, object> raw = copy.Encode(false);
            Dictionary<string, object> clean = new Dictionary<string, object>();
            foreach (KeyValuePair<string, object> kv in raw) clean[kv.Key] = ToJsonValue(kv.Value);
            string encoded = Json.Serialize((object)clean);
            if (encoded.Length >= 2 && encoded[0] == '{' && encoded[encoded.Length - 1] == '}')
                encoded = encoded.Substring(1, encoded.Length - 2);
            return encoded;
        }

        /// <summary>
        /// 把 Encode 出来的值清洗成 GDMiniJSON 能正确序列化的原始值：字典/列表递归，
        /// Decimal 转 Double，枚举转字符串，自定义结构体（如粒子颜色的 SerializedMinMaxGradient）按公开属性转字典。
        /// 否则 GDMiniJSON 只会写出类型名字符串，粘贴解析时 Decode 的 JObject.FromObject 会抛异常。
        /// </summary>
        private static object ToJsonValue(object v)
        {
            if (v == null) return null;
            if (v is string || v is bool) return v;
            if (v is decimal dec) return (double)dec;
            if (v is int || v is long || v is float || v is double) return v;
            if (v is Enum) return v.ToString();
            if (v is Dictionary<string, object> map)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                foreach (KeyValuePair<string, object> kv in map) d[kv.Key] = ToJsonValue(kv.Value);
                return d;
            }
            if (v is System.Collections.IDictionary idict)
            {
                Dictionary<string, object> d2 = new Dictionary<string, object>();
                foreach (System.Collections.DictionaryEntry kv in idict)
                    d2[Convert.ToString(kv.Key)] = ToJsonValue(kv.Value);
                return d2;
            }
            if (v is System.Collections.IEnumerable seq)
            {
                List<object> l = new List<object>();
                foreach (object x in seq) l.Add(ToJsonValue(x));
                return l;
            }
            Type t = v.GetType();
            if (!t.IsPrimitive)
            {
                Dictionary<string, object> d3 = new Dictionary<string, object>();
                bool any = false;
                foreach (System.Reflection.PropertyInfo p in t.GetProperties(
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
                    object pv;
                    try { pv = p.GetValue(v, null); } catch { continue; }
                    if (pv == null) continue;
                    d3[p.Name] = ToJsonValue(pv);
                    any = true;
                }
                if (any) return d3;
            }
            return v.ToString();
        }

        /// <summary>
        /// 旧版本把非原生类型序列化成了类型名字符串（如 "ADOFAI.Editor.Models.SerializedMinMaxGradient"），
        /// 解析前去掉这些垃圾键，让 Decode 用默认值补上。
        /// </summary>
        private static void SanitizeLegacyDict(Dictionary<string, object> dict)
        {
            List<string> bad = null;
            foreach (KeyValuePair<string, object> kv in dict)
            {
                string s = kv.Value as string;
                if (s != null && s.StartsWith("ADOFAI.", StringComparison.Ordinal))
                {
                    if (bad == null) bad = new List<string>();
                    bad.Add(kv.Key);
                }
            }
            if (bad == null) return;
            foreach (string k in bad) dict.Remove(k);
        }

        /// <summary>
        /// 把源关卡的一个装饰做成副本（floor 重基到选段起点），保持原效果不动：
        /// - 选段内：relativeTo / position / parallax 原样保留（视差、屏幕固定等效果与源谱完全一致）；
        /// - 选段外（按标签引用或画面落在选段包围盒内）：重新锚定到选段内最近的砖块，
        ///   锚点世界坐标不变（Tile/Global 按世界坐标差改 position；Camera 类只改 floor），渲染结果一致；
        /// - 其余返回 null（不复制）。
        /// </summary>
        private static LevelEvent BuildDecorationCopy(LevelEvent item, scnEditor ed, int first, int last,
            Vector2 bboxMin, Vector2 bboxMax, HashSet<string> referencedTags)
        {
            DecPlacementType rel;
            try { rel = (DecPlacementType)item["relativeTo"]; }
            catch { rel = DecPlacementType.Tile; }
            Vector2 pos = Vector2.zero;
            try { pos = (Vector2)item["position"]; } catch { }

            float tile = Mathf.Max(0.01f, EditorUtil.TileSize());
            int count = ed.floors.Count;
            if (count == 0) return null;

            bool screenBased = rel == DecPlacementType.Camera || rel == DecPlacementType.CameraAspect;

            // 装饰锚点的世界坐标（屏幕基准的用其楼层砖块位置近似，仅用于包围盒判断）
            Vector2 anchorWorld;
            if (rel == DecPlacementType.Global)
            {
                anchorWorld = pos * tile;
            }
            else if (item.floor >= 0 && item.floor < count)
            {
                Vector3 p = ed.floors[item.floor].transform.position;
                anchorWorld = new Vector2(p.x, p.y) + pos * tile;
            }
            else
            {
                anchorWorld = pos * tile;
            }

            bool inRange = item.floor >= first && item.floor <= last;
            bool inBox = anchorWorld.x >= bboxMin.x && anchorWorld.x <= bboxMax.x && anchorWorld.y >= bboxMin.y && anchorWorld.y <= bboxMax.y;
            string tag = GetString(item, "tag");
            bool tagged = !string.IsNullOrEmpty(tag) && referencedTags.Contains(tag);
            if (!inRange && !inBox && !tagged) return null;

            if (inRange)
            {
                // 选段内：原样保留（只重基 floor）
                return new LevelEvent(item.floor - first, item.eventType, item.info,
                    item.GetData(), item.disabled, item.active, item.visible, item.locked);
            }

            // 选段外：锚定到选段内离它最近的砖块
            int anchor = first;
            float best = float.MaxValue;
            for (int i = first; i <= last && i < count; i++)
            {
                Vector3 p = ed.floors[i].transform.position;
                float d = (p.x - anchorWorld.x) * (p.x - anchorWorld.x) + (p.y - anchorWorld.y) * (p.y - anchorWorld.y);
                if (d < best) { best = d; anchor = i; }
            }
            anchor = Mathf.Clamp(anchor, 0, count - 1);

            LevelEvent copy = new LevelEvent(anchor - first, item.eventType, item.info,
                item.GetData(), item.disabled, item.active, item.visible, item.locked);
            if (screenBased)
            {
                // 屏幕基准的渲染与砖块无关，只把 floor 挪进选段，其余原样
                return copy;
            }
            // 保持锚点世界坐标不变：新 position = (原锚点世界坐标 - 新砖块世界坐标) / tileSize，
            // relativeTo 统一为 Tile（Global 的绝对坐标被等价改写），parallax/其余字段原样保留。
            Vector3 ap = ed.floors[anchor].transform.position;
            Vector2 newPos = (anchorWorld - new Vector2(ap.x, ap.y)) / tile;
            copy["relativeTo"] = DecPlacementType.Tile;
            copy["position"] = newPos;
            return copy;
        }

        private static CamMovementType ParseCamRelTo(string s)
        {
            CamMovementType v;
            if (!string.IsNullOrEmpty(s) && Enum.TryParse(s, true, out v)) return v;
            return CamMovementType.Tile;
        }

        private static string GetString(LevelEvent ev, string key)
        {
            try { return ev.GetString(key); }
            catch { return null; }
        }

        /// <summary>自动检测事件标签 + 自动探测素材路径（与游戏导出关卡时收集的文件引用同源）。</summary>
        private static void CollectRefs(LevelEvent ev, HashSet<string> tags, HashSet<string> assets, string sourceDir, string assetRoot)
        {
            string t = GetString(ev, "tag");
            if (!string.IsNullOrEmpty(t)) tags.Add(t);
            string et = GetString(ev, "eventTag");
            if (!string.IsNullOrEmpty(et)) tags.Add(et);

            string file = null;
            switch (ev.eventType)
            {
                case LevelEventType.CustomBackground:
                    file = GetString(ev, "bgImage");
                    break;
                case LevelEventType.ColorTrack:
                case LevelEventType.RecolorTrack:
                    file = GetString(ev, "trackTexture");
                    break;
                case LevelEventType.MoveDecorations:
                {
                    bool disabled = false;
                    try { ev.disabled?.TryGetValue("decorationImage", out disabled); }
                    catch { disabled = false; }
                    if (!disabled) file = GetString(ev, "decorationImage");
                    break;
                }
                case LevelEventType.AddDecoration:
                case LevelEventType.AddParticle:
                    file = GetString(ev, "decorationImage");
                    break;
            }

            if (string.IsNullOrEmpty(file)) return;
            if (file.Contains("..")) return; // 防目录穿越
            string norm = file.Replace('\\', '/');
            if (assets.Contains(norm)) return;

            if (string.IsNullOrEmpty(sourceDir))
            {
                if (!MissingAssets.Contains(norm)) MissingAssets.Add(norm);
                return;
            }
            try
            {
                string src = ResolveSourceFile(sourceDir, norm);
                if (src == null)
                {
                    Main.Logger?.Warning("[BetterEditer] 源素材不存在: " + Path.Combine(sourceDir, norm));
                    if (!MissingAssets.Contains(norm)) MissingAssets.Add(norm);
                    return;
                }
                string dst = Path.Combine(assetRoot, norm.Replace('/', Path.DirectorySeparatorChar));
                string dstDir = Path.GetDirectoryName(dst);
                if (!string.IsNullOrEmpty(dstDir) && !Directory.Exists(dstDir)) Directory.CreateDirectory(dstDir);
                File.Copy(src, dst, true);
                assets.Add(norm);
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[BetterEditer] 复制素材失败 " + norm + ": " + ex.Message);
                if (!MissingAssets.Contains(norm)) MissingAssets.Add(norm);
            }
        }

        /// <summary>按引用名找源文件；原始名找不到时再试去掉首尾空格的文件名（兼容带空格的引用）。</summary>
        private static string ResolveSourceFile(string sourceDir, string norm)
        {
            string relOs = norm.Replace('/', Path.DirectorySeparatorChar);
            string src = Path.Combine(sourceDir, relOs);
            if (File.Exists(src)) return src;
            string trimmed = Path.Combine(sourceDir, Path.GetFileName(relOs).Trim());
            if (!string.Equals(Path.GetFileName(relOs), Path.GetFileName(relOs).Trim(), StringComparison.Ordinal) && File.Exists(trimmed))
                return trimmed;
            string dirOnly = Path.GetDirectoryName(relOs);
            if (!string.IsNullOrEmpty(dirOnly))
            {
                string sub = Path.Combine(sourceDir, dirOnly);
                if (Directory.Exists(sub))
                {
                    string name = Path.GetFileName(relOs).Trim();
                    string hit = Directory.GetFiles(sub).FirstOrDefault(f =>
                        string.Equals(Path.GetFileName(f).Trim(), name, StringComparison.OrdinalIgnoreCase));
                    if (hit != null) return hit;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ 粘贴

        public static string PasteAfterSelection()
        {
            SpliceClip clip = Selected;
            if (clip == null || !clip.HasContent) return "拼接历史是空的。先到源谱面选中一段砖，点「复制选中片段」。";

            scnEditor ed = EditorUtil.Editor;
            if (ed == null || ed.playMode) return "请先进入关卡编辑器。";
            if (ed.selectedFloors == null || ed.selectedFloors.Count == 0)
                return "请先选中一个方块，拼接内容会创建在这个方块之后。";
            int insertAt = ed.selectedFloors[0].seqID;
            if (insertAt < 0 || ed.floors == null || insertAt >= ed.floors.Count) return "选中的砖块无效。";

            bool oldTarget = ed.levelData.isOldLevel;

            // 与游戏 PasteFloors 相同的防护：第一块角度若与选中砖的出射方向重合会叠砖，拒绝。
            float firstAngle = clip.Angles[0] % 360f;
            if (firstAngle < 0f) firstAngle += 360f;
            float entryDeg = (float)(ed.floors[insertAt].entryangle * Mathf.Rad2Deg);
            float exitDir = Mathf.Abs(450f - entryDeg) % 360f;
            if (exitDir < 0f) exitDir += 360f;
            if (Mathf.Approximately(firstAngle, exitDir))
                return "第一块角度与选中砖的出射方向重合，会叠在一起，换个方块或改一下片段开头。";

            // 先整体反序列化（干跑），任何事件解析失败都不动关卡，避免半粘贴状态。
            List<LevelEvent> prepared = new List<LevelEvent>();
            List<string> failed = new List<string>();
            foreach (string encoded in clip.Events ?? new List<string>())
            {
                if (string.IsNullOrWhiteSpace(encoded)) continue;
                try
                {
                    if (!(Json.Deserialize("{" + encoded + "}") is Dictionary<string, object> dict))
                    {
                        failed.Add("无法解析");
                        continue;
                    }
                    SanitizeLegacyDict(dict);
                    prepared.Add(new LevelEvent(dict));
                }
                catch (Exception ex)
                {
                    Main.Logger?.Warning("[BetterEditer] 拼接事件解析失败: " + ex.Message);
                    failed.Add(ex.Message);
                }
            }
            if (failed.Count > 0)
                return "有 " + failed.Count + " 个事件解析失败，已取消拼接（详情见 UMM 日志）。";

            // 目标关卡还没保存过（文件名显示「未保存」）时 ADOBase.levelPath 为空：
            // 装饰图片没有地方放，而且游戏自身 Setup 里 Path.Combine(null, ...) 会每帧抛异常，
            // 打断 scnEditor.Update 导致鼠标视角和键位全部失灵。必须先保存关卡。
            string targetDir = GetLevelDir();
            if (targetDir == null)
            {
                Main.Logger?.Warning("[BetterEditer] 拼接取消：当前关卡没有关卡文件夹（ADOBase.levelPath 为空，关卡未保存）");
                return "当前关卡还没保存到文件夹（文件名显示「未保存」）。请先 Ctrl+S 保存关卡，再点拼接。";
            }

            try
            {
                using (new SaveStateScope(ed, clearRedo: false, dataHasChanged: true))
                {
                    EditorUtil.Invoke(ed, "OffsetFloorIDsInEvents", insertAt, clip.Angles.Count);

                    // 老格式目标：往 pathData 插字符（与游戏 InsertCharFloor 同路）；新格式：插 angleData。
                    if (oldTarget)
                    {
                        string chars = BuildPathChars(clip);
                        ed.levelData.pathData = ed.levelData.pathData.Insert(insertAt, chars);
                        Main.Logger?.Log("[BetterEditer] 老格式插入 pathData[" + insertAt + "..] 共 " + chars.Length + " 字符");
                    }
                    else
                    {
                        ed.levelData.angleData.InsertRange(insertAt, clip.Angles);
                    }

                    int pasted = 0;
                    List<LevelEvent> pastedEvents = new List<LevelEvent>();
                    foreach (LevelEvent ev in prepared)
                    {
                        try
                        {
                            ev.floor = Mathf.Max(0, insertAt + 1 + ev.floor);
                            if (ev.IsDecoration)
                            {
                                try
                                {
                                    ed.AddDecoration(ev);
                                }
                                catch
                                {
                                    // AddDecoration 先插入列表再创建精灵；创建失败时装饰会留在列表里却没精灵，
                                    // 之后每帧刷新都会崩。这里把残留从列表里撤掉再抛出。
                                    try { ed.levelData.decorations.Remove(ev); } catch { }
                                    throw;
                                }
                            }
                            else
                            {
                                ed.events.Add(ev);
                            }
                            pastedEvents.Add(ev);
                            pasted++;
                        }
                        catch (Exception ex)
                        {
                            Main.Logger?.Warning("[BetterEditer] 拼接单个事件失败: " + ex);
                        }
                    }

                    // 素材迁移：从拼接历史缓存复制进当前谱面目录，重名不同内容则改名并改写引用。
                    List<string> migrated = new List<string>();
                    List<string> warnings = new List<string>();
                    string clipAssetRoot = AssetRoot(clip);
                    Main.Logger?.Log("[BetterEditer] 拼接粘贴：目标目录=" + targetDir + "，待迁移素材 " + (clip.Assets?.Count ?? 0));
                    foreach (string rel in clip.Assets ?? new List<string>())
                        MigrateAsset(rel, clipAssetRoot, targetDir, pastedEvents, migrated, warnings);

                    // 套用源谱相机设置，镜头行为与源谱一致（否则 legacyCamRelativeTo 等差异会让画面跟源谱不一样）
                    bool camApplied = false;
                    if (clip.HasCamSettings)
                    {
                        try
                        {
                            LevelEvent cs = ed.levelData.cameraSettings;
                            if (cs != null)
                            {
                                cs["zoom"] = clip.CamZoom;
                                cs["relativeTo"] = ParseCamRelTo(clip.CamRelTo);
                                cs["position"] = new Vector2(clip.CamPosX, clip.CamPosY);
                                cs["rotation"] = clip.CamRot;
                                cs.disabled["zoom"] = false;
                                cs.disabled["relativeTo"] = false;
                                cs.disabled["position"] = false;
                                cs.disabled["rotation"] = false;
                                ed.levelData.legacyCamRelativeTo = clip.LegacyCamRel;
                                ed.levelData.legacyFlash = clip.LegacyFlash;
                                camApplied = true;
                                Main.Logger?.Log("[BetterEditer] 已套用源谱相机设置：zoom=" + clip.CamZoom + " relTo=" + clip.CamRelTo
                                    + " legacyCamRel=" + clip.LegacyCamRel + " legacyFlash=" + clip.LegacyFlash);
                            }
                        }
                        catch (Exception ex)
                        {
                            Main.Logger?.Warning("[BetterEditer] 套用相机设置失败: " + ex.Message);
                        }
                    }

                    SetEditorFlag(ed, "refreshBgSprites", true);
                    ed.RemakePath(true, true);

                    int newFirst = insertAt + 1;
                    if (newFirst < ed.floors.Count)
                    {
                        try { ed.SelectFloor(ed.floors[newFirst], cameraJump: false); }
                        catch { /* 选择失败不影响拼接结果 */ }
                        try
                        {
                            Vector3 t = ed.floors[newFirst].transform.position;
                            Vector3 cur = ed.camera.transform.position;
                            if (clip.HasCamOffset)
                            {
                                // 镜头摆到“源谱复制时相对第一块砖”的位置：视差/屏幕装饰看起来和源谱一致
                                ed.camera.transform.position = new Vector3(t.x + clip.CamOffX, t.y + clip.CamOffY, cur.z);
                            }
                            else
                            {
                                ed.camera.transform.position = new Vector3(t.x, t.y, cur.z);
                            }
                        }
                        catch { /* 镜头移动失败不影响拼接结果 */ }
                    }
                    EditorUtil.MarkUnsaved(ed);

                    // 标签校验：MoveDecorations 等引用的 tag 在目标谱面装饰里应能找到。
                    HashSet<string> targetTags = new HashSet<string>(StringComparer.Ordinal);
                    try
                    {
                        foreach (LevelEvent d in ed.levelData.decorations)
                        {
                            string t = GetString(d, "tag");
                            if (!string.IsNullOrEmpty(t)) targetTags.Add(t);
                        }
                    }
                    catch { /* 校验失败不影响拼接 */ }

                    List<string> dangling = new List<string>();
                    foreach (LevelEvent ev in pastedEvents)
                    {
                        if (ev.eventType != LevelEventType.MoveDecorations) continue;
                        string t = GetString(ev, "tag");
                        if (!string.IsNullOrEmpty(t) && !targetTags.Contains(t) && !dangling.Contains(t))
                            dangling.Add(t);
                    }

                    string msg = "已拼接 " + clip.Angles.Count + " 格轨道、" + pasted + " 个事件";
                    if (migrated.Count > 0) msg += "、迁移 " + migrated.Count + " 个素材";
                    if ((clip.Tags?.Count ?? 0) > 0)
                        msg += "；标签保持一致: " + string.Join(", ", clip.Tags.Take(6)) + (clip.Tags.Count > 6 ? " 等" : "");
                    if (dangling.Count > 0) msg += "（注意: 标签 " + string.Join(", ", dangling) + " 在本谱面没有对应装饰物）";
                    if (warnings.Count > 0) msg += "（" + warnings[0] + "）";
                    if (oldTarget) msg += "（老格式目标）";
                    if (clip.DecoMode < 2 && clip.Converted) msg += "（此记录由旧版换算过、已失去原视差，建议重新复制一次）";
                    if (camApplied) msg += "；已套用源谱相机设置";
                    return msg;
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[BetterEditer] 拼接失败: " + ex);
                return "拼接失败，详情见 UMM 日志。";
            }
        }

        /// <summary>为老格式目标生成要插入的 pathData 字符串。</summary>
        private static string BuildPathChars(SpliceClip clip)
        {
            int n = clip.Angles.Count;
            char[] chars = new char[n];

            // 优先用源关卡（老格式）的原始字符，可无损还原特殊角度；首位若依赖上文则改用绝对角度换算。
            string raw = clip.PathChars ?? "";
            for (int i = 0; i < n; i++)
            {
                char c = (i < raw.Length) ? raw[i] : '\0';
                if (i == 0 && IsRelativeChar(c))
                    c = AngleToChar(clip.Angles[0]);
                if (c == '\0' || !IsValidPathChar(c))
                    c = AngleToChar(clip.Angles[i]);
                chars[i] = c;
            }
            return new string(chars);
        }

        private static bool IsValidPathChar(char c)
        {
            return c == '!' || "R p J E T o U q G Q H W L x N Z F V D Y B C M A".Split(' ').Contains(c.ToString());
        }

        private static bool IsRelativeChar(char c)
        {
            return c == '5' || c == '6' || c == '7' || c == '8' || c == '9'
                || c == 'h' || c == 'j' || c == 't' || c == 'y';
        }

        // 与游戏 FloorHelper.TryGetPathInDegrees 完全一致的角度→字符表。
        private static readonly KeyValuePair<float, char>[] AngleChars =
        {
            new KeyValuePair<float, char>(0f, 'R'), new KeyValuePair<float, char>(15f, 'p'),
            new KeyValuePair<float, char>(30f, 'J'), new KeyValuePair<float, char>(45f, 'E'),
            new KeyValuePair<float, char>(60f, 'T'), new KeyValuePair<float, char>(75f, 'o'),
            new KeyValuePair<float, char>(90f, 'U'), new KeyValuePair<float, char>(105f, 'q'),
            new KeyValuePair<float, char>(120f, 'G'), new KeyValuePair<float, char>(135f, 'Q'),
            new KeyValuePair<float, char>(150f, 'H'), new KeyValuePair<float, char>(165f, 'W'),
            new KeyValuePair<float, char>(180f, 'L'), new KeyValuePair<float, char>(195f, 'x'),
            new KeyValuePair<float, char>(210f, 'N'), new KeyValuePair<float, char>(225f, 'Z'),
            new KeyValuePair<float, char>(240f, 'F'), new KeyValuePair<float, char>(255f, 'V'),
            new KeyValuePair<float, char>(270f, 'D'), new KeyValuePair<float, char>(285f, 'Y'),
            new KeyValuePair<float, char>(300f, 'B'), new KeyValuePair<float, char>(315f, 'C'),
            new KeyValuePair<float, char>(330f, 'M'), new KeyValuePair<float, char>(345f, 'A')
        };

        /// <summary>角度→老格式字符：999 视为中旋 '!'，其余按 15° 网格取最近值。</summary>
        public static char AngleToChar(float angle)
        {
            if (Mathf.Approximately(Mathf.Abs(angle), 999f)) return '!';
            float a = angle % 360f;
            if (a < 0f) a += 360f;
            char bestChar = 'R';
            float bestDist = float.MaxValue;
            foreach (var pair in AngleChars)
            {
                float d = Mathf.Abs(pair.Key - a);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestChar = pair.Value;
                }
            }
            return bestChar;
        }

        /// <summary>把拼接历史缓存里的素材复制进目标谱面目录；重名且内容不同则另起名字并改写新事件里的引用。</summary>
        private static void MigrateAsset(string rel, string clipAssetRoot, string targetDir, List<LevelEvent> pastedEvents,
            List<string> migrated, List<string> warnings)
        {
            if (string.IsNullOrEmpty(rel)) return;
            string norm = rel.Replace('\\', '/');
            string relOs = norm.Replace('/', Path.DirectorySeparatorChar);
            try
            {
                string src = Path.Combine(clipAssetRoot, relOs);
                if (string.IsNullOrEmpty(targetDir))
                {
                    warnings.Add("无法定位当前谱面目录，素材未迁移: " + norm);
                    return;
                }
                string dst = Path.Combine(targetDir, relOs);
                if (File.Exists(dst))
                {
                    if (src.Equals(dst, StringComparison.OrdinalIgnoreCase))
                    {
                        migrated.Add(norm);
                        return;
                    }
                    if (!File.Exists(src) || FilesEqual(src, dst))
                    {
                        migrated.Add(norm); // 目标已有相同文件，直接复用
                        return;
                    }
                    string newRel = UniqueRelPath(targetDir, norm);
                    string newRelOs = newRel.Replace('/', Path.DirectorySeparatorChar);
                    File.Copy(src, Path.Combine(targetDir, newRelOs), false);
                    RewriteRefs(pastedEvents, norm, newRel);
                    migrated.Add(newRel);
                    return;
                }
                if (!File.Exists(src))
                {
                    warnings.Add("素材缺失: " + norm);
                    return;
                }
                string dstDir = Path.GetDirectoryName(dst);
                if (!string.IsNullOrEmpty(dstDir) && !Directory.Exists(dstDir)) Directory.CreateDirectory(dstDir);
                File.Copy(src, dst, false);
                migrated.Add(norm);
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[BetterEditer] 迁移素材失败 " + norm + ": " + ex.Message);
                warnings.Add("素材迁移失败: " + norm);
            }
        }

        private static void RewriteRefs(List<LevelEvent> events, string oldRel, string newRel)
        {
            foreach (LevelEvent ev in events)
            {
                switch (ev.eventType)
                {
                    case LevelEventType.CustomBackground:
                        TryRewrite(ev, "bgImage", oldRel, newRel);
                        break;
                    case LevelEventType.ColorTrack:
                    case LevelEventType.RecolorTrack:
                        TryRewrite(ev, "trackTexture", oldRel, newRel);
                        break;
                    case LevelEventType.MoveDecorations:
                    case LevelEventType.AddDecoration:
                    case LevelEventType.AddParticle:
                        TryRewrite(ev, "decorationImage", oldRel, newRel);
                        break;
                }
            }
        }

        private static void TryRewrite(LevelEvent ev, string key, string oldRel, string newRel)
        {
            try
            {
                var data = ev.GetData();
                if (data != null && data.TryGetValue(key, out object o) && o is string s
                    && string.Equals(s.Replace('\\', '/'), oldRel, StringComparison.OrdinalIgnoreCase))
                {
                    ev[key] = newRel;
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[BetterEditer] 改写素材引用失败: " + ex.Message);
            }
        }

        private static string UniqueRelPath(string targetDir, string rel)
        {
            string dir = Path.GetDirectoryName(rel)?.Replace('\\', '/') ?? "";
            string name = Path.GetFileNameWithoutExtension(rel);
            string ext = Path.GetExtension(rel);
            string prefix = string.IsNullOrEmpty(dir) ? "" : dir + "/";
            for (int i = 1; i < 1000; i++)
            {
                string cand = prefix + name + "_拼" + i + ext;
                if (!File.Exists(Path.Combine(targetDir, cand.Replace('/', Path.DirectorySeparatorChar))))
                    return cand;
            }
            return prefix + name + "_拼" + Guid.NewGuid().ToString("N").Substring(0, 4) + ext;
        }

        private static bool FilesEqual(string a, string b)
        {
            try
            {
                FileInfo fa = new FileInfo(a);
                FileInfo fb = new FileInfo(b);
                if (!fa.Exists || !fb.Exists || fa.Length != fb.Length) return false;
                byte[] ba = File.ReadAllBytes(a);
                byte[] bb = File.ReadAllBytes(b);
                for (int i = 0; i < ba.Length; i++)
                    if (ba[i] != bb[i]) return false;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void SetEditorFlag(scnEditor ed, string field, bool value)
        {
            try
            {
                System.Reflection.FieldInfo f = typeof(scnEditor).GetField(field,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                f?.SetValue(ed, value);
            }
            catch { /* 刷新标志设置失败只影响外观刷新 */ }
        }

        // ------------------------------------------------------------------ 其他

        /// <summary>定位当前关卡目录：ADOBase.levelPath → scnEditor.customLevel.levelPath，结果写入 UMM 日志。</summary>
        public static string GetLevelDir()
        {
            string p = null;
            try
            {
                p = ADOBase.levelPath;
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[BetterEditer] ADOBase.levelPath 读取失败: " + ex.Message);
            }
            if (string.IsNullOrEmpty(p))
            {
                try
                {
                    scnEditor ed = scnEditor.instance;
                    p = ed?.customLevel?.levelPath;
                }
                catch { /* 备选也失败则返回 null */ }
            }
            if (string.IsNullOrEmpty(p)) return null;
            string dir = Path.GetDirectoryName(p);
            if (string.IsNullOrEmpty(dir)) return null;
            if (dir.IndexOf("\\Temp\\", StringComparison.OrdinalIgnoreCase) >= 0 || dir.IndexOf("/Temp/", StringComparison.OrdinalIgnoreCase) >= 0)
                Main.Logger?.Warning("[BetterEditer] 关卡目录指向临时目录: " + dir);
            return dir;
        }

        public static string OpenFolder()
        {
            try
            {
                if (!Directory.Exists(ClipDir)) Directory.CreateDirectory(ClipDir);
                Application.OpenURL("file:///" + ClipDir.Replace('\\', '/'));
                return "已打开拼接素材缓存文件夹。";
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[BetterEditer] 打开缓存文件夹失败: " + ex.Message);
                return "打开文件夹失败。";
            }
        }
    }
}
