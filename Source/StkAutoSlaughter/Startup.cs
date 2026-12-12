using HarmonyLib;
using Verse;

namespace StkAutoSlaughter;

[StaticConstructorOnStartup]
public static class Startup
{
	static Startup()
	{
		var harmony = new Harmony("stk.autoslaughter");
		harmony.PatchAll();
	}

}
