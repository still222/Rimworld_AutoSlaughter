using UnityEngine;
using Verse;

namespace StkAutoSlaughter;
public class SlaughterModSettings : ModSettings
{
	public static bool countNamedAsBonded = true;

	public override void ExposeData()
	{
		base.ExposeData();

		Scribe_Values.Look(ref countNamedAsBonded, "countNamedAsBonded", true);
	}

}
public class StkAutoSlaughter : Mod
{
	public override string SettingsCategory() => "StK AutoSlaughter";
	public StkAutoSlaughter(ModContentPack content) : base(content)
	{
		GetSettings<SlaughterModSettings>();
	}

	public override void DoSettingsWindowContents(Rect canvas)
	{
		Listing_Standard listing = new();
		listing.Begin(canvas);
		listing.Gap();

		listing.CheckboxLabeled("stk.autoslaughter.countNamedAsBonded".TranslateSimple(),
			ref SlaughterModSettings.countNamedAsBonded);
		listing.End();
	}

}