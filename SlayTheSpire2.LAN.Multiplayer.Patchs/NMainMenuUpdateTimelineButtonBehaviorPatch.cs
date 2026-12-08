using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Timeline;
using MegaCrit.Sts2.Core.Unlocks;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NMainMenu), "UpdateTimelineButtonBehavior")]
internal class NMainMenuUpdateTimelineButtonBehaviorPatch
{
	private static void Prefix()
	{
		HashSet<string> revealed = (from epoch in SaveManager.Instance.Progress.Epochs
			where epoch.State == EpochState.Revealed
			select epoch.Id).ToHashSet();
		List<string> list = (from id in EpochModel.AllEpochIds.Where(UnlockState.IsValidEpoch)
			where !revealed.Contains(id)
			select id).ToList();
		if (list.Count == 0)
		{
			return;
		}
		foreach (string item in list)
		{
			SaveManager.Instance.ObtainEpochOverride(item, EpochState.Revealed);
		}
		SaveManager.Instance.SaveProgressFile();
		Log.Info($"Revealed {list.Count} timeline epochs");
	}
}
