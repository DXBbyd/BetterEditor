using HarmonyLib;

namespace BetterEditor;

[HarmonyPatch(typeof(scrLevelMaker), "MakeLevel")]
internal static class PreviewMakeLevelPatch
{
	private static void Postfix()
	{
		PreviewManager.Build();
	}
}
