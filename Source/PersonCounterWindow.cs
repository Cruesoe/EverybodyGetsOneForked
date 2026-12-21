using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Everybody_Gets_One
{
	// Edits who a bill counts; a bill gets its own counter only once its settings differ from the default
	public class PersonCounterWindow : Window
	{
		private readonly Bill_Production bill;
		private readonly string title;
		private PersonCounter counter;

		// Settings the count and summaries were last built for
		private PersonCounter shownSettings;
		private string countedText;
		private string xenotypeSummary;
		private string ideoSummary;
		private string apparelPolicySummary;

		public PersonCounterWindow(Bill_Production bill)
		{
			this.bill = bill;
			title = "EGO_PersonCounterTitle".Translate(bill.LabelCap).Resolve();
			counter = bill.HasPersonCounter() ? bill.GetPersonCounter() : bill.PersonCounterOrDefault().Clone();
			forcePause = true;
			doCloseX = true;
			absorbInputAroundWindow = true;
			closeOnClickedOutside = true;
			onlyOneOfTypeAllowed = true;
		}

		private static PersonCountWorldComp Comp => Find.World.GetComponent<PersonCountWorldComp>();

		public override Vector2 InitialSize => new Vector2(460f, 720f);

		public override void DoWindowContents(Rect inRect)
		{
			RefreshIfChanged();
			Listing_Standard listing = new Listing_Standard();
			listing.Begin(inRect);

			Text.Font = GameFont.Medium;
			listing.Label(title);
			Text.Font = GameFont.Small;
			listing.GapLine();

			Checkbox(listing, "EGO_CountColonists", ref counter.colonists, true, null);
			Checkbox(listing, "EGO_CountSlaves", ref counter.slaves, ModsConfig.IdeologyActive, ModContentPack.IdeologyModPackageId);
			Checkbox(listing, "EGO_CountPrisoners", ref counter.prisoners, true, null);
			Checkbox(listing, "EGO_CountQuestLodgers", ref counter.questLodgers, true, null);
			Checkbox(listing, "EGO_CountMechanoids", ref counter.mechanoids, ModsConfig.BiotechActive, ModContentPack.BiotechModPackageId);
			Checkbox(listing, "EGO_CountAnimals", ref counter.animals, true, null);

			listing.GapLine();
			listing.Label(Translated.Get("EGO_FiltersHeader"), tooltip: Translated.Get("EGO_FiltersHeaderTip"));
			Rect ageRow = listing.GetRect(Text.LineHeight);
			float third = ageRow.width / 3f;
			CheckboxIn(ageRow.LeftPartPixels(third - 10f), "EGO_CountAdults", ref counter.adults, ModsConfig.BiotechActive, ModContentPack.BiotechModPackageId, true);
			CheckboxIn(new Rect(ageRow.x + third, ageRow.y, third - 10f, ageRow.height), "EGO_CountChildren", ref counter.children, ModsConfig.BiotechActive, ModContentPack.BiotechModPackageId, true);
			CheckboxIn(new Rect(ageRow.x + 2f * third, ageRow.y, third - 10f, ageRow.height), "EGO_CountBabies", ref counter.babies, ModsConfig.BiotechActive, ModContentPack.BiotechModPackageId, true);
			listing.Gap(listing.verticalSpacing);
			Checkbox(listing, "EGO_CountWarcaskets", ref counter.warcaskets, Compat.VFEPirates.Active, Compat.VFEPirates.PackageId, true);
			FilterButton(listing, "EGO_FilterXenotype", xenotypeSummary,
				XenotypeOptions, () => { counter.xenotypes.Clear(); counter.customXenotypes.Clear(); }, ModsConfig.BiotechActive, ModContentPack.BiotechModPackageId, null);
			FilterButton(listing, "EGO_FilterIdeo", ideoSummary,
				IdeoOptions, () => counter.ideos.Clear(), ModsConfig.IdeologyActive, ModContentPack.IdeologyModPackageId, null);
			FilterButton(listing, "EGO_FilterApparelPolicy", apparelPolicySummary,
				ApparelPolicyOptions, () => counter.apparelPolicies.Clear(), true, null, Translated.Get("EGO_FilterApparelPolicyTip"));

			listing.GapLine();
			if (listing.RadioButton(Translated.Get("EGO_CountThisMap"), !counter.allMaps))
				counter.allMaps = false;
			if (listing.RadioButton(Translated.Get("EGO_CountAllMaps"), counter.allMaps))
				counter.allMaps = true;

			if (!bill.HasPersonCounter() && !counter.SameSettings(Comp.defaultCounter))
				bill.SetPersonCounter(counter);

			listing.GapLine();
			listing.Label(countedText);

			listing.Gap();
			if (listing.ButtonText(Translated.Get("EGO_SetAsDefault"), Translated.Get("EGO_SetAsDefaultTip")))
			{
				Comp.defaultCounter = counter.Clone();
				bill.RemovePersonCounter();
			}
			if (listing.ButtonText(Translated.Get("EGO_ResetCounter")))
			{
				bill.RemovePersonCounter();
				counter = Comp.defaultCounter.Clone();
			}

			listing.End();
		}

		// The game is paused while this is open, so the count changes only with the settings
		private void RefreshIfChanged()
		{
			if (shownSettings != null && counter.SameSettings(shownSettings))
				return;
			shownSettings = counter.Clone();
			counter.ClearCache();
			countedText = "EGO_CountedNow".Translate(counter.Count(bill.Map)).Resolve();
			xenotypeSummary = Summary(counter.xenotypes.Count + counter.customXenotypes.Count,
				() => counter.xenotypes.Count > 0 ? counter.xenotypes[0].LabelCap.Resolve() : counter.customXenotypes[0].CapitalizeFirst());
			ideoSummary = Summary(counter.ideos.Count, () => counter.ideos[0].name.CapitalizeFirst());
			apparelPolicySummary = Summary(counter.apparelPolicies.Count, () => counter.apparelPolicies[0].label);
		}

		private static string Summary(int selectedCount, Func<string> singleLabel) =>
			selectedCount == 0 ? Translated.Get("EGO_FilterAny") : selectedCount == 1 ? singleLabel() : "EGO_FilterSelected".Translate(selectedCount).Resolve();

		private List<FilterOption> XenotypeOptions()
		{
			List<FilterOption> options = DefDatabase<XenotypeDef>.AllDefs.OrderBy(def => def.label)
				.Select(def => new FilterOption(def.LabelCap, () => counter.xenotypes.Contains(def), on => Toggle(counter.xenotypes, def, on)))
				.ToList();
			// Custom xenotypes: saved designs, ones carried by pawns on any map, and ones already picked
			IEnumerable<string> customNames = Current.Game.customXenotypeDatabase.customXenotypes.Select(custom => custom.name)
				.Concat(Find.Maps.SelectMany(map => map.mapPawns.AllPawnsSpawned).Where(pawn => pawn.genes != null && pawn.genes.UniqueXenotype).Select(pawn => pawn.genes.xenotypeName))
				.Concat(counter.customXenotypes)
				.Where(name => !name.NullOrEmpty())
				.Distinct()
				.OrderBy(name => name);
			options.AddRange(customNames.Select(name => new FilterOption(name.CapitalizeFirst(), () => counter.customXenotypes.Contains(name), on => Toggle(counter.customXenotypes, name, on))));
			return options;
		}

		private List<FilterOption> IdeoOptions() =>
			Find.IdeoManager.IdeosInViewOrder
				.Select(ideo => new FilterOption(ideo.name.CapitalizeFirst(), () => counter.ideos.Contains(ideo), on => Toggle(counter.ideos, ideo, on)))
				.ToList();

		private List<FilterOption> ApparelPolicyOptions() =>
			Current.Game.outfitDatabase.AllOutfits
				.Select(policy => new FilterOption(policy.label, () => counter.apparelPolicies.Contains(policy), on => Toggle(counter.apparelPolicies, policy, on)))
				.ToList();

		private static void Toggle<T>(List<T> list, T item, bool on)
		{
			if (on && !list.Contains(item))
				list.Add(item);
			else if (!on)
				list.Remove(item);
		}

		// Opens the filter's checklist, whose options are built only then
		private static void FilterButton(Listing_Standard listing, string key, string summary, Func<List<FilterOption>> getOptions, Action clear, bool available, string requiredPackageId, string tooltip)
		{
			Rect rect = listing.GetRect(30f);
			Widgets.Label(rect.LeftPart(0.4f), Translated.Get(key));
			Rect buttonRect = rect.RightPart(0.6f);
			if (Widgets.ButtonText(buttonRect, available ? summary : Translated.Get("EGO_FilterAny"), active: available) && available)
				Find.WindowStack.Add(new FilterChecklistWindow(Translated.Get(key), getOptions(), clear));
			if (!available)
				TooltipHandler.TipRegion(rect, Translated.Requires(requiredPackageId));
			else if (tooltip != null)
				TooltipHandler.TipRegion(rect, tooltip);
			listing.Gap(listing.verticalSpacing);
		}

		private static void Checkbox(Listing_Standard listing, string key, ref bool value, bool available, string requiredPackageId, bool unavailableValue = false)
		{
			CheckboxIn(listing.GetRect(Text.LineHeight), key, ref value, available, requiredPackageId, unavailableValue);
			listing.Gap(listing.verticalSpacing);
		}

		// Options for an inactive DLC or mod stay visible but greyed out, showing unavailableValue, with a tooltip naming it
		private static void CheckboxIn(Rect rect, string key, ref bool value, bool available, string requiredPackageId, bool unavailableValue = false)
		{
			bool shown = available ? value : unavailableValue;
			Widgets.CheckboxLabeled(rect, Translated.Get(key), ref shown, disabled: !available);
			if (available)
				value = shown;
			else
				TooltipHandler.TipRegion(rect, Translated.Requires(requiredPackageId));
		}
	}
}
