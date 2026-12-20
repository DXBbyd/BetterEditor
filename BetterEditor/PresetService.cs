using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using ADOFAI;
using GDMiniJSON;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterEditor;

public static class PresetService
{
	[Serializable]
	public sealed class TrackPreset
	{
		public string Name = "";

		public List<float> Angles = new List<float>();

		public List<PresetEvent> Events = new List<PresetEvent>();

		[NonSerialized]
		public string StoragePath = "";
	}

	[Serializable]
	public sealed class PresetEvent
	{
		public string Encoded = "";
	}

	public static readonly List<TrackPreset> Presets = new List<TrackPreset>();

	private static bool _loaded;

	private static string PresetsDirectory => Path.Combine(Main.ModPath, "Presets");

	private static string LegacyFilePath => Path.Combine(Main.ModPath, "Presets.json");

	public static void Load(bool force = false)
	{
		if (_loaded && !force)
		{
			return;
		}
		_loaded = true;
		Presets.Clear();
		try
		{
			Directory.CreateDirectory(PresetsDirectory);
			MigrateLegacyFile();
			foreach (string item in Directory.GetFiles(PresetsDirectory, "*.mspreset").OrderBy((string path) => path, StringComparer.OrdinalIgnoreCase))
			{
				try
				{
					TrackPreset trackPreset = ReadPreset(item);
					if (trackPreset != null)
					{
						Presets.Add(trackPreset);
					}
				}
				catch (Exception ex)
				{
					Main.Logger.Error("Failed to load preset file '" + item + "': " + ex);
				}
			}
		}
		catch (Exception ex2)
		{
			Main.Logger.Error("Failed to load presets: " + ex2);
		}
	}

