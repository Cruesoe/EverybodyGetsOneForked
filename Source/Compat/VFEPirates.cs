using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Everybody_Gets_One.Compat
{
	[StaticConstructorOnStartup]
	public static class VFEPirates
	{
		public const string PackageId = "oskarpotocki.vfe.pirates";

		private static readonly Type warcasketType;

		public static bool Active => warcasketType != null;

		static VFEPirates()
		{
			if (ModLister.GetActiveModWithIdentifier(PackageId, ignorePostfix: true) != null)
				warcasketType = AccessTools.TypeByName("VFEPirates.Apparel_Warcasket");
		}

		public static bool InWarcasket(Pawn pawn)
		{
			if (warcasketType == null || pawn.apparel == null)
				return false;
			List<Apparel> worn = pawn.apparel.WornApparel;
			for (int i = 0; i < worn.Count; i++)
			{
				if (warcasketType.IsInstanceOfType(worn[i]))
					return true;
			}
			return false;
		}
	}
}
