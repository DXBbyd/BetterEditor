using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterEditor;

public sealed class PopupBehaviour : MonoBehaviour
{
	private static PopupBehaviour _instance;
	private static string _pendingStatus;

	private Canvas _canvas;

	private GameObject _root;

	private RectTransform _buttonRect;

	private GameObject _panel;

	private GameObject _multiplyPage;

	private GameObject _createPage;

	private GameObject _presetPage;

	private GameObject _morePage;

	private GameObject _splicePage;

	private readonly GameObject[] _spliceRows = new GameObject[6];

	private GameObject _backupPage;

	private GameObject _historyPage;

	private readonly Text[] _historyRows = new Text[6];

	private readonly Button[] _historyButtons = new Button[6];

	private Font _font;

	private Text _status;

	private bool _visible;

	private MagicShapeCore.MultiplyType _mode;

	private MagicShapeCore.MultiplyType _output;

	private MagicShapeCore.AngleMode _direction;

	private MagicShapeCore.EventOrder _order;

	private bool _changeShape;

	private int _correction;

	private bool _inverse;

	private bool _preview;

	private bool _followEnd = true;

	private InputField _bpm;

	private InputField _multiplier;

	private InputField _start;

	private InputField _end;

	private InputField _vertices;

	private Text _modeText;

	private Text _outputText;

	private Text _directionText;

	private Text _orderText;

	private Text _shapeText;

	private Text _correctionText;

	private Text _inverseText;

	private Text _previewText;

	private Text _followEndText;

	private InputField _presetName;

	private readonly GameObject[] _presetRows = new GameObject[4];

	private int _presetPageIndex;

	private int _selectedPreset = -1;

	private Sprite _buttonSprite;

	private Texture2D _buttonTexture;

	private Sprite _roundedSprite;

	private readonly List<UnityEngine.Object> _generatedAssets = new List<UnityEngine.Object>();

	private readonly GameObject[] _tabButtons = new GameObject[7];

	private int _activeTab;

	private static readonly Color PanelColor = new Color(0.055f, 0.06f, 0.07f, 0.98f);

	private static readonly Color SurfaceColor = new Color(0.105f, 0.115f, 0.13f, 1f);

	private static readonly Color FieldColor = new Color(0.14f, 0.15f, 0.17f, 1f);

	private static readonly Color AccentColor = new Color(0.95f, 0.69f, 0.22f, 1f);

	private static readonly Color MutedColor = new Color(0.62f, 0.65f, 0.7f, 1f);

	private void Awake()
	{
		_instance = this;
	}

	public static void Notify(string value)
	{
		if (_instance != null && _instance._status != null) _instance._status.text = value;
		else _pendingStatus = value;
	}

	private void Update()
	{
		if (!Main.Enabled)
		{
			return;
		}
		if (!ADOBase.isLevelEditor || (Object)(object)scnEditor.instance == (Object)null || (Object)(object)scnEditor.instance.levelEditorCanvas == (Object)null)
		{
			if ((Object)(object)_root != (Object)null)
			{
				_root.SetActive(false);
			}
			return;
		}
		Canvas levelEditorCanvas = scnEditor.instance.levelEditorCanvas;
		if ((Object)(object)_root == (Object)null || (Object)(object)levelEditorCanvas != (Object)(object)_canvas)
		{
			Build(levelEditorCanvas);
		}
		_root.SetActive(true);
		if (!string.IsNullOrEmpty(_pendingStatus)) { Notify(_pendingStatus); _pendingStatus = ""; }
		PreviewManager.Tick();
		SyncFollowedEnd();
		if (_visible)
		{
			PositionPanel();
		}
	}

	private void OnDestroy()
	{
		if (_instance == this) _instance = null;
		PreviewManager.Disable();
		if ((Object)(object)_root != (Object)null)
		{
			Object.Destroy((Object)(object)_root);
		}
		if ((Object)(object)_buttonSprite != (Object)null)
		{
			Object.Destroy((Object)(object)_buttonSprite);
		}
		if ((Object)(object)_buttonTexture != (Object)null)
		{
			Object.Destroy((Object)(object)_buttonTexture);
		}
		foreach (Object generatedAsset in _generatedAssets)
		{
			if (generatedAsset != (Object)null)
			{
				Object.Destroy(generatedAsset);
			}
		}
	}

	private void Build(Canvas canvas)
	{
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Expected Obj, but got Unknown
		if ((Object)(object)_root != (Object)null)
		{
			Object.Destroy((Object)(object)_root);
		}
		_canvas = canvas;
		_font = Font.CreateDynamicFontFromOSFont(new string[4] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 18);
		_roundedSprite = CreateRoundedSprite();
		_root = new GameObject("MagicShapeStandaloneRoot", new Type[1] { typeof(RectTransform) });
		_root.transform.SetParent(((Component)canvas).transform, false);
		Stretch(_root.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
		CreateFloatingButton();
		CreatePanel();
		_panel.SetActive(_visible);
		PositionPanel();
	}

	private void CreateFloatingButton()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected Obj, but got Unknown
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Expected Obj, but got Unknown
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("MagicShapeButton", new Type[4]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(Shadow),
			typeof(DragHandle)
		});
		val.transform.SetParent(_root.transform, false);
		_buttonRect = val.GetComponent<RectTransform>();
		RectTransform buttonRect = _buttonRect;
		Vector2 anchorMin = (_buttonRect.anchorMax = new Vector2(0f, 0.5f));
		buttonRect.anchorMin = anchorMin;
		_buttonRect.sizeDelta = new Vector2(60f, 60f);
		_buttonRect.anchoredPosition = new Vector2(455f, 10f);
		Image component = val.GetComponent<Image>();
		component.sprite = _roundedSprite;
		component.type = (Image.Type)1;
		((Graphic)component).color = PanelColor;
		Shadow component2 = val.GetComponent<Shadow>();
		component2.effectColor = new Color(0f, 0f, 0f, 0.65f);
		component2.effectDistance = new Vector2(4f, -4f);
		GameObject val3 = new GameObject("Icon", new Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		val3.transform.SetParent(val.transform, false);
		Stretch(val3.GetComponent<RectTransform>(), 9f, 9f, 9f, 9f);
		Image component3 = val3.GetComponent<Image>();
		((Graphic)component3).raycastTarget = false;
		component3.preserveAspect = true;
		((Graphic)component3).color = AccentColor;
		component3.sprite = LoadButtonSprite();
		if ((Object)(object)component3.sprite == (Object)null)
		{
			val3.SetActive(false);
			Stretch(((Graphic)CreateText(val.transform, "形", 25, Color.black, (TextAnchor)4)).rectTransform, 0f, 0f, 0f, 0f);
		}
		val.GetComponent<DragHandle>().Initialize(_buttonRect, PositionPanel, TogglePanel);
	}