	public static string AddFromSelection(string requestedName, out int index)
	{
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Expected Obj, but got Unknown
		index = -1;
		Load();
		scnEditor instance = scnEditor.instance;
		if ((Object)(object)instance == (Object)null || (Object)(object)scrLevelMaker.instance == (Object)null)
		{
			return "请先进入关卡编辑器。";
		}
		if (instance.levelData.isOldLevel)
		{
			return "轨道预设只支持角度数据格式的关卡。";
		}
		List<scrFloor> list = instance.selectedFloors?.Where((scrFloor f) => (Object)(object)f != (Object)null).OrderBy((scrFloor f) => f.seqID).ToList();
		if (list == null || list.Count == 0)
		{
			return "请先选中一段轨道。";
		}
		int first = list[0].seqID;
		int last = list[list.Count - 1].seqID;
		List<scrFloor> listFloors = scrLevelMaker.instance.listFloors;
		List<float> list2 = new List<float>();
		for (int num = first; num <= last && num < listFloors.Count; num++)
		{
			list2.Add(listFloors[num].floatDirection);
		}
		if (list2.Count == 0)
		{
			return "选区中没有可保存的轨道。";
		}
		List<PresetEvent> list3 = new List<PresetEvent>();
		foreach (LevelEvent item in from LevelEvent e in (IEnumerable)instance.events
			where e != null && !e.isFake && !e.IsDecoration && e.floor >= first && e.floor <= last
			select e)
		{
			LevelEvent val = new LevelEvent(item.floor - first, item.eventType, item.info, item.GetData(), item.disabled, item.active, item.visible, item.locked);
			string encodedEvent = Json.Serialize((object)val.Encode(false));
			if (encodedEvent.Length >= 2 && encodedEvent[0] == '{' && encodedEvent[encodedEvent.Length - 1] == '}')
			{
				encodedEvent = encodedEvent.Substring(1, encodedEvent.Length - 2);
			}
			list3.Add(new PresetEvent
			{
				Encoded = encodedEvent
			});
		}
		string name = (string.IsNullOrWhiteSpace(requestedName) ? $"预设 {Presets.Count + 1}" : requestedName.Trim());
		TrackPreset trackPreset = new TrackPreset
		{
			Name = UniqueName(name),
			Angles = list2,
			Events = list3
		};
		trackPreset.StoragePath = CreateStoragePath(trackPreset.Name);
		WritePreset(trackPreset);
		Presets.Add(trackPreset);
		Presets.Sort((TrackPreset a, TrackPreset b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
		index = Presets.IndexOf(trackPreset);
		return $"已保存预设：{Presets[index].Name}（{list3.Count} 个效果）";
	}

	public static string Apply(int index)
	{
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Expected Obj, but got Unknown
		Load();
		if (index < 0 || index >= Presets.Count)
		{
			return "预设不存在。";
		}
		scnEditor instance = scnEditor.instance;
		if ((Object)(object)instance == (Object)null || (Object)(object)scrLevelMaker.instance == (Object)null)
		{
			return "请先进入关卡编辑器。";
		}
		if (instance.levelData.isOldLevel)
		{
			return "轨道预设只支持角度数据格式的关卡。";
		}
		List<scrFloor> list = instance.selectedFloors?.Where((scrFloor f) => (Object)(object)f != (Object)null).OrderBy((scrFloor f) => f.seqID).ToList();
		if (list == null || list.Count == 0)
		{
			return "请选择插入位置的格子。";
		}
		try
		{
			Invoke(instance, "SaveState", true, true);
			int num = Mathf.Clamp(list[list.Count - 1].seqID, 0, instance.levelData.angleData.Count);
			TrackPreset trackPreset = Presets[index];
			Invoke(instance, "OffsetFloorIDsInEvents", num, trackPreset.Angles.Count);
			instance.levelData.angleData.InsertRange(num, trackPreset.Angles);
			int num2 = 0;
			foreach (PresetEvent item in trackPreset.Events ?? new List<PresetEvent>())
			{
				if (item != null && !string.IsNullOrWhiteSpace(item.Encoded) && Json.Deserialize("{" + item.Encoded + "}") is Dictionary<string, object> dictionary)
				{
					LevelEvent val = new LevelEvent(dictionary);
					val.floor = num + 1 + val.floor;
					instance.events.Add(val);
					num2++;
				}
			}
			instance.RemakePath(true, true);
			MarkUnsaved(instance);
			return $"已插入预设：{trackPreset.Name}（{num2} 个效果）";
		}
		catch (Exception ex)
		{
			Main.Logger.Error("Failed to apply preset: " + ex);
			return "插入预设失败，详情已写入 UMM 日志。";
		}
	}

	public static void Delete(int index)
	{
		Load();
		if (index >= 0 && index < Presets.Count)
		{
			string storagePath = Presets[index].StoragePath;
			Presets.RemoveAt(index);
			if (!string.IsNullOrEmpty(storagePath) && File.Exists(storagePath))
			{
				File.Delete(storagePath);
			}
		}
	}

	public static string OpenFolder()
	{
		try
		{
			Directory.CreateDirectory(PresetsDirectory);
			Process.Start("explorer.exe", PresetsDirectory);
			return "已打开预设文件夹。";
		}
		catch (Exception ex)
		{
			Main.Logger.Error("Failed to open presets folder: " + ex);
			return "无法打开预设文件夹。";
		}
	}

	private static string UniqueName(string name)
	{
		if (Presets.All((TrackPreset p) => !string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
		{
			return name;
		}
		int suffix;
		for (suffix = 2; Presets.Any((TrackPreset p) => string.Equals(p.Name, $"{name} ({suffix})", StringComparison.OrdinalIgnoreCase)); suffix++)
		{
		}
		return $"{name} ({suffix})";
	}

	private static TrackPreset ReadPreset(string path)
	{
		if (!(Json.Deserialize(File.ReadAllText(path, Encoding.UTF8)) is Dictionary<string, object> dictionary))
		{
			return null;
		}
		if (!dictionary.TryGetValue("name", out var value))
		{
			return null;
		}
		if (!dictionary.TryGetValue("angles", out var value2) || !(value2 is List<object> list))
		{
			return null;
		}
		TrackPreset trackPreset = new TrackPreset
		{
			Name = (value?.ToString() ?? Path.GetFileNameWithoutExtension(path)),
			StoragePath = path
		};
		foreach (object item in list)
		{
			trackPreset.Angles.Add(Convert.ToSingle(item));
		}
		if (dictionary.TryGetValue("events", out var value3) && value3 is List<object> list2)
		{
			foreach (object item2 in list2)
			{
				if (item2 != null)
				{
					trackPreset.Events.Add(new PresetEvent
					{
						Encoded = item2.ToString()
					});
				}
			}
		}
		if (trackPreset.Angles.Count <= 0)
		{
			return null;
		}
		return trackPreset;
	}

	private static void WritePreset(TrackPreset preset)
	{
		Directory.CreateDirectory(PresetsDirectory);
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			["format"] = "MagicShapePreset",
			["version"] = 1,
			["name"] = preset.Name,
			["angles"] = preset.Angles.Cast<object>().ToList(),
			["events"] = (preset.Events ?? new List<PresetEvent>()).Where((PresetEvent e) => e != null && !string.IsNullOrWhiteSpace(e.Encoded)).Select((Func<PresetEvent, object>)((PresetEvent e) => e.Encoded)).ToList()
		};
		File.WriteAllText(preset.StoragePath, Json.Serialize((object)dictionary), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
	}

	private static string CreateStoragePath(string name)
	{
		char[] invalid = Path.GetInvalidFileNameChars();
		string text = new string(name.Select((char c) => (!invalid.Contains(c)) ? c : '_').ToArray()).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			text = "Preset";
		}
		if (text.Length > 60)
		{
			text = text.Substring(0, 60);
		}
		string text2 = Path.Combine(PresetsDirectory, text + ".mspreset");
		int num = 2;
		while (File.Exists(text2))
		{
			text2 = Path.Combine(PresetsDirectory, $"{text} ({num++}).mspreset");
		}
		return text2;
	}

	private static void MigrateLegacyFile()
	{
		if (!File.Exists(LegacyFilePath))
		{
			return;
		}
		string path = LegacyFilePath + ".legacy";
		try
		{
			Dictionary<string, object> dictionary = Json.Deserialize(File.ReadAllText(LegacyFilePath, Encoding.UTF8)) as Dictionary<string, object>;
			int num = 0;
			if (dictionary != null && dictionary.TryGetValue("Presets", out var value) && value is List<object> source)
			{
				foreach (Dictionary<string, object> item in source.OfType<Dictionary<string, object>>())
				{
					if (!item.TryGetValue("Angles", out var value2) || !(value2 is List<object> list))
					{
						continue;
					}
					TrackPreset trackPreset = new TrackPreset
					{
						Name = ((!item.TryGetValue("Name", out var value3)) ? "迁移预设" : value3?.ToString())
					};
					foreach (object item2 in list)
					{
						trackPreset.Angles.Add(Convert.ToSingle(item2));
					}
					if (item.TryGetValue("Events", out var value4) && value4 is List<object> source2)
					{
						foreach (Dictionary<string, object> item3 in source2.OfType<Dictionary<string, object>>())
						{
							if (item3.TryGetValue("Encoded", out var value5) && value5 != null)
							{
								trackPreset.Events.Add(new PresetEvent
								{
									Encoded = value5.ToString()
								});
							}
						}
					}
					if (trackPreset.Angles.Count != 0)
					{
						trackPreset.Name = UniqueName(string.IsNullOrWhiteSpace(trackPreset.Name) ? "迁移预设" : trackPreset.Name);
						trackPreset.StoragePath = CreateStoragePath(trackPreset.Name);
						WritePreset(trackPreset);
						num++;
					}
				}
			}
			File.Move(LegacyFilePath, UniqueBackupPath(path));
			if (num > 0)
			{
				Main.Logger.Log($"Migrated {num} legacy presets.");
			}
		}
		catch (Exception ex)
		{
			Main.Logger.Error("Failed to migrate legacy presets: " + ex);
		}
	}

	private static string UniqueBackupPath(string path)
	{
		if (!File.Exists(path))
		{
			return path;
		}
		int num = 2;
		while (File.Exists(path + "." + num))
		{
			num++;
		}
		return path + "." + num;
	}

	private static object Invoke(object target, string name, params object[] args)
	{
		return target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo m) => m.Name == name && m.GetParameters().Length == args.Length)?.Invoke(target, args);
	}

	private static void MarkUnsaved(scnEditor editor)
	{
		((object)editor).GetType().GetField("unsavedChanges", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(editor, true);
	}
}
