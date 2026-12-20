using HarmonyLib;

namespace BetterEditor;

[HarmonyPatch(typeof(scnEditor), "Play")]
internal static class PreviewPlayPatch
{
	private static void Prefix()
	{
		PreviewManager.Playing = true;
		PreviewManager.ClearFakeFloors();
	}
}