	private void CreatePanel()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Expected Obj, but got Unknown
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Expected Obj, but got Unknown
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cb: Unknown result type (might be due to invalid IL or missing references)
		_panel = new GameObject("MagicShapePopup", new Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(Shadow)
		});
		_panel.transform.SetParent(_root.transform, false);
		RectTransform component = _panel.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0f, 0.5f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0f, 0.5f);
		component.sizeDelta = new Vector2(440f, 640f);
		Image component2 = _panel.GetComponent<Image>();
		component2.sprite = _roundedSprite;
		component2.type = (Image.Type)1;
		((Graphic)component2).color = PanelColor;
		Shadow component3 = _panel.GetComponent<Shadow>();
		component3.effectColor = new Color(0f, 0f, 0f, 0.7f);
		component3.effectDistance = new Vector2(7f, -7f);
		Text val2 = CreateText(_panel.transform, "BETTER EDITER", 11, AccentColor, (TextAnchor)3);
		((Graphic)val2).rectTransform.sizeDelta = new Vector2(360f, 18f);
		((Graphic)val2).rectTransform.anchoredPosition = new Vector2(0f, -14f);
		Text val3 = CreateText(_panel.transform, "更好的编辑器", 22, Color.white, (TextAnchor)3);
		((Graphic)val3).rectTransform.sizeDelta = new Vector2(360f, 30f);
		((Graphic)val3).rectTransform.anchoredPosition = new Vector2(0f, -34f);
		GameObject val4 = new GameObject("TabBar", new Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		val4.transform.SetParent(_panel.transform, false);
		RectTransform component4 = val4.GetComponent<RectTransform>();
		anchorMin = (component4.anchorMax = new Vector2(0.5f, 1f));
		component4.anchorMin = anchorMin;
		component4.pivot = new Vector2(0.5f, 1f);
		component4.sizeDelta = new Vector2(392f, 42f);
		component4.anchoredPosition = new Vector2(0f, -70f);
		val4.GetComponent<Image>().sprite = _roundedSprite;
		val4.GetComponent<Image>().type = (Image.Type)1;
		((Graphic)val4.GetComponent<Image>()).color = SurfaceColor;
		_tabButtons[0] = CreateTabButton(val4.transform, "相乘", IconKind.Multiply, -168f, ShowMultiplyPage, 54f);
		_tabButtons[1] = CreateTabButton(val4.transform, "形状", IconKind.Shape, -112f, ShowCreatePage, 54f);
		_tabButtons[2] = CreateTabButton(val4.transform, "预设", IconKind.Library, -56f, ShowPresetPage, 54f);
		_tabButtons[3] = CreateTabButton(val4.transform, "拼接", IconKind.Insert, 0f, ShowSplicePage, 54f);
		_tabButtons[4] = CreateTabButton(val4.transform, "更多", IconKind.None, 56f, ShowMorePage, 54f);
		_tabButtons[5] = CreateTabButton(val4.transform, "备份", IconKind.None, 112f, ShowBackupPage, 54f);
		_tabButtons[6] = CreateTabButton(val4.transform, "历史", IconKind.None, 168f, ShowHistoryPage, 54f);
		_multiplyPage = CreatePage("MultiplyPage");
		BuildMultiplyPage();
		_createPage = CreatePage("CreatePage");
		BuildCreatePage();
		_createPage.SetActive(false);
		_presetPage = CreatePage("PresetPage");
		BuildPresetPage();
		_presetPage.SetActive(false);
		_morePage = CreatePage("MorePage");
		BuildMorePage();
		_morePage.SetActive(false);
		_splicePage = CreatePage("SplicePage");
		BuildSplicePage();
		_splicePage.SetActive(false);
		_backupPage = CreatePage("BackupPage");
		BuildBackupPage();
		_backupPage.SetActive(false);
		_historyPage = CreatePage("HistoryPage");
		BuildHistoryPage();
		_historyPage.SetActive(false);
		_status = CreateText(_panel.transform, "", 15, new Color(0.85f, 0.9f, 1f), (TextAnchor)4);
		((Graphic)_status).rectTransform.sizeDelta = new Vector2(375f, 44f);
		((Graphic)_status).rectTransform.anchoredPosition = new Vector2(0f, -590f);
		SetActiveTab(0);
	}

	private GameObject CreatePage(string name)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Expected Obj, but got Unknown
		GameObject val = new GameObject(name, new Type[1] { typeof(RectTransform) });
		val.transform.SetParent(_panel.transform, false);
		RectTransform component = val.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 1f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 1f);
		component.sizeDelta = new Vector2(400f, 460f);
		component.anchoredPosition = new Vector2(0f, -126f);
		return val;
	}

	private void BuildMultiplyPage()
	{
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		float y = -4f;
		_modeText = AddCycleRow(_multiplyPage.transform, "计算方式", ref y, CycleMode);
		_bpm = AddInputRow(_multiplyPage.transform, "目标 BPM", "100", ref y);
		_multiplier = AddInputRow(_multiplyPage.transform, "倍频器", "1", ref y);
		_outputText = AddCycleRow(_multiplyPage.transform, "速度事件类型", ref y, CycleOutput);
		_directionText = AddCycleRow(_multiplyPage.transform, "旋转方向", ref y, CycleDirection);
		_orderText = AddCycleRow(_multiplyPage.transform, "可见事件", ref y, CycleOrder);
		_shapeText = AddCycleRow(_multiplyPage.transform, "更改形状", ref y, ToggleShape);
		_correctionText = AddCycleRow(_multiplyPage.transform, "角度校正", ref y, CycleCorrection);
		CreateButton(_multiplyPage.transform, "执行相乘", new Vector2(0f, y - 8f), new Vector2(360f, 42f), ExecuteMultiply, IconKind.Multiply, primary: true);
		RefreshLabels();
	}

	private void BuildCreatePage()
	{
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		float y = -8f;
		_start = AddInputRow(_createPage.transform, "起始格", "", ref y);
		_end = AddInputRow(_createPage.transform, "结束格", "", ref y);
		_vertices = AddInputRow(_createPage.transform, "顶点数", "2", ref y);
		((UnityEvent<string>)(object)_start.onEndEdit).AddListener((UnityAction<string>)((string _) =>
		{
			RefreshPreview();
		}));
		((UnityEvent<string>)(object)_end.onEndEdit).AddListener((UnityAction<string>)((string _) =>
		{
			RefreshPreview();
		}));
		((UnityEvent<string>)(object)_vertices.onEndEdit).AddListener((UnityAction<string>)((string _) =>
		{
			RefreshPreview();
		}));
		_inverseText = AddCycleRow(_createPage.transform, "反向角度", ref y, ToggleInverse);
		_followEndText = AddCycleRow(_createPage.transform, "结束格跟随终点", ref y, ToggleFollowEnd);
		_previewText = AddCycleRow(_createPage.transform, "显示预览", ref y, TogglePreview);
		CreateButton(_createPage.transform, "从当前选择读取", new Vector2(0f, y - 4f), new Vector2(360f, 38f), ReadSelection, IconKind.Selection);
		y -= 50f;
		CreateButton(_createPage.transform, "创建形状", new Vector2(0f, y - 4f), new Vector2(360f, 42f), ExecuteCreate, IconKind.Shape, primary: true);
		Text val = CreateText(_createPage.transform, "预览为半透明临时轨道，不会写入关卡。", 14, Color.white, (TextAnchor)4);
		((Graphic)val).rectTransform.sizeDelta = new Vector2(355f, 42f);
		((Graphic)val).rectTransform.anchoredPosition = new Vector2(0f, y - 58f);
		RefreshLabels();
	}

	private void BuildPresetPage()
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0244: Unknown result type (might be due to invalid IL or missing references)
		PresetService.Load();
		float y = -8f;
		_presetName = AddInputRow(_presetPage.transform, "预设名称", "", ref y);
		CreateButton(_presetPage.transform, "把当前选中轨道加入预设库", new Vector2(0f, y - 4f), new Vector2(360f, 40f), AddPreset, IconKind.Add, primary: true);
		y -= 54f;
		CreateButton(_presetPage.transform, "打开预设文件夹", new Vector2(0f, y), new Vector2(360f, 34f), OpenPresetFolder, IconKind.Library);
		y -= 44f;
		for (int i = 0; i < _presetRows.Length; i++)
		{
			int row = i;
			_presetRows[i] = CreateButton(_presetPage.transform, "", new Vector2(0f, y), new Vector2(360f, 38f), () =>
			{
				SelectPreset(row);
			});
			y -= 44f;
		}
		CreateButton(_presetPage.transform, "上一页", new Vector2(-90f, y - 2f), new Vector2(170f, 36f), PreviousPresetPage, IconKind.Previous);
		CreateButton(_presetPage.transform, "下一页", new Vector2(90f, y - 2f), new Vector2(170f, 36f), NextPresetPage, IconKind.Next);
		y -= 48f;
		CreateButton(_presetPage.transform, "插入到当前选中格之后", new Vector2(0f, y - 2f), new Vector2(360f, 40f), ApplyPreset, IconKind.Insert, primary: true);
		y -= 48f;
		CreateButton(_presetPage.transform, "删除选中的预设", new Vector2(0f, y - 2f), new Vector2(360f, 38f), DeletePreset, IconKind.Delete);
		RefreshPresetRows();
	}

	private void BuildMorePage()
	{
		Text hint = CreateText(_morePage.transform, "选中砖块后按回车创建轴线 · Alt+Z/X 鼠标建轴 · Alt+C 清除", 12, MutedColor, (TextAnchor)4);
		hint.rectTransform.sizeDelta = new Vector2(380f, 18f);
		hint.rectTransform.anchoredPosition = new Vector2(0f, 14f);
		float y = -4f;
		AddNumberRow(_morePage.transform, "角度步长", MoreSettings.Current.angleStep, 1f, 45f, v => { MoreSettings.Current.angleStep = v; SaveMore(); }, ref y);
		AddNumberRow(_morePage.transform, "轴线速度", MoreSettings.Current.axleMoveStep, 0.1f, 5f, v => { MoreSettings.Current.axleMoveStep = v; SaveMore(); }, ref y);
		AddToggleRow(_morePage.transform, "砖块 INFO", () => MoreSettings.Current.infoEnabled, ref y, ToggleMoreInfo);
		AddToggleRow(_morePage.transform, "右键旋转", () => MoreSettings.Current.rightDragEnabled, ref y, ToggleMoreDrag);
		AddToggleRow(_morePage.transform, "回车建轴线", () => MoreSettings.Current.enterAxleEnabled, ref y, ToggleMoreEnterAxle);
		CreateButton(_morePage.transform, "清除轴线", new Vector2(0f, y - 4f), new Vector2(360f, 34f), () => { AxleService.Clear(); SetStatus("轴线已清除"); });
		CreateButton(_morePage.transform, "选点创建 MoveCamera", new Vector2(0f, y - 50f), new Vector2(360f, 40f), () => { MoreController.BeginCameraPick(); SetStatus("请点击要创建事件的砖块"); }, IconKind.None, primary: true);
		CreateButton(_morePage.transform, "还原默认设置", new Vector2(0f, y - 98f), new Vector2(360f, 34f), RestoreAllDefaults);
	}

	private void ToggleMoreEnterAxle()
	{
		MoreSettings.Current.enterAxleEnabled = !MoreSettings.Current.enterAxleEnabled;
		SaveMore();
		SetStatus("回车建轴线 " + (MoreSettings.Current.enterAxleEnabled ? "开" : "关"));
	}

	private void BuildSplicePage()
	{
		Text hint = CreateText(_splicePage.transform, "源谱面：选中一段砖 → 复制进历史（可留多条）\n目标谱面：选中一个方块 → 点选一条 → 拼接到其后", 12, MutedColor, (TextAnchor)4);
		hint.rectTransform.sizeDelta = new Vector2(380f, 36f);
		hint.rectTransform.anchoredPosition = new Vector2(0f, 12f);
		float y = -20f;
		CreateButton(_splicePage.transform, "复制选中片段到历史", new Vector2(0f, y - 4f), new Vector2(360f, 38f), CopySplice, IconKind.Selection, primary: true);
		y -= 48f;
		for (int i = 0; i < _spliceRows.Length; i++)
		{
			int row = i;
			_spliceRows[i] = CreateButton(_splicePage.transform, "", new Vector2(0f, y), new Vector2(360f, 32f), () => { SelectSpliceRow(row); });
			y -= 36f;
		}
		CreateButton(_splicePage.transform, "拼接到选中砖块之后", new Vector2(0f, y - 4f), new Vector2(360f, 42f), PasteSplice, IconKind.Insert, primary: true);
		y -= 54f;
		CreateButton(_splicePage.transform, "删除选中记录", new Vector2(-90f, y - 2f), new Vector2(170f, 32f), DeleteSpliceRow, IconKind.Delete);
		CreateButton(_splicePage.transform, "清空全部记录", new Vector2(90f, y - 2f), new Vector2(170f, 32f), ClearSpliceRows);
		y -= 42f;
		CreateButton(_splicePage.transform, "打开素材缓存文件夹", new Vector2(0f, y - 2f), new Vector2(360f, 32f), () => SetStatus(SpliceService.OpenFolder()), IconKind.Library);
		y -= 40f;
		Text note = CreateText(_splicePage.transform, "自动带上装饰与文字装饰、引用的图片素材和事件标签；素材会复制进当前谱面文件夹，重名自动避开。", 11, MutedColor, (TextAnchor)4);
		note.rectTransform.sizeDelta = new Vector2(372f, 40f);
		note.rectTransform.anchoredPosition = new Vector2(0f, y - 8f);
		RefreshSpliceRows();
	}

	private void RefreshSpliceRows()
	{
		if (_spliceRows[0] == null) return;
		var clips = SpliceService.Clips;
		int sel = SpliceService.SelectedIndex;
		for (int i = 0; i < _spliceRows.Length; i++)
		{
			GameObject row = _spliceRows[i];
			if (i < clips.Count)
			{
				row.SetActive(true);
				Text t = row.GetComponentInChildren<Text>();
				if (t != null) t.text = (i == sel ? "▶ " : "") + SpliceService.RowText(i);
			}
			else
			{
				row.SetActive(false);
			}
		}
	}

	private void SelectSpliceRow(int row)
	{
		SetStatus(SpliceService.SelectClip(row));
		RefreshSpliceRows();
	}

	private void DeleteSpliceRow()
	{
		SetStatus(SpliceService.DeleteSelected());
		RefreshSpliceRows();
	}

	private void ClearSpliceRows()
	{
		SetStatus(SpliceService.ClearAll());
		RefreshSpliceRows();
	}

	private void CopySplice()
	{
		SetStatus(SpliceService.CopySelection());
		RefreshSpliceRows();
	}

	private void PasteSplice()
	{
		SetStatus(SpliceService.PasteAfterSelection());
	}

	private void BuildBackupPage()
	{
		Text hint = CreateText(_backupPage.transform, "异常退出靠临时快照 · 正式备份永不自动删除 · 原稿一键回滚不写回文件", 12, MutedColor, (TextAnchor)4);
		hint.rectTransform.sizeDelta = new Vector2(380f, 18f);
		hint.rectTransform.anchoredPosition = new Vector2(0f, 14f);
		float y = -4f;
		AddNumberRow(_backupPage.transform, "过期(分钟)", BackupSettings.Current.expireMinutes, 1f, 999f, v => { BackupSettings.Current.expireMinutes = Mathf.RoundToInt(v); SaveBackup(); }, ref y, true);
		AddNumberRow(_backupPage.transform, "周期(分钟)", BackupSettings.Current.autoIntervalMinutes, 1f, 999f, v => { BackupSettings.Current.autoIntervalMinutes = Mathf.RoundToInt(v); SaveBackup(); }, ref y, true);
		AddNumberRow(_backupPage.transform, "事件阈值", BackupSettings.Current.eventChangeThreshold, 1f, 999f, v => { BackupSettings.Current.eventChangeThreshold = Mathf.RoundToInt(v); SaveBackup(); }, ref y, true);
		AddNumberRow(_backupPage.transform, "轨道阈值", BackupSettings.Current.trackChangeThreshold, 1f, 999f, v => { BackupSettings.Current.trackChangeThreshold = Mathf.RoundToInt(v); SaveBackup(); }, ref y, true);
		CreateButton(_backupPage.transform, "手动临时备份", new Vector2(0f, y - 4f), new Vector2(360f, 38f), ManualBackup);
		CreateButton(_backupPage.transform, "临时转正式", new Vector2(0f, y - 50f), new Vector2(360f, 38f), PromoteBackup);
		CreateButton(_backupPage.transform, "回滚到原稿", new Vector2(0f, y - 96f), new Vector2(360f, 38f), RestoreOriginal);
		CreateButton(_backupPage.transform, "打开备份目录", new Vector2(0f, y - 142f), new Vector2(360f, 34f), OpenBackupFolder);
	}

	private void BuildHistoryPage()
	{
		Text hint = CreateText(_historyPage.transform, "主菜单初始砖块显示此列表 · 离开隐藏 · 返回重现", 12, MutedColor, (TextAnchor)4);
		hint.rectTransform.sizeDelta = new Vector2(380f, 18f);
		hint.rectTransform.anchoredPosition = new Vector2(0f, 14f);
		float y = -8f;
		for (int i = 0; i < _historyRows.Length; i++)
		{
			Text row = CreateText(_historyPage.transform, "", 14, Color.white, (TextAnchor)3);
			row.rectTransform.sizeDelta = new Vector2(270f, 32f);
			row.rectTransform.anchoredPosition = new Vector2(-45f, y);
			_historyRows[i] = row;
			GameObject btn = CreateButton(_historyPage.transform, "进入", new Vector2(145f, y), new Vector2(80f, 30f), () => { }, IconKind.None);
			int index = i;
			btn.GetComponent<Button>().onClick.AddListener(() => EnterHistory(index));
			_historyButtons[i] = btn.GetComponent<Button>();
			y -= 42f;
		}
		CreateButton(_historyPage.transform, "刷新", new Vector2(-90f, y - 4f), new Vector2(170f, 34f), RefreshHistoryRows);
		CreateButton(_historyPage.transform, "清空记录", new Vector2(90f, y - 4f), new Vector2(170f, 34f), () => { HistoryService.Clear(); RefreshHistoryRows(); SetStatus("历史记录已清空"); });
	}

	private Text AddToggleRow(Transform parent, string label, Func<bool> getter, ref float y, Action action)
	{
		Text l = CreateText(parent, label, 15, MutedColor, (TextAnchor)3);
		l.rectTransform.sizeDelta = new Vector2(150f, 34f);
		l.rectTransform.anchoredPosition = new Vector2(-105f, y);
		GameObject b = CreateButton(parent, getter() ? "开" : "关", new Vector2(100f, y), new Vector2(180f, 34f), () => { }, IconKind.None);
		Text valueText = b.GetComponentInChildren<Text>();
		b.GetComponent<Button>().onClick.AddListener(() =>
		{
			action();
			valueText.text = getter() ? "开" : "关";
		});
		y -= 47f;
		return valueText;
	}

	private void AddNumberRow(Transform parent, string label, float value, float min, float max, Action<float> onChanged, ref float y, bool integer = false)
	{
		Text l = CreateText(parent, label, 15, MutedColor, (TextAnchor)3);
		l.rectTransform.sizeDelta = new Vector2(150f, 34f);
		l.rectTransform.anchoredPosition = new Vector2(-105f, y);
		InputField input = CreateInput(parent, integer ? Mathf.RoundToInt(value).ToString() : value.ToString("F1"));
		((Component)input).GetComponent<RectTransform>().anchoredPosition = new Vector2(90f, y);
		input.onEndEdit.AddListener((UnityAction<string>)(text =>
		{
			float parsed;
			if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
			{
				parsed = Mathf.Clamp(parsed, min, max);
				onChanged(parsed);
				input.text = integer ? Mathf.RoundToInt(parsed).ToString() : parsed.ToString("F1");
				SetStatus("已生效");
			}
			else input.text = integer ? Mathf.RoundToInt(value).ToString() : value.ToString("F1");
		}));
		y -= 47f;
	}

	private void SaveMore()
	{
		MoreSettings.Current.Save();
		MoreSettings.Reload();
	}

	private void SaveBackup()
	{
		BackupSettings.Current.Save();
		BackupSettings.Reload();
	}

	private void ToggleMoreInfo() { MoreSettings.Current.infoEnabled = !MoreSettings.Current.infoEnabled; SaveMore(); SetStatus("砖块信息 " + (MoreSettings.Current.infoEnabled ? "开" : "关")); }
	private void ToggleMoreDrag() { MoreSettings.Current.rightDragEnabled = !MoreSettings.Current.rightDragEnabled; SaveMore(); SetStatus("右键旋转 " + (MoreSettings.Current.rightDragEnabled ? "开" : "关")); }

	private void RestoreAllDefaults()
	{
		MoreSettings.Reset();
		BackupSettings.Reset();
		HistorySettings.Reset();
		SetStatus("设置已还原为默认值");
	}

	private void ManualBackup()
	{
		try
		{
			if (scnEditor.instance == null) { SetStatus("请先进入编辑器"); return; }
			ChangeTracker.ManualTempBackup(scnEditor.instance, ADOBase.levelPath);
			SetStatus("已手动临时备份");
		}
		catch (Exception ex) { SetStatus("备份失败: " + ex.Message); }
	}

	private void PromoteBackup()
	{
		try
		{
			string msg;
			bool ok = BackupService.PromoteToPermanent(ADOBase.levelPath, out msg);
			SetStatus(ok ? "已转为正式备份" : msg);
		}
		catch (Exception ex) { SetStatus("转正失败: " + ex.Message); }
	}

	private void RestoreOriginal()
	{
		try
		{
			scnEditor ed = scnEditor.instance;
			if (ed == null) { SetStatus("请先进入编辑器"); return; }
			string file = BackupService.GetOriginalFile(ADOBase.levelPath);
			if (string.IsNullOrEmpty(file)) { SetStatus("该关卡还没有原稿"); return; }
			string msg;
			bool ok = ReflectionUtil.Restore(ed, BackupService.ReadContent(file), out msg);
			SetStatus(ok ? "已回滚到原稿（未写回文件）" : msg);
		}
		catch (Exception ex) { SetStatus("回滚失败: " + ex.Message); }
	}

	private void OpenBackupFolder()
	{
		try { Process.Start(BackupService.BackupRoot); SetStatus("已打开备份目录"); }
		catch (Exception ex) { SetStatus("打开失败: " + ex.Message); }
	}

	private void RefreshHistoryRows()
	{
		if (_historyRows == null) return;
		var records = HistoryService.Records;
		for (int i = 0; i < _historyRows.Length; i++)
		{
			bool has = i < records.Count;
			_historyRows[i].text = has ? records[i].Name + " · " + records[i].EditCount + "次" : "— 空 —";
			if (_historyButtons[i] != null) _historyButtons[i].gameObject.SetActive(has);
		}
	}

	private void EnterHistory(int index)
	{
		var records = HistoryService.Records;
		if (index < 0 || index >= records.Count) return;
		LevelRecord record = records[index];
		if (!HistoryService.Exists(record)) { SetStatus("关卡文件不存在"); return; }
		try
		{
			scnEditor.levelToOpenOnLoad = record.Path;
			GCS.sceneToLoad = "scnEditor";
			ADOBase.loader.LoadSceneWithTransition(WipeDirection.StartsFromRight, "scnEditor");
		}
		catch (Exception ex) { SetStatus("进入失败: " + ex.Message); }
	}

	private Text AddCycleRow(Transform parent, string label, ref float y, Action action)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		Text val = CreateText(parent, label, 15, MutedColor, (TextAnchor)3);
		((Graphic)val).rectTransform.sizeDelta = new Vector2(150f, 34f);
		((Graphic)val).rectTransform.anchoredPosition = new Vector2(-105f, y);
		GameObject val2 = CreateButton(parent, "", new Vector2(90f, y), new Vector2(200f, 34f), action);
		y -= 47f;
		return val2.GetComponentInChildren<Text>();
	}

	private InputField AddInputRow(Transform parent, string label, string value, ref float y)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		Text val = CreateText(parent, label, 15, MutedColor, (TextAnchor)3);
		((Graphic)val).rectTransform.sizeDelta = new Vector2(150f, 34f);
		((Graphic)val).rectTransform.anchoredPosition = new Vector2(-105f, y);
		InputField val2 = CreateInput(parent, value);
		((Component)val2).GetComponent<RectTransform>().anchoredPosition = new Vector2(90f, y);
		y -= 47f;
		return val2;
	}

	private InputField CreateInput(Transform parent, string value)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected Obj, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("Input", new Type[4]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(InputField),
			typeof(ModInputMarker)
		});
		val.transform.SetParent(parent, false);
		RectTransform component = val.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 1f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 1f);
		component.sizeDelta = new Vector2(200f, 36f);
		Image component2 = val.GetComponent<Image>();
		component2.sprite = _roundedSprite;
		component2.type = (Image.Type)1;
		((Graphic)component2).color = FieldColor;
		Text val3 = CreateText(val.transform, value, 16, Color.white, (TextAnchor)3);
		Stretch(((Graphic)val3).rectTransform, 9f, 3f, 9f, 3f);
		InputField component3 = val.GetComponent<InputField>();
		component3.textComponent = val3;
		component3.text = value;
		component3.caretColor = Color.white;
		return component3;
	}

	private Sprite LoadButtonSprite()
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Expected Obj, but got Unknown
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			string text = Path.Combine(Main.ModPath, "Magic.png");
			if (!File.Exists(text))
			{
				Main.Logger.Warning("Magic.png not found: " + text);
				return null;
			}
			_buttonTexture = new Texture2D(2, 2, (TextureFormat)4, false);
			byte[] imageBytes = File.ReadAllBytes(text);
			if (!(bool)typeof(ImageConversion).GetMethod("LoadImage", new System.Type[] { typeof(Texture2D), typeof(byte[]) }).Invoke(null, new object[] { _buttonTexture, imageBytes }))
			{
				return null;
			}
			((Object)_buttonTexture).name = "MagicShapeStandaloneIcon";
			((Texture)_buttonTexture).filterMode = (FilterMode)1;
			_buttonSprite = Sprite.Create(_buttonTexture, new Rect(0f, 0f, (float)((Texture)_buttonTexture).width, (float)((Texture)_buttonTexture).height), new Vector2(0.5f, 0.5f), 100f);
			return _buttonSprite;
		}
		catch (Exception ex)
		{
			Main.Logger.Error("Failed to load Magic.png: " + ex);
			return null;
		}
	}

	private GameObject CreateButton(Transform parent, string label, Vector2 position, Vector2 size, Action action, IconKind icon = IconKind.None, bool primary = false)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Expected Obj, but got Unknown
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Expected Obj, but got Unknown
		GameObject val = new GameObject("Button", new Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(Button)
		});
		val.transform.SetParent(parent, false);
		RectTransform component = val.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 1f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 1f);
		component.sizeDelta = size;
		component.anchoredPosition = position;
		Image component2 = val.GetComponent<Image>();
		component2.sprite = _roundedSprite;
		component2.type = (Image.Type)1;
		((Graphic)component2).color = (primary ? AccentColor : SurfaceColor);
		Stretch(((Graphic)CreateText(val.transform, label, 15, (Color)(primary ? new Color(0.08f, 0.07f, 0.04f) : Color.white), (TextAnchor)4)).rectTransform, (icon == IconKind.None) ? 8 : 34, 2f, 8f, 2f);
		if (icon != IconKind.None)
		{
			CreateIcon(val.transform, icon, new Vector2(18f, 18f), new Vector2(17f, 0f), (Color)(primary ? new Color(0.08f, 0.07f, 0.04f) : AccentColor));
		}
		Button component3 = val.GetComponent<Button>();
		ColorBlock colors = ((Selectable)component3).colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = (primary ? new Color(1f, 0.83f, 0.48f) : new Color(1.18f, 1.18f, 1.18f));
		colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
		colors.fadeDuration = 0.08f;
		((Selectable)component3).colors = colors;
		((UnityEvent)component3.onClick).AddListener((UnityAction)(() =>
		{
			action();
		}));
		return val;
	}

	private Text CreateText(Transform parent, string value, int size, Color color, TextAnchor anchor)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("Text", new Type[2]
		{
			typeof(RectTransform),
			typeof(Text)
		});
		val.transform.SetParent(parent, false);
		RectTransform component = val.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 1f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 1f);
		component.sizeDelta = new Vector2(360f, 30f);
		Text component2 = val.GetComponent<Text>();
		component2.font = _font;
		component2.text = value;
		component2.fontSize = size;
		((Graphic)component2).color = color;
		component2.alignment = anchor;
		component2.fontStyle = (FontStyle)0;
		return component2;
	}

	private void TogglePanel()
	{
		_visible = !_visible;
		_panel.SetActive(_visible);
		if (_visible)
		{
			PositionPanel();
		}
	}

	private void PositionPanel()
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)_panel == (Object)null) && !((Object)(object)_buttonRect == (Object)null))
		{
			RectTransform component = _panel.GetComponent<RectTransform>();
			RectTransform component2 = _root.GetComponent<RectTransform>();
			Vector2 val = _buttonRect.anchoredPosition + new Vector2(38f, 0f);
			Rect rect = component2.rect;
			float num = rect.width - component.sizeDelta.x - 8f;
			rect = component2.rect;
			float num2 = Mathf.Max(0f, rect.height * 0.5f - component.sizeDelta.y * 0.5f - 8f);
			val.x = Mathf.Clamp(val.x, 8f, Mathf.Max(8f, num));
			val.y = Mathf.Clamp(val.y, 0f - num2, num2);
			component.anchoredPosition = val;
		}
	}

	private void HideAllPages()
	{
		if (_multiplyPage != null) _multiplyPage.SetActive(false);
		if (_createPage != null) _createPage.SetActive(false);
		if (_presetPage != null) _presetPage.SetActive(false);
		if (_morePage != null) _morePage.SetActive(false);
		if (_splicePage != null) _splicePage.SetActive(false);
		if (_backupPage != null) _backupPage.SetActive(false);
		if (_historyPage != null) _historyPage.SetActive(false);
	}

	private void ShowMultiplyPage()
	{
		DisablePreview();
		HideAllPages();
		_multiplyPage.SetActive(true);
		SetActiveTab(0);
		SetStatus("");
	}

	private void ShowCreatePage()
	{
		HideAllPages();
		_createPage.SetActive(true);
		SetActiveTab(1);
		ReadSelection();
	}

	private void ShowPresetPage()
	{
		DisablePreview();
		HideAllPages();
		_presetPage.SetActive(true);
		SetActiveTab(2);
		PresetService.Load(force: true);
		RefreshPresetRows();
		SetStatus("选择轨道后可以保存为预设。");
	}

	private void ShowMorePage()
	{
		DisablePreview();
		HideAllPages();
		_morePage.SetActive(true);
		SetActiveTab(4);
		SetStatus("修改后自动立即生效。");
	}

	private void ShowSplicePage()
	{
		DisablePreview();
		HideAllPages();
		_splicePage.SetActive(true);
		SetActiveTab(3);
		RefreshSpliceRows();
		SetStatus(SpliceService.Summary());
	}

	private void ShowBackupPage()
	{
		DisablePreview();
		HideAllPages();
		_backupPage.SetActive(true);
		SetActiveTab(5);
		SetStatus("备份参数修改后自动立即生效。");
	}

	private void ShowHistoryPage()
	{
		DisablePreview();
		HideAllPages();
		_historyPage.SetActive(true);
		SetActiveTab(6);
		RefreshHistoryRows();
		SetStatus("历史记录在主菜单初始砖块处也会显示。");
	}

	private void CycleMode()
	{
		_mode = ((_mode == MagicShapeCore.MultiplyType.Bpm) ? MagicShapeCore.MultiplyType.Multiplier : MagicShapeCore.MultiplyType.Bpm);
		RefreshLabels();
	}

	private void CycleOutput()
	{
		_output = ((_output == MagicShapeCore.MultiplyType.Bpm) ? MagicShapeCore.MultiplyType.Multiplier : MagicShapeCore.MultiplyType.Bpm);
		RefreshLabels();
	}

	private void CycleDirection()
	{
		_direction = (MagicShapeCore.AngleMode)((int)(_direction + 1) % 3);
		RefreshLabels();
	}

	private void CycleOrder()
	{
		_order = ((_order == MagicShapeCore.EventOrder.SetSpeed) ? MagicShapeCore.EventOrder.Twirl : MagicShapeCore.EventOrder.SetSpeed);
		RefreshLabels();
	}

	private void ToggleShape()
	{
		_changeShape = !_changeShape;
		RefreshLabels();
	}

	private void CycleCorrection()
	{
		_correction = ((_correction == 0) ? (-1) : ((_correction == -1) ? 1 : 0));
		RefreshLabels();
	}

	private void ToggleInverse()
	{
		_inverse = !_inverse;
		RefreshLabels();
		RefreshPreview();
	}

	private void ToggleFollowEnd()
	{
		_followEnd = !_followEnd;
		RefreshLabels();
		RefreshPreview();
	}

	private void TogglePreview()
	{
		_preview = !_preview;
		RefreshLabels();
		RefreshPreview();
	}

	private void RefreshLabels()
	{
		if ((Object)(object)_modeText != (Object)null)
		{
			_modeText.text = ((_mode == MagicShapeCore.MultiplyType.Bpm) ? "BPM" : "倍频器");
		}
		if ((Object)(object)_outputText != (Object)null)
		{
			_outputText.text = ((_output == MagicShapeCore.MultiplyType.Bpm) ? "BPM" : "倍频器");
		}
		if ((Object)(object)_directionText != (Object)null)
		{
			Text val = _directionText;
			string text;
			if (_direction != MagicShapeCore.AngleMode.None)
			{
				text = ((_direction == MagicShapeCore.AngleMode.Internal) ? "内旋" : "外旋");
			}
			else
			{
				text = "关闭";
			}
			((Text)val).text = text;
		}
		if ((Object)(object)_orderText != (Object)null)
		{
			_orderText.text = ((_order == MagicShapeCore.EventOrder.SetSpeed) ? "设定速度优先" : "旋转优先");
		}
		if ((Object)(object)_shapeText != (Object)null)
		{
			_shapeText.text = (_changeShape ? "开启" : "关闭");
		}
		if ((Object)(object)_correctionText != (Object)null)
		{
			_correctionText.text = ((_correction == 0) ? "关闭" : _correction.ToString(CultureInfo.InvariantCulture));
		}
		if ((Object)(object)_inverseText != (Object)null)
		{
			_inverseText.text = (_inverse ? "开启" : "关闭");
		}
		if ((Object)(object)_previewText != (Object)null)
		{
			_previewText.text = (_preview ? "开启" : "关闭");
		}
		if ((Object)(object)_followEndText != (Object)null)
		{
			_followEndText.text = (_followEnd ? "开启" : "关闭");
		}
	}

	private void ExecuteMultiply()
	{
		double result2;
		if (!double.TryParse(_bpm.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || result <= 0.0)
		{
			SetStatus("BPM 必须是大于 0 的数字。");
		}
		else if (!double.TryParse(_multiplier.text, NumberStyles.Float, CultureInfo.InvariantCulture, out result2) || result2 <= 0.0)
		{
			SetStatus("倍频器必须是大于 0 的数字。");
		}
		else
		{
			SetStatus(MagicShapeCore.Multiply(_mode, result, result2, _output, _direction, _order, _changeShape, (_correction == 0) ? ((int?)null) : new int?(_correction)));
		}
	}

	private void ReadSelection()
	{
		if (MagicShapeCore.TryGetSelectionRange(out var start, out var end))
		{
			_start.text = start.ToString(CultureInfo.InvariantCulture);
			_end.text = end.ToString(CultureInfo.InvariantCulture);
			SetStatus("已读取当前选区。");
			RefreshPreview();
		}
		else
		{
			SetStatus("请至少选中两个格子。");
		}
	}

	private void ExecuteCreate()
	{
		SyncFollowedEnd();
		if (!int.TryParse(_start.text, out var result) || !int.TryParse(_end.text, out var result2) || !int.TryParse(_vertices.text, out var result3))
		{
			SetStatus("起始格、结束格和顶点数必须是整数。");
			return;
		}
		SetStatus(MagicShapeCore.CreateShape(result, result2, result3, _inverse));
		_preview = false;
		RefreshLabels();
	}

	private void RefreshPreview()
	{
		if (!_preview)
		{
			PreviewManager.Disable();
			return;
		}
		SyncFollowedEnd();
		if (!int.TryParse(_start.text, out var result) || !int.TryParse(_end.text, out var result2) || !int.TryParse(_vertices.text, out var result3) || result3 < 2)
		{
			PreviewManager.Disable();
			SetStatus("预览参数无效。");
		}
		else
		{
			SetStatus(PreviewManager.Enable(result, result2, result3, _inverse, _followEnd));
		}
	}

	private void SyncFollowedEnd()
	{
		if (_followEnd && !((Object)(object)_end == (Object)null) && !((Object)(object)ADOBase.lm == (Object)null) && ADOBase.lm.listFloors != null && ADOBase.lm.listFloors.Count != 0)
		{
			string text = (ADOBase.lm.listFloors.Count - 1).ToString(CultureInfo.InvariantCulture);
			if (_end.text != text)
			{
				_end.text = text;
			}
		}
	}

	private void DisablePreview()
	{
		_preview = false;
		PreviewManager.Disable();
		RefreshLabels();
	}

	private void AddPreset()
	{
		string status = PresetService.AddFromSelection(_presetName.text, out var index);
		if (index >= 0)
		{
			_selectedPreset = index;
			_presetPageIndex = index / _presetRows.Length;
			_presetName.text = "";
		}
		RefreshPresetRows();
		SetStatus(status);
	}

	private void OpenPresetFolder()
	{
		SetStatus(PresetService.OpenFolder());
	}

	private void SelectPreset(int row)
	{
		int num = _presetPageIndex * _presetRows.Length + row;
		if (num < PresetService.Presets.Count)
		{
			_selectedPreset = num;
			RefreshPresetRows();
			SetStatus("已选择：" + PresetService.Presets[num].Name);
		}
	}

	private void ApplyPreset()
	{
		if (_selectedPreset < 0 || _selectedPreset >= PresetService.Presets.Count)
		{
			SetStatus("请先从列表中选择一个预设。");
		}
		else
		{
			SetStatus(PresetService.Apply(_selectedPreset));
		}
	}

	private void DeletePreset()
	{
		if (_selectedPreset < 0 || _selectedPreset >= PresetService.Presets.Count)
		{
			SetStatus("请先从列表中选择要删除的预设。");
			return;
		}
		string name = PresetService.Presets[_selectedPreset].Name;
		PresetService.Delete(_selectedPreset);
		_selectedPreset = -1;
		int num = Mathf.Max(0, (PresetService.Presets.Count - 1) / _presetRows.Length);
		_presetPageIndex = Mathf.Min(_presetPageIndex, num);
		RefreshPresetRows();
		SetStatus("已删除预设：" + name);
	}

	private void PreviousPresetPage()
	{
		_presetPageIndex = Mathf.Max(0, _presetPageIndex - 1);
		RefreshPresetRows();
	}

	private void NextPresetPage()
	{
		int num = Mathf.Max(0, (PresetService.Presets.Count - 1) / _presetRows.Length);
		_presetPageIndex = Mathf.Min(num, _presetPageIndex + 1);
		RefreshPresetRows();
	}

	private void RefreshPresetRows()
	{
		if ((Object)(object)_presetRows[0] == (Object)null)
		{
			return;
		}
		for (int i = 0; i < _presetRows.Length; i++)
		{
			int num = _presetPageIndex * _presetRows.Length + i;
			GameObject val = _presetRows[i];
			Text componentInChildren = val.GetComponentInChildren<Text>();
			if (num < PresetService.Presets.Count)
			{
				PresetService.TrackPreset trackPreset = PresetService.Presets[num];
				val.SetActive(true);
				int num2 = trackPreset.Events?.Count ?? 0;
				componentInChildren.text = string.Format("{0}{1}  ({2} 格 / {3} 效果)", (num == _selectedPreset) ? "▶ " : "", trackPreset.Name, trackPreset.Angles.Count, num2);
			}
			else
			{
				val.SetActive(false);
			}
		}
	}

	private void SetStatus(string value)
	{
		if ((Object)(object)_status != (Object)null)
		{
			_status.text = value;
		}
	}

	private GameObject CreateTabButton(Transform parent, string label, IconKind icon, float x, Action action, float width = 124f)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Expected Obj, but got Unknown
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Expected Obj, but got Unknown
		GameObject val = new GameObject("Tab", new Type[3]
		{
			typeof(RectTransform),
			typeof(Image),
			typeof(Button)
		});
		val.transform.SetParent(parent, false);
		RectTransform component = val.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 0.5f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 0.5f);
		component.sizeDelta = new Vector2(width, 34f);
		component.anchoredPosition = new Vector2(x, 0f);
		Image component2 = val.GetComponent<Image>();
		component2.sprite = _roundedSprite;
		component2.type = (Image.Type)1;
		((Graphic)component2).color = Color.clear;
		bool compact = width < 100f;
		if (!compact) CreateIcon(val.transform, icon, new Vector2(17f, 17f), new Vector2(21f, 0f), MutedColor);
		Stretch(((Graphic)CreateText(val.transform, label, compact ? 12 : 14, MutedColor, (TextAnchor)4)).rectTransform, compact ? 2f : 35f, 1f, 2f, 1f);
		((UnityEvent)val.GetComponent<Button>().onClick).AddListener((UnityAction)(() =>
		{
			action();
		}));
		return val;
	}

	private void SetActiveTab(int index)
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		_activeTab = index;
		for (int i = 0; i < _tabButtons.Length; i++)
		{
			if (!((Object)(object)_tabButtons[i] == (Object)null))
			{
				bool flag = i == index;
				((Graphic)_tabButtons[i].GetComponent<Image>()).color = (Color)(flag ? new Color(0.19f, 0.17f, 0.12f, 1f) : Color.clear);
				Text[] componentsInChildren = _tabButtons[i].GetComponentsInChildren<Text>();
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					((Graphic)componentsInChildren[j]).color = (flag ? Color.white : MutedColor);
				}
				Image[] componentsInChildren2 = _tabButtons[i].GetComponentsInChildren<Image>();
				for (int k = 1; k < componentsInChildren2.Length; k++)
				{
					((Graphic)componentsInChildren2[k]).color = (flag ? AccentColor : MutedColor);
				}
			}
		}
	}

	private void CreateIcon(Transform parent, IconKind kind, Vector2 size, Vector2 position, Color color)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject("Icon", new Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		val.transform.SetParent(parent, false);
		RectTransform component = val.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0f, 0.5f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 0.5f);
		component.sizeDelta = size;
		component.anchoredPosition = position;
		Image component2 = val.GetComponent<Image>();
		component2.sprite = CreateIconSprite(kind);
		((Graphic)component2).color = color;
		component2.preserveAspect = true;
		((Graphic)component2).raycastTarget = false;
	}

	private Sprite CreateRoundedSprite()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected Obj, but got Unknown
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(48, 48, (TextureFormat)4, false);
		((Object)val).name = "MagicShapeRoundedUI";
		((Texture)val).wrapMode = (TextureWrapMode)1;
		for (int i = 0; i < 48; i++)
		{
			for (int j = 0; j < 48; j++)
			{
				float num = Mathf.Max(0f, 11f - (float)Mathf.Min(j, 47 - j));
				float num2 = Mathf.Max(0f, 11f - (float)Mathf.Min(i, 47 - i));
				float num3 = ((num * num + num2 * num2 <= 121f) ? 1f : 0f);
				val.SetPixel(j, i, new Color(1f, 1f, 1f, num3));
			}
		}
		val.Apply();
		Sprite val2 = Sprite.Create(val, new Rect(0f, 0f, 48f, 48f), new Vector2(0.5f, 0.5f), 100f, 0u, (SpriteMeshType)0, new Vector4(12f, 12f, 12f, 12f));
		_generatedAssets.Add((Object)(object)val);
		_generatedAssets.Add((Object)(object)val2);
		return val2;
	}

	private Sprite CreateIconSprite(IconKind kind)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		Texture2D texture = new Texture2D(32, 32, (TextureFormat)4, false);
		((Object)texture).name = "MagicShapeIcon_" + kind;
		Color val = new Color(1f, 1f, 1f, 0f);
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				texture.SetPixel(j, i, val);
			}
		}
		switch (kind)
		{
		case IconKind.Multiply:
			Line(7, 8, 25, 24);
			Line(25, 8, 7, 24);
			Line(20, 8, 25, 8);
			Line(25, 8, 25, 13);
			Line(7, 19, 7, 24);
			Line(7, 24, 12, 24);
			break;
		case IconKind.Shape:
			Line(16, 4, 27, 24);
			Line(27, 24, 5, 24);
			Line(5, 24, 16, 4);
			Line(5, 8, 27, 8);
			Line(27, 8, 16, 28);
			Line(16, 28, 5, 8);
			break;
		case IconKind.Library:
			Line(6, 7, 26, 7);
			Line(6, 7, 6, 25);
			Line(26, 7, 26, 25);
			Line(6, 25, 26, 25);
			Line(12, 8, 12, 24);
			Line(20, 8, 20, 24);
			break;
		case IconKind.Selection:
			Line(6, 10, 6, 6);
			Line(6, 6, 10, 6);
			Line(22, 6, 26, 6);
			Line(26, 6, 26, 10);
			Line(6, 22, 6, 26);
			Line(6, 26, 10, 26);
			Line(22, 26, 26, 26);
			Line(26, 26, 26, 22);
			break;
		case IconKind.Add:
			Line(16, 6, 16, 26);
			Line(6, 16, 26, 16);
			break;
		case IconKind.Insert:
			Line(5, 16, 22, 16);
			Line(17, 10, 23, 16);
			Line(23, 16, 17, 22);
			Line(26, 7, 26, 25);
			break;
		case IconKind.Delete:
			Line(9, 10, 23, 10);
			Line(12, 7, 20, 7);
			Line(11, 11, 12, 26);
			Line(21, 11, 20, 26);
			Line(12, 26, 20, 26);
			break;
		case IconKind.Previous:
			Line(21, 7, 11, 16);
			Line(11, 16, 21, 25);
			break;
		case IconKind.Next:
			Line(11, 7, 21, 16);
			Line(21, 16, 11, 25);
			break;
		}
		texture.Apply();
		((Texture)texture).filterMode = (FilterMode)1;
		Sprite val2 = Sprite.Create(texture, new Rect(0f, 0f, 32f, 32f), new Vector2(0.5f, 0.5f), 100f);
		_generatedAssets.Add((Object)(object)texture);
		_generatedAssets.Add((Object)(object)val2);
		return val2;
		void Line(int x0, int y0, int x1, int y1, int thickness = 2)
		{
			int num = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
			for (int k = 0; k <= num; k++)
			{
				float num2 = ((num == 0) ? 0f : ((float)k / (float)num));
				Pixel(Mathf.RoundToInt(Mathf.Lerp((float)x0, (float)x1, num2)), Mathf.RoundToInt(Mathf.Lerp((float)y0, (float)y1, num2)), thickness);
			}
		}
		void Pixel(int x, int y, int thickness = 2)
		{
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			for (int k = -thickness; k <= thickness; k++)
			{
				for (int l = -thickness; l <= thickness; l++)
				{
					if (x + l >= 0 && x + l < 32 && y + k >= 0 && y + k < 32 && l * l + k * k <= thickness * thickness)
					{
						texture.SetPixel(x + l, y + k, Color.white);
					}
				}
			}
		}
	}

	private static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.offsetMin = new Vector2(left, bottom);
		rect.offsetMax = new Vector2(0f - right, 0f - top);
	}

	static PopupBehaviour()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
	}
}
