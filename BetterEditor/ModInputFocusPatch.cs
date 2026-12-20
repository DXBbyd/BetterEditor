using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterEditor;

[HarmonyPatch(typeof(scnEditor), "get_userIsEditingAnInputField")]
internal static class ModInputFocusPatch
{
	private static void Postfix(ref bool __result)
	{
		if (__result || (Object)(object)EventSystem.current == (Object)null)
		{
			return;
		}
		GameObject currentSelectedGameObject = EventSystem.current.currentSelectedGameObject;
		if (!((Object)(object)currentSelectedGameObject == (Object)null) && !((Object)(object)currentSelectedGameObject.GetComponent<ModInputMarker>() == (Object)null))
		{
			InputField component = currentSelectedGameObject.GetComponent<InputField>();
			if ((Object)(object)component != (Object)null && component.isFocused)
			{
				__result = true;
			}
		}
	}
}
