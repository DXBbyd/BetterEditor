using System;
using System.Collections.Generic;
using System.IO;
using GDMiniJSON;
using UnityEngine;

namespace BetterEditor
{
    internal sealed class MoreSettings
    {
        public bool enabled = true;
        public bool showPanel = true;
        public float angleStep = 5f;
        public bool rightDragEnabled = true;
        public bool infoEnabled = true;
        public bool axleEnabled = true;
        public float axleMoveStep = 1f;
        public bool enterAxleEnabled = true;
        public bool rotateViewEnabled = true;
        public float rotateSpeed = 15f;
        public float telescopeZoom = 0.45f;
        public float cameraDuration = 1f;
        public string cameraEase = "OutQuint";
        public bool cameraRelativeToTile = true;
        public bool cameraUseAxisOffset = true;
        public float cameraXOffset;
        public float cameraYOffset;
        public bool cameraZoomEnabled;
        public float cameraZoom = 100f;
        public string cameraTag = "";

        public static float AngleStep = 5f;

        private static MoreSettings _current;

        public static MoreSettings Current => _current ?? (_current = Load());

        public static string FilePath => Path.Combine(Main.ModPath ?? "", "more.json");

        public static MoreSettings Load()
        {
            MoreSettings s = new MoreSettings();
            try
            {
                string p = FilePath;
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                {
                    var d = Json.Deserialize(File.ReadAllText(p)) as Dictionary<string, object>;
                    if (d != null)
                    {
                        if (d.ContainsKey("enabled")) s.enabled = Convert.ToBoolean(d["enabled"]);
                        if (d.ContainsKey("showPanel")) s.showPanel = Convert.ToBoolean(d["showPanel"]);
                        if (d.ContainsKey("angleStep")) s.angleStep = Convert.ToSingle(d["angleStep"]);
                        if (d.ContainsKey("rightDragEnabled")) s.rightDragEnabled = Convert.ToBoolean(d["rightDragEnabled"]);
                        if (d.ContainsKey("infoEnabled")) s.infoEnabled = Convert.ToBoolean(d["infoEnabled"]);
                        if (d.ContainsKey("axleEnabled")) s.axleEnabled = Convert.ToBoolean(d["axleEnabled"]);
                        if (d.ContainsKey("axleMoveStep")) s.axleMoveStep = Convert.ToSingle(d["axleMoveStep"]);
                        if (d.ContainsKey("enterAxleEnabled")) s.enterAxleEnabled = Convert.ToBoolean(d["enterAxleEnabled"]);
                        if (d.ContainsKey("rotateViewEnabled")) s.rotateViewEnabled = Convert.ToBoolean(d["rotateViewEnabled"]);
                        if (d.ContainsKey("rotateSpeed")) s.rotateSpeed = Convert.ToSingle(d["rotateSpeed"]);
                        if (d.ContainsKey("telescopeZoom")) s.telescopeZoom = Convert.ToSingle(d["telescopeZoom"]);
                        if (d.ContainsKey("cameraDuration")) s.cameraDuration = Convert.ToSingle(d["cameraDuration"]);
                        if (d.ContainsKey("cameraEase")) s.cameraEase = Convert.ToString(d["cameraEase"]);
                        if (d.ContainsKey("cameraRelativeToTile")) s.cameraRelativeToTile = Convert.ToBoolean(d["cameraRelativeToTile"]);
                        if (d.ContainsKey("cameraUseAxisOffset")) s.cameraUseAxisOffset = Convert.ToBoolean(d["cameraUseAxisOffset"]);
                        if (d.ContainsKey("cameraXOffset")) s.cameraXOffset = Convert.ToSingle(d["cameraXOffset"]);
                        if (d.ContainsKey("cameraYOffset")) s.cameraYOffset = Convert.ToSingle(d["cameraYOffset"]);
                        if (d.ContainsKey("cameraZoomEnabled")) s.cameraZoomEnabled = Convert.ToBoolean(d["cameraZoomEnabled"]);
                        if (d.ContainsKey("cameraZoom")) s.cameraZoom = Convert.ToSingle(d["cameraZoom"]);
                        if (d.ContainsKey("cameraTag")) s.cameraTag = Convert.ToString(d["cameraTag"]);
                    }
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Warning("[Morelevelactively] 读取设置失败: " + ex.Message);
            }
            ApplyRuntime();
            return s;
        }

        public static void Reload()
        {
            _current = Load();
            ApplyRuntime();
        }

        public static void Reset()
        {
            _current = new MoreSettings();
            _current.Save();
            ApplyRuntime();
        }

        public void Save()
        {
            try
            {
                var d = new Dictionary<string, object>
                {
                    ["enabled"] = enabled,
                    ["showPanel"] = showPanel,
                    ["angleStep"] = angleStep,
                    ["rightDragEnabled"] = rightDragEnabled,
                    ["infoEnabled"] = infoEnabled,
                    ["axleEnabled"] = axleEnabled,
                    ["axleMoveStep"] = axleMoveStep,
                    ["enterAxleEnabled"] = enterAxleEnabled,
                    ["rotateViewEnabled"] = rotateViewEnabled,
                    ["rotateSpeed"] = rotateSpeed,
                    ["telescopeZoom"] = telescopeZoom,
                    ["cameraDuration"] = cameraDuration,
                    ["cameraEase"] = cameraEase,
                    ["cameraRelativeToTile"] = cameraRelativeToTile,
                    ["cameraUseAxisOffset"] = cameraUseAxisOffset,
                    ["cameraXOffset"] = cameraXOffset,
                    ["cameraYOffset"] = cameraYOffset,
                    ["cameraZoomEnabled"] = cameraZoomEnabled,
                    ["cameraZoom"] = cameraZoom,
                    ["cameraTag"] = cameraTag
                };
                string p = FilePath;
                if (!string.IsNullOrEmpty(p))
                {
                    string dir = Path.GetDirectoryName(p);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(p, Json.Serialize(d));
                }
            }
            catch (Exception ex)
            {
                Main.Logger?.Error("[Morelevelactively] 保存设置失败: " + ex.Message);
            }
            ApplyRuntime();
        }

        private static void ApplyRuntime()
        {
            if (_current == null) return;
            AngleStep = Mathf.Clamp(_current.angleStep, 1f, 90f);
        }
    }
}
