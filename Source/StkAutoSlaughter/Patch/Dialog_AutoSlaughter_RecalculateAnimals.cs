using HarmonyLib;
using RimWorld;

namespace StkAutoSlaughter.Patch;

[HarmonyPatch(typeof(Dialog_AutoSlaughter), nameof(Dialog_AutoSlaughter.RecalculateAnimals))]
public static class Dialog_AutoSlaughter_RecalculateAnimals
{
	// RecalculateAnimals called when pregnant or bonded settings are changed
	// which we need to track in order to properly update the animals list
	// otherwise reload/changing numeric settings will be required for it to work
	[HarmonyPostfix]
	public static void Postfix(Dialog_AutoSlaughter __instance)
	{
		__instance.map.autoSlaughterManager.Notify_ConfigChanged();
	}

}
