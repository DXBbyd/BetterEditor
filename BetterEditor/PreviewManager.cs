using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterEditor;

public static class PreviewManager
{
	internal static bool Enabled;

	internal static bool Playing;

	internal static int Start;

	internal static int End;

	internal static int Vertices = 2;

	internal static bool Inverse;

	internal static bool FollowEnd;

	internal static readonly List<scrFloor> FakeFloors = new List<scrFloor>();

	private static int _lastSignature;

	private static float _nextCheckTime;

	private static bool _building;

	public static string Enable(int start, int end, int vertices, bool inverse, bool followEnd)
	{
		if ((Object)(object)scnEditor.instance == (Object)null || (Object)(object)scrLevelMaker.instance == (Object)null)
		{
			return "请先进入关卡编辑器。";
		}
		if (scnEditor.instance.levelData.isOldLevel)
		{
			return "预览只支持角度数据格式的关卡。";
		}
		if (vertices < 2)
		{
			return "顶点数必须至少为 2。";
		}
		int count = scrLevelMaker.instance.listFloors.Count;
		FollowEnd = followEnd;
		Start = Mathf.Clamp(start, 0, count - 1);
		End = (followEnd ? (count - 1) : Mathf.Clamp(end, 0, count - 1));
		if (Start > End)
		{
			int start2 = Start;
			Start = End;
			End = start2;
		}
		Vertices = vertices;
		Inverse = inverse;
		Enabled = true;
		Playing = false;
		_lastSignature = 0;
		Rebuild();
		return "预览已开启。";
	}

	public static void Disable()
	{
		if (Enabled)
		{
			_ = 1;
		}
		else
			_ = FakeFloors.Count > 0;
		Enabled = false;
		FollowEnd = false;
		_lastSignature = 0;
		ClearFakeFloors();
	}

	public static void Rebuild()
	{
		if ((Object)(object)scnEditor.instance == (Object)null || Playing)
		{
			return;
		}
		try
		{
			Build();
		}
		catch (Exception ex)
		{
			Main.Logger.Error(ex.ToString());
			Enabled = false;
			ClearFakeFloors();
		}
	}

	public static void Tick()
	{
		if (!Enabled || Playing || _building || Time.unscaledTime < _nextCheckTime)
		{
			return;
		}
		_nextCheckTime = Time.unscaledTime + 0.12f;
		if (!((Object)(object)ADOBase.lm == (Object)null) && ADOBase.lm.listFloors != null && ADOBase.lm.listFloors.Count != 0)
		{
			if (FollowEnd)
			{
				End = ADOBase.lm.listFloors.Count - 1;
			}
			if (ComputeSignature() != _lastSignature)
			{
				Build();
			}
		}
	}

	public static int CurrentEnd()
	{
		if ((Object)(object)ADOBase.lm == (Object)null || ADOBase.lm.listFloors == null || ADOBase.lm.listFloors.Count == 0)
		{
			return End;
		}
		if (!FollowEnd)
		{
			return Mathf.Clamp(End, 0, ADOBase.lm.listFloors.Count - 1);
		}
		return ADOBase.lm.listFloors.Count - 1;
	}

	internal static void ClearFakeFloors()
	{
		foreach (scrFloor item in FakeFloors.Where((scrFloor f) => (Object)(object)f != (Object)null).ToList())
		{
			Object.DestroyImmediate((Object)(object)((Component)item).gameObject);
		}
		FakeFloors.Clear();
		GameObject val = GameObject.Find("MagicShapeStandalonePreview");
		if ((Object)(object)val != (Object)null)
		{
			Object.DestroyImmediate((Object)(object)val);
		}
	}

