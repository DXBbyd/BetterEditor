using HarmonyLib;

namespace BetterEditor;

[HarmonyPatch(typeof(scnEditor), "Awake")]
internal static class PreviewEditorAwakePatch
{
	private static void Prefix()
	{
		PreviewManager.Playing = false;
		PreviewManager.Enabled = false;
		PreviewManager.ClearFakeFloors();
	}
}
