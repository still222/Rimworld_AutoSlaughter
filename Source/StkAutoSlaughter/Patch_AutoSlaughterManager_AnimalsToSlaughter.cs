using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using static Verse.AutoSlaughterManager;

namespace StkAutoSlaughter;

[HarmonyPatch(typeof(AutoSlaughterManager), nameof(AutoSlaughterManager.AnimalsToSlaughter), MethodType.Getter)]
public static class Patch_AutoSlaughterManager_AnimalsToSlaughter
{
	public static float LifeExpectancyFactor(Pawn animal)
	{
		return 1f;	// In case you want to tune it somehow
	}

	public static float SlaughterWeight(Pawn animal)
	{
		float lifeExpectancy = animal.RaceProps.lifeExpectancy * GenDate.TicksPerYear * LifeExpectancyFactor(animal);
		float AgeBiologicalTicks = animal.ageTracker.AgeBiologicalTicks;

		float ageWeight = AgeBiologicalTicks > lifeExpectancy ?
			AgeBiologicalTicks : lifeExpectancy - AgeBiologicalTicks;

		if (animal.health.hediffSet.HasHediff(HediffDefOf.Pregnant))
			ageWeight *= 1f - animal.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Pregnant).Severity;

		// Even when bonded is allowed, we really should prefer other animals.
		if (animal.relations.GetDirectRelationsCount(PawnRelationDefOf.Bond) > 0)
			ageWeight *= 0.1f;
	
		return ageWeight;
	}

	public static bool CountsAsBonded(Pawn animal)
	{
		if (animal.relations.GetDirectRelationsCount(PawnRelationDefOf.Bond) > 0)
			return true;

		if (SlaughterModSettings.countNamedAsBonded && animal.Name != null && !animal.Name.Numerical)
			return true;

		return false;
	}

	public static IEnumerable<Pawn> CullingList(List<Pawn> inputList, List<Pawn> alreadyInList, AutoSlaughterConfig config, int excessAnimals)
	{
		foreach (Pawn animal in inputList)
		{
			if (excessAnimals <= 0)
				yield break;

			if (alreadyInList != null && alreadyInList.Contains(animal))
				continue;

			if (!CanAutoSlaughterNow(animal)) // Patch this method if you want additional logic to prevent culling
				continue;

			if (!config.allowSlaughterBonded && CountsAsBonded(animal))
				continue;
			
			if (!config.allowSlaughterPregnant && animal.health.hediffSet.HasHediff(HediffDefOf.Pregnant))
				continue;
			
			yield return animal;
			excessAnimals--;
		}

	}

	// Replacing entire vanilla method, because I think it will be easier to maintain than a huge transplier
	[HarmonyPrefix]
	public static bool Prefix(AutoSlaughterManager __instance, ref List<Pawn> __result)
	{
		if (__instance.cacheDirty)
		{
			try
			{
				__instance.animalsToSlaughterCached.Clear();
				foreach (AutoSlaughterConfig config in __instance.configs)
				{
					if (!config.AnyLimit)
						continue;

					tmpAnimals.Clear();
					tmpAnimalsMale.Clear();
					tmpAnimalsMaleYoung.Clear();
					tmpAnimalsFemale.Clear();
					tmpAnimalsFemaleYoung.Clear();

					foreach (Pawn spawnedColonyAnimal in __instance.map.mapPawns.SpawnedColonyAnimals)
					{
						if (spawnedColonyAnimal.def != config.animal)
							continue;

						if (spawnedColonyAnimal.gender == Gender.Male)
						{
							if (!spawnedColonyAnimal.ageTracker.CurLifeStage.reproductive)
								tmpAnimalsMaleYoung.Add(spawnedColonyAnimal);

							tmpAnimalsMale.Add(spawnedColonyAnimal);
						}

						else if (spawnedColonyAnimal.gender == Gender.Female)
						{
							if (!spawnedColonyAnimal.ageTracker.CurLifeStage.reproductive)
								tmpAnimalsFemaleYoung.Add(spawnedColonyAnimal);

							tmpAnimalsFemale.Add(spawnedColonyAnimal);

						}

						tmpAnimals.Add(spawnedColonyAnimal);
					}

					tmpAnimals.SortByDescending(SlaughterWeight);
					tmpAnimalsMale.SortByDescending(SlaughterWeight);
					tmpAnimalsMaleYoung.SortByDescending(SlaughterWeight);
					tmpAnimalsFemale.SortByDescending(SlaughterWeight);
					tmpAnimalsFemaleYoung.SortByDescending(SlaughterWeight);

					int excessAnimals;
					List<Pawn> culledMales = [];
					List<Pawn> culledFemales = [];
					if (config.maxMalesYoung != -1)
					{
						excessAnimals = tmpAnimalsMaleYoung.Count - config.maxMalesYoung;
						culledMales.AddRange(CullingList(tmpAnimalsMaleYoung, null, config, excessAnimals));
					}
					if (config.maxMales != -1)
					{
						excessAnimals = tmpAnimalsMale.Count - config.maxMales - culledMales.Count;
						culledMales.AddRange(CullingList(tmpAnimalsMale, culledMales, config, excessAnimals));
					}
					__instance.animalsToSlaughterCached.AddRange(culledMales);

					if (config.maxFemalesYoung != -1)
					{
						excessAnimals = tmpAnimalsFemaleYoung.Count - config.maxFemalesYoung;
						culledFemales.AddRange(CullingList(tmpAnimalsFemaleYoung, null, config, excessAnimals));
					}
					if (config.maxFemales != -1)
					{
						excessAnimals = tmpAnimalsFemale.Count - config.maxFemales - culledFemales.Count;
						culledFemales.AddRange(CullingList(tmpAnimalsFemale, culledFemales, config, excessAnimals));
					}
					__instance.animalsToSlaughterCached.AddRange(culledFemales);

					if (config.maxTotal != -1)
					{
						excessAnimals = tmpAnimals.Count - config.maxTotal - __instance.animalsToSlaughterCached.Count;
						__instance.animalsToSlaughterCached.AddRange(CullingList(tmpAnimals, __instance.animalsToSlaughterCached, config, excessAnimals));
					}

				}

				__instance.cacheDirty = false;
			}

			finally
			{
				tmpAnimals.Clear();
				tmpAnimalsMale.Clear();
				tmpAnimalsFemale.Clear();
				tmpAnimalsMaleYoung.Clear();
				tmpAnimalsFemaleYoung.Clear();
			}

		}

		__result = __instance.animalsToSlaughterCached;
		return false;
	}

}
