using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Timeline;
using MegaCrit.Sts2.Core.Unlocks;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(UnlockState), MethodType.Constructor, new Type[] { typeof(ProgressState) })]
internal class UnlockStateConstructorPatch
{
	private static void Postfix(HashSet<string> ____unlockedEpochIds, HashSet<ModelId> ____encountersSeen)
	{
		____unlockedEpochIds.UnionWith(EpochModel.AllEpochIds.Where(UnlockState.IsValidEpoch));
		____encountersSeen.UnionWith(ModelDb.AllEncounters.Select((EncounterModel encounter) => encounter.Id));
	}
}
