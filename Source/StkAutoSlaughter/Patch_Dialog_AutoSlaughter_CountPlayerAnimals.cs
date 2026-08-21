using HarmonyLib;
using RimWorld;
using Verse;

namespace StkAutoSlaughter;

[HarmonyPatch(typeof(Dialog_AutoSlaughter), nameof(Dialog_AutoSlaughter.CountPlayerAnimals))]
public static class Patch_Dialog_AutoSlaughter_CountPlayerAnimals
{
	// Replacing entire vanilla method, because I think it will be easier to maintain than a huge transplier
	[HarmonyPrefix]
	public static bool Prefix(
		Dialog_AutoSlaughter __instance,
		Map map,
		AutoSlaughterConfig config,
		ThingDef animal,
		ref int currentMales,
		ref int currentMalesYoung,
		ref int currentFemales,
		ref int currentFemalesYoung,
		ref int currentTotal,
		ref int currentPregnant,
		ref int currentBonded)
	{
		currentMales = 0;
		currentMalesYoung = 0;
		currentFemales = 0;
		currentFemalesYoung = 0;
		currentTotal = 0;
		currentPregnant = 0;
		currentBonded = 0;
		
		foreach (Pawn spawnedColonyAnimal in map.mapPawns.SpawnedColonyAnimals)
		{
			if (spawnedColonyAnimal.def != animal || !AutoSlaughterManager.CanEverAutoSlaughter(spawnedColonyAnimal))
				continue;

			if (spawnedColonyAnimal.Name != null || spawnedColonyAnimal.relations.GetDirectRelationsCount(PawnRelationDefOf.Bond) > 0)
				currentBonded++;

			if (spawnedColonyAnimal.health.hediffSet.HasHediff(HediffDefOf.Pregnant))
				currentPregnant++;

			if (spawnedColonyAnimal.gender == Gender.Male)
			{
				currentMales++;
				if (!spawnedColonyAnimal.ageTracker.CurLifeStage.reproductive)
					currentMalesYoung++;
			}

			else if (spawnedColonyAnimal.gender == Gender.Female)
			{
				currentFemales++;
				if (!spawnedColonyAnimal.ageTracker.CurLifeStage.reproductive)
					currentFemalesYoung++;
			}

			currentTotal++;
		}

		return false;
	}

}
