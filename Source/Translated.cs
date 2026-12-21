using System.Collections.Generic;
using Verse;

namespace Everybody_Gets_One
{
	// Translated UI text, cached until the language changes
	public static class Translated
	{
		private static LoadedLanguage language;
		private static readonly Dictionary<string, string> texts = new();
		private static readonly Dictionary<string, string> requirements = new();

		public static string Get(string key)
		{
			CheckLanguage();
			if (!texts.TryGetValue(key, out string text))
				texts[key] = text = key.Translate().Resolve();
			return text;
		}

		public static string Requires(string packageId)
		{
			CheckLanguage();
			if (!requirements.TryGetValue(packageId, out string text))
				requirements[packageId] = text = packageId == Compat.VFEPirates.PackageId
					? "EGO_RequiresVFEPirates".Translate().Resolve()
					: "EGO_RequiresDlc".Translate(ModLister.GetExpansionWithIdentifier(packageId)?.label ?? packageId).Resolve();
			return text;
		}

		private static void CheckLanguage()
		{
			if (language == LanguageDatabase.activeLanguage)
				return;
			texts.Clear();
			requirements.Clear();
			language = LanguageDatabase.activeLanguage;
		}
	}
}
