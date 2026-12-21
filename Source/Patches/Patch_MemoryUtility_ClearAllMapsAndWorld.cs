using HarmonyLib;
using Verse.Profile;

namespace Everybody_Gets_One.Patches
{
	// The game clears its bill clipboard when a game ends; the copied person counter goes with it
	[HarmonyPatch(typeof(MemoryUtility), nameof(MemoryUtility.ClearAllMapsAndWorld))]
	public static class Patch_MemoryUtility_ClearAllMapsAndWorld
	{
		public static void Postfix()
		{
			Patch_Bill_DoInterface.Clipboard = null;
		}
	}
}
