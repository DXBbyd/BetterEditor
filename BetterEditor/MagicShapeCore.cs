using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using ADOFAI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterEditor;

public static class MagicShapeCore
{
	public enum MultiplyType
	{
		Bpm,
		Multiplier
	}

	public enum AngleMode
	{
		None,
		Internal,
		External
	}

	public enum EventOrder
	{
		SetSpeed,
		Twirl
	}

	private static readonly List<LevelEventType> ExceptionTypes = new List<LevelEventType>
	{
		(LevelEventType)44,
		(LevelEventType)48,
		(LevelEventType)33
	};

	private const string PathChars = "UoTEJpRAMCBYDVFZNxLWHQGq";

	public static string Multiply(MultiplyType mode, double bpm, double multiplier, MultiplyType outputType, AngleMode direction, EventOrder order, bool changeShape, int? angleCorrection)
	{
		try
		{
			scnEditor instance = scnEditor.instance;
			List<scrFloor> selection = GetSelection();
			if ((Object)(object)instance == (Object)null)
			{
				return "请先进入关卡编辑器。";
			}
			if (selection == null)
			{
				return "请至少选中两个连续格子。";
			}
			SaveState(instance);
			Tuple<int, Dictionary<string, object>> result;
			if (mode != MultiplyType.Bpm)
			{
				result = ((!changeShape) ? MultiplyWithMultiplier(multiplier, outputType, order, direction, selection) : MultiplyWithAngle(multiplier, angleCorrection, outputType, selection));
			}
			else
			{
				result = MultiplyWithBpm(bpm, outputType, order, direction, selection);
			}
			return ResultMessage(result);
		}
		catch (Exception ex)
		{
			Main.Logger.Error(ex.ToString());
			return "执行失败，详情已写入 UMM 日志。";
		}
	}

