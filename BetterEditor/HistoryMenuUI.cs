using System;
using System.Collections.Generic;
using ADOFAI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterEditor
{
    /// <summary>
    /// 主菜单初始砖块处的历史关卡列表：星球停留在该区间时显示，离开后隐藏，返回时重新显示。
    /// </summary>
    internal sealed class HistoryMenuUI : MonoBehaviour
    {
        private static HistoryMenuUI _instance;

        private GameObject _root;
        private Font _font;
        private Sprite _rounded;
        private readonly List<Text> _rows = new List<Text>();
        private readonly List<Button> _buttons = new List<Button>();
        private float _nextRefresh;
        private scnLevelSelect _lastScene;

        public static void EnsureCreated()
        {
            if (_instance != null) return;
            GameObject host = new GameObject("BetterEditorHistoryMenu");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<HistoryMenuUI>();
        }

        private void OnDestroy()
        {
            if (_root != null) Object.Destroy(_root);
        }

        private void Update()
        {
            if (!Main.Enabled || !HistorySettings.Current.showPanel)
            {
                if (_root != null) _root.SetActive(false);
                return;
            }

            scnLevelSelect menu = scnLevelSelect.instance;
            if (menu == null || ADOBase.controller == null || ADOBase.controller.chosenPlanet == null)
            {
                if (_root != null) _root.SetActive(false);
                return;
            }

            if (_root == null || _lastScene != menu) Build(menu);

            float x = ADOBase.controller.chosenPlanet.transform.position.x;
            bool onInitialTile = x > 6f && x < 10f;
            _root.SetActive(onInitialTile);
            if (onInitialTile && Time.realtimeSinceStartup >= _nextRefresh)
            {
                _nextRefresh = Time.realtimeSinceStartup + 1f;
                Refresh();
            }
        }

        private void Build(scnLevelSelect menu)
        {
            if (_root != null) Object.Destroy(_root);
            _lastScene = menu;
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 18);
            _rounded = CreateRounded();

            _root = new GameObject("BetterEditorHistoryRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _root.transform.SetParent(transform, false);
            Canvas canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(_root.transform, false);
            RectTransform pr = panel.GetComponent<RectTransform>();
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(430f, 330f);
            pr.anchoredPosition = new Vector2(0f, 40f);
            Image img = panel.GetComponent<Image>();
            img.sprite = _rounded;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.055f, 0.06f, 0.07f, 0.96f);

            Text title = MakeText(panel.transform, "我们编辑过的关卡", 20, new Color(0.95f, 0.69f, 0.22f, 1f), TextAnchor.MiddleLeft);
            title.rectTransform.sizeDelta = new Vector2(380f, 34f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -24f);

            for (int i = 0; i < 6; i++)
            {
                float y = -66f - i * 40f;
                Text row = MakeText(panel.transform, "", 15, Color.white, TextAnchor.MiddleLeft);
                row.rectTransform.sizeDelta = new Vector2(300f, 32f);
                row.rectTransform.anchoredPosition = new Vector2(-48f, y);
                _rows.Add(row);

                GameObject btnGo = MakeButton(panel.transform, "进入", new Vector2(150f, y), new Vector2(86f, 30f));
                int index = i;
                btnGo.GetComponent<Button>().onClick.AddListener(() => Enter(index));
                _buttons.Add(btnGo.GetComponent<Button>());
            }

            Text hint = MakeText(panel.transform, "离开此砖块自动隐藏 · 返回后重新显示", 13, new Color(0.62f, 0.65f, 0.70f, 1f), TextAnchor.MiddleCenter);
            hint.rectTransform.sizeDelta = new Vector2(380f, 24f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -310f);

            Refresh();
        }

        private void Refresh()
        {
            List<LevelRecord> records = HistoryService.Records;
            for (int i = 0; i < _rows.Count; i++)
            {
                bool has = i < records.Count;
                if (_rows[i] != null)
                    _rows[i].text = has ? records[i].Name + "  ·  " + records[i].EditCount + " 次编辑" : "— 空 —";
                if (_buttons[i] != null)
                    _buttons[i].gameObject.SetActive(has);
            }
        }

        private void Enter(int index)
        {
            List<LevelRecord> records = HistoryService.Records;
            if (index < 0 || index >= records.Count) return;
            LevelRecord r = records[index];
            if (!HistoryService.Exists(r)) return;
            try
            {
                scnEditor.levelToOpenOnLoad = r.Path;
                GCS.sceneToLoad = "scnEditor";
                ADOBase.loader.LoadSceneWithTransition(WipeDirection.StartsFromRight, "scnEditor");
            }
            catch (Exception ex)
            {
                PopupBehaviour.Notify("进入失败: " + ex.Message);
            }
        }

        private Text MakeText(Transform parent, string value, int size, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            Text t = go.GetComponent<Text>();
            t.font = _font;
            t.text = value;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            return t;
        }

        private GameObject MakeButton(Transform parent, string label, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            Image img = go.GetComponent<Image>();
            img.sprite = _rounded;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.14f, 0.15f, 0.17f, 1f);
            Text t = MakeText(go.transform, label, 14, new Color(0.95f, 0.69f, 0.22f, 1f), TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 0, 0, 0, 0);
            return go;
        }

        private Sprite CreateRounded()
        {
            Texture2D tex = new Texture2D(48, 48, TextureFormat.RGBA32, false);
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    float dx = Mathf.Max(0f, 10f - Mathf.Min(x, 47 - x));
                    float dy = Mathf.Max(0f, 10f - Mathf.Min(y, 47 - y));
                    tex.SetPixel(x, y, dx * dx + dy * dy <= 100f ? Color.white : Color.clear);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(11, 11, 11, 11));
        }

        private static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
