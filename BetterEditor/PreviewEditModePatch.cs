using HarmonyLib;

namespace BetterEditor;

[HarmonyPatch(typeof(scnEditor), "SwitchToEditMode")]
internal static class PreviewEditModePatch
{
	private static void Prefix()
	{
		PreviewManager.Playing = false;
	}
}