	public static string CreateShape(int start, int end, int vertices, bool inverse)
	{
		try
		{
			PreviewManager.Disable();
			scnEditor instance = scnEditor.instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)scrLevelMaker.instance == (Object)null)
			{
				return "请先进入关卡编辑器。";
			}
			if (instance.levelData.isOldLevel)
			{
				return "创建形状只支持角度数据格式的关卡。";
			}
			if (vertices < 2)
			{
				return "顶点数必须至少为 2。";
			}
			int count = scrLevelMaker.instance.listFloors.Count;
			start = Mathf.Clamp(start, 0, count - 1);
			end = Mathf.Clamp(end, 0, count - 1);
			if (start > end)
			{
				int num = end;
				end = start;
				start = num;
			}
			SaveState(instance);
			int num2 = ((!inverse) ? 1 : (-1));
			List<float> list = new List<float>();
			for (int i = 1; i < vertices; i++)
			{
				for (int j = start; j <= end; j++)
				{
					float num3 = ((j == 0) ? 0f : scrLevelMaker.instance.listFloors[j].floatDirection);
					list.Add((num3 == 999f) ? 999f : (num3 - 360f / (float)vertices * (float)i * (float)num2));
				}
			}
			instance.levelData.angleData.InsertRange(end, list);
			instance.RemakePath(true, true);
			MarkUnsaved(instance);
			return $"已创建 {vertices} 重形状，共插入 {list.Count} 个格子。";
		}
		catch (Exception ex)
		{
			Main.Logger.Error(ex.ToString());
			return "创建失败，详情已写入 UMM 日志。";
		}
	}

	public static bool TryGetSelectionRange(out int start, out int end)
	{
		start = (end = 0);
		List<scrFloor> selection = GetSelection();
		if (selection == null)
		{
			return false;
		}
		start = selection[0].seqID;
		end = selection[selection.Count - 1].seqID;
		return true;
	}

	private static List<scrFloor> GetSelection()
	{
		List<scrFloor> list = scnEditor.instance?.selectedFloors?.Where((scrFloor f) => (Object)(object)f != (Object)null).OrderBy((scrFloor f) => f.seqID).ToList();
		if (list == null || list.Count <= 1)
		{
			return null;
		}
		return list;
	}

	private static Tuple<int, Dictionary<string, object>> MultiplyWithBpm(double bpm, MultiplyType outputType, EventOrder order, AngleMode direction, List<scrFloor> floors)
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Invalid comparison between Unknown and I4
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Invalid comparison between Unknown and I4
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		scnEditor instance = scnEditor.instance;
		List<scrFloor> listFloors = scrLevelMaker.instance.listFloors;
		List<LevelEvent> list = new List<LevelEvent>();
		List<LevelEventType> list2 = new List<LevelEventType>();
		foreach (LevelEvent item in from LevelEvent e in (IEnumerable)instance.events
			where InRange(e, floors)
			select e)
		{
			if ((int)item.eventType == 1 || ((int)item.eventType == 2 && direction != AngleMode.None))
			{
				list.Add(item);
			}
			else if (ExceptionTypes.Contains(item.eventType) && !list2.Contains(item.eventType))
			{
				list2.Add(item.eventType);
			}
		}
		if (list2.Count > 0)
		{
			return Error(-3, "eventTypes", list2);
		}
		foreach (LevelEvent item2 in list)
		{
			((List<LevelEvent>)(object)instance.events).Remove(item2);
		}
		instance.ApplyEventsToFloors();
		ApplyDirection(direction, floors);
		instance.ApplyEventsToFloors();
		double num = instance.levelData.bpm * (GetFloor(floors[0].seqID - 1)?.speed ?? 1f);
		for (int num2 = floors[0].seqID; num2 <= floors[floors.Count - 1].seqID; num2++)
		{
			scrFloor val = listFloors[num2];
			if (!((Object)(object)val.nextfloor == (Object)null) && !val.midSpin)
			{
				double num3 = bpm * GetAngleLength(val) / 180.0;
				if (!(Math.Abs(num3 - num) <= 0.001))
				{
					AddSpeedEvent(instance, EventFloor(val), num3, num, outputType, order);
					num = num3;
				}
			}
		}
		Finish(instance);
		return Ok();
	}

	private static Tuple<int, Dictionary<string, object>> MultiplyWithMultiplier(double multiplier, MultiplyType outputType, EventOrder order, AngleMode direction, List<scrFloor> floors)
	{
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Invalid comparison between Unknown and I4
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Invalid comparison between Unknown and I4
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		scnEditor instance = scnEditor.instance;
		List<scrFloor> listFloors = scrLevelMaker.instance.listFloors;
		Dictionary<int, LevelEvent> dictionary = new Dictionary<int, LevelEvent>();
		List<LevelEvent> list = new List<LevelEvent>();
		List<LevelEventType> list2 = new List<LevelEventType>();
		foreach (LevelEvent item in from LevelEvent e in (IEnumerable)instance.events
			where InRange(e, floors)
			select e)
		{
			if ((int)item.eventType == 1)
			{
				dictionary[item.floor] = item;
			}
			else if ((int)item.eventType == 2 && direction != AngleMode.None)
			{
				list.Add(item);
			}
			else if (ExceptionTypes.Contains(item.eventType) && !list2.Contains(item.eventType))
			{
				list2.Add(item.eventType);
			}
		}
		if (list2.Count > 0)
		{
			return Error(-3, "eventTypes", list2);
		}
		foreach (LevelEvent item2 in list)
		{
			((List<LevelEvent>)(object)instance.events).Remove(item2);
		}
		instance.ApplyEventsToFloors();
		ApplyDirection(direction, floors);
		instance.ApplyEventsToFloors();
		double num = instance.levelData.bpm * (GetFloor(floors[0].seqID - 1)?.speed ?? 1f);
		for (int num2 = floors[0].seqID; num2 <= floors[floors.Count - 1].seqID; num2++)
		{
			scrFloor val = listFloors[num2];
			if ((Object)(object)val.nextfloor == (Object)null || val.midSpin)
			{
				continue;
			}
			double num3 = (double)(val.speed * instance.levelData.bpm) * multiplier;
			int num4 = EventFloor(val);
			dictionary.TryGetValue(num4, out var value);
			if (Math.Abs(num3 / num - 1.0) <= 1E-06)
			{
				if (value != null)
				{
					((List<LevelEvent>)(object)instance.events).Remove(value);
				}
				continue;
			}
			if (value != null)
			{
				((List<LevelEvent>)(object)instance.events).Remove(value);
			}
			AddSpeedEvent(instance, num4, num3, num, outputType, order, value);
			num = num3;
		}
		Finish(instance);
		return Ok();
	}

	private static Tuple<int, Dictionary<string, object>> MultiplyWithAngle(double multiplier, int? correction, MultiplyType outputType, List<scrFloor> floors)
	{
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Expected Obj, but got Unknown
		if (multiplier <= 0.0)
		{
			return Error(-6);
		}
		scnEditor instance = scnEditor.instance;
		List<scrFloor> listFloors = scrLevelMaker.instance.listFloors;
		List<LevelEventType> list = ((IEnumerable)instance.events).Cast<LevelEvent>().Where((LevelEvent e) =>
		{
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			return InRange(e, floors) && ExceptionTypes.Contains(e.eventType);
		}).Select((LevelEvent e) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return e.eventType;
		})
			.Distinct()
			.ToList();
		if (list.Count > 0)
		{
			return Error(-3, "eventTypes", list);
		}
		double num = 0.0;
		StringBuilder stringBuilder = new StringBuilder(instance.levelData.pathData);
		List<float> list2 = instance.levelData.angleData.ToList();
		for (int num2 = floors[0].seqID; num2 <= floors[floors.Count - 1].seqID - 1; num2++)
		{
			scrFloor val = listFloors[num2];
			if ((Object)(object)val.nextfloor == (Object)null || val.midSpin || val.seqID == 0)
			{
				continue;
			}
			double angle = GetAngle(GetFloor(val.seqID + 1));
			double angleLength = GetAngleLength(val);
			double num3 = FixAngle((angleLength / multiplier - angleLength) * (double)((!val.isCCW) ? 1 : (-1)) * (double)(instance.levelData.isOldLevel ? 1 : (-1)));
			num = FixAngle(num + num3);
			float num4 = (float)FixAngle(angle + num);
			if (angleLength / multiplier > 360.0)
			{
				if (!correction.HasValue)
				{
					return Error(-4, "floor", val.seqID);
				}
				LevelEvent val2 = new LevelEvent(val.seqID, (LevelEventType)48);
				val2.GetData()["duration"] = (float)((int)(angleLength / multiplier / 360.0) + 1);
				val2.GetData()["angleCorrectionDir"] = correction.Value;
				instance.events.Add(val2);
			}
			if (instance.levelData.isOldLevel)
			{
				if (num4 % 15f != 0f)
				{
					return Error(-5, "floor", val.seqID + 1);
				}
				stringBuilder.Remove(val.seqID, 1).Insert(val.seqID, "UoTEJpRAMCBYDVFZNxLWHQGq"[(int)num4 / 15]);
			}
			else
			{
				list2[val.seqID] = num4;
			}
		}
		instance.levelData.pathData = stringBuilder.ToString();
		instance.levelData.angleData = list2;
		Finish(instance);
		return Ok();
	}

	private static void ApplyDirection(AngleMode direction, List<scrFloor> floors)
	{
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Expected Obj, but got Unknown
		if (direction == AngleMode.None)
		{
			return;
		}
		scnEditor instance = scnEditor.instance;
		bool flag = floors[0].isCCW;
		for (int i = floors[0].seqID; i <= floors[floors.Count - 1].seqID; i++)
		{
			scrFloor floor = GetFloor(i);
			if (!((Object)(object)floor?.nextfloor == (Object)null) && !floor.midSpin)
			{
				double angleLength = GetAngleLength(floor, flag);
				if (direction == AngleMode.Internal == angleLength > GetAngleLength(floor, !flag))
				{
					instance.events.Add(new LevelEvent(EventFloor(floor), (LevelEventType)2));
					flag = !flag;
				}
			}
		}
	}

	private static void AddSpeedEvent(scnEditor editor, int floor, double bpm, double previous, MultiplyType type, EventOrder order, LevelEvent existing = null)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		LevelEvent val = existing ?? new LevelEvent(floor, (LevelEventType)1);
		val.floor = floor;
		if (type == MultiplyType.Bpm)
		{
			val.GetData()["speedType"] = MultiplyType.Bpm;
			val.GetData()["beatsPerMinute"] = (float)bpm;
		}
		else
		{
			val.GetData()["speedType"] = MultiplyType.Multiplier;
			val.GetData()["bpmMultiplier"] = (float)(bpm / previous);
		}
		if (order == EventOrder.Twirl)
		{
			editor.events.Add(val);
		}
		else
		{
			((List<LevelEvent>)(object)editor.events).Insert(0, val);
		}
	}

	private static bool InRange(LevelEvent e, List<scrFloor> floors)
	{
		if (e.floor >= floors[0].seqID)
		{
			return e.floor <= floors[floors.Count - 1].seqID;
		}
		return false;
	}

	private static int EventFloor(scrFloor floor)
	{
		int num;
		for (num = floor.seqID; num > 0; num--)
		{
			scrFloor floor2 = GetFloor(num - 1);
			if (floor2 == null || !floor2.midSpin)
			{
				break;
			}
		}
		return num;
	}

	private static double GetAngleLength(scrFloor floor, bool? ccw = null)
	{
		double angle = GetAngle(floor);
		if (scnEditor.instance.levelData.isOldLevel)
		{
			angle = ((ccw ?? floor.isCCW) ? (angle - GetAngle(floor.nextfloor)) : (0.0 - angle + GetAngle(floor.nextfloor)));
		}
		else
		{
			angle = ((!(ccw ?? floor.isCCW)) ? (angle - GetAngle(floor.nextfloor)) : (0.0 - angle + GetAngle(floor.nextfloor)));
		}
		angle += 180.0;
		if (floor.numPlanets > 2 && (Object)(object)floor.prevfloor != (Object)null && !floor.prevfloor.midSpin)
		{
			angle -= (double)(180f * (float)(floor.numPlanets - 2) / (float)floor.numPlanets);
		}
		angle = FixAngle(angle);
		if (angle != 0.0)
		{
			return angle;
		}
		return 360.0;
	}

	private static double GetAngle(scrFloor floor)
	{
		if (scnEditor.instance.levelData.isOldLevel)
		{
			if (floor.seqID == 0)
			{
				return 90.0;
			}
			if (scnEditor.instance.levelData.pathData[floor.seqID - 1] == '!')
			{
				return FixAngle(GetAngle(GetFloor(floor.seqID - 1)) + 180.0);
			}
			double num = (double)"UoTEJpRAMCBYDVFZNxLWHQGq".IndexOf(scnEditor.instance.levelData.pathData[floor.seqID - 1]) * 15.0;
			if (num == -15.0)
			{
				scrFloor floor2 = GetFloor(floor.seqID - 1);
				num = ((scnEditor.instance.levelData.pathData[floor.seqID - 1] == '7') ? (GetAngle(floor2) - 52.0) : (GetAngle(floor2) - 72.0));
			}
			return FixAngle(num);
		}
		if (floor.seqID == 0)
		{
			return 0.0;
		}
		if (GetFloor(floor.seqID - 1).midSpin)
		{
			return FixAngle(GetAngle(GetFloor(floor.seqID - 1)) + 180.0);
		}
		return FixAngle(scnEditor.instance.levelData.angleData[floor.seqID - 1]);
	}

	private static scrFloor GetFloor(int id)
	{
		if (id < 0 || id >= scrLevelMaker.instance.listFloors.Count)
		{
			return null;
		}
		return scrLevelMaker.instance.listFloors[id];
	}

	private static double FixAngle(double angle)
	{
		if (angle == 999.0)
		{
			return angle;
		}
		while (angle >= 360.0)
		{
			angle -= 360.0;
		}
		while (angle < 0.0)
		{
			angle += 360.0;
		}
		return angle;
	}

	private static void Finish(scnEditor editor)
	{
		editor.RemakePath(true, true);
		MarkUnsaved(editor);
	}

	private static void SaveState(scnEditor editor)
	{
		Invoke(editor, "SaveState", true, true);
	}

	private static void MarkUnsaved(scnEditor editor)
	{
		((object)editor).GetType().GetField("unsavedChanges", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(editor, true);
	}

	private static object Invoke(object target, string name, params object[] args)
	{
		return target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo m) => m.Name == name && m.GetParameters().Length == args.Length)?.Invoke(target, args);
	}

	private static Tuple<int, Dictionary<string, object>> Ok()
	{
		return Tuple.Create<int, Dictionary<string, object>>(1, null);
	}

	private static Tuple<int, Dictionary<string, object>> Error(int code, string key = null, object value = null)
	{
		Dictionary<string, object> item = ((key == null) ? null : new Dictionary<string, object> { [key] = value });
		return Tuple.Create(code, item);
	}

	private static string ResultMessage(Tuple<int, Dictionary<string, object>> result)
	{
		return result.Item1 switch
		{
			1 => "处理完成。", 
			-3 => "选区中包含暂停、重复或角度校正等不兼容事件，请先移除后重试。", 
			-4 => string.Format("第 {0} 格产生超过 360° 的角度，请开启角度校正。", result.Item2?["floor"]), 
			-5 => string.Format("第 {0} 格无法转换为旧格式支持的 15° 倍数。", result.Item2?["floor"]), 
			-6 => "倍数必须大于 0。", 
			_ => "处理失败。", 
		};
	}
}
