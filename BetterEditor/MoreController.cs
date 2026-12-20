using System;
using ADOFAI;
using UnityEngine;

namespace BetterEditor
{
    /// <summary>更多关卡操作的输入层（UI 已合并进魔法轨道菜单）。</summary>
    internal sealed class MoreController : MonoBehaviour
    {
        private static MoreController _instance;
        private static scrFloor _infoFloor;
        private static float _infoUntil;
        private static float _rightDragAngle = float.NaN;
        private static float _rightDragUntil;
        private static int _rightDragFloor = -1;

        private static bool _pickingCamera;

        private GUIStyle _card;
        private GUIStyle _title;
        private GUIStyle _label;
        private Texture2D _pixel;

        public static void EnsureCreated()
        {
            if (_instance != null) return;
            GameObject host = new GameObject("BetterEditorMoreInput");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<MoreController>();
        }

        public static bool ShouldSkipEditorMouse()
        {
            if (!Main.Enabled || !MoreSettings.Current.infoEnabled) return false;
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (!alt || !Input.GetMouseButton(1)) return false;
            if (!EditorUtil.CanUseInput()) return false;
            _infoFloor = EditorUtil.FloorAtMouse();
            _infoUntil = Time.realtimeSinceStartup + 0.25f;
            return true;
        }

        public static void SetRightDragAngle(float degrees, int floorId)
        {
            _rightDragAngle = degrees;
            _rightDragFloor = floorId;
            _rightDragUntil = Time.realtimeSinceStartup + 0.25f;
        }

        public static void BeginCameraPick() { _pickingCamera = true; }

        private void Awake()
        {
            _pixel = new Texture2D(1, 1);
            _pixel.SetPixel(0, 0, Color.white);
            _pixel.Apply();
        }

        private void Update()
        {
            if (!Main.Enabled || !EditorUtil.HasEditor() || !EditorUtil.CanUseInput()) return;
            scnEditor ed = EditorUtil.Editor;
            if (ed == null || ed.camera == null) return;

            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (alt)
            {
                if (Input.GetKeyDown(KeyCode.Z)) { AxleService.CreateHorizontal(); PopupBehaviour.Notify("横轴已创建"); }
                if (Input.GetKeyDown(KeyCode.X)) { AxleService.CreateVertical(); PopupBehaviour.Notify("竖轴已创建"); }
                if (Input.GetKeyDown(KeyCode.C)) { AxleService.Clear(); PopupBehaviour.Notify("轴线已清除"); }
            }

            float step = MoreSettings.Current.axleMoveStep * Time.unscaledDeltaTime;
            if (AxleService.Horizontal)
            {
                if (Input.GetKey(KeyCode.W)) AxleService.MoveHorizontal(step);
                if (Input.GetKey(KeyCode.S)) AxleService.MoveHorizontal(-step);
            }
            if (AxleService.Vertical)
            {
                if (Input.GetKey(KeyCode.D)) AxleService.MoveVertical(step);
                if (Input.GetKey(KeyCode.A)) AxleService.MoveVertical(-step);
            }

            HandleCameraPick();
        }

        private void HandleCameraPick()
        {
            if (!_pickingCamera || !Input.GetMouseButtonDown(0)) return;
            _pickingCamera = false;
            scrFloor floor = EditorUtil.FloorAtMouse();
            if (floor == null)
            {
                PopupBehaviour.Notify("没点到砖块，已退出选点模式");
                return;
            }
            PopupBehaviour.Notify(AxleService.CreatePickedCameraEvent(floor.seqID));
        }

        private void DrawAxes()
        {
            if (!MoreSettings.Current.axleEnabled || _pixel == null) return;

            if (AxleService.Horizontal)
            {
                float y = AxleService.WorldToGuiY(AxleService.HorizontalY);
                Color old = GUI.color;
                GUI.color = new Color(0.20f, 0.75f, 1f, 0.95f);
                GUI.DrawTexture(new Rect(0f, y - 1f, Screen.width, 2f), _pixel);
                GUI.color = old;
                GUI.color = new Color(0.05f, 0.06f, 0.07f, 0.9f);
                GUI.Box(new Rect(8f, y - 28f, 190f, 22f), "横轴  Y = " + AxleService.HorizontalY.ToString("F2"), _label);
                GUI.color = old;
            }

            if (AxleService.Vertical)
            {
                float x = AxleService.WorldToGuiX(AxleService.VerticalX);
                Color old = GUI.color;
                GUI.color = new Color(0.20f, 0.75f, 1f, 0.95f);
                GUI.DrawTexture(new Rect(x - 1f, 0f, 2f, Screen.height), _pixel);
                GUI.color = old;
                GUI.color = new Color(0.05f, 0.06f, 0.07f, 0.9f);
                GUI.Box(new Rect(x + 8f, 8f, 190f, 22f), "竖轴  X = " + AxleService.VerticalX.ToString("F2"), _label);
                GUI.color = old;
            }
        }

        private void EnsureStyles()
        {
            if (_card != null) return;
            _card = new GUIStyle(GUI.skin.box);
            _card.normal.background = _pixel;
            _card.normal.textColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            _card.padding = new RectOffset(10, 10, 8, 8);
            _title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            _title.normal.textColor = new Color(0.95f, 0.69f, 0.22f, 1f);
            _label = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            _label.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (!Main.Enabled) return;
            EnsureStyles();
            DrawAxes();

            if (!float.IsNaN(_rightDragAngle) && Time.realtimeSinceStartup <= _rightDragUntil)
            {
                Vector2 mp = Input.mousePosition;
                float x = mp.x + 18f;
                float y = Screen.height - mp.y + 18f;
                Rect r = new Rect(x, y, 190f, 76f);
                Color old = GUI.color;
                GUI.color = new Color(0.06f, 0.07f, 0.08f, 0.94f);
                GUI.Box(r, "", _card);
                GUI.color = old;
                GUI.Label(new Rect(x + 10f, y + 6f, 170f, 34f), _rightDragAngle.ToString("F1") + "°", _title);
                GUI.Label(new Rect(x + 10f, y + 44f, 170f, 20f), "块 " + _rightDragFloor + " · 步长 " + MoreSettings.AngleStep.ToString("F0") + "°", _label);
            }

            if (_infoFloor != null && Time.realtimeSinceStartup <= _infoUntil)
            {
                Vector2 mp = Input.mousePosition;
                float x = mp.x + 20f;
                float y = Screen.height - mp.y + 20f;
                Rect r = new Rect(x, y, 230f, 120f);
                Color old = GUI.color;
                GUI.color = new Color(0.06f, 0.07f, 0.08f, 0.94f);
                GUI.Box(r, "", _card);
                GUI.color = old;
                GUI.Label(new Rect(x + 10f, y + 8f, 210f, 22f), "块数 " + _infoFloor.seqID + " / " + Mathf.Max(0, EditorUtil.Editor.floors.Count - 1), _title);
                GUI.Label(new Rect(x + 10f, y + 36f, 210f, 20f), "角度 " + _infoFloor.floatDirection.ToString("F1") + "°", _label);
                GUI.Label(new Rect(x + 10f, y + 58f, 210f, 20f), "速度 " + _infoFloor.speed.ToString("F3") + "x", _label);
                GUI.Label(new Rect(x + 10f, y + 80f, 210f, 20f), "真 BPM " + EditorUtil.TrueBpm(_infoFloor).ToString("F2"), _label);
            }
        }
    }
}