	internal static void Build()
	{
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Expected Obj, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		if (_building)
		{
			return;
		}
		_building = true;
		try
		{
			ClearFakeFloors();
			if (!Enabled || Playing || (Object)(object)scnEditor.instance == (Object)null || (Object)(object)ADOBase.lm == (Object)null || ADOBase.lm.isOldLevel || ADOBase.lm.listFloors == null || ADOBase.lm.listFloors.Count == 0)
			{
				return;
			}
			List<scrFloor> listFloors = ADOBase.lm.listFloors;
			if (FollowEnd)
			{
				End = listFloors.Count - 1;
			}
			int num = Mathf.Clamp(Start, 0, listFloors.Count - 1);
			int num2 = Mathf.Clamp(End, 0, listFloors.Count - 1);
			if (num > num2)
			{
				int num3 = num;
				num = num2;
				num2 = num3;
			}
			GameObject val = new GameObject("MagicShapeStandalonePreview");
			Vector3 val2 = ((Component)listFloors[num2]).transform.position;
			scrFloor val3 = null;
			int num4 = 100 + listFloors.Count + (num2 - num + 1) * (Vertices - 1);
			int num5 = ((!Inverse) ? 1 : (-1));
			for (int i = 1; i < Vertices; i++)
			{
				for (int j = num; j <= num2; j++)
				{
					float num6 = ((j == 0) ? 0f : listFloors[j].floatDirection);
					double num7;
					if (num6 != 999f)
					{
						num7 = (double)(0f - num6 + 90f + 360f / (float)Vertices * (float)i * (float)num5) * Math.PI / 180.0;
					}
					else
					{
						num7 = (((Object)(object)val3 != (Object)null) ? val3.entryangle : listFloors[num2].entryangle);
					}
					val2 += scrMisc.getVectorFromAngle(num7, (double)scrController.instance.tileSize);
					GameObject val4 = Object.Instantiate<GameObject>(ADOBase.lm.meshFloor, val2, Quaternion.identity);
					((Object)val4).name = $"Magic Shape Preview #{j}";
					val4.transform.SetParent(val.transform, true);
					scrFloor component = val4.GetComponent<scrFloor>();
					component.entryangle = (num7 + Math.PI) % (Math.PI * 2.0);
					component.exitangle = num7;
					component.prevfloor = val3;
					if ((Object)(object)val3 != (Object)null)
					{
						val3.exitangle = num7;
						val3.nextfloor = component;
						val3.midSpin = num6 == 999f;
						val3.UpdateAngle(true);
					}
					val3 = component;
					component.floorRenderer.color = new Color(1f, 1f, 1f, 0.42f);
					if ((Object)(object)component.editorNumText != (Object)null && (Object)(object)component.editorNumText.letterText != (Object)null)
					{
						((Component)component.editorNumText.letterText).gameObject.SetActive(false);
					}
					component.SetSortingOrder(num4 * 5);
					num4--;
					FakeFloors.Add(component);
				}
			}
			if ((Object)(object)val3 != (Object)null)
			{
				val3.nextfloor = null;
				val3.midSpin = false;
				val3.exitangle = (val3.entryangle + Math.PI) % (Math.PI * 2.0);
				val3.UpdateAngle(true);
			}
			_lastSignature = ComputeSignature();
		}
		finally
		{
			_building = false;
		}
	}

	private static int ComputeSignature()
	{
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		List<scrFloor> listFloors = ADOBase.lm.listFloors;
		int num = Mathf.Clamp(Start, 0, listFloors.Count - 1);
		int num2 = Mathf.Clamp(CurrentEnd(), 0, listFloors.Count - 1);
		if (num > num2)
		{
			int num3 = num;
			num = num2;
			num2 = num3;
		}
		int num4 = 17;
		num4 = num4 * 31 + listFloors.Count;
		num4 = num4 * 31 + num;
		num4 = num4 * 31 + num2;
		num4 = num4 * 31 + Vertices;
		num4 = num4 * 31 + Inverse.GetHashCode();
		num4 = num4 * 31 + scrController.instance.tileSize.GetHashCode();
		for (int i = num; i <= num2; i++)
		{
			scrFloor val = listFloors[i];
			Vector3 position = ((Component)val).transform.position;
			num4 = num4 * 31 + val.floatDirection.GetHashCode();
			num4 = num4 * 31 + val.entryangle.GetHashCode();
			num4 = num4 * 31 + val.exitangle.GetHashCode();
			num4 = num4 * 31 + val.midSpin.GetHashCode();
			num4 = num4 * 31 + position.x.GetHashCode();
			num4 = num4 * 31 + position.y.GetHashCode();
		}
		return num4;
	}
}
