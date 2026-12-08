using HarmonyLib;
using MegaCrit.Sts2.Core.Saves;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(SaveManager), "DeleteCurrentMultiplayerRun")]
internal class SaveManagerDeleteCurrentMultiplayerRunPatch
{
	private static bool Prefix()
	{
		if (!RunManagerOnEndedPatch.EndingLanRun)
		{
			return true;
		}
		LanRunSaveManagerService.Instance.DeleteCurrentMultiplayerRun();
		return false;
	}
}
